using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static CostruttoreAreaProva;
using static CostruttoreGiardini;

/// <summary>
/// Ricostruisce il castello grezzo nella scena Castello: menu Rogue2D > Ricostruisci castello.
/// Misure in blocchi da 1 unità, come nei giardini. Ciò che si aggiunge a mano dentro "Castello" va perso.
/// Qui il terreno è tutto pieno e le stanze si scavano. Tre piani: al piano terra si va a destra, si cade
/// nelle prigioni e si torna a sinistra fino al salto a muro, che riporta nell'atrio vicino al braciere;
/// da lì, sempre col salto a muro, si sale alla galleria e si va a destra fino al pozzo della torre.
/// Di proposito dalle prigioni si esce solo col salto a muro: si trova lì in fondo.
/// </summary>
public static class CostruttoreCastello
{
    const string NomeScena = "Castello";

    const int Inizio = -26, Fine = 182, Fondo = -28, Cima = 62;

    // 1. Piano terra: atrio, col corridoio da cui si arriva dai giardini.
    const int IngressoInizio = -12, AtrioInizio = -6, AtrioFine = 44, SoffittoSale = 11;
    // Passaggi bassi: 2 unità di altezza, ci si passa solo con la capriola.
    const int PassaggioFine = 48;
    const int SalaFine = 92, TrappoleFine = 118, SoffittoTrappole = 7;
    // Pilastro dell'atrio: pende dal soffitto a 3 unità da terra e si scala solo col salto a muro.
    const int PilastroInizio = 8, PilastroFine = 10, SalitaInizio = 4;

    // 2. Prigioni, si percorrono da destra a sinistra.
    const int Prigioni = -18, SoffittoPrigioni = -8;
    const int CadutaInizio = 118, CadutaFine = 122;
    const int Cella1Inizio = 100, Cella1Fine = 104, Cella2Inizio = 48, Cella2Fine = 52, Cella3Inizio = 0, Cella3Fine = 4;
    // Pozzo che riporta nell'atrio, sopra il corridoio d'ingresso.
    const int RitornoInizio = -19, RitornoFine = -15, RitornoQuota = 6;

    // 3. Galleria, il piano di sopra.
    const int Galleria = 22, SoffittoGalleria = 34;
    const int LoggiaInizio = 96, LoggiaFine = 118, Loggia = 27;
    // Pozzo della torre, largo 4 unità: saltando da una parete all'altra si guadagnano circa 2,5 unità.
    const int PozzoInizio = 142, PozzoFine = 146, PozzoCima = 48;
    const int UscitaFine = 168;

    [MenuItem("Rogue2D/Ricostruisci castello")]
    public static void Ricostruisci()
    {
        if (SceneManager.GetActiveScene().name != NomeScena)
        {
            Debug.LogError($"Apri prima la scena {NomeScena}.");
            return;
        }

        var vecchio = GameObject.Find(NomeScena);
        if (vecchio != null)
            Object.DestroyImmediate(vecchio);

        Svuota();
        DisegnaTerreno();

        var radice = new GameObject(NomeScena).transform;
        var terreno = CreaTerreno(radice);
        CopiaDavanti(terreno, AtrioFine, PassaggioFine);
        CopiaDavanti(terreno, Cella1Inizio, Cella1Fine, Prigioni + 2);
        CopiaDavanti(terreno, Cella2Inizio, Cella2Fine, Prigioni + 2);
        CopiaDavanti(terreno, Cella3Inizio, Cella3Fine, Prigioni + 2);
        CopiaDavanti(terreno, AtrioFine, PassaggioFine, Galleria + 2);
        Ambiente(radice);
        PianoTerra(Figlio("1_PianoTerra", radice));
        StanzePrigioni(Figlio("2_Prigioni", radice));
        PianoGalleria(Figlio("3_Galleria", radice));
        PozzoTorre(Figlio("4_PozzoTorre", radice));
        Suggerimenti(Figlio("Suggerimenti", radice));

        EditorSceneManager.MarkSceneDirty(radice.gameObject.scene);
    }

    static void Suggerimenti(Transform padre)
    {
        ZonaSuggerimento(padre, RitornoInizio, Cella3Inizio, "A D Spazio", "Spingi contro il muro in aria, poi salta",
            Suggerimento.Condizione.ConSaltoMuro, Prigioni, -2f);
        // Dice dove andare a chi torna nell'atrio con la nuova abilità.
        ZonaSuggerimento(padre, SalitaInizio, PilastroInizio, "A D Spazio", "Sali lungo il pilastro",
            Suggerimento.Condizione.ConSaltoMuro, 0f, SoffittoSale);
    }

