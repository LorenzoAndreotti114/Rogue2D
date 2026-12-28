using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Grotta nascosta dietro un muro. Entrando, il muro davanti svanisce; arrivati in mezzo le radici chiudono
/// l'uscita e i nemici spuntano dal terreno a ondate, attorno al cavaliere. Battuta l'ultima compare un cuore:
/// una tacca in più per sempre e la vita piena. Se si muore si rifà tutto; preso il cuore resta aperta e vuota.
/// SalaArmature usa le stesse regole con porte e grate al posto della terra e delle radici.
/// </summary>
public class GrottaSegreta : MonoBehaviour
{
    enum Stato { Attesa, Preavviso, Combattimento, Pausa, Cuore, Finita }

    [Header("Zone, rispetto a questo oggetto (unità)")]
    [SerializeField, Tooltip("Tutta la grotta, passaggio basso compreso.")] Rect interno;
    [SerializeField, Tooltip("Arrivando qui comincia il combattimento.")] Rect innesco;
    [SerializeField, Tooltip("Dove possono spuntare i nemici: angolo in basso a sinistra e larghezza.")] Rect arena;

    [Header("Parti")]
    [SerializeField, Tooltip("Muro finto davanti alla grotta: svanisce con tutto quello che contiene.")] Transform copertura;
    [SerializeField, Tooltip("Chiudono l'uscita: salgono da dietro il terreno.")] Collider2D radici;
    [SerializeField, Tooltip("Dove sta il disegno dell'uscita chiusa quando è aperta, rispetto al suo posto (unità).")]
    Vector2 scomparsaRadici = new Vector2(0f, -3.5f);
    [SerializeField, Tooltip("Ogni figlio è un'ondata. Il suo primo nemico spunta davanti al cavaliere, il secondo alle spalle.")]
    Transform ondate;
    [SerializeField, Tooltip("Mucchi di terra che avvisano dove spunta un nemico, uno per nemico.")] Transform zolle;
    [SerializeField] GameObject cuore;
    [SerializeField, Tooltip("Luci, gocce e fondo: si accendono entrando.")] AtmosferaGrotta atmosfera;

    [Header("Tempi, in secondi")]
    [SerializeField, Min(0f), Tooltip("Per quanto la terra trema prima che spuntino i nemici.")] float preavviso = 1f;
    [SerializeField, Min(0f), Tooltip("Respiro tra un'ondata e la successiva.")] float pausa = 1f;

    const float DurataSvelamento = 0.25f;
    const float DurataRadici = 0.35f;
    const float DurataComparsa = 0.25f;
    const float AltezzaZolla = 0.75f;
    // Più vicino di così al cavaliere non spunta nessuno.
    protected const float DistanzaMinima = 5f;
    const float RaggioCuore = 0.5f;

    protected DannoCavaliere cavaliere;
    VitaCavaliere vita;
    MovimentoCavaliere movimento;
    MorteCavaliere morte;
    TelecameraSegue telecamera;
    Rect limitiFuori;

    // Elencati all'inizio: durante il gioco i balestrieri aggiungono i loro dardi agli stessi gruppi.
    GameObject[][] schiere;
    Tilemap[] muri;
    SpriteRenderer[] decori;
    readonly List<SpriteRenderer> comparsi = new List<SpriteRenderer>();
    readonly List<INemico> nemici = new List<INemico>();
    protected readonly float[] posti = new float[2];

    Stato stato;
    int ondata;
    float tempo;            // da quando è cominciato lo stato attuale
    float velo = 1f;        // 1 = grotta nascosta
    float chiusura;         // 1 = radici del tutto fuori
    float quotaRadici;
    Vector3 postoCuore;
    bool dentro;

    protected bool Presa => StatoPartita.CuorePreso(Nome);
    protected GameObject[] Ondata => schiere[ondata];

    string Nome => gameObject.scene.name + "/" + name;

    /// <summary>Quello che sta succedendo, per le prove.</summary>
    public string Azione => stato + " " + (ondata + 1);

    protected virtual void Awake()
    {
        schiere = ondate.Cast<Transform>().Select(gruppo => gruppo.Cast<Transform>()
            .Where(figlio => figlio.TryGetComponent<INemico>(out _)).Select(figlio => figlio.gameObject).ToArray()).ToArray();
        muri = copertura.GetComponentsInChildren<Tilemap>();
        decori = copertura.GetComponentsInChildren<SpriteRenderer>();
        quotaRadici = radici.transform.localPosition.y;
        postoCuore = cuore.transform.position;
        Rivela(0f);
    }

