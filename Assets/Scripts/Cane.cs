using UnityEngine;

/// <summary>
/// Mastino da guardia: più veloce del cavaliere, lo rincorre, si ferma a ringhiare e gli salta addosso.
/// Dopo il balzo scivola e per un attimo resta scoperto. A ferire è il contatto (FerisceAlContatto).
/// Non si allontana troppo dal suo posto e ci torna quando perde di vista il cavaliere.
/// Gli sprite guardano a destra: verso sinistra vengono specchiati.
/// </summary>
[RequireComponent(typeof(Animator), typeof(SpriteRenderer), typeof(Collider2D))]
public class Cane : MonoBehaviour, IColpibile, INemico
{
    enum Stato { Riposa, Insegue, Ringhia, Balza, Scoperto, Ferito, Morto }

    [SerializeField] SchizziSangue sangue;
    [SerializeField, Min(1), Tooltip("Colpi di spada che servono per ucciderlo.")] int vita = 2;

    [Header("Inseguimento")]
    [SerializeField, Min(0f), Tooltip("Distanza a cui vede il cavaliere davanti a sé (unità).")] float vista = 10f;
    [SerializeField, Min(0f), Tooltip("Distanza a cui si accorge di lui anche alle spalle (unità).")] float udito = 6f;
    [SerializeField, Min(0f), Tooltip("Differenza di altezza oltre cui non lo vede (unità).")] float altezzaVista = 3.5f;
    [SerializeField, Min(0f), Tooltip("Per quanto lo cerca ancora dopo averlo perso di vista (secondi).")] float memoria = 1.5f;
    [SerializeField, Min(0f)] float velocita = 6.5f;
    [SerializeField, Min(0f), Tooltip("Velocità con cui torna al suo posto.")] float velocitaRitorno = 3.5f;
    [SerializeField, Min(0f), Tooltip("Quanto si allontana al massimo dal suo posto, per lato (unità).")] float guinzaglio = 9f;

    [Header("Balzo")]
    [SerializeField, Min(0f), Tooltip("Distanza da cui comincia a ringhiare (unità).")] float distanzaBalzo = 4.5f;
    [SerializeField, Min(0f), Tooltip("Se il cavaliere è più in alto di così aspetta invece di saltare (unità).")] float altezzaBalzo = 1.8f;
    [SerializeField, Min(0f), Tooltip("Preavviso prima del balzo (secondi).")] float ringhio = 0.5f;
    [SerializeField, Min(0f)] float lunghezzaBalzo = 4f;
    [SerializeField, Min(0f)] float altezzaSalto = 0.6f;
    [SerializeField, Min(0.01f)] float durataBalzo = 0.4f;
    [SerializeField, Min(0f), Tooltip("Quanto scivola dopo l'atterraggio (unità).")] float scivolata = 1.2f;
    [SerializeField, Min(0.01f), Tooltip("Per quanto resta scoperto dopo il balzo, scivolata compresa (secondi).")] float scoperto = 0.9f;

    [Header("Danno subito")]
    [SerializeField, Min(0f), Tooltip("Di quanto viene spinto via da un colpo (unità).")] float spinta = 1f;
    [SerializeField, Min(0.01f)] float durataFerita = 0.45f;

    [SerializeField] LayerMask terreno = 1 << 6;

    const float DurataScivolata = 0.35f;
    const float DurataMorte = 0.9f;
    const float AttesaScomparsa = 0.9f;
    const float DurataScomparsa = 0.5f;
    const float MezzaLarghezza = 1f;
    const float AltezzaOcchi = 1.4f;
    const float AltezzaTesta = 1.7f;
    // Entro questa distanza orizzontale non si gira, per non scattare avanti e indietro.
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
    float ultimaVista = float.NegativeInfinity;
    float versoSpinta;
    int vitaAttuale;
    bool haMorso;           // l'ultimo balzo ha preso il cavaliere
    string animazione;

    float Verso => disegno.flipX ? -1f : 1f;
    bool Allerta => Time.time - ultimaVista <= memoria;