    static void DisegnaTerreno()
    {
        Riempi(Inizio, Fine, Fondo, Cima);
        TerrenoPianoTerra();
        TerrenoPrigioni();
        TerrenoGalleria();
    }

    static void TerrenoPianoTerra()
    {
        // Atrio: due gradoni con gli spuntoni in mezzo; in alto a sinistra la sporgenza dove si sbuca dalle prigioni.
        Scava(IngressoInizio, AtrioInizio, 0, 4);
        Scava(AtrioInizio, AtrioFine, 0, SoffittoSale);
        Riempi(AtrioInizio, -1, 4, 5);
        Riempi(18, 20, 0, 1);
        Riempi(20, 24, 0, 2);
        Riempi(27, 31, 0, 2);               // tra i gradoni 3 unità di spuntoni, da cui si risale saltando
        Scava(AtrioFine, PassaggioFine, 0, 2);

        // Salita alla galleria. Il gradino serve ad arrivare con mani e piedi sul pilastro; sta a 2 unità,
        // altrimenti ci si incastra tra il bordo e il pilastro.
        Scava(SalitaInizio, PilastroInizio, SoffittoSale, Galleria);
        Riempi(PilastroInizio, PilastroFine, 3, SoffittoSale);
        Riempi(PilastroInizio - 4, PilastroInizio - 2, 0, 1);
        Riempi(SalitaInizio, SalitaInizio + 1, 15, 16);

        // Sala d'armi: spuntoni larghi con una piattaforma in mezzo; in alto a sinistra la nicchia del segreto.
        Scava(PassaggioFine, SalaFine, 0, SoffittoSale);
        Scava(54, 61, -2, 0);
        Riempi(56, 59, 1, 2);
        Scava(PassaggioFine - 3, PassaggioFine, 7, 10);

        // Corridoio delle trappole, poi si cade nelle prigioni.
        Scava(SalaFine, CadutaFine, 0, SoffittoTrappole);
        Scava(100, 103, -2, 0);
        Scava(109, 112, -2, 0);
        Scava(CadutaInizio, CadutaFine, SoffittoPrigioni, 0);
    }

    static void TerrenoPrigioni()
    {
        Scava(Cella1Fine, CadutaFine, Prigioni, SoffittoPrigioni);
        Scava(Cella1Inizio, Cella1Fine, Prigioni, Prigioni + 2);

        // Pilastri bassi sugli spuntoni, a 3 unità l'uno dall'altro.
        Scava(Cella2Fine, Cella1Inizio, Prigioni, SoffittoPrigioni);
        Scava(83, 96, Prigioni - 2, Prigioni);
        Riempi(91, 93, Prigioni - 2, Prigioni);
        Riempi(86, 88, Prigioni - 2, Prigioni + 1);
        Scava(Cella2Inizio, Cella2Fine, Prigioni, Prigioni + 2);

        // Muro da scavalcare salendo a gradoni; dall'altra parte, ai suoi piedi, ci sono gli spuntoni.
        Scava(Cella3Fine, Cella2Inizio, Prigioni, SoffittoPrigioni);
        Riempi(42, 45, Prigioni, Prigioni + 2);
        Riempi(38, 41, Prigioni + 3, Prigioni + 4);
        Riempi(32, 36, Prigioni, Prigioni + 6);
        Scava(28, 32, Prigioni - 2, Prigioni);
        // Soffitto più alto: dalla cima del muro si salta oltre gli spuntoni senza battere la testa.
        Scava(24, 42, SoffittoPrigioni, SoffittoPrigioni + 2);
        Scava(Cella3Inizio, Cella3Fine, Prigioni, Prigioni + 2);

        // Stanza del salto a muro e pozzo di ritorno.
        Scava(RitornoInizio, Cella3Inizio, Prigioni, SoffittoPrigioni);
        Riempi(-9, -6, Prigioni, Prigioni + 2);     // piedistallo
        Scava(RitornoInizio, RitornoFine, SoffittoPrigioni, RitornoQuota + 4);
        Riempi(RitornoFine - 1, RitornoFine, -3, -2);    // sporgenza per riposare
        Scava(RitornoFine, AtrioInizio, RitornoQuota, RitornoQuota + 4);
    }