    void Start()
    {
        telecamera = FindAnyObjectByType<TelecameraSegue>();
        limitiFuori = telecamera.Limiti;
        cavaliere = FindAnyObjectByType<DannoCavaliere>();
        vita = cavaliere.GetComponent<VitaCavaliere>();
        movimento = cavaliere.GetComponent<MovimentoCavaliere>();
        morte = cavaliere.GetComponent<MorteCavaliere>();
        morte.Ricominciato += Azzera;
        Azzera();
    }

    void OnDestroy()
    {
        if (morte != null)
            morte.Ricominciato -= Azzera;
    }

    // Com'era prima di entrare; se il cuore è già stato preso resta vuota.
    void Azzera()
    {
        foreach (GameObject[] schiera in schiere)
            foreach (GameObject nemico in schiera)
                Riponi(nemico);
        NascondiAvvisi();
        nemici.Clear();
        comparsi.Clear();
        cuore.SetActive(false);
        ondata = 0;
        chiusura = 0f;
        Passa(Presa ? Stato.Finita : Stato.Attesa);
        MuoviRadici();
    }

    /// <summary>Un nemico prima della sua ondata.</summary>
    protected virtual void Riponi(GameObject nemico) => nemico.SetActive(false);

    void Update()
    {
        Svela();
        MuoviRadici();
        // Mentre il cavaliere muore resta tutto com'è: poi ci pensa Azzera.
        if (morte.InCorso)
            return;

        tempo += Time.deltaTime;
        switch (stato)
        {
            case Stato.Attesa:
                if (cavaliere.CorpoTocca(NelMondo(innesco)))
                    Annuncia();
                break;
            case Stato.Preavviso:
                TremaTerra();
                if (tempo >= preavviso)
                    Spunta();
                break;
            case Stato.Combattimento:
                Compari();
                if (nemici.TrueForAll(nemico => !nemico.Vivo))
                    Passa(Stato.Pausa);
                break;
            case Stato.Pausa:
                if (tempo < pausa)
                    break;
                ondata++;
                if (ondata < schiere.Length)
                    Annuncia();
                else
                    MostraCuore();
                break;
            case Stato.Cuore:
                AspettaPresa();
                break;
        }
    }

    void Svela()
    {
        bool ora = cavaliere.CorpoTocca(NelMondo(interno));
        if (ora != dentro)
        {
            dentro = ora;
            Rect grotta = NelMondo(interno);
            // Un paio di unità di roccia oltre il fondo e il soffitto: anche dalle piattaforme si vede il pavimento.
            telecamera.Limiti = dentro
                ? Rect.MinMaxRect(grotta.xMin - 2f, limitiFuori.yMin, limitiFuori.xMax, grotta.yMax + 2f)
                : limitiFuori;
        }

        float meta = dentro ? 0f : 1f;
        if (velo == meta)
            return;
        velo = Mathf.MoveTowards(velo, meta, Time.deltaTime / DurataSvelamento);
        var colore = new Color(1f, 1f, 1f, velo);
        foreach (Tilemap muro in muri)
            muro.color = colore;
        foreach (SpriteRenderer decoro in decori)
            decoro.color = colore;
        Rivela(1f - velo);
    }

    /// <summary>0 = vista da fuori; 1 = ci si è dentro.</summary>
    protected virtual void Rivela(float quanto) => atmosfera.Mostra(quanto);

    void MuoviRadici()
    {
        bool chiusa = stato != Stato.Attesa && stato != Stato.Finita;
        radici.enabled = chiusa;
        chiusura = Mathf.MoveTowards(chiusura, chiusa ? 1f : 0f, Time.deltaTime / DurataRadici);
        Transform t = radici.transform;
        // Il collider sta già al suo posto: scende con il disegno solo quando è spento.
        t.localPosition = new Vector3(t.localPosition.x, quotaRadici, 0f);
        t.GetChild(0).localPosition = scomparsaRadici * (1f - chiusura);
    }

    // Sceglie dove spunta l'ondata: un nemico per lato, quello più importante davanti al cavaliere.
    void Annuncia()
    {
        float davanti = movimento.VersoSinistra ? -1f : 1f;
        for (int i = 0; i < Ondata.Length; i++)
            posti[i] = Posto(Ondata[i], i == 0 ? davanti : -davanti);
        Passa(Stato.Preavviso);
        TremaTerra();
    }

