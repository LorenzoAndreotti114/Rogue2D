using UnityEngine;

/// <summary>
/// Parti comuni ai nemici del castello (balestriere, armatura vuota, carceriere): vedere il cavaliere,
/// camminare senza cadere, subire la spinta di un colpo, svanire e tornare al proprio posto quando lui ricomincia.
/// Ogni nemico decide da sé che cosa fare in Aggiorna e che effetto hanno i colpi di spada.
/// Gli sprite guardano a destra: verso sinistra vengono specchiati.
/// </summary>
[RequireComponent(typeof(Animator), typeof(SpriteRenderer), typeof(Collider2D))]
public abstract class NemicoBase : MonoBehaviour, IColpibile, INemico
{
    [SerializeField] protected SchizziSangue sangue;
    [SerializeField, Min(1), Tooltip("Colpi di spada che servono per batterlo.")] protected int vita = 3;

    [Header("Vista")]
    [SerializeField, Min(0f), Tooltip("Distanza a cui vede il cavaliere davanti a sé (unità).")] float vista = 9f;
    [SerializeField, Min(0f), Tooltip("Distanza a cui si accorge di lui anche alle spalle (unità).")] float udito = 4f;
    [SerializeField, Min(0f), Tooltip("Differenza di altezza oltre cui non lo vede (unità).")] float altezzaVista = 3.5f;
    [SerializeField, Min(0f), Tooltip("Per quanto lo cerca ancora dopo averlo perso di vista (secondi).")] float memoria = 1.5f;

    [Header("Spazio")]
    [SerializeField, Min(0f), Tooltip("Quanto si allontana al massimo dal suo posto, per lato (unità).")] protected float guinzaglio = 7f;
    [SerializeField, Min(0f), Tooltip("Distanza a cui si ferma da una fossa, per lasciare spazio a chi la salta (unità).")]
    float distanzaFosse = 4.5f;

    [Header("Danno subito")]
    [SerializeField, Min(0f), Tooltip("Di quanto viene spinto via da un colpo (unità).")] float spinta = 0.6f;

    [SerializeField] protected LayerMask terreno = 1 << 6;

    const float DurataScomparsa = 0.5f;
    const float MezzaLarghezza = 0.7f;
    const float AltezzaOcchi = 2f;
    const float AltezzaTesta = 2.3f;
    // Entro questa distanza orizzontale non si gira, per non scattare avanti e indietro se lui gli salta sopra.
    const float ZonaCieca = 0.3f;

    protected Animator animator;
    protected SpriteRenderer disegno;
    protected Collider2D corpo;
    protected FerisceAlContatto contatto;
    protected DannoCavaliere cavaliere;
    protected float tempo;      // da quando è cominciato lo stato attuale
    protected float versoSpinta;
    protected int vitaAttuale;

    MorteCavaliere morteCavaliere;
    Vector3 posto;
    bool versoSinistraIniziale;
    float ultimaVista = float.NegativeInfinity;
    float fermoFinoA;           // pausa ai bordi della ronda
    string animazione;

    protected float Verso => disegno.flipX ? -1f : 1f;
    protected bool Allerta => Time.time - ultimaVista <= memoria;
    protected float DaPosto => transform.position.x - posto.x;
    protected Vector2 Scarto => cavaliere.transform.position - transform.position;

    public int Vita => vitaAttuale;
    public abstract bool Vivo { get; }
    public virtual bool Dormiente => false;
    protected Vector2 Posto => posto;

