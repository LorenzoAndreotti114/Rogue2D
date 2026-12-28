using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

/// <summary>
/// Lo scudiero che aiuta il cavaliere. Lo segue rifacendo con un po' di ritardo il suo stesso percorso, così passa
/// ovunque passi lui: salti, muri e passaggi bassi. Quando un nemico è a tiro decide da solo di caricarlo.
/// I nemici mirano sempre al cavaliere, ma i loro colpi feriscono anche lui; trappole e contatto no.
/// Se cade torna solo quando muore, e ricomincia, anche il cavaliere.
/// </summary>
[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class Companion : MonoBehaviour
{
    enum Stato { Segue, Carica, Rientra, Ferito, Caduto }
    enum Posa { Corsa, Aria, Muro, Capriola }

    // Un tratto del percorso del cavaliere, lungo un fotogramma.
    struct Passo
    {
        public Vector2 Posizione;
        public float Durata;
        public float Lunghezza;
        public Posa Posa;
        public float Fase;          // del salto: 0 allo stacco, 1 all'atterraggio
        public bool VersoSinistra;
    }

    public const int VitaMassima = 3;

    [Header("Seguire")]
    [SerializeField, Min(0.5f), Tooltip("Quanta strada lascia tra sé e il cavaliere (unità).")] float distanza = 2f;
    [SerializeField, Min(1f), Tooltip("Quanto va più veloce del cavaliere se è rimasto indietro.")] float recupero = 1.35f;
    [SerializeField, Min(0.1f), Tooltip("Velocità quando torna dal cavaliere dopo una carica (unità al secondo).")] float velocitaRientro = 7f;
    [SerializeField, Min(5f), Tooltip("Se è più lontano di così gli riappare vicino (unità).")] float distanzaMassima = 20f;

    [Header("Carica")]
    [SerializeField, Min(0f), Tooltip("Lunghezza della carica (unità).")] float lunghezzaCarica = 6f;
    [SerializeField, Tooltip("Distanza minima e massima del nemico per caricarlo (unità).")] Vector2 tiro = new Vector2(1f, 4.8f);
    [SerializeField, Tooltip("Attesa minima e massima tra due cariche: ogni volta ne sceglie una (secondi).")] Vector2 attesa = new Vector2(2.5f, 4f);
    [SerializeField, Min(1f), Tooltip("Con una sola tacca è più prudente: l'attesa si allunga di tanto.")] float prudenza = 1.8f;
    [SerializeField, Tooltip("Zona colpita dal cavalluccio, rispetto ai piedi.")] Rect areaCarica = new Rect(-0.4f, 0.1f, 1.9f, 1.9f);

    [Header("Danno")]
    [SerializeField] Vector2 centroCorpo = new Vector2(0f, 1.2f);
    [SerializeField] Vector2 dimensioniCorpo = new Vector2(1f, 2.2f);
    [SerializeField, Min(0f), Tooltip("Per quanto non può essere ferito di nuovo (secondi).")] float protezione = 1.5f;
    [SerializeField] LayerMask terreno = 1 << 6;

    // Tempi delle clip Companion_*, in secondi.
    const float DurataCarica = 1.67f, InizioSlancio = 0.1f, FineSlancio = 1.4f;
    const float DurataFerito = 0.33f;
    const float DurataScomparsa = 0.6f, DurataComparsa = 0.3f;
    // Companion_Salto: 3 fotogrammi di stacco, 9 in aria, 3 di atterraggio.
    const int FotogrammiSalto = 15, PrimoInAria = 3, InAria = 9;
    // Companion_Capriola: 12 fotogrammi, il giro completo sono gli 8 dal terzo al decimo.
    const float PrimoGiro = 2.1f / 12f, RipetiDa = 9.7f / 12f;
    const float VelocitaStacco = 16.7f;     // del cavaliere, per ricavare la fase del salto
    const float RitardoMassimo = 5f;        // oltre questi secondi di strada arretrata riappare vicino
    const float RitmoLampeggio = 0.08f;

    static readonly int StatoCapriola = Animator.StringToHash("Capriola");

    /// <summary>Il companion in scena, se è già stato liberato.</summary>
    [NoAutoStaticsCleanup]      // si azzera da solo in OnDestroy
    public static Companion Attuale { get; private set; }

    readonly Queue<Passo> percorso = new Queue<Passo>();
    readonly List<Collider2D> toccati = new List<Collider2D>();
    readonly HashSet<IColpibile> giaColpiti = new HashSet<IColpibile>();

    Animator animator;
    SpriteRenderer disegno;
    Transform cavaliere;
    SaltoCavaliere salto;
    CapriolaCavaliere capriola;
    MovimentoCavaliere movimento;
    MorteCavaliere morte;

    Stato stato;
    string animazione;
    float tempo;                // da quando è cominciato lo stato attuale
    float strada;               // lunghezza del percorso ancora da fare
    float arretrato;            // la stessa, in secondi
    Vector2 ultimaPosizione;    // del cavaliere, all'ultimo passo registrato
    bool appoggiato = true;     // è a terra e può fermarsi qui
    float consumato;            // parte già fatta del primo passo in coda
    Vector2 origine;            // da dove è cominciato il primo passo in coda
    float prossimaCarica;
    float slancio;              // lunghezza della carica in corso
    float verso;
    Vector2 meta;               // dove torna dopo una carica
    float ultimoDanno = float.NegativeInfinity;
    float comparsa;

    /// <summary>Scatta quando cambia la sua vita.</summary>
    public event Action Cambiata;

    public int Vita => StatoPartita.CompanionVita;
    public bool Vivo => stato != Stato.Caduto;

    /// <summary>Quello che sta facendo, per le prove.</summary>
    public string Azione => stato == Stato.Segue ? $"{stato} {animazione}" : stato.ToString();

    /// <summary>Se è già stato liberato lo fa comparire accanto al cavaliere, per esempio entrando in una nuova area.</summary>
    public static void Accompagna(Vector3 posto)
    {
        if (!StatoPartita.CompanionLibero)
            return;
        if (Attuale == null)
            Attuale = Instantiate(Resources.Load<Companion>("Companion"));
        Attuale.transform.position = posto;
        Attuale.percorso.Clear();
    }

    /// <summary>Un colpo che ferisce tutto quello che c'è nell'area, in coordinate mondo: qui conta solo per il companion.</summary>
    public static void ColpisciArea(Rect area, int danno)
    {
        if (Attuale != null)
            Attuale.Subisci(area, danno);
    }

    void Awake()
    {
        animator = GetComponent<Animator>();
        disegno = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        if (Attuale == null)
            Attuale = this;
        var danno = FindAnyObjectByType<DannoCavaliere>();
        if (danno == null)
        {
            enabled = false;
            return;
        }
        cavaliere = danno.transform;
        salto = danno.GetComponent<SaltoCavaliere>();
        capriola = danno.GetComponent<CapriolaCavaliere>();
        movimento = danno.GetComponent<MovimentoCavaliere>();
        morte = danno.GetComponent<MorteCavaliere>();
        morte.Ricominciato += Risorgi;
        ultimaPosizione = cavaliere.position;
        disegno.flipX = movimento.VersoSinistra;
        prossimaCarica = Time.time + attesa.x;

        BarraCompanion.Crea(this);
        // Caduto in un'altra area: resta a terra finché non si ricomincia.
        if (Vita <= 0)
        {
            Passa(Stato.Caduto);
            disegno.enabled = false;
        }
        else
            Mostra("Idle");
    }

    void OnDestroy()
    {
        if (morte != null)
            morte.Ricominciato -= Risorgi;
        if (Attuale == this)
            Attuale = null;
    }

    // Il cavaliere ricomincia: torna anche lui, con la vita piena.
    void Risorgi()
    {
        StatoPartita.CompanionVita = VitaMassima;
        Cambiata?.Invoke();
        ultimoDanno = float.NegativeInfinity;
        Riappari(cavaliere.position);
    }

    void Riappari(Vector2 posto)
    {
        Svuota();
        transform.position = posto;
        ultimaPosizione = cavaliere.position;
        appoggiato = true;
        disegno.enabled = true;
        disegno.flipX = movimento.VersoSinistra;
        comparsa = 0f;
        Passa(Stato.Segue);
        Mostra("Idle");
    }

    // Dopo il cavaliere, che si muove in Update.
    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;
        tempo += dt;
        comparsa += dt;
        Colora();
        if (stato == Stato.Caduto || morte.InCorso)
        {
            // Il cavaliere è a terra: finisce quello che stava facendo e aspetta.
            if (stato == Stato.Segue && appoggiato)
                Mostra("Idle");
            if (stato != Stato.Carica && stato != Stato.Ferito)
                return;
        }
        else
        {
            Registra(dt);
            if (((Vector2)cavaliere.position - (Vector2)transform.position).sqrMagnitude > distanzaMassima * distanzaMassima
                || arretrato > RitardoMassimo)
                Riappari(PostoVicino());
        }

        switch (stato)
        {
            case Stato.Segue:
                Segui(dt);
                if (appoggiato && Time.time >= prossimaCarica)
                    ProvaCarica();
                break;
            case Stato.Carica: Avanza(dt); break;
            case Stato.Rientra: Rientra(dt); break;
            case Stato.Ferito:
                if (tempo >= DurataFerito)
                    TornaDaLui();
                break;
        }
    }

    // ---------- Seguire

    void Registra(float dt)
    {
        Vector2 posizione = cavaliere.position;
        Vector2 spostamento = posizione - ultimaPosizione;
        bool aTerra = salto.ATerra;
        if (aTerra && !capriola.InCorso && spostamento.sqrMagnitude < 1e-6f)
            return;

        float lunga = spostamento.magnitude;
        percorso.Enqueue(new Passo
        {
            Posizione = posizione,
            Durata = dt,
            Lunghezza = lunga,
            Posa = capriola.InCorso ? Posa.Capriola : salto.SulMuro ? Posa.Muro : aTerra ? Posa.Corsa : Posa.Aria,
            Fase = Mathf.Clamp01(0.5f - 0.5f * spostamento.y / dt / VelocitaStacco),
            VersoSinistra = movimento.VersoSinistra,
        });
        if (percorso.Count == 1)
        {
            origine = transform.position;
            consumato = 0f;
        }
        strada += lunga;
        arretrato += dt;
        ultimaPosizione = posizione;
    }

    void Segui(float dt)
    {
        // Percorso finito dove il cavaliere sta in piedi: può starci anche lui, qualunque cosa stesse facendo.
        if (percorso.Count == 0 && salto.ATerra && !capriola.InCorso)
            appoggiato = true;

        // Si ferma solo dove può stare in piedi: un salto o un passaggio basso cominciati vanno finiti.
        if (percorso.Count == 0 || (appoggiato && strada <= distanza))
        {
            if (appoggiato)
                Mostra("Idle");
            return;
        }

        float ritmo = strada > distanza + 1.5f ? recupero : 1f;
        float resto = dt * ritmo;
        Passo passo = default;
        while (resto > 0f && percorso.Count > 0)
        {
            passo = percorso.Peek();
            float manca = passo.Durata - consumato;
            if (resto < manca)
            {
                consumato += resto;
                transform.position = Vector2.Lerp(origine, passo.Posizione, consumato / passo.Durata);
                break;
            }
            resto -= manca;
            Togli();
            transform.position = passo.Posizione;
            if (appoggiato && strada <= distanza)
                break;
        }
        disegno.flipX = passo.VersoSinistra;
        MostraPosa(passo, ritmo);
    }

    // Toglie il primo passo dalla coda: da qui comincia il prossimo.
    void Togli()
    {
        Passo passo = percorso.Dequeue();
        strada = percorso.Count == 0 ? 0f : strada - passo.Lunghezza;
        arretrato = percorso.Count == 0 ? 0f : arretrato - passo.Durata;
        origine = passo.Posizione;
        consumato = 0f;
        appoggiato = passo.Posa == Posa.Corsa;
    }

    void Svuota()
    {
        percorso.Clear();
        strada = arretrato = consumato = 0f;
    }

    void MostraPosa(Passo passo, float ritmo)
    {
        switch (passo.Posa)
        {
            case Posa.Aria:
                int fotogramma = PrimoInAria + Mathf.Min(InAria - 1, (int)(passo.Fase * InAria));
                animazione = "Salto";
                animator.speed = 0f;
                animator.Play("Salto", 0, (fotogramma + 0.5f) / FotogrammiSalto);
                break;
            case Posa.Muro:
                Mostra("Muro");
                break;
            case Posa.Capriola:
                Mostra("Capriola", ritmo);
                // Sotto un soffitto lungo continua a rotolare invece di alzarsi.
                AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash == StatoCapriola && info.normalizedTime > RipetiDa && !PuoAlzarsi())
                    animator.Play(StatoCapriola, 0, Mathf.Max(PrimoGiro, info.normalizedTime - 8f / 12f));
                break;
            default:
                Mostra("Corsa", ritmo);
                break;
        }
    }

    bool PuoAlzarsi() => !Physics2D.OverlapBox((Vector2)transform.position + centroCorpo, new Vector2(1f, 2.1f), 0f, terreno);

    // Un punto del percorso in cui può stare in piedi, non troppo addosso al cavaliere.
    Vector2 PostoVicino()
    {
        Vector2 migliore = cavaliere.position;
        float coda = strada;
        foreach (Passo passo in percorso)
        {
            coda -= passo.Lunghezza;
            if (passo.Posa != Posa.Corsa)
                continue;
            migliore = passo.Posizione;
            if (coda <= distanza)
                break;
        }
        return migliore;
    }

    // ---------- Carica

    void ProvaCarica()
    {
        // Ricontrolla qualche volta al secondo, non a ogni fotogramma.
        prossimaCarica = Time.time + 0.15f;

        Vector2 piedi = transform.position;
        Physics2D.OverlapBox(piedi + Vector2.up * 1.1f, new Vector2(2f * tiro.y, 1.8f), 0f, ContactFilter2D.noFilter, toccati);
        float vicino = float.PositiveInfinity;
        foreach (Collider2D toccato in toccati)
        {
            if (!toccato.TryGetComponent(out INemico nemico) || !nemico.Vivo || nemico.Dormiente)
                continue;
            float scarto = toccato.bounds.center.x - piedi.x;
            if (Mathf.Abs(scarto) >= tiro.x && Mathf.Abs(scarto) < Mathf.Abs(vicino))
                vicino = scarto;
        }
        if (float.IsInfinity(vicino))
            return;

        // Deve poterlo trapassare e avere ancora terreno dall'altra parte.
        float lato = Mathf.Sign(vicino);
        float libera = StradaLibera(lato, lunghezzaCarica);
        if (libera < Mathf.Abs(vicino) + 1f)
            return;

        verso = lato;
        slancio = libera;
        meta = piedi;
        giaColpiti.Clear();
        disegno.flipX = lato < 0f;
        Passa(Stato.Carica);
        Mostra("Carica", 1f, true);
    }

    void Avanza(float dt)
    {
        float passo = slancio * (Percorso(tempo) - Percorso(tempo - dt));
        transform.Translate(verso * passo, 0f, 0f, Space.World);

        if (tempo >= InizioSlancio && tempo <= FineSlancio)
        {
            Vector2 centro = (Vector2)transform.position + new Vector2(areaCarica.center.x * verso, areaCarica.center.y);
            // Più larga del tratto appena fatto: anche con pochi fotogrammi al secondo non salta nessuno.
            Physics2D.OverlapBox(centro, areaCarica.size + Vector2.right * passo, 0f, ContactFilter2D.noFilter, toccati);
            foreach (Collider2D toccato in toccati)
                if (toccato.TryGetComponent(out INemico nemico) && nemico.Vivo && !nemico.Dormiente
                    && nemico is IColpibile bersaglio && giaColpiti.Add(bersaglio))
                    bersaglio.Colpisci(toccato.ClosestPoint(centro), new Vector2(verso, 0.2f).normalized);
        }

        if (tempo < DurataCarica)
            return;
        prossimaCarica = Time.time + UnityEngine.Random.Range(attesa.x, attesa.y) * (Vita == 1 ? prudenza : 1f);
        TornaDaLui();
    }

    // Da 0 a 1: galoppo costante e frenata finale.
    static float Percorso(float t)
    {
        float x = Mathf.Clamp01((t - InizioSlancio) / (FineSlancio - InizioSlancio));
        const float frenata = 0.8f;
        // Dopo la frenata la velocità scende a zero.
        float totale = frenata + (1f - frenata) * 0.5f;
        if (x <= frenata)
            return x / totale;
        float y = (x - frenata) / (1f - frenata);
        return (frenata + (1f - frenata) * (y - 0.5f * y * y)) / totale;
    }

    // Quanta strada piana e senza muri c'è da questo lato, al massimo pari a "massima".
    float StradaLibera(float lato, float massima)
    {
        const float passo = 0.25f, mezzaLarghezza = 0.5f;
        Vector2 piedi = transform.position;
        float libera = 0f;
        for (float x = passo; x <= massima + 0.001f; x += passo)
        {
            Vector2 punto = piedi + new Vector2(lato * (x + mezzaLarghezza), 0f);
            if (Physics2D.OverlapBox(punto + Vector2.up * 1.1f, new Vector2(0.1f, 1.8f), 0f, terreno))
                break;
            RaycastHit2D suolo = Physics2D.Raycast(punto + Vector2.up * 0.4f, Vector2.down, 0.5f, terreno);
            if (!suolo)
                break;
            libera = x;
        }
        return libera;
    }

    // ---------- Tornare dal cavaliere

    // Cerca il punto più avanti del percorso che si raggiunge correndo in piano; se non c'è torna da dove era partito.
    void TornaDaLui()
    {
        Vector2 piedi = transform.position;
        float destra = StradaLibera(1f, distanzaMassima), sinistra = StradaLibera(-1f, distanzaMassima);
        int quale = -1, indice = 0;
        foreach (Passo passo in percorso)
        {
            float scarto = passo.Posizione.x - piedi.x;
            if (passo.Posa == Posa.Corsa && Mathf.Abs(passo.Posizione.y - piedi.y) < 0.1f && scarto <= destra && scarto >= -sinistra)
            {
                quale = indice;
                meta = passo.Posizione;
            }
            indice++;
        }
        for (int i = 0; i <= quale; i++)
            Togli();
        Passa(Stato.Rientra);
    }

    void Rientra(float dt)
    {
        float scarto = meta.x - transform.position.x;
        float passo = velocitaRientro * dt;
        if (Mathf.Abs(scarto) > passo)
        {
            disegno.flipX = scarto < 0f;
            transform.Translate(Mathf.Sign(scarto) * passo, 0f, 0f, Space.World);
            Mostra("Corsa", velocitaRientro / 5.5f);
            return;
        }
        transform.position = meta;
        origine = meta;
        consumato = 0f;
        appoggiato = true;
        Passa(Stato.Segue);
    }

    // ---------- Danno

    bool Protetto => stato == Stato.Caduto || Time.time - ultimoDanno < protezione
        || (stato == Stato.Carica && tempo < FineSlancio)
        || (stato == Stato.Segue && animazione == "Capriola");

    void Subisci(Rect area, int danno)
    {
        if (Protetto || morte.InCorso)
            return;
        Vector2 minimo = (Vector2)transform.position + centroCorpo - dimensioniCorpo * 0.5f;
        if (!area.Overlaps(new Rect(minimo, dimensioniCorpo)))
            return;

        ultimoDanno = Time.time;
        StatoPartita.CompanionVita = Mathf.Max(0, Vita - danno);
        Cambiata?.Invoke();
        if (Vita == 0)
        {
            Svuota();
            Passa(Stato.Caduto);
            Mostra("Danno", 1f, true);
            return;
        }
        // In aria e sul muro finisce il movimento: fermandosi resterebbe sospeso.
        if (stato == Stato.Segue && !appoggiato)
            return;
        if (stato == Stato.Segue)
            meta = transform.position;
        Passa(Stato.Ferito);
        Mostra("Danno", 1f, true);
    }

    void Colora()
    {
        float alfa = Mathf.Clamp01(comparsa / DurataComparsa);
        if (stato == Stato.Caduto)
        {
            alfa = 1f - Mathf.Clamp01((tempo - DurataFerito) / DurataScomparsa);
            if (alfa <= 0f)
                disegno.enabled = false;
        }
        else if (Time.time - ultimoDanno < protezione && Mathf.Repeat(Time.time - ultimoDanno, 2f * RitmoLampeggio) >= RitmoLampeggio)
            alfa *= 0.35f;
        disegno.color = new Color(1f, 1f, 1f, alfa);
    }

    void Passa(Stato nuovo)
    {
        stato = nuovo;
        tempo = 0f;
    }

    void Mostra(string nome, float ritmo = 1f, bool daCapo = false)
    {
        animator.speed = ritmo;
        if (animazione == nome && !daCapo)
            return;
        animazione = nome;
        animator.Play(nome, 0, 0f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube((Vector2)transform.position + centroCorpo, dimensioniCorpo);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube((Vector2)transform.position + areaCarica.center, areaCarica.size);
    }
}