    public int Vita => vitaAttuale;
    public bool Vivo => stato != Stato.Morto;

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

    /// <summary>Torna al suo posto, vivo e con la vita piena.</summary>
    public void Ripristina()
    {
        transform.position = posto;
        disegno.flipX = versoSinistraIniziale;
        disegno.color = Color.white;
        disegno.enabled = true;
        corpo.enabled = true;
        vitaAttuale = vita;
        ultimaVista = float.NegativeInfinity;
        animazione = null;
        Passa(Stato.Riposa);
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
        if ((stato == Stato.Riposa || stato == Stato.Insegue) && VedeCavaliere())
            ultimaVista = Time.time;

        switch (stato)
        {
            case Stato.Riposa: Riposa(); break;
            case Stato.Insegue: Insegui(); break;
            case Stato.Ringhia: Ringhia(); break;
            case Stato.Balza: Balza(); break;
            case Stato.Scoperto: Scivola(); break;
            case Stato.Ferito: Arretra(); break;
            case Stato.Morto: Svanisci(); break;
        }
    }

    void Riposa()
    {
        if (Allerta)
        {
            Passa(Stato.Insegue);
            return;
        }

        float ritorno = posto.x - transform.position.x;
        if (Mathf.Abs(ritorno) < 0.1f)
        {
            disegno.flipX = versoSinistraIniziale;
            Mostra("Idle");
            return;
        }
        disegno.flipX = ritorno < 0f;
        float passo = Mathf.Min(velocitaRitorno * Time.deltaTime, Mathf.Abs(ritorno));
        if (Sposta(Verso, passo))
            Mostra("Corsa", velocitaRitorno / velocita);
        else
            Mostra("Idle");
    }

    void Insegui()
    {
        if (!Allerta || cavaliere == null)
        {
            Passa(Stato.Riposa);
            return;
        }

        Vector2 scarto = cavaliere.transform.position - transform.position;
        GiraVerso(scarto.x);

        if (Mathf.Abs(scarto.x) <= distanzaBalzo && Mathf.Abs(scarto.y) <= altezzaBalzo)
        {
            Passa(Stato.Ringhia);
            return;
        }

        // Quando gli arriva sotto, o al limite del suo spazio, resta lì a ringhiare.
        bool sotto = Mathf.Abs(scarto.x) <= 1.5f;
        if (!sotto && DentroLoSpazio() && Sposta(Verso, velocita * Time.deltaTime))
            Mostra("Corsa");
        else
            Mostra("Idle");
    }

    void Ringhia()
    {
        Mostra("Ringhio");
        // Nella seconda metà la direzione è decisa: chi rotola alle sue spalle lo lascia saltare a vuoto.
        if (tempo < ringhio * 0.5f && cavaliere != null)
            GiraVerso(cavaliere.transform.position.x - transform.position.x);
        AvvertiBalzo(ringhio - tempo);
        if (tempo >= ringhio)
            Passa(Stato.Balza);
    }

    void Balza()
    {
        Mostra("Balzo");
        AvvertiBalzo(0f);
        Sposta(Verso, lunghezzaBalzo / durataBalzo * Time.deltaTime);
        float fase = Mathf.Clamp01(tempo / durataBalzo);
        Alza(4f * altezzaSalto * fase * (1f - fase));
        Companion.ColpisciArea(new Rect(corpo.bounds.min, corpo.bounds.size), 1);
        // Se lo ha preso rimbalza indietro: restandogli addosso lo ferirebbe subito un'altra volta.
        haMorso = cavaliere != null && cavaliere.InCorso;
        if (haMorso || tempo >= durataBalzo)
            Passa(Stato.Scoperto);
    }

    // Il tratto che sta per attraversare saltando.
    void AvvertiBalzo(float traQuanto)
    {
        const float anticipo = 2f;
        Rect area = new Rect(corpo.bounds.min, corpo.bounds.size);
        area.width += anticipo;
        if (Verso < 0f)
            area.x -= anticipo;
        Companion.Avverti(area, traQuanto, Verso);
    }

