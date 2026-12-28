using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Grotta nascosta dietro un muro. Entrando, il muro davanti svanisce; arrivati in mezzo le radici chiudono
/// l'uscita e i nemici spuntano dal terreno a ondate, attorno al cavaliere. Battuta l'ultima compare un cuore:
/// una tacca in più per sempre e la vita piena. Se si muore si rifà tutto; preso il cuore resta aperta e vuota.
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
    const float AltezzaRadici = 3.5f;
    // Più vicino di così al cavaliere non spunta nessuno.
    const float DistanzaMinima = 5f;
    const float RaggioCuore = 0.5f;

    DannoCavaliere cavaliere;
    VitaCavaliere vita;
    MovimentoCavaliere movimento;
    MorteCavaliere morte;
    TelecameraSegue telecamera;
    Rect limitiFuori;

    Tilemap[] muri;
    SpriteRenderer[] decori;
    readonly List<SpriteRenderer> comparsi = new List<SpriteRenderer>();
    readonly List<INemico> nemici = new List<INemico>();
    readonly float[] posti = new float[2];

    Stato stato;
    int ondata;
    float tempo;            // da quando è cominciato lo stato attuale
    float velo = 1f;        // 1 = grotta nascosta
    float chiusura;         // 1 = radici del tutto fuori
    float quotaRadici;
    Vector3 postoCuore;
    bool dentro;

    string Nome => gameObject.scene.name + "/" + name;

    /// <summary>Quello che sta succedendo, per le prove.</summary>
    public string Azione => stato + " " + (ondata + 1);

    void Awake()
    {
        muri = copertura.GetComponentsInChildren<Tilemap>();
        decori = copertura.GetComponentsInChildren<SpriteRenderer>();
        quotaRadici = radici.transform.localPosition.y;
        postoCuore = cuore.transform.position;
        atmosfera.Mostra(0f);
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
        foreach (Transform gruppo in ondate)
            foreach (Transform nemico in gruppo)
                nemico.gameObject.SetActive(false);
        foreach (Transform zolla in zolle)
            zolla.gameObject.SetActive(false);
        nemici.Clear();
        comparsi.Clear();
        cuore.SetActive(false);
        ondata = 0;
        chiusura = 0f;
        Passa(StatoPartita.CuorePreso(Nome) ? Stato.Finita : Stato.Attesa);
        MuoviRadici();
    }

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
                if (ondata < ondate.childCount)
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
        atmosfera.Mostra(1f - velo);
    }

    void MuoviRadici()
    {
        bool chiusa = stato != Stato.Attesa && stato != Stato.Finita;
        radici.enabled = chiusa;
        chiusura = Mathf.MoveTowards(chiusura, chiusa ? 1f : 0f, Time.deltaTime / DurataRadici);
        Transform t = radici.transform;
        // Il collider sta già al suo posto: scende con il disegno solo quando è spento.
        t.localPosition = new Vector3(t.localPosition.x, quotaRadici, 0f);
        t.GetChild(0).localPosition = Vector3.down * (AltezzaRadici * (1f - chiusura));
    }

    // Sceglie dove spunta l'ondata: un nemico per lato, quello più importante davanti al cavaliere.
    void Annuncia()
    {
        float davanti = movimento.VersoSinistra ? -1f : 1f;
        Transform gruppo = ondate.GetChild(ondata);
        for (int i = 0; i < gruppo.childCount; i++)
        {
            posti[i] = Posto(i == 0 ? davanti : -davanti);
            zolle.GetChild(i).gameObject.SetActive(true);
        }
        Passa(Stato.Preavviso);
        TremaTerra();
    }

    float Posto(float lato)
    {
        Rect zona = NelMondo(arena);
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
        for (int i = 0; i < ondate.GetChild(ondata).childCount; i++)
            zolle.GetChild(i).position = new Vector3(posti[i] + tremito, NelMondo(arena).yMin - AltezzaZolla * (1f - salita));
    }

    void Spunta()
    {
        nemici.Clear();
        comparsi.Clear();
        Transform gruppo = ondate.GetChild(ondata);
        for (int i = 0; i < gruppo.childCount; i++)
        {
            GameObject oggetto = gruppo.GetChild(i).gameObject;
            var posto = new Vector3(posti[i], NelMondo(arena).yMin);
            // Prima di attivarlo, altrimenti per un attimo la fisica lo vede dov'era e può ferire da lontano.
            oggetto.transform.position = posto;
            oggetto.SetActive(true);
            var nemico = oggetto.GetComponent<INemico>();
            nemico.Schiera(posto, posti[i] > cavaliere.transform.position.x);
            nemici.Add(nemico);
            comparsi.Add(oggetto.GetComponent<SpriteRenderer>());
        }
        Passa(Stato.Combattimento);
        Compari();
    }

    // I nemici si vedono a poco a poco mentre la terra si riabbassa.
    void Compari()
    {
        if (comparsi.Count == 0)
            return;
        float t = Mathf.Clamp01(tempo / DurataComparsa);
        for (int i = 0; i < comparsi.Count; i++)
        {
            comparsi[i].color = new Color(1f, 1f, 1f, t);
            Transform zolla = zolle.GetChild(i);
            zolla.position = new Vector3(posti[i], NelMondo(arena).yMin - AltezzaZolla * t);
            zolla.gameObject.SetActive(t < 1f);
        }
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