    static void TerrenoGalleria()
    {
        // Muro alto da scalare; chi scende deve saltare gli spuntoni.
        Scava(SalitaInizio, AtrioFine, Galleria, SoffittoGalleria);
        Riempi(30, 34, Galleria, Galleria + 7);
        Scava(34, 38, Galleria - 2, Galleria);
        Scava(AtrioFine, PassaggioFine, Galleria, Galleria + 2);

        // Biblioteca: colonna in mezzo agli spuntoni, da raggiungere al volo e scalare.
        Scava(PassaggioFine, LoggiaInizio, Galleria, SoffittoGalleria);
        Scava(58, 69, Galleria - 2, Galleria);
        Riempi(62, 64, Galleria - 2, Galleria + 6);

        // Loggia in alto con le trappole, poi l'ultima sala.
        Scava(LoggiaInizio, LoggiaFine, Loggia, SoffittoGalleria);
        Scava(LoggiaFine, PozzoInizio, Galleria, SoffittoGalleria);

        // Pozzo con una sporgenza per riposare e uscita verso la torre.
        Scava(PozzoInizio, PozzoFine, Galleria, PozzoCima + 6);
        Riempi(PozzoInizio, PozzoInizio + 1, 41, 42);
        Scava(PozzoFine, UscitaFine, PozzoCima, PozzoCima + 6);
    }

    static void PianoTerra(Transform padre)
    {
        // Ultima luce del tramonto che entra dal ponte.
        Luce("LuceIngresso", padre, new Vector2(-11f, 2.5f), new Color(1f, 0.62f, 0.35f), 1.1f, 9f);
        CreaBraciere(padre, 1f, "Il castello");

        Nemico("Guardia", padre, 14f, 0f);
        Spuntoni(padre, 24, 27, 0);
        Nemico("Balestriere", padre, 40f, 0f);      // il secondo gradone fa da riparo
        Torce(padre, 5f, 13f, 22f, 29f, 38f);
        // Lungo la salita alla galleria.
        TorciaMuro(padre, new Vector2(6f, 9f));
        TorciaMuro(padre, new Vector2(6f, 17f));

        Spuntoni(padre, 54, 61, -2);
        Nemico("ArmaturaVuota", padre, 69f, 0f);
        Nemico("GuardiaScudo", padre, 80f, 0f);
        Segno("PostoSegreto", padre, new Vector2(PassaggioFine - 2f, 7f));
        Torce(padre, 5f, 51f, 57.5f, 66f, 74f, 83f, 90f);

        Palla(padre, 96f, 0.9f, 4.6f, SoffittoTrappole, 2.4f, 0f);
        Spuntoni(padre, 100, 103, -2);
        Palla(padre, 106f, 0.9f, 4.6f, SoffittoTrappole, 2.2f, 0.3f);
        Spuntoni(padre, 109, 112, -2);
        Palla(padre, 115f, 0.9f, 4.6f, SoffittoTrappole, 2f, 0.6f);
        Torce(padre, 4f, 98f, 107.5f, 117f);
        // Nella caduta la luce fa vedere che in fondo c'è un pavimento.
        TorciaMuro(padre, new Vector2((CadutaInizio + CadutaFine) * 0.5f, -5f));
    }

    static void StanzePrigioni(Transform padre)
    {
        // Il cavaliere arriva da destra.
        Nemico("Carceriere", padre, 108f, Prigioni, false);
        Torce(padre, Prigioni + 5f, 107f, 119f);

        // Tre file separate: in mezzo ci sono i pilastri.
        Spuntoni(padre, 83, 86, Prigioni - 2);
        Spuntoni(padre, 88, 91, Prigioni - 2);
        Spuntoni(padre, 93, 96, Prigioni - 2);
        // Abbastanza lontano da non tirare a chi è sui pilastri: cadrebbe sugli spuntoni.
        Nemico("Balestriere", padre, 70f, Prigioni, false);
        Nemico("GuardiaScudo", padre, 59f, Prigioni, false);
        Torce(padre, Prigioni + 5f, 98f, 89.5f, 80f, 70f, 61f, 54f);

        Spuntoni(padre, 28, 32, Prigioni - 2);
        Nemico("Carceriere", padre, 13f, Prigioni, false);
        Torce(padre, Prigioni + 5f, 46f, 24f, 14f, 6f);
        TorciaMuro(padre, new Vector2(34f, Prigioni + 7.5f));

        // Provvisorio: è il medaglione della capriola con un altro colore.
        var posto = new Vector2(-7.5f, Prigioni + 3.25f);
        var verde = new Color(0.6f, 1f, 0.75f);
        var salto = Immagine("OggettoSaltoMuro", "Giardini_Medaglione", padre, posto, 1);
        salto.GetComponent<SpriteRenderer>().color = verde;
        Imposta(salto.AddComponent<OggettoAbilita>(), ("abilita", (int)Abilita.SaltoMuro));
        Luce("LuceOggetto", padre, posto, verde, 0.8f, 3.5f);
        TorciaMuro(padre, new Vector2(-2.5f, Prigioni + 5f));

        // Le torce segnano la strada verso l'alto.
        foreach (float y in new[] { -13f, -6f, 1f, 7.5f })
            TorciaMuro(padre, new Vector2((RitornoInizio + RitornoFine) * 0.5f, y));
        TorciaMuro(padre, new Vector2(-9f, RitornoQuota + 2f));
    }

