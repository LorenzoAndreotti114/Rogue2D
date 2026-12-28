using UnityEngine;

/// <summary>
/// Guardia con alabarda: fa la ronda, se vede il cavaliere si avvicina e lo colpisce dall'alto dopo un preavviso.
/// Muore dopo pochi colpi e torna al suo posto quando il cavaliere ricomincia.
/// Gli sprite guardano a destra: verso sinistra vengono specchiati.
/// </summary>
[RequireComponent(typeof(Animator), typeof(SpriteRenderer), typeof(Collider2D))]
public class Guardia : MonoBehaviour, IColpibile, INemico
{
    enum Stato { Ronda, Insegue, Attacca, Attende, Ferita, Morta }

    [SerializeField] SchizziSangue sangue;
    [SerializeField, Min(1), Tooltip("Colpi di spada che servono per ucciderla.")] int vita = 3;

    [Header("Ronda")]
    [SerializeField, Min(0f), Tooltip("Quanto si allontana dal suo posto, per lato (unità).")] float raggioRonda = 3.5f;
    [SerializeField, Min(0f)] float velocitaRonda = 1.5f;
    [SerializeField, Min(0f), Tooltip("Pausa prima di tornare indietro (secondi).")] float pausa = 1f;

    [Header("Inseguimento")]
    [SerializeField, Min(0f), Tooltip("Distanza a cui vede il cavaliere davanti a sé (unità).")] float vista = 8f;
    [SerializeField, Min(0f), Tooltip("Distanza a cui si accorge di lui anche alle spalle (unità).")] float udito = 3f;
    [SerializeField, Min(0f), Tooltip("Differenza di altezza oltre cui non lo vede (unità).")] float altezzaVista = 3f;
    [SerializeField, Min(0f), Tooltip("Per quanto lo cerca ancora dopo averlo perso di vista (secondi).")] float memoria = 1.5f;
    [SerializeField, Min(0f)] float velocitaInseguimento = 2.5f;

    [Header("Attacco")]
    [SerializeField, Min(0f), Tooltip("Distanza da cui comincia il colpo (unità).")] float distanzaAttacco = 2.3f;
    [SerializeField, Min(1), Tooltip("Tacche di vita tolte dal colpo.")] int danno = 1;
    [SerializeField, Min(0f), Tooltip("Pausa dopo un colpo (secondi).")] float riposo = 0.6f;
    [SerializeField, Tooltip("Centro dell'area colpita rispetto ai piedi, guardando a destra.")]
    Vector2 centroColpo = new Vector2(1.65f, 1.2f);
    [SerializeField] Vector2 dimensioniColpo = new Vector2(2.5f, 2.4f);

    [Header("Danno subito")]
    [SerializeField, Min(0f), Tooltip("Di quanto viene spinta via da un colpo (unità).")] float spinta = 0.8f;

    [SerializeField, Min(0f), Tooltip("Distanza a cui si ferma da una fossa, per lasciare spazio a chi la salta (unità).")]
    float distanzaFosse = 4.5f;

    [SerializeField] LayerMask terreno = 1 << 6;

    // Tempi delle clip Guardia_*, in secondi.
    const float InizioColpo = 0.53f;    // la lama comincia a scendere: fin qui è il preavviso
    const float FineColpo = 0.66f;
    const float DurataAttacco = 1.18f;
    const float DurataFerita = 0.44f;
    const float DurataMorte = 1.01f;

    const float AttesaScomparsa = 1.5f;
    const float DurataScomparsa = 0.5f;
    const float MezzaLarghezza = 0.7f;
    const float AltezzaOcchi = 2f;
    const float AltezzaTesta = 2.3f;
    // Entro questa distanza orizzontale non si gira, per non scattare avanti e indietro se lui le salta sopra.
    const float ZonaCieca = 0.3f;

    Animator animator;
    SpriteRenderer disegno;
    Collider2D corpo;
    DannoCavaliere cavaliere;
    MorteCavaliere morteCavaliere;

    Stato stato;
    Vector3 posto;
    bool versoSinistraIniziale;
    float tempo;            // da quando è cominciato lo stato attuale
    float fermaFinoA;       // pausa ai bordi della ronda
    float ultimaVista = float.NegativeInfinity;
    float versoSpinta;
    int vitaAttuale;
    bool haColpito;
    string animazione;