    protected virtual float Posto(GameObject nemico, float lato)
    {
        Rect zona = Arena;
        float x = cavaliere.transform.position.x;
        float bordo = lato < 0f ? zona.xMin : zona.xMax;
        // Con le spalle al muro non c'è posto da quel lato: spunta dall'altro.
        return Mathf.Abs(bordo - x) >= DistanzaMinima ? bordo : x - lato * DistanzaMinima;
    }

    void TremaTerra()
    {
        float salita = Mathf.Clamp01(tempo / preavviso);
        // Un pixel a destra e a sinistra.
        float tremito = Mathf.Repeat(tempo, 0.12f) < 0.06f ? 0f : 0.0625f;
        Avvisa(salita, tremito);
    }

    /// <summary>Prima che arrivino i nemici, a ogni fotogramma: salita va da 0 a 1, tremito è uno spostamento in unità.</summary>
    protected virtual void Avvisa(float salita, float tremito)
    {
        for (int i = 0; i < Ondata.Length; i++)
        {
            zolle.GetChild(i).gameObject.SetActive(true);
            zolle.GetChild(i).position = new Vector3(posti[i] + tremito, Arena.yMin - AltezzaZolla * (1f - salita));
        }
    }

    /// <summary>Mentre i nemici compaiono, a ogni fotogramma: t va da 0 a 1.</summary>
    protected virtual void Arrivano(float t)
    {
        for (int i = 0; i < Ondata.Length; i++)
            zolle.GetChild(i).position = new Vector3(posti[i], Arena.yMin - AltezzaZolla * t);
        if (t >= 1f)
            NascondiAvvisi();
    }

    protected virtual void NascondiAvvisi()
    {
        foreach (Transform zolla in zolle)
            zolla.gameObject.SetActive(false);
    }

    void Spunta()
    {
        nemici.Clear();
        comparsi.Clear();
        for (int i = 0; i < Ondata.Length; i++)
        {
            GameObject oggetto = Ondata[i];
            if (Schiera(oggetto, new Vector3(posti[i], Arena.yMin)))
                comparsi.Add(oggetto.GetComponent<SpriteRenderer>());
            nemici.Add(oggetto.GetComponent<INemico>());
        }
        Passa(Stato.Combattimento);
        Compari();
    }

    /// <summary>Fa entrare un nemico nel combattimento. Vero se deve comparire a poco a poco.</summary>
    protected virtual bool Schiera(GameObject oggetto, Vector3 posto)
    {
        // Prima di attivarlo, altrimenti per un attimo la fisica lo vede dov'era e può ferire da lontano.
        oggetto.transform.position = posto;
        oggetto.SetActive(true);
        oggetto.GetComponent<INemico>().Schiera(posto, posto.x > cavaliere.transform.position.x);
        return true;
    }

    // I nemici si vedono a poco a poco mentre la terra si riabbassa.
    void Compari()
    {
        if (comparsi.Count == 0)
            return;
        float t = Mathf.Clamp01(tempo / DurataComparsa);
        foreach (SpriteRenderer disegno in comparsi)
            disegno.color = new Color(1f, 1f, 1f, t);
        Arrivano(t);
        if (t >= 1f)
            comparsi.Clear();
    }

    void MostraCuore()
    {
        cuore.SetActive(true);
        Passa(Stato.Cuore);
        AspettaPresa();
    }

    void AspettaPresa()
    {
        // Cresce comparendo, poi ondeggia come il medaglione.
        float comparsa = Mathf.Clamp01(tempo / 0.4f);
        cuore.transform.localScale = Vector3.one * comparsa;
        cuore.transform.position = postoCuore + Vector3.up * (0.15f * Mathf.Sin(tempo * Mathf.PI));
        var zona = new Rect((Vector2)postoCuore - Vector2.one * RaggioCuore, Vector2.one * (2f * RaggioCuore));
        if (comparsa < 1f || !cavaliere.CorpoTocca(zona))
            return;

        StatoPartita.PrendiCuore(Nome);
        vita.AggiungiTacca();
        vita.RiempiTutta();
        cuore.SetActive(false);
        Passa(Stato.Finita);
    }

    void Passa(Stato nuovo)
    {
        stato = nuovo;
        tempo = 0f;
    }

    protected Rect Arena => NelMondo(arena);

    Rect NelMondo(Rect area) => new Rect((Vector2)transform.position + area.position, area.size);

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(NelMondo(interno).center, interno.size);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(NelMondo(innesco).center, innesco.size);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(NelMondo(arena).center, arena.size);
    }
}