    static void PianoGalleria(Transform padre)
    {
        Nemico("GuardiaScudo", padre, 20f, Galleria);
        Spuntoni(padre, 34, 38, Galleria - 2);
        Torce(padre, Galleria + 5f, 11f, 19f, 27f, 41f);
        TorciaMuro(padre, new Vector2(32f, Galleria + 9f));

        Spuntoni(padre, 58, 62, Galleria - 2);
        Spuntoni(padre, 64, 69, Galleria - 2);
        Nemico("ArmaturaVuota", padre, 79f, Galleria);
        Nemico("Balestriere", padre, 90f, Galleria);
        Torce(padre, Galleria + 5f, 51f, 57f, 67f, 76f, 85f, 93f);

        // Loggia: l'ultima trappola scorre rasoterra e va saltata.
        Palla(padre, 101f, Loggia + 0.9f, Loggia + 4.6f, SoffittoGalleria, 2.2f, 0f);
        Palla(padre, 105f, Loggia + 0.9f, Loggia + 4.6f, SoffittoGalleria, 2.2f, 0.5f);
        PallaBassa(padre, 109f, 114f, Loggia, 2.6f);
        Torce(padre, Loggia + 4f, 98f, 103f, 111.5f);

        Nemico("GuardiaScudo", padre, 127f, Galleria);
        Nemico("Balestriere", padre, 135f, Galleria);
        Torce(padre, Galleria + 5f, 121f, 130f, 139f);
    }

    static void PozzoTorre(Transform padre)
    {
        foreach (float y in new[] { 25f, 32f, 39f, 46f })
            TorciaMuro(padre, new Vector2((PozzoInizio + PozzoFine) * 0.5f, y));

        Nemico("Guardia", padre, 158f, PozzoCima);
        Torce(padre, PozzoCima + 3.5f, 151f, 162f);
        // Chiaro di luna: dietro la parete comincia la torre.
        Luce("LuceTorre", padre, new Vector2(UscitaFine, PozzoCima + 3f), new Color(0.55f, 0.7f, 1f), 0.9f, 7f);
        Segno("PostoTorre", padre, new Vector2(UscitaFine - 1f, PozzoCima));
    }

    static void Nemico(string nome, Transform padre, float x, float quota, bool versoSinistra = true)
    {
        var nemico = Guardia(nome, padre, x);
        nemico.transform.position = new Vector3(x, quota);
        nemico.GetComponent<SpriteRenderer>().flipX = versoSinistra;
    }

    static void Torce(Transform padre, float quota, params float[] posti)
    {
        foreach (float x in posti)
            TorciaMuro(padre, new Vector2(x, quota));
    }

    // Palla chiodata appesa che sale e scende: si passa quando è in alto.
    static void Palla(Transform padre, float x, float basso, float alto, float soffitto, float durata, float fase)
    {
        var palla = PallaMobile("Castello_PallaChiodata", padre, new Vector2(x, basso), new Vector2(0f, alto - basso), durata, fase);

        // La catena si muove con la palla: la parte di troppo sparisce dietro la pietra del soffitto.
        var catena = Immagine("Catena", "Castello_Catena", palla.transform, new Vector2(x, basso + 0.875f), -4);
        var maglie = catena.GetComponent<SpriteRenderer>();
        maglie.drawMode = SpriteDrawMode.Tiled;
        maglie.size = new Vector2(maglie.sprite.bounds.size.x, soffitto - basso);
    }

    // Palla chiodata che rotola avanti e indietro sul pavimento.
    static void PallaBassa(Transform padre, float x0, float x1, float pavimento, float durata)
    {
        var palla = PallaMobile("Castello_PallaRotola", padre, new Vector2(x0, pavimento + 0.9f), new Vector2(x1 - x0, 0f), durata, 0f);
        palla.GetComponent<CircleCollider2D>().offset = new Vector2(0f, -0.2f);     // più bassa del disegno: è più facile da saltare
        ImpostaElenco(palla.AddComponent<Rotolamento>(), "fotogrammi",
            AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Castello_PallaRotola.png")
                .OfType<Sprite>().OrderBy(sprite => sprite.name).ToArray());
    }