    float Verso => disegno.flipX ? -1f : 1f;

    public int Vita => vitaAttuale;
    public bool Viva => stato != Stato.Morta;
    bool INemico.Vivo => Viva;

    void Awake()
    {
        animator = GetComponent<Animator>();
        disegno = GetComponent<SpriteRenderer>();
        corpo = GetComponent<Collider2D>();
        posto = transform.position;
        versoSinistraIniziale = disegno.flipX;
        vitaAttuale = vita;
    }

    void Start()
    {
        cavaliere = FindAnyObjectByType<DannoCavaliere>();
        if (cavaliere != null && cavaliere.TryGetComponent(out morteCavaliere))
            morteCavaliere.Ricominciato += Ripristina;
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
        disegno.flipX = versoSinistraIniziale;
        disegno.color = Color.white;
        disegno.enabled = true;
        corpo.enabled = true;
        vitaAttuale = vita;
        fermaFinoA = 0f;
        ultimaVista = float.NegativeInfinity;
        animazione = null;
        Passa(Stato.Ronda);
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
        if (stato == Stato.Ronda || stato == Stato.Insegue || stato == Stato.Attende)
        {
            if (VedeCavaliere())
                ultimaVista = Time.time;
        }

        switch (stato)
        {
            case Stato.Ronda: Pattuglia(); break;
            case Stato.Insegue: Insegui(); break;
            case Stato.Attacca: Attacca(); break;
            case Stato.Attende:
                Mostra("Idle");
                if (tempo >= riposo)
                    Passa(Stato.Insegue);
                break;
            case Stato.Ferita: Arretra(); break;
            case Stato.Morta: Svanisci(); break;
        }
    }

    bool Allerta => Time.time - ultimaVista <= memoria;

    void Pattuglia()
    {
        if (Allerta)
        {
            Passa(Stato.Insegue);
            return;
        }
        if (Time.time < fermaFinoA)
        {
            Mostra("Idle");
            return;
        }

        float distanza = transform.position.x - posto.x;
        bool alBordo = Mathf.Abs(distanza) >= raggioRonda && Mathf.Sign(distanza) == Verso;
        if (alBordo || !Cammina(velocitaRonda))
        {
            // Si ferma guardando avanti, poi al giro dopo riparte dall'altra parte.
            if (fermaFinoA > 0f)
            {
                fermaFinoA = 0f;
                disegno.flipX = !disegno.flipX;
                return;
            }
            fermaFinoA = Time.time + pausa;
            return;
        }
        fermaFinoA = 0f;
        Mostra("Camminata");
    }

    void Insegui()
    {
        if (!Allerta || cavaliere == null)
        {
            Passa(Stato.Ronda);
            return;
        }

        float distanza = cavaliere.transform.position.x - transform.position.x;
        if (Mathf.Abs(distanza) > ZonaCieca)
            disegno.flipX = distanza < 0f;

        // Se lui è su una piattaforma sopra la testa lo aspetta invece di colpire l'aria.
        if (Mathf.Abs(distanza) <= distanzaAttacco)
        {
            float dislivello = Mathf.Abs(cavaliere.transform.position.y - transform.position.y);
            if (dislivello < dimensioniColpo.y)
                Passa(Stato.Attacca);
            else
                Mostra("Idle");
            return;
        }
        Mostra(Cammina(velocitaInseguimento) ? "Camminata" : "Idle");
    }

    void Attacca()
    {
        Mostra("Attacco");
        if (tempo < InizioColpo)
            Companion.Avverti(AreaColpo(), InizioColpo - tempo, Verso);
        if (!haColpito && tempo >= InizioColpo && tempo < FineColpo)
            ColpisciCavaliere();
        if (tempo >= DurataAttacco)
            Passa(Stato.Attende);
    }

    void ColpisciCavaliere()
    {
        Rect area = AreaColpo();
        Companion.ColpisciArea(area, danno);
        // Durante la capriola non conta: se si rialza sotto la lama viene colpito.
        if (cavaliere == null || cavaliere.Protetto)
            return;
        if (!cavaliere.CorpoTocca(area))
            return;
        haColpito = true;
        cavaliere.Subisci(danno, transform.position.x);
    }

