using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

/// <summary>
/// Il cucciolo di gargoyle che aiuta il cavaliere. Lo segue in volo lungo la sua stessa strada, tagliando dove può,
/// così passa ovunque passi lui. Quando un nemico è vicino decide da solo di andare a graffiarlo.
/// Se sta per essere colpito diventa di pietra: cade a terra e per un attimo non prende danni.
/// I nemici mirano sempre al cavaliere, ma i loro colpi feriscono anche lui; trappole e contatto no.
/// Se cade torna solo quando muore, e ricomincia, anche il cavaliere.
/// </summary>
[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class Companion : MonoBehaviour
{
    enum Stato { Liberato, Segue, Avvicina, Attacca, Statua, Risveglio, Ferito, Caduto }

    public const int VitaMassima = 3;

    [Header("Seguire")]
    [SerializeField, Min(0.5f), Tooltip("Quanta strada lascia tra sé e il cavaliere (unità).")] float distanza = 2f;
    [SerializeField, Min(0f), Tooltip("Quanto vola più in alto dei piedi del cavaliere, se c'è spazio (unità).")] float quota = 1.2f;
    [SerializeField, Min(1f), Tooltip("Velocità massima in volo (unità al secondo).")] float velocitaVolo = 9f;
    [SerializeField, Min(1f), Tooltip("La stessa quando è rimasto indietro.")] float velocitaRecupero = 16f;
    [SerializeField, Min(5f), Tooltip("Se è più lontano di così gli riappare vicino (unità).")] float distanzaMassima = 20f;

    [Header("Attacco")]
    [SerializeField, Min(0f), Tooltip("Distanza a cui va a cercare un nemico (unità).")] float tiro = 7f;
    [SerializeField, Min(0f), Tooltip("Strada più lunga che fa per girare intorno a muri e piattaforme e raggiungerlo (unità).")] float giroMassimo = 14f;
    [SerializeField, Tooltip("Attesa minima e massima tra due attacchi: ogni volta ne sceglie una (secondi).")] Vector2 attesa = new Vector2(2.5f, 4f);
    [SerializeField, Min(1f), Tooltip("Con una sola tacca è più prudente: l'attesa si allunga di tanto.")] float prudenza = 1.8f;
    [SerializeField, Min(0f), Tooltip("Lunghezza dello scatto con cui graffia (unità).")] float scatto = 1.2f;
    [SerializeField, Tooltip("Zona colpita dagli artigli, rispetto al centro del corpo guardando a destra.")]
    Rect areaArtigli = new Rect(-0.2f, -0.9f, 1.8f, 1.8f);

    [Header("Statua")]
    [SerializeField, Min(0f), Tooltip("Quanto prima del colpo diventa di pietra (secondi).")] float prontezza = 0.2f;
    [SerializeField, Min(0.2f), Tooltip("Per quanto resta di pietra (secondi).")] float durataStatua = 0.7f;
    [SerializeField, Tooltip("Attesa minima e massima prima di poterlo rifare: ogni volta ne sceglie una (secondi).")]
    Vector2 attesaStatua = new Vector2(1.5f, 3f);

    [Header("Danno")]
    [SerializeField] Vector2 dimensioniCorpo = new Vector2(1f, 1.3f);
    [SerializeField, Min(0f), Tooltip("Per quanto non può essere ferito di nuovo (secondi).")] float protezione = 1.5f;
    [SerializeField] LayerMask terreno = 1 << 6;

    // Tempi delle clip Companion_*, in secondi.
    const float DurataDecollo = 0.37f, DurataAttacco = 0.81f, DurataRisveglio = 0.21f, DurataFerito = 0.44f;
    const float InizioScatto = 0.24f, FineScatto = 0.38f;       // la scia degli artigli compare a 0,30
    const float InizioColpo = 0.3f, FineColpo = 0.42f;
    const float AltezzaCentro = 0.8f;       // dai piedi al centro del corpo
    const float Raggio = 0.4f;              // ingombro
    const float SpazioTesta = 0.8f;         // quanto testa e ali superano l'ingombro
    const float DistanzaColpo = 1f;         // tra lui e il nemico, a fine scatto
    const float DurataMassimaAvvicinamento = 1.2f;
    const float PassoScia = 0.3f;
    const float Cella = 0.5f;               // passo con cui cerca la strada intorno agli ostacoli
    const float AttesaBloccato = 1.5f;      // se non trova la strada per tanto, riappare vicino
    const float Gravita = 40f;
    const float AttesaScomparsa = 2f, DurataScomparsa = 0.6f, DurataComparsa = 0.3f;
    const float RitmoLampeggio = 0.08f;

    /// <summary>Il companion in scena, se è già stato liberato.</summary>
    [NoAutoStaticsCleanup]      // si azzera da solo in OnDestroy
    public static Companion Attuale { get; private set; }

    readonly List<Vector2> scia = new List<Vector2>();      // strada del cavaliere ancora da fare, dal punto più vecchio
    readonly List<Vector2> giro = new List<Vector2>();      // curve da fare per raggiungere la preda, se non è in linea retta
    readonly Dictionary<Vector2Int, Vector2Int> visitate = new Dictionary<Vector2Int, Vector2Int>();
    readonly Queue<Vector2Int> daVisitare = new Queue<Vector2Int>();
    readonly List<Collider2D> toccati = new List<Collider2D>();
    readonly HashSet<IColpibile> giaColpiti = new HashSet<IColpibile>();

    Animator animator;
    SpriteRenderer disegno;
    Transform cavaliere;
    MovimentoCavaliere movimento;
    MorteCavaliere morte;

    Stato stato;
    string animazione;
    float tempo;                // da quando è cominciato lo stato attuale
    Vector2 centro;             // del corpo, senza l'ondeggiare del volo
    Vector2 velocita;
    float bloccatoDa;
    Collider2D preda;
    INemico nemico;
    float verso = 1f;           // lato verso cui attacca
    float tempoMassimo;         // per raggiungere la preda
    float caduta;               // velocità verso il basso
    float aTerraDa;             // da quando è steso, dopo essere caduto
    bool atterrato;
    bool daSistemare;           // deve ancora prendere posto accanto al cavaliere
    float prossimoAttacco;
    float prossimaStatua;
    float ultimoDanno = float.NegativeInfinity;
    float comparsa;

    /// <summary>Scatta quando cambia la sua vita.</summary>
    public event Action Cambiata;

    public int Vita => StatoPartita.CompanionVita;
    public bool Vivo => stato != Stato.Caduto;

    /// <summary>Quello che sta facendo, per le prove.</summary>
    public string Azione => stato.ToString();

    /// <summary>Se è già stato liberato lo fa comparire accanto al cavaliere, per esempio entrando in una nuova area.</summary>
    public static void Accompagna(Vector3 posto)
    {
        if (!StatoPartita.CompanionLibero)
            return;
        Crea(posto);
        Attuale.daSistemare = true;
    }

    /// <summary>Esce dalla gabbia: si alza in volo da terra.</summary>
    public static void Libera(Vector3 posto)
    {
        StatoPartita.CompanionLibero = true;
        StatoPartita.CompanionVita = VitaMassima;
        Crea(posto);
        Attuale.comparsa = DurataComparsa;
        Attuale.disegno.flipX = true;       // come nella gabbia
        Attuale.Passa(Stato.Liberato);
        Attuale.Mostra("Decollo", true);
    }

    static void Crea(Vector3 posto)
    {
        if (Attuale == null)
            Attuale = Instantiate(Resources.Load<Companion>("Companion"));
        Attuale.centro = (Vector2)posto + Vector2.up * AltezzaCentro;
        Attuale.scia.Clear();
        Attuale.velocita = Vector2.zero;
        Attuale.Posa(false);
    }

    /// <summary>Un colpo che ferisce tutto quello che c'è nell'area, in coordinate mondo: qui conta solo per il companion.</summary>
    public static void ColpisciArea(Rect area, int danno)
    {
        if (Attuale != null)
            Attuale.Subisci(area, danno);
    }

    /// <summary>Un nemico sta per colpire quest'area, in coordinate mondo, tra tot secondi: se il companion è lì può difendersi.</summary>
    public static void Avverti(Rect area, float traQuanto)
    {
        if (Attuale != null && traQuanto <= Attuale.prontezza)
            Attuale.ProvaStatua(area);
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
        movimento = danno.GetComponent<MovimentoCavaliere>();
        morte = danno.GetComponent<MorteCavaliere>();
        morte.Ricominciato += Risorgi;
        prossimoAttacco = Time.time + attesa.x;

        BarraCompanion.Crea(this);
        // Caduto in un'altra area: non si vede finché non si ricomincia.
        if (Vita <= 0)
        {
            Passa(Stato.Caduto);
            disegno.enabled = false;
        }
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
        Riappari();
    }

    // Accanto al cavaliere, alle sue spalle, per quanto lo permettono i muri.
    void Riappari()
    {
        daSistemare = false;
        Vector2 sopra = PuntoInVolo();
        float lato = movimento.VersoSinistra ? 1f : -1f;
        centro = sopra + Vector2.right * (lato * Spazio(sopra, Vector2.right * lato, distanza));
        scia.Clear();
        scia.Add(centro);
        velocita = Vector2.zero;
        bloccatoDa = 0f;
        disegno.enabled = true;
        disegno.flipX = movimento.VersoSinistra;
        comparsa = 0f;
        Passa(Stato.Segue);
        Mostra("Volo");
        Posa(true);
    }

    // Dopo il cavaliere, che si muove in Update.
    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;
        tempo += dt;
        comparsa += dt;
        if (stato != Stato.Caduto && !morte.InCorso)
        {
            if (daSistemare || ((Vector2)cavaliere.position - centro).sqrMagnitude > distanzaMassima * distanzaMassima
                || bloccatoDa > AttesaBloccato)
                Riappari();
            Registra();
        }

        switch (stato)
        {
            case Stato.Liberato:
                Muovi(Vector2.up * (quota / DurataDecollo * dt));
                if (tempo >= DurataDecollo)
                {
                    // La strada comincia da qui: resta a distanza invece di finire addosso al cavaliere.
                    scia.Clear();
                    scia.Add(centro);
                    Torna();
                }
                break;
            case Stato.Segue:
                Mostra("Volo");
                if (morte.InCorso)
                    break;          // il cavaliere è a terra: lo aspetta lì
                Segui(dt);
                if (Time.time >= prossimoAttacco)
                    CercaPreda();
                break;
            case Stato.Avvicina: Avvicinati(dt); break;
            case Stato.Attacca: Graffia(dt); break;
            case Stato.Statua:
                Cadi(dt);
                if (tempo >= durataStatua)
                {
                    Passa(Stato.Risveglio);
                    Mostra("Risveglio", true);
                }
                break;
            case Stato.Risveglio:
                if (tempo >= DurataRisveglio)
                    Torna();
                break;
            case Stato.Ferito:
                Muovi(Vector2.right * (-verso * 2.5f * Mathf.Clamp01(1f - tempo / 0.3f) * dt));
                if (tempo >= DurataFerito)
                    Torna();
                break;
            case Stato.Caduto: Precipita(dt); break;
        }
        Posa(stato == Stato.Segue || stato == Stato.Avvicina);
        Colora();
    }

    // ---------- Seguire

    // Sopra il cavaliere alla quota di volo, più in basso se il soffitto non lo permette.
    Vector2 PuntoInVolo()
    {
        Vector2 basso = (Vector2)cavaliere.position + Vector2.up * AltezzaCentro;
        // Guarda anche poco più in qua e in là: si abbassa prima di infilarsi sotto un soffitto.
        float spazio = Spazio(basso, Vector2.up, quota + SpazioTesta);
        for (float lato = -1f; lato <= 1f; lato += 2f)
        {
            Vector2 accanto = basso + Vector2.right * (lato * Spazio(basso, Vector2.right * lato, 1f));
            spazio = Mathf.Min(spazio, Spazio(accanto, Vector2.up, quota + SpazioTesta));
        }
        return basso + Vector2.up * Mathf.Max(0f, spazio - SpazioTesta);
    }

    void Registra()
    {
        Vector2 punto = PuntoInVolo();
        if (scia.Count == 0 || (punto - scia[^1]).sqrMagnitude >= PassoScia * PassoScia)
            scia.Add(punto);
    }

    void Segui(float dt)
    {
        // Il punto della strada a "distanza" dal cavaliere.
        Vector2 meta = scia[0], ultimo = PuntoInVolo();
        float resto = distanza;
        int indice = scia.Count - 1;
        for (; indice >= 0; indice--)
        {
            float tratto = (scia[indice] - ultimo).magnitude;
            if (tratto >= resto)
            {
                meta = Vector2.Lerp(ultimo, scia[indice], resto / tratto);
                break;
            }
            resto -= tratto;
            ultimo = scia[indice];
        }
        indice = Mathf.Max(0, indice);

        // Se ci arriva dritto taglia, altrimenti va al punto più avanti della strada che riesce a raggiungere.
        bool diretto = StradaLibera(meta);
        if (!diretto)
        {
            while (indice > 0 && !StradaLibera(scia[indice]))
                indice--;
            meta = scia[indice];
        }
        scia.RemoveRange(0, indice);
        if (!diretto && scia.Count > 1 && (meta - centro).sqrMagnitude < 0.04f)
            scia.RemoveAt(0);

        Vector2 manca = meta - centro;
        bool indietro = ((Vector2)cavaliere.position - centro).sqrMagnitude > 25f;
        float massima = indietro ? velocitaRecupero : velocitaVolo;
        Vector2 voluta = diretto ? Vector2.ClampMagnitude(manca * 8f, massima) : manca.normalized * massima;
        velocita = Vector2.MoveTowards(velocita, voluta, 60f * dt);
        Vector2 passo = velocita * dt;
        if (passo.sqrMagnitude > manca.sqrMagnitude)
            passo = manca;
        centro += passo;
        bloccatoDa = !diretto && passo.magnitude < 0.2f * dt ? bloccatoDa + dt : 0f;

        // Vicino al cavaliere guarda dalla sua stessa parte.
        if (Mathf.Abs(velocita.x) > 1f)
            disegno.flipX = velocita.x < 0f;
        else if (diretto)
            disegno.flipX = movimento.VersoSinistra;
    }

    void Torna()
    {
        velocita = Vector2.zero;
        Passa(Stato.Segue);
        Mostra("Volo");
    }

    // ---------- Attacco

    void CercaPreda()
    {
        // Ricontrolla qualche volta al secondo, non a ogni fotogramma.
        prossimoAttacco = Time.time + 0.15f;
        Physics2D.OverlapCircle(centro, tiro, ContactFilter2D.noFilter, toccati);
        toccati.RemoveAll(t => !t.TryGetComponent(out INemico candidato) || !candidato.Vivo || candidato.Dormiente);
        toccati.Sort((a, b) => (Petto(a) - centro).sqrMagnitude.CompareTo((Petto(b) - centro).sqrMagnitude));

        // Prima chi raggiunge in linea retta, poi chi sta su un altro livello.
        giro.Clear();
        foreach (Collider2D toccato in toccati)
            if (StradaLibera(centro, Petto(toccato)))
            {
                Punta(toccato, Petto(toccato).x < centro.x ? -1f : 1f);
                return;
            }
        foreach (Collider2D toccato in toccati)
        {
            float lato = Petto(toccato).x < centro.x ? -1f : 1f;
            if (TrovaGiro(Posizione(toccato, lato)))
                Punta(toccato, lato);
            else if (TrovaGiro(Posizione(toccato, -lato)))
                Punta(toccato, -lato);
            else
                continue;
            return;
        }
        // Cercare la strada costa di più: se nessuno è raggiungibile riprova con calma.
        if (toccati.Count > 0)
            prossimoAttacco = Time.time + 0.4f;
    }

    // All'altezza del petto, ma mai così in basso da dover strisciare a terra, per esempio contro un cane.
    static Vector2 Petto(Collider2D bersaglio)
    {
        Bounds b = bersaglio.bounds;
        return new Vector2(b.center.x, Mathf.Max(b.center.y, b.min.y + AltezzaCentro));
    }

    // Da dove parte lo scatto per colpirlo guardando da quel lato.
    Vector2 Posizione(Collider2D bersaglio, float lato) =>
        Petto(bersaglio) - Vector2.right * (lato * (DistanzaColpo + scatto));

    void Punta(Collider2D bersaglio, float lato)
    {
        preda = bersaglio;
        nemico = bersaglio.GetComponent<INemico>();
        verso = lato;
        tempoMassimo = DurataMassimaAvvicinamento;
        if (giro.Count > 0)
        {
            // Al ritorno rifà le stesse curve al contrario, poi riprende la strada del cavaliere.
            scia.Insert(0, centro);
            Vector2 prima = centro;
            foreach (Vector2 curva in giro)
            {
                scia.Insert(0, curva);
                tempoMassimo += (curva - prima).magnitude / velocitaVolo;
                prima = curva;
            }
        }
        Passa(Stato.Avvicina);
    }

    // La strada più breve fino a lì passando solo dove c'è posto per lui. Falso se non c'è o è troppo lunga.
    bool TrovaGiro(Vector2 meta)
    {
        giro.Clear();
        if (!CeSta(meta))
            return false;
        Vector2 origine = centro;
        int massimo = Mathf.FloorToInt(giroMassimo / Cella);
        visitate.Clear();
        daVisitare.Clear();
        visitate[Vector2Int.zero] = Vector2Int.zero;
        daVisitare.Enqueue(Vector2Int.zero);
        // Le celle si visitano in ordine di distanza: a ogni giro di coda si fa un passo in più.
        for (int passi = 0; passi <= massimo && daVisitare.Count > 0; passi++)
            for (int restano = daVisitare.Count; restano > 0; restano--)
            {
                Vector2Int cella = daVisitare.Dequeue();
                Vector2 punto = origine + (Vector2)cella * Cella;
                if ((punto - meta).sqrMagnitude <= Cella * Cella && StradaLibera(punto, meta))
                {
                    Raddrizza(origine, cella, meta);
                    return true;
                }
                Visita(cella, Vector2Int.right, origine);
                Visita(cella, Vector2Int.left, origine);
                Visita(cella, Vector2Int.up, origine);
                Visita(cella, Vector2Int.down, origine);
            }
        return false;
    }

    void Visita(Vector2Int da, Vector2Int passo, Vector2 origine)
    {
        Vector2Int cella = da + passo;
        if (!visitate.ContainsKey(cella) && StradaLibera(origine + (Vector2)da * Cella, origine + (Vector2)cella * Cella))
        {
            visitate[cella] = da;
            daVisitare.Enqueue(cella);
        }
    }

    // Dalle celle alle sole curve che servono.
    void Raddrizza(Vector2 origine, Vector2Int ultima, Vector2 meta)
    {
        giro.Add(meta);
        for (Vector2Int cella = ultima; cella != Vector2Int.zero; cella = visitate[cella])
            giro.Add(origine + (Vector2)cella * Cella);
        giro.Reverse();
        Vector2 da = origine;
        for (int i = 0; i < giro.Count; i++)
        {
            while (i + 1 < giro.Count && StradaLibera(da, giro[i + 1]))
                giro.RemoveAt(i);
            da = giro[i];
        }
    }

    // Prende posizione davanti al nemico, alla distanza dello scatto.
    void Avvicinati(float dt)
    {
        Mostra("Volo");
        if (preda == null || !nemico.Vivo || nemico.Dormiente || morte.InCorso || tempo >= tempoMassimo)
        {
            prossimoAttacco = Time.time + 1f;
            Torna();
            return;
        }
        if (giro.Count > 0)
        {
            Vector2 prima = centro;
            centro = Vector2.MoveTowards(centro, giro[0], velocitaVolo * dt);
            if (Mathf.Abs(centro.x - prima.x) > 0.3f * velocitaVolo * dt)
                disegno.flipX = centro.x < prima.x;
            if (centro == giro[0])
                giro.RemoveAt(0);
            return;
        }
        disegno.flipX = verso < 0f;
        Vector2 manca = Posizione(preda, verso) - centro;
        Muovi(Vector2.ClampMagnitude(manca, velocitaVolo * dt));
        // Se il nemico gli è già addosso non arretra: graffia subito.
        bool addosso = Mathf.Abs(manca.y) < 0.4f && manca.x * verso < 0.3f;
        if (manca.sqrMagnitude > 0.09f && !addosso)
            return;
        giaColpiti.Clear();
        Passa(Stato.Attacca);
        Mostra("Attacco", true);
    }

    void Graffia(float dt)
    {
        float passo = 0f;
        if (tempo > InizioScatto && tempo - dt < FineScatto)
        {
            passo = scatto / (FineScatto - InizioScatto) * Mathf.Min(dt, tempo - InizioScatto, FineScatto - (tempo - dt));
            Muovi(Vector2.right * (verso * passo));
        }
        else if (tempo > FineColpo)
            Muovi(Vector2.right * (-verso * 2f * dt));       // si stacca piano

        // Anche con pochi fotogrammi al secondo il colpo non si perde.
        if (tempo >= InizioColpo && tempo - dt < FineColpo)
        {
            Vector2 punto = centro + new Vector2(areaArtigli.center.x * verso, areaArtigli.center.y);
            Physics2D.OverlapBox(punto, areaArtigli.size + Vector2.right * passo, 0f, ContactFilter2D.noFilter, toccati);
            foreach (Collider2D toccato in toccati)
                if (toccato.TryGetComponent(out INemico colpito) && colpito.Vivo && !colpito.Dormiente
                    && colpito is IColpibile bersaglio && giaColpiti.Add(bersaglio))
                    bersaglio.Colpisci(toccato.ClosestPoint(punto), new Vector2(verso, 0.2f).normalized);
        }

        if (tempo < DurataAttacco)
            return;
        RimandaAttacco();
        Torna();
    }

    void RimandaAttacco() =>
        prossimoAttacco = Time.time + UnityEngine.Random.Range(attesa.x, attesa.y) * (Vita == 1 ? prudenza : 1f);

    // ---------- Statua

    void ProvaStatua(Rect area)
    {
        bool puo = stato == Stato.Segue || stato == Stato.Avvicina;
        if (!puo || morte == null || morte.InCorso || Protetto || Time.time < prossimaStatua || !area.Overlaps(Corpo))
            return;
        prossimaStatua = Time.time + durataStatua + UnityEngine.Random.Range(attesaStatua.x, attesaStatua.y);
        Passa(Stato.Statua);
        Mostra("Statua", true);
    }

    // Di pietra pesa: va giù finché non tocca terra. Vero quando è appoggiato.
    bool Cadi(float dt)
    {
        if (atterrato)
            return true;
        caduta += Gravita * dt;
        float passo = caduta * dt;
        RaycastHit2D suolo = Physics2D.Raycast(centro, Vector2.down, AltezzaCentro + passo, terreno);
        atterrato = suolo;
        centro += Vector2.down * (suolo ? suolo.distance - AltezzaCentro : passo);
        return atterrato;
    }

    // ---------- Danno

    bool Protetto => stato == Stato.Caduto || stato == Stato.Statua || stato == Stato.Risveglio || stato == Stato.Liberato
        || Time.time - ultimoDanno < protezione;

    Rect Corpo => new Rect(centro - dimensioniCorpo * 0.5f, dimensioniCorpo);

    void Subisci(Rect area, int danno)
    {
        if (morte == null || morte.InCorso || Protetto || !area.Overlaps(Corpo))
            return;
        ultimoDanno = Time.time;
        StatoPartita.CompanionVita = Mathf.Max(0, Vita - danno);
        Cambiata?.Invoke();
        if (stato == Stato.Attacca)
            RimandaAttacco();
        if (Vita == 0)
        {
            Passa(Stato.Caduto);
            Mostra("Caduta", true);
            return;
        }
        // Il contraccolpo lo porta indietro rispetto a dove guarda.
        verso = disegno.flipX ? -1f : 1f;
        Passa(Stato.Ferito);
        Mostra("Danno", true);
    }

    void Precipita(float dt)
    {
        if (!disegno.enabled)
            return;
        bool prima = atterrato;
        if (Cadi(dt))
        {
            if (!prima)
            {
                aTerraDa = tempo;
                Mostra("ATerra", true);
            }
        }
        else
            aTerraDa = tempo;
    }

    // ---------- Movimento e disegno

    // Quanto può spostarsi da qui in questa direzione prima di toccare il terreno.
    float Spazio(Vector2 da, Vector2 direzione, float massimo)
    {
        const float margine = 0.05f;
        RaycastHit2D muro = Physics2D.CircleCast(da, Raggio, direzione, massimo + margine, terreno);
        // Già a contatto e in allontanamento: il muro non conta.
        if (!muro || Vector2.Dot(muro.normal, direzione) >= 0f)
            return massimo;
        return Mathf.Clamp(muro.distance - margine, 0f, massimo);
    }

    static readonly Vector2 Sagoma = new Vector2(0.7f, 1.3f);

    bool CeSta(Vector2 punto) => !Physics2D.OverlapBox(punto, Sagoma, 0f, terreno);

    bool StradaLibera(Vector2 meta) => StradaLibera(centro, meta);

    bool StradaLibera(Vector2 da, Vector2 a)
    {
        Vector2 strada = a - da;
        float lunga = strada.magnitude;
        return lunga < 0.01f || !Physics2D.BoxCast(da, Sagoma, 0f, strada / lunga, lunga, terreno);
    }

    // Un asse alla volta: contro un muro scivola lungo il bordo.
    void Muovi(Vector2 passo)
    {
        if (passo.x != 0f)
            centro.x += Mathf.Sign(passo.x) * Spazio(centro, Vector2.right * Mathf.Sign(passo.x), Mathf.Abs(passo.x));
        if (passo.y != 0f)
            centro.y += Mathf.Sign(passo.y) * Spazio(centro, Vector2.up * Mathf.Sign(passo.y), Mathf.Abs(passo.y));
    }

    void Posa(bool ondeggia)
    {
        float onda = ondeggia ? 0.08f * Mathf.Sin(Time.time * 4f) : 0f;
        transform.position = centro + Vector2.up * (onda - AltezzaCentro);
    }

    void Colora()
    {
        float alfa = Mathf.Clamp01(comparsa / DurataComparsa);
        if (stato == Stato.Caduto)
        {
            alfa = 1f - Mathf.Clamp01((tempo - aTerraDa - AttesaScomparsa) / DurataScomparsa);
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
        caduta = 0f;
        aTerraDa = 0f;
        atterrato = false;
    }

    void Mostra(string nome, bool daCapo = false)
    {
        if (animazione == nome && !daCapo)
            return;
        animazione = nome;
        animator.Play(nome, 0, 0f);
    }

    void OnDrawGizmosSelected()
    {
        Vector2 qui = (Vector2)transform.position + Vector2.up * AltezzaCentro;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(qui, dimensioniCorpo);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(qui + areaArtigli.center, areaArtigli.size);
    }
}
