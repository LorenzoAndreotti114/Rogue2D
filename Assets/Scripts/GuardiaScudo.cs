using UnityEngine;

/// <summary>
/// Guardia con lo scudo: para tutto ciò che arriva da davanti e si ferisce solo alle spalle, passandole dietro con la capriola.
/// Se il cavaliere prova a saltarla alza lo scudo e lo respinge; col doppio salto le si passa sopra.
/// Dopo un colpo alle spalle si rigira in fretta e fino ad allora non può essere ferita di nuovo.
/// Gli sprite guardano a destra: verso sinistra vengono specchiati.
/// </summary>
[RequireComponent(typeof(Animator), typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class GuardiaScudo : MonoBehaviour, IColpibile, INemico
{
    enum Stato { Guardia, Avanza, Attacca, Attende, Para, AlzaScudo, AbbassaScudo, Gira, Ferita, Morta }

    [SerializeField] SchizziSangue sangue;
    [SerializeField, Min(1), Tooltip("Colpi alle spalle che servono per ucciderla.")] int vita = 3;

    [Header("Sorveglianza")]
    [SerializeField, Min(0f), Tooltip("Distanza a cui vede il cavaliere davanti a sé (unità).")] float vista = 8f;
    [SerializeField, Min(0f), Tooltip("Distanza a cui si accorge di lui anche alle spalle (unità).")] float udito = 6f;
    [SerializeField, Min(0f), Tooltip("Differenza di altezza oltre cui non lo vede (unità).")] float altezzaVista = 6f;
    [SerializeField, Min(0f), Tooltip("Per quanto lo cerca ancora dopo averlo perso di vista (secondi).")] float memoria = 1.5f;
    [SerializeField, Min(0f), Tooltip("Quanto si allontana dal suo posto, per lato (unità).")] float raggioGuardia = 4f;
    [SerializeField, Min(0f)] float velocita = 1.2f;
    [SerializeField, Min(0f), Tooltip("Attesa prima di cominciare a girarsi (secondi).")] float reazione = 0.1f;

    [Header("Attacco")]
    [SerializeField, Min(0f), Tooltip("Distanza da cui comincia il colpo (unità).")] float distanzaAttacco = 2.3f;
    [SerializeField, Min(1), Tooltip("Tacche di vita tolte dal colpo.")] int danno = 1;
    [SerializeField, Min(0f), Tooltip("Pausa dopo un colpo (secondi).")] float riposo = 0.8f;
    [SerializeField, Tooltip("Centro dell'area colpita rispetto ai piedi, guardando a destra.")]
    Vector2 centroColpo = new Vector2(1.5f, 1.4f);
    [SerializeField] Vector2 dimensioniColpo = new Vector2(1.9f, 2.2f);

    [Header("Scudo alzato")]
    [SerializeField, Min(0f), Tooltip("Distanza a cui alza lo scudo se il cavaliere salta (unità).")] float distanzaSalto = 4.5f;
    [SerializeField, Tooltip("Area che respinge chi salta, rispetto ai piedi. Deve essere più alta del salto normale (3 unità).")]
    Rect areaRespinta = new Rect(-0.2f, 0f, 1.6f, 3.4f);
    [SerializeField, Min(0f), Tooltip("Altezza della stessa area contro il doppio salto: più è bassa, più è facile scavalcarla (unità).")]
    float altezzaDoppioSalto = 2.4f;
    [SerializeField, Min(0f), Tooltip("Di quanto viene respinto il cavaliere (unità).")] float respinta = 2.5f;

    [Header("Colpi ricevuti")]
    [SerializeField, Min(0f), Tooltip("Di quanto arretra parando (unità).")] float spintaParata = 0.25f;
    [SerializeField, Min(0f), Tooltip("Di quanto barcolla in avanti se ferita alle spalle (unità).")] float spintaFerita = 1f;
    [SerializeField, Min(1f), Tooltip("Quanto si gira più in fretta dopo essere stata ferita.")] float fretta = 3f;

    [SerializeField] LayerMask terreno = 1 << 6;

    // Tempi delle clip GuardiaScudo_*, in secondi.
    const float InizioColpo = 0.61f;    // la mazza supera lo scudo: fin qui è il preavviso
    const float FineColpo = 0.79f;
    const float DurataAttacco = 1.03f;
    const float DurataParata = 0.3f;
    const float DurataScudoAlzato = 0.63f;
    const float DurataScudoAbbassato = 0.35f;
    const float DurataGiro = 0.99f;
    const float DurataFerita = 0.42f;
    const float DurataMorte = 1.44f;

    const float AttesaScomparsa = 1.5f;
    const float DurataScomparsa = 0.5f;
    const float MezzaLarghezza = 0.9f;
    const float AltezzaOcchi = 2f;
    // Il cavaliere conta come "dietro" solo oltre questa distanza dal centro.
    const float ZonaCieca = 0.5f;
    const float TolleranzaPosto = 0.1f;

    Animator animator;
    SpriteRenderer disegno;
    BoxCollider2D corpo;
    DannoCavaliere cavaliere;
    SaltoCavaliere saltoCavaliere;
    CapriolaCavaliere capriolaCavaliere;
    MorteCavaliere morteCavaliere;

    Stato stato;
    Vector3 posto;
    bool versoSinistraIniziale;
    Vector2 centroCorpo;    // del collider, guardando a destra
    float tempo;            // da quando è cominciato lo stato attuale
    float dietroDa;         // da quanto il cavaliere le sta alle spalle
    float ultimaVista = float.NegativeInfinity;
    float versoSpinta;
    int vitaAttuale;
    bool haColpito;
    bool diFretta;          // si sta rigirando dopo una ferita
    string animazione;

    float Verso => disegno.flipX ? -1f : 1f;

    public int Vita => vitaAttuale;
    public bool Viva => stato != Stato.Morta;
    bool INemico.Vivo => Viva;

    /// <summary>Quello che sta facendo, per le prove.</summary>
    public string Azione => stato.ToString();

    void Awake()
    {
        animator = GetComponent<Animator>();
        disegno = GetComponent<SpriteRenderer>();
        corpo = GetComponent<BoxCollider2D>();
        centroCorpo = corpo.offset;
        posto = transform.position;
        versoSinistraIniziale = disegno.flipX;
        vitaAttuale = vita;
    }

    void Start()
    {
        cavaliere = FindAnyObjectByType<DannoCavaliere>();
        if (cavaliere != null)
        {
            saltoCavaliere = cavaliere.GetComponent<SaltoCavaliere>();
            capriolaCavaliere = cavaliere.GetComponent<CapriolaCavaliere>();
            if (cavaliere.TryGetComponent(out morteCavaliere))
                morteCavaliere.Ricominciato += Ripristina;
        }
        Ripristina();
    }

    void OnDestroy()
    {
        if (morteCavaliere != null)
            morteCavaliere.Ricominciato -= Ripristina;
    }

    /// <summary>Torna al suo posto, viva e con la vita piena.</summary>
    public void Ripristina()
    {
        transform.position = posto;
        Guarda(versoSinistraIniziale);
        disegno.color = Color.white;
        disegno.enabled = true;
        corpo.enabled = true;
        vitaAttuale = vita;
        ultimaVista = float.NegativeInfinity;
        dietroDa = 0f;
        diFretta = false;
        animazione = null;
        Passa(Stato.Guardia);
    }

    public void Schiera(Vector3 nuovoPosto, bool versoSinistra)
    {
        posto = nuovoPosto;
        versoSinistraIniziale = versoSinistra;
        Ripristina();
    }

    void Update()
    {
        tempo += Time.deltaTime;
        if (stato == Stato.Morta)
        {
            Svanisci();
            return;
        }

        if (VedeCavaliere())
            ultimaVista = Time.time;
        // La capriola non conta: comincia a girarsi solo quando lui si è rialzato.
        dietroDa = Allerta && ScartoDavanti < -ZonaCieca && !capriolaCavaliere.InCorso ? dietroDa + Time.deltaTime : 0f;

        if (CavaliereSalta() && PuoAlzareScudo)
            Passa(Stato.AlzaScudo);

        switch (stato)
        {
            case Stato.Guardia: Sorveglia(); break;
            case Stato.Avanza: Avanza(); break;
            case Stato.Attacca: Attacca(); break;
            case Stato.Attende:
                Mostra("Idle");
                if (!ProvaAGirarsi() && tempo >= riposo)
                    Passa(Stato.Avanza);
                break;
            case Stato.Para:
                Scivola(spintaParata, DurataParata);
                if (tempo >= DurataParata)
                    Passa(Stato.Avanza);
                break;
            case Stato.AlzaScudo: Respingi(); break;
            case Stato.AbbassaScudo:
                Mostra("ScudoAbbassato");
                if (tempo >= DurataScudoAbbassato)
                    Passa(Stato.Avanza);
                break;
            case Stato.Gira: Gira(); break;
            case Stato.Ferita:
                Scivola(spintaFerita, DurataFerita);
                if (tempo >= DurataFerita)
                {
                    // Si rigira solo se lui è ancora alle spalle.
                    diFretta = ScartoDavanti < 0f;
                    Passa(diFretta ? Stato.Gira : Stato.Avanza);
                }
                break;
        }
    }

    bool Allerta => cavaliere != null && Time.time - ultimaVista <= memoria;

    // Distanza orizzontale del cavaliere: positiva se è davanti, negativa se è alle spalle.
    float ScartoDavanti => cavaliere == null ? 0f : (cavaliere.transform.position.x - transform.position.x) * Verso;

    bool PuoAlzareScudo => stato != Stato.AlzaScudo && stato != Stato.Gira && stato != Stato.Ferita;

    void Sorveglia()
    {
        if (Allerta)
        {
            Passa(Stato.Avanza);
            return;
        }

        // Nessuno in vista: torna al suo posto e si rimette a guardare dal lato iniziale.
        float ritorno = posto.x - transform.position.x;
        if (Mathf.Abs(ritorno) > TolleranzaPosto)
        {
            if (Mathf.Sign(ritorno) != Verso)
                Passa(Stato.Gira);
            else
                Mostra(Sposta(Verso, velocita * Time.deltaTime) ? "Camminata" : "Idle");
        }
        else if (disegno.flipX != versoSinistraIniziale)
        {
            Passa(Stato.Gira);
        }
        else
        {
            Mostra("Idle");
        }
    }

    void Avanza()
    {
        if (!Allerta)
        {
            Passa(Stato.Guardia);
            return;
        }
        if (ProvaAGirarsi())
            return;

        float distanza = ScartoDavanti;
        if (distanza <= distanzaAttacco)
        {
            float dislivello = Mathf.Abs(cavaliere.transform.position.y - transform.position.y);
            if (distanza > -ZonaCieca && dislivello < dimensioniColpo.y)
                Passa(Stato.Attacca);
            else
                Mostra("Idle");
            return;
        }

        bool alLimite = (transform.position.x - posto.x) * Verso >= raggioGuardia;
        Mostra(!alLimite && Sposta(Verso, velocita * Time.deltaTime) ? "Camminata" : "Idle");
    }

    bool ProvaAGirarsi()
    {
        if (dietroDa < reazione || dietroDa <= 0f)
            return false;
        Passa(Stato.Gira);
        return true;
    }

    void Gira()
    {
        Mostra("Giro");
        animator.speed = diFretta ? fretta : 1f;
        if (tempo * animator.speed < DurataGiro)
            return;
        Guarda(!disegno.flipX);
        dietroDa = 0f;
        Passa(Allerta ? Stato.Avanza : Stato.Guardia);
        // Nello stesso fotogramma, altrimenti l'ultima posa del giro si vedrebbe specchiata.
        Mostra("Idle");
    }

    void Attacca()
    {
        Mostra("Attacco");
        if (tempo < InizioColpo)
            Companion.Avverti(AreaColpo(), InizioColpo - tempo, Verso);
        if (tempo >= InizioColpo && tempo < FineColpo)
            Companion.ColpisciArea(AreaColpo(), danno);
        if (!haColpito && tempo >= InizioColpo && tempo < FineColpo && cavaliere != null && !cavaliere.Protetto
            && cavaliere.CorpoTocca(AreaColpo()))
        {
            haColpito = true;
            cavaliere.Subisci(danno, transform.position.x);
        }
        if (tempo >= DurataAttacco)
            Passa(Stato.Attende);
    }

    // Vero se il cavaliere è in aria davanti a lei e abbastanza vicino da poterla scavalcare.
    bool CavaliereSalta()
    {
        if (!Allerta || saltoCavaliere.ATerra || saltoCavaliere.SulMuro || (morteCavaliere != null && morteCavaliere.InCorso))
            return false;
        float altezza = cavaliere.transform.position.y - transform.position.y;
        return altezza > 0f && ScartoDavanti > 0f && ScartoDavanti <= distanzaSalto;
    }

    void Respingi()
    {
        Mostra("ScudoAlzato");
        Rect area = areaRespinta;
        if (saltoCavaliere.InDoppioSalto)
            area.height = altezzaDoppioSalto;
        if (!saltoCavaliere.ATerra && cavaliere.CorpoTocca(Specchia(area)))
            cavaliere.Respingi(Verso, respinta);
        if (tempo >= DurataScudoAlzato && !CavaliereSalta())
            Passa(Stato.AbbassaScudo);
    }

    public void Colpisci(Vector2 punto, Vector2 direzione)
    {
        if (stato == Stato.Morta)
            return;

        bool alleSpalle = direzione.x * Verso > 0f;
        if (!alleSpalle)
        {
            // Colpita mentre fa altro para lo stesso, senza interrompersi: così non la si blocca a furia di colpi.
            if (stato == Stato.Guardia || stato == Stato.Avanza || stato == Stato.Attende || stato == Stato.Para)
                Reagisci(Stato.Para, "Parata", direzione);
            return;
        }
        // Un solo colpo a segno per ogni volta che le si passa dietro.
        if (stato == Stato.Ferita || (stato == Stato.Gira && diFretta))
            return;

        sangue.Schizza(punto, direzione);
        ultimaVista = Time.time;
        vitaAttuale--;
        if (vitaAttuale <= 0)
        {
            corpo.enabled = false;
            Passa(Stato.Morta);
            Mostra("Morte");
            return;
        }
        Reagisci(Stato.Ferita, "Danno", direzione);
    }

    void Reagisci(Stato nuovo, string nome, Vector2 direzione)
    {
        versoSpinta = Mathf.Sign(direzione.x);
        animazione = null;      // due colpi di fila fanno ripartire l'animazione
        Passa(nuovo);
        Mostra(nome);
    }

    // Spostamento dovuto a un colpo: parte veloce e rallenta.
    void Scivola(float distanza, float durata)
    {
        float Percorso(float t)
        {
            float resto = 1f - Mathf.Clamp01(t / durata);
            return 1f - resto * resto;
        }
        Sposta(versoSpinta, distanza * (Percorso(tempo) - Percorso(tempo - Time.deltaTime)));
    }

    void Svanisci()
    {
        float trascorso = tempo - DurataMorte - AttesaScomparsa;
        if (trascorso <= 0f || !disegno.enabled)
            return;
        disegno.color = new Color(1f, 1f, 1f, 1f - trascorso / DurataScomparsa);
        // Resta attiva per potersi ripristinare e per lasciare a terra il sangue.
        disegno.enabled = trascorso < DurataScomparsa;
    }

    bool VedeCavaliere()
    {
        if (cavaliere == null || (morteCavaliere != null && morteCavaliere.InCorso))
            return false;
        Vector2 scarto = cavaliere.transform.position - transform.position;
        if (Mathf.Abs(scarto.y) > altezzaVista || Mathf.Abs(scarto.x) > (ScartoDavanti >= 0f ? vista : udito))
            return false;
        Vector2 occhi = Vector2.up * AltezzaOcchi;
        return !Physics2D.Linecast((Vector2)transform.position + occhi, (Vector2)cavaliere.transform.position + occhi, terreno);
    }

    // Falso se da quel lato c'è un muro o il vuoto: in quel caso resta ferma.
    bool Sposta(float lato, float passo)
    {
        Vector2 piedi = transform.position;
        if (Physics2D.Raycast(piedi + Vector2.up, Vector2.right * lato, MezzaLarghezza + passo, terreno))
            return false;
        if (!Physics2D.Raycast(piedi + new Vector2(lato * (MezzaLarghezza + passo), 0.5f), Vector2.down, 0.7f, terreno))
            return false;
        transform.Translate(lato * passo, 0f, 0f, Space.World);
        return true;
    }

    // Lo scudo sporge in avanti, quindi il collider si specchia insieme al disegno.
    void Guarda(bool sinistra)
    {
        disegno.flipX = sinistra;
        corpo.offset = new Vector2(centroCorpo.x * Verso, centroCorpo.y);
    }

    void Passa(Stato nuovo)
    {
        if (stato == Stato.Gira && nuovo != Stato.Gira)
            diFretta = false;
        stato = nuovo;
        tempo = 0f;
        haColpito = false;
        animator.speed = 1f;
    }

    void Mostra(string nome)
    {
        if (animazione == nome)
            return;
        animazione = nome;
        animator.Play(nome, 0, 0f);
    }

    Rect AreaColpo() => Specchia(new Rect(centroColpo - dimensioniColpo * 0.5f, dimensioniColpo));

    // Da misure rispetto ai piedi, guardando a destra, a coordinate mondo.
    Rect Specchia(Rect area)
    {
        bool sinistra = disegno != null && disegno.flipX;
        area.x = sinistra ? -area.xMax : area.x;
        area.position += (Vector2)transform.position;
        return area;
    }

    void OnDrawGizmosSelected()
    {
        if (disegno == null)
            disegno = GetComponent<SpriteRenderer>();
        Vector3 centro = Application.isPlaying ? posto : transform.position;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(centro + Vector3.left * raggioGuardia, centro + Vector3.right * raggioGuardia);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(AreaColpo().center, AreaColpo().size);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(Specchia(areaRespinta).center, areaRespinta.size);
    }
}