    void Scivola()
    {
        Mostra("Scivolata");
        if (tempo < DurataScivolata)
            Sposta(haMorso ? -Verso : Verso, scivolata * Avanzamento(DurataScivolata));
        if (tempo >= scoperto)
            Riparti();
    }

    void Arretra()
    {
        Mostra("Danno");
        Sposta(versoSpinta, spinta * Avanzamento(durataFerita));
        if (tempo >= durataFerita)
            Riparti();
    }

    void Riparti()
    {
        ultimaVista = Time.time;
        Passa(Stato.Insegue);
    }

    void Svanisci()
    {
        if (!disegno.enabled)
            return;
        Mostra("Morte");
        Sposta(versoSpinta, spinta * Avanzamento(durataFerita));
        // Resta un po' a terra prima di svanire.
        float trascorso = tempo - DurataMorte - AttesaScomparsa;
        disegno.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(trascorso / DurataScomparsa));
        // Resta attivo per potersi ripristinare e per lasciare a terra il sangue.
        disegno.enabled = trascorso < DurataScomparsa;
    }

    // Parte di percorso fatta in questo fotogramma: parte veloce e rallenta.
    float Avanzamento(float durata)
    {
        return Percorso(tempo / durata) - Percorso((tempo - Time.deltaTime) / durata);

        static float Percorso(float t)
        {
            float resto = 1f - Mathf.Clamp01(t);
            return 1f - resto * resto;
        }
    }

    public void Colpisci(Vector2 punto, Vector2 direzione)
    {
        if (stato == Stato.Morto)
            return;

        sangue.Schizza(punto, direzione);
        vitaAttuale--;
        animazione = null;
        versoSpinta = Mathf.Sign(direzione.x);
        // Si gira verso chi lo colpisce.
        disegno.flipX = direzione.x > 0f;
        if (vitaAttuale <= 0)
        {
            corpo.enabled = false;
            Passa(Stato.Morto);
        }
        else
            Passa(Stato.Ferito);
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

    bool DentroLoSpazio()
    {
        float distanza = transform.position.x - posto.x;
        return Mathf.Abs(distanza) < guinzaglio || distanza * Verso < 0f;
    }

    void GiraVerso(float distanza)
    {
        if (Mathf.Abs(distanza) > ZonaCieca)
            disegno.flipX = distanza < 0f;
    }

    // Falso se davanti c'è un muro o il vuoto: in quel caso resta fermo.
    bool Sposta(float lato, float passo)
    {
        // Il suo tratto di terreno è piano: durante il balzo i controlli si fanno comunque dal suolo.
        var piedi = new Vector2(transform.position.x, posto.y);
        float davanti = MezzaLarghezza + passo;
        if (Physics2D.Raycast(piedi + Vector2.up * 0.5f, Vector2.right * lato, davanti, terreno)
            || Physics2D.Raycast(piedi + Vector2.up * AltezzaTesta, Vector2.right * lato, davanti, terreno))
            return false;
        if (!Physics2D.Raycast(piedi + new Vector2(lato * davanti, 0.5f), Vector2.down, 0.7f, terreno))
            return false;
        transform.Translate(lato * passo, 0f, 0f, Space.World);
        return true;
    }

    void Alza(float altezza)
    {
        Vector3 posizione = transform.position;
        posizione.y = posto.y + altezza;
        transform.position = posizione;
    }

    void Passa(Stato nuovo)
    {
        stato = nuovo;
        tempo = 0f;
        // Un colpo può interrompere il balzo a mezz'aria.
        if (nuovo != Stato.Balza)
            Alza(0f);
    }

    void Mostra(string nome, float ritmo = 1f)
    {
        animator.speed = ritmo;
        if (animazione == nome)
            return;
        animazione = nome;
        animator.Play(nome, 0, 0f);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 centro = Application.isPlaying ? posto : transform.position;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(centro + Vector3.left * guinzaglio, centro + Vector3.right * guinzaglio);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, distanzaBalzo);
    }
}