    static GameObject PallaMobile(string sprite, Transform padre, Vector2 partenza, Vector2 spostamento, float durata, float fase)
    {
        var palla = Immagine("PallaChiodata", sprite, padre, partenza, 1);
        var cerchio = palla.AddComponent<CircleCollider2D>();
        cerchio.isTrigger = true;
        cerchio.radius = 0.55f;             // un po' meno del disegno: sfiorare le punte non fa male
        cerchio.offset = Vector2.zero;      // Unity lo centrerebbe sul disegno, anello compreso
        palla.AddComponent<FerisceAlContatto>();
        var corpo = palla.AddComponent<Rigidbody2D>();
        corpo.bodyType = RigidbodyType2D.Kinematic;
        corpo.interpolation = RigidbodyInterpolation2D.Interpolate;
        Imposta(palla.AddComponent<OstacoloMobile>(), ("spostamento", spostamento), ("durata", durata), ("fase", fase));
        return palla;
    }

    static void Ambiente(Transform padre)
    {
        var area = new Rect(Inizio, Fondo, Fine - Inizio, Cima - Fondo);
        var parete = Immagine("Parete", "Prova_PareteCastello", padre, area.center, -100).GetComponent<SpriteRenderer>();
        parete.drawMode = SpriteDrawMode.Tiled;
        parete.size = area.size;

        // Penombra: il resto lo fanno le torce.
        var globale = Object.FindObjectsByType<Light2D>().First(luce => luce.lightType == Light2D.LightType.Global);
        globale.intensity = 0.6f;
        globale.color = new Color(0.8f, 0.86f, 1f);
        EditorUtility.SetDirty(globale);

        var telecamera = Camera.main;
        telecamera.clearFlags = CameraClearFlags.SolidColor;
        telecamera.backgroundColor = new Color32(0x14, 0x14, 0x1F, 0xFF);
        Imposta(telecamera.GetComponent<TelecameraSegue>(),
            ("limiti", Rect.MinMaxRect(RitornoInizio - 2, Prigioni - 6, UscitaFine + 2, PozzoCima + 9)));
        EditorUtility.SetDirty(telecamera);

        // Si entra dal corridoio del ponte. La capriola si è già trovata nei giardini:
        // serve qui solo per provare la scena da sola, dai giardini arrivano le abilità vere.
        var cavaliere = Object.FindAnyObjectByType<AbilitaCavaliere>();
        cavaliere.transform.position = new Vector3(IngressoInizio + 2f, 0f);
        cavaliere.Sblocca(Abilita.Capriola);
        EditorUtility.SetDirty(cavaliere);
    }

    internal static void TorciaMuro(Transform padre, Vector2 posizione, int ordine = -50, float intensita = 1.6f, float raggio = 7.5f)
    {
        var fiamma = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Prova_Torcia.png")
            .OfType<Sprite>().OrderBy(sprite => sprite.name).ToArray();
        var torcia = Segno("Torcia", padre, posizione).gameObject;
        var disegno = torcia.AddComponent<SpriteRenderer>();
        disegno.sprite = fiamma[0];
        disegno.sortingOrder = ordine;
        var luce = Luce("Luce", torcia.transform, posizione + Vector2.up * 0.5f, new Color(1f, 0.7f, 0.4f), intensita, raggio);

        var componente = torcia.AddComponent<Torcia>();
        Imposta(componente, ("luce", luce));
        ImpostaElenco(componente, "fiamma", fiamma);
    }

    static Light2D Luce(string nome, Transform padre, Vector2 posizione, Color colore, float intensita, float raggio)
    {
        var luce = Segno(nome, padre, posizione).gameObject.AddComponent<Light2D>();
        luce.lightType = Light2D.LightType.Point;
        luce.color = colore;
        luce.intensity = intensita;
        luce.pointLightInnerRadius = 0.5f;
        luce.pointLightOuterRadius = raggio;
        return luce;
    }

    static GameObject Immagine(string nome, string sprite, Transform padre, Vector2 posizione, int ordine)
    {
        var oggetto = Segno(nome, padre, posizione).gameObject;
        var disegno = oggetto.AddComponent<SpriteRenderer>();
        disegno.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/" + sprite + ".png");
        disegno.sortingOrder = ordine;
        return oggetto;
    }
}