    protected virtual void Awake()
    {
        animator = GetComponent<Animator>();
        disegno = GetComponent<SpriteRenderer>();
        corpo = GetComponent<Collider2D>();
        contatto = GetComponent<FerisceAlContatto>();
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

    protected virtual void OnDestroy()
    {
        if (morteCavaliere != null)
            morteCavaliere.Ricominciato -= Ripristina;
    }

    /// <summary>Torna al suo posto, vivo e con la vita piena.</summary>
    public void Ripristina()
    {
        transform.position = posto;
        disegno.flipX = versoSinistraIniziale;
        disegno.color = Color.white;
        disegno.enabled = true;
        corpo.enabled = true;
        contatto.enabled = true;
        vitaAttuale = vita;
        ultimaVista = float.NegativeInfinity;
        fermoFinoA = 0f;
        animazione = null;
        tempo = 0f;
        Ricomincia();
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
        Aggiorna();
    }

    /// <summary>Rimette il nemico nel suo primo stato.</summary>
    protected abstract void Ricomincia();

    /// <summary>Comportamento dello stato attuale, una volta per fotogramma.</summary>
    protected abstract void Aggiorna();

    public abstract void Colpisci(Vector2 punto, Vector2 direzione);

    protected void Guarda()
    {
        if (VedeCavaliere())
            Avvista();
    }

    protected void Avvista() => ultimaVista = Time.time;

    bool VedeCavaliere()
    {
        if (cavaliere == null || (morteCavaliere != null && morteCavaliere.InCorso))
            return false;
        Vector2 scarto = Scarto;
        if (Mathf.Abs(scarto.y) > altezzaVista)
            return false;
        bool davanti = scarto.x * Verso >= 0f;
        if (Mathf.Abs(scarto.x) > (davanti ? vista : udito))
            return false;
        Vector2 occhi = Vector2.up * AltezzaOcchi;
        return !Physics2D.Linecast((Vector2)transform.position + occhi, (Vector2)cavaliere.transform.position + occhi, terreno);
    }

    protected void GiraVersoCavaliere()
    {
        if (cavaliere != null && Mathf.Abs(Scarto.x) > ZonaCieca)
            disegno.flipX = Scarto.x < 0f;
    }

    /// <summary>Va avanti e indietro intorno al suo posto, con una pausa ai bordi.</summary>
    protected void Pattuglia(float raggio, float velocita, float pausa)
    {
        if (Time.time < fermoFinoA)
        {
            Mostra("Idle");
            return;
        }
        bool alBordo = Mathf.Abs(DaPosto) >= raggio && DaPosto * Verso > 0f;
        if (!alBordo && Cammina(velocita))
        {
            fermoFinoA = 0f;
            Mostra("Camminata");
            return;
        }
        // Si ferma guardando avanti, poi al giro dopo riparte dall'altra parte.
        if (fermoFinoA > 0f)
        {
            fermoFinoA = 0f;
            disegno.flipX = !disegno.flipX;
            return;
        }
        fermoFinoA = Time.time + pausa;
    }

    /// <summary>Cammina in avanti restando entro il suo spazio e lontano dalle fosse; falso se resta fermo.</summary>
    protected bool Cammina(float velocita)
    {
        bool troppoLontano = Mathf.Abs(DaPosto) >= guinzaglio && DaPosto * Verso > 0f;
        return !troppoLontano && !FossaVicina() && Sposta(Verso, velocita * Time.deltaTime);
    }

    /// <summary>Spinta all'indietro dopo un colpo: parte veloce e rallenta.</summary>
    protected void Arretra(float durata)
    {
        Sposta(versoSpinta, spinta * (Percorso(tempo / durata) - Percorso((tempo - Time.deltaTime) / durata)));

        static float Percorso(float t)
        {
            float resto = 1f - Mathf.Clamp01(t);
            return 1f - resto * resto;
        }
    }

    /// <summary>Svanisce quando lo stato attuale dura da più di "attesa" secondi.</summary>
    protected void Svanisci(float attesa)
    {
        float trascorso = tempo - attesa;
        if (trascorso <= 0f || !disegno.enabled)
            return;
        disegno.color = new Color(1f, 1f, 1f, 1f - trascorso / DurataScomparsa);
        // Resta attivo per potersi ripristinare e per lasciare a terra gli schizzi.
        disegno.enabled = trascorso < DurataScomparsa;
    }

    /// <summary>Ferisce il cavaliere se tocca l'area, data rispetto ai piedi guardando a destra. Vero se l'ha preso.</summary>
    protected bool ColpisciArea(Vector2 centro, Vector2 dimensioni, int danno)
    {
        var area = new Rect(CentroArea(centro) - dimensioni * 0.5f, dimensioni);
        Companion.ColpisciArea(area, danno);
        // Durante la capriola non conta: se si rialza mentre il colpo è ancora attivo viene preso.
        if (cavaliere == null || cavaliere.Protetto)
            return false;
        if (!cavaliere.CorpoTocca(area))
            return false;
        cavaliere.Subisci(danno, transform.position.x);
        return true;
    }

    /// <summary>Avvisa il companion del colpo in arrivo, con le stesse misure di ColpisciArea.</summary>
    protected void Preannuncia(Vector2 centro, Vector2 dimensioni, float traQuanto) =>
        Companion.Avverti(new Rect(CentroArea(centro) - dimensioni * 0.5f, dimensioni), traQuanto, Verso);

    protected Vector2 CentroArea(Vector2 centro)
    {
        float verso = disegno != null && disegno.flipX ? -1f : 1f;
        return (Vector2)transform.position + new Vector2(centro.x * verso, centro.y);
    }

    // Più larga della portata del colpo: chi atterra sul bordo non deve trovarsi già sotto tiro.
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

    // Falso se davanti c'è un muro o il vuoto: in quel caso resta fermo.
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

    protected void Mostra(string nome, bool daCapo = false)
    {
        if (animazione == nome && !daCapo)
            return;
        animazione = nome;
        animator.Play(nome, 0, 0f);
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Vector3 centro = Application.isPlaying ? posto : transform.position;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(centro + Vector3.left * guinzaglio, centro + Vector3.right * guinzaglio);
    }
}