    void Arretra()
    {
        float prima = Percorso(tempo - Time.deltaTime);
        Sposta(versoSpinta, spinta * (Percorso(tempo) - prima));
        if (tempo >= DurataFerita)
            Passa(Stato.Insegue);
    }

    // Da 0 a 1: parte veloce e rallenta.
    static float Percorso(float t)
    {
        float resto = 1f - Mathf.Clamp01(t / DurataFerita);
        return 1f - resto * resto;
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

    public void Colpisci(Vector2 punto, Vector2 direzione)
    {
        if (stato == Stato.Morta)
            return;

        sangue.Schizza(punto, direzione);
        vitaAttuale--;
        // Si gira verso chi la colpisce.
        disegno.flipX = direzione.x > 0f;
        ultimaVista = Time.time;

        if (vitaAttuale <= 0)
        {
            corpo.enabled = false;
            Passa(Stato.Morta);
            Mostra("Morte");
            return;
        }
        versoSpinta = Mathf.Sign(direzione.x);
        animazione = null;      // due colpi di fila fanno ripartire l'animazione
        Passa(Stato.Ferita);
        Mostra("Danno");
    }

    bool VedeCavaliere()
    {
        if (cavaliere == null || (morteCavaliere != null && morteCavaliere.InCorso))
            return false;
        Vector2 scarto = cavaliere.transform.position - transform.position;
        if (Mathf.Abs(scarto.y) > altezzaVista)
            return false;
        bool davanti = scarto.x * Verso >= 0f;
        if (Mathf.Abs(scarto.x) > (davanti ? vista : udito))
            return false;
        Vector2 occhi = Vector2.up * AltezzaOcchi;
        return !Physics2D.Linecast((Vector2)transform.position + occhi, (Vector2)cavaliere.transform.position + occhi, terreno);
    }

    bool Cammina(float velocita) => !FossaVicina() && Sposta(Verso, velocita * Time.deltaTime);

    // Più larga della portata del colpo: chi atterra sul bordo non deve trovarsi già sotto la lama.
    bool FossaVicina()
    {
        const float passo = 0.5f;
        for (float distanza = MezzaLarghezza; distanza <= distanzaFosse; distanza += passo)
        {
            Vector2 punto = (Vector2)transform.position + new Vector2(Verso * distanza, 0.5f);
            // Oltre un muro o un gradino non si passa comunque.
            if (Physics2D.OverlapPoint(punto, terreno))
                return false;
            if (!Physics2D.Raycast(punto, Vector2.down, 0.7f, terreno))
                return true;
        }
        return false;
    }

    // Falso se davanti c'è un muro o il vuoto: in quel caso resta ferma.
    bool Sposta(float lato, float passo)
    {
        Vector2 piedi = transform.position;
        // Anche all'altezza della testa: sotto i passaggi bassi non ci sta.
        if (Physics2D.Raycast(piedi + Vector2.up, Vector2.right * lato, MezzaLarghezza + passo, terreno)
            || Physics2D.Raycast(piedi + Vector2.up * AltezzaTesta, Vector2.right * lato, MezzaLarghezza + passo, terreno))
            return false;
        if (!Physics2D.Raycast(piedi + new Vector2(lato * (MezzaLarghezza + passo), 0.5f), Vector2.down, 0.7f, terreno))
            return false;
        transform.Translate(lato * passo, 0f, 0f, Space.World);
        return true;
    }

    void Passa(Stato nuovo)
    {
        stato = nuovo;
        tempo = 0f;
        haColpito = false;
    }

    void Mostra(string nome)
    {
        if (animazione == nome)
            return;
        animazione = nome;
        animator.Play(nome, 0, 0f);
    }

    Rect AreaColpo() => new Rect(CentroColpo() - dimensioniColpo * 0.5f, dimensioniColpo);

    Vector2 CentroColpo()
    {
        float verso = disegno != null && disegno.flipX ? -1f : 1f;
        return (Vector2)transform.position + new Vector2(centroColpo.x * verso, centroColpo.y);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 centro = Application.isPlaying ? posto : transform.position;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(centro + Vector3.left * raggioRonda, centro + Vector3.right * raggioRonda);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(CentroColpo(), dimensioniColpo);
    }
}
