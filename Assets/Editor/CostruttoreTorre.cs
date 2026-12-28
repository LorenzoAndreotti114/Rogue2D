using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static CostruttoreAreaProva;
using static CostruttoreGiardini;
using static CostruttoreCastello;

/// <summary>
/// Ricostruisce la torre grezza nella scena Torre: menu Rogue2D > Ricostruisci torre.
/// Misure in blocchi da 1 unità, come nelle altre aree. Ciò che si aggiunge a mano dentro "Torre" va perso.
/// Si sale quasi sempre in verticale: camminamento, scala crollata, campanile, stanzetta prima del re.
/// Ogni piano è chiuso da un solaio con un'apertura, altrimenti col salto a muro si scalerebbe la torre d'un fiato.
/// Chi cade torna a un piano più basso, senza danni. L'arena del re non c'è ancora.
/// </summary>
public static class CostruttoreTorre
{
    const string NomeScena = "Torre";
    const int LivelloTerreno = 6;

    const int Inizio = -20, Partenza = -14, SoffittoInvisibile = 10;
    // Interno della torre; i muri sono spessi 4. Il portone è un passaggio basso: 2 unità, solo con la capriola.
    const int MuroSinistro = 40, Sinistra = 44, Destra = 68, MuroDestro = 72, Cima = 70;
    // Pavimenti dei piani; il solaio sotto ognuno è spesso 1.
    const int Pianerottolo = 11, Vuoto = 22, Campanile = 33, Stanzetta = 58, SoffittoStanzetta = 64;
    // Vuoto a metà della scala: il salto semplice copre poco meno di 5 unità, il doppio quasi 7.
    const int VuotoInizio = 54, VuotoFine = 59;
    // Sala dei due gargoyle, a sinistra della torre.
    const int SalaInizio = 14, SalaSoffitto = 33;

    [MenuItem("Rogue2D/Ricostruisci torre")]
    public static void Ricostruisci()
    {
        if (SceneManager.GetActiveScene().name != NomeScena)
        {
            Debug.LogError($"Apri prima la scena {NomeScena}.");
            return;
        }

        var vecchia = GameObject.Find(NomeScena);
        if (vecchia != null)
            Object.DestroyImmediate(vecchia);

        Svuota();
        DisegnaTerreno();

        var radice = new GameObject(NomeScena).transform;
        var terreno = CreaTerreno(radice);
        CopiaDavanti(terreno, MuroSinistro, Sinistra);
        Ambiente(radice);
        Camminamento(Figlio("1_Camminamento", radice));
        ScalaCrollata(Figlio("2_ScalaCrollata", radice));
        TerzaStanza(Figlio("3_Campanile", radice));
        PrimaDelRe(Figlio("4_Stanzetta", radice));

        EditorSceneManager.MarkSceneDirty(radice.gameObject.scene);
    }

    static void DisegnaTerreno()
    {
        Riempi(Inizio, MuroDestro, -16, 0);
        Riempi(Inizio, Partenza, 0, SoffittoInvisibile);
        Riempi(14, 17, 4, 5);                       // mensola del primo gargoyle

        // La torre è tutta piena e si scava.
        Riempi(MuroSinistro, MuroDestro, 0, Cima);
        Riempi(SalaInizio - 4, MuroSinistro, Vuoto - 4, SalaSoffitto + 4);
        Scava(MuroSinistro, Sinistra, 0, 2);

        // 2. Scala crollata: apertura a destra, poi a sinistra, poi di nuovo a destra oltre il vuoto.
        Scava(Sinistra, Destra, 0, Pianerottolo - 1);
        Scava(Destra - 4, Destra, Pianerottolo - 1, Pianerottolo);
        Riempi(60, Destra, 0, 2);
        Riempi(64, Destra, 2, 4);
        Riempi(52, 56, 0, 2);
        Riempi(Sinistra, 50, 3, 4);                 // sporgenza del balestriere

        Scava(Sinistra, Destra, Pianerottolo, Vuoto - 1);
        Scava(Sinistra, Sinistra + 3, Vuoto - 1, Vuoto);

        Scava(Sinistra, Destra, Vuoto, Campanile - 1);
        Scava(VuotoInizio, VuotoFine, Vuoto - 1, Vuoto);
        Scava(Destra - 4, Destra, Campanile - 1, Campanile);

        Scava(MuroSinistro, Sinistra, Vuoto, Vuoto + 6);       // alta: ci si entra saltando
        Scava(SalaInizio, MuroSinistro, Vuoto, SalaSoffitto);
        Riempi(18, 21, 28, 29);
        Riempi(33, 36, 28, 29);
        Riempi(25, 28, Vuoto, Vuoto + 2);           // piedistallo del doppio salto

        // 3. Campanile: piattaforme a 4 unità l'una dall'altra, solo col doppio salto.
        Scava(Sinistra, Destra, Campanile, Stanzetta - 1);
        Riempi(50, 55, 36, 37);
        Riempi(57, 62, 40, 41);
        Riempi(Sinistra, 47, 40, 41);
        Riempi(45, 56, 44, 45);
        Riempi(63, Destra, 44, 45);                   // balestriere: ci si sale dalla piattaforma sotto
        Riempi(56, 61, 48, 49);
        Riempi(48, 53, 52, 53);
        Riempi(65, Destra, 52, 53);
        Riempi(58, 62, 53, 54);
        Scava(52, 58, Stanzetta - 1, Stanzetta);     // larga: sotto si deve poter saltare senza battere la testa

        Scava(Sinistra, Destra, Stanzetta, SoffittoStanzetta);
    }

    static void Ambiente(Transform padre)
    {
        // Notte: fuori la luna, dentro le torce.
        var globale = Object.FindObjectsByType<Light2D>().First(luce => luce.lightType == Light2D.LightType.Global);
        globale.intensity = 0.8f;
        globale.color = new Color(0.72f, 0.82f, 1f);
        EditorUtility.SetDirty(globale);

        var telecamera = Camera.main;
        telecamera.clearFlags = CameraClearFlags.SolidColor;
        telecamera.backgroundColor = new Color32(0x16, 0x1C, 0x38, 0xFF);
        Imposta(telecamera.GetComponent<TelecameraSegue>(), ("limiti", Rect.MinMaxRect(Inizio, -6f, MuroDestro, Cima)));
        EditorUtility.SetDirty(telecamera);

        // Le abilità servono per cominciare da qui; arrivando dal castello ci sono già.
        var cavaliere = Object.FindAnyObjectByType<AbilitaCavaliere>();
        cavaliere.transform.position = new Vector3(-10f, 0f);
        cavaliere.Sblocca(Abilita.Capriola);
        cavaliere.Sblocca(Abilita.SaltoMuro);
        EditorUtility.SetDirty(cavaliere);

        Parete(padre, Rect.MinMaxRect(MuroSinistro, 0f, Destra, SoffittoStanzetta));
        Parete(padre, Rect.MinMaxRect(SalaInizio, Vuoto, MuroSinistro, SalaSoffitto));

        // Soffitto invisibile: da fuori non si scala la torre.
        var limite = Segno("LimiteAlto", padre, new Vector2((Inizio + MuroSinistro) * 0.5f, SoffittoInvisibile + 4f)).gameObject;
        limite.layer = LivelloTerreno;
        limite.AddComponent<BoxCollider2D>().size = new Vector2(MuroSinistro - Inizio, 8f);
    }

    static void Parete(Transform padre, Rect area)
    {
        var disegno = Immagine("Parete", "Prova_PareteCastello", padre, area.center, -60).GetComponent<SpriteRenderer>();
        disegno.drawMode = SpriteDrawMode.Tiled;
        disegno.size = area.size;
        disegno.color = new Color(0.9f, 0.95f, 1f);
    }

    // Un gargoyle da solo per impararlo, una guardia, poi la gabbia del companion davanti al portone.
    static void Camminamento(Transform padre)
    {
        CreaBraciere(padre, -3f, "La torre");
        Fermata(padre, "Montacarichi_Base", new Vector2(3f, 0f), false, false);
        Nemico("Gargoyle", padre, 15.5f, 5f);
        Nemico("Guardia", padre, 26f, 0f);

        CreaGabbia(padre, new Vector2(35f, 0f));
        ZonaSuggerimento(padre, 32f, 38f, "J", "Rompi la gabbia", Suggerimento.Condizione.GabbiaChiusa, 0f, 9f);
        ZonaSuggerimento(padre, 38f, Sinistra, "K", "Passa sotto rotolando", Suggerimento.Condizione.ConCapriola, 0f, 3f);

        Luce("Luna", padre, new Vector2(8f, 9f), new Color(0.6f, 0.75f, 1f), 0.5f, 16f);
        TorciaMuro(padre, new Vector2(31f, 3f));
    }

    static void ScalaCrollata(Transform padre)
    {
        TorciaMuro(padre, new Vector2(47f, 6f));
        TorciaMuro(padre, new Vector2(59f, 5f));
        Nemico("Balestriere", padre, 46.5f, 4f, false);

        TorciaMuro(padre, new Vector2(51f, 15f));
        TorciaMuro(padre, new Vector2(62f, 15f));
        Nemico("ArmaturaVuota", padre, 55f, Pianerottolo, false);

        TorciaMuro(padre, new Vector2(50f, 26f));
        TorciaMuro(padre, new Vector2(64f, 26f));

        // Sala dei gargoyle: il medaglione compare quando sono battuti tutti e due.
        var nemici = Figlio("Gargoyle", padre);
        Nemico("Gargoyle", nemici, 19.5f, 29f, false);
        Nemico("Gargoyle", nemici, 34.5f, 29f);
        TorciaMuro(padre, new Vector2(23f, 26f));
        TorciaMuro(padre, new Vector2(30f, 26f));
        var posto = new Vector2(26.5f, Vuoto + 3.25f);
        var oggetto = Immagine("OggettoDoppioSalto", "Castello_Medaglione", padre, posto, 1);
        oggetto.GetComponent<SpriteRenderer>().color = new Color(0.7f, 0.85f, 1f);
        Imposta(oggetto.AddComponent<OggettoAbilita>(), ("abilita", (int)Abilita.DoppioSalto));
        Luce("Luce", oggetto.transform, posto, new Color(0.6f, 0.8f, 1f), 0.8f, 3.5f);
        oggetto.SetActive(false);
        Imposta(padre.gameObject.AddComponent<PremioNemici>(), ("nemici", nemici), ("premio", oggetto));

        ZonaSuggerimento(padre, 22f, VuotoInizio, "Spazio Spazio", "Salta di nuovo in aria",
            Suggerimento.Condizione.ConDoppioSalto, Vuoto, Campanile - 1);
    }

    static void TerzaStanza(Transform padre)
    {
        Immagine("Campana", "Prova_Campana", padre, new Vector2(55f, 51f), -20).transform.localScale = Vector3.one * 2f;
        TorciaMuro(padre, new Vector2(48f, 36f));
        TorciaMuro(padre, new Vector2(65f, 38f));
        TorciaMuro(padre, new Vector2(47f, 48f));
        TorciaMuro(padre, new Vector2(65f, 48f));
        TorciaMuro(padre, new Vector2(46f, 55f));

        Nemico("Gargoyle", padre, 45.5f, 41f, false);
        // Si arriva da destra: guarda da quella parte, e il balestriere tira da oltre il vuoto.
        Nemico("GuardiaScudo", padre, 50f, 45f, false);
        Nemico("Balestriere", padre, 66f, 45f);
        Nemico("Gargoyle", padre, 66.5f, 53f);
    }

    static void PrimaDelRe(Transform padre)
    {
        TorciaMuro(padre, new Vector2(52f, 61f));
        TorciaMuro(padre, new Vector2(61f, 61f));
        Fermata(padre, "Montacarichi_Cima", new Vector2(48f, Stanzetta), true, false);
        // Chiusa: l'arena del re verrà dopo.
        Immagine("PortaRe", "Prova_PortaRe", padre, new Vector2(66f, Stanzetta + 2.5f), -10);
    }

    static void CreaGabbia(Transform padre, Vector2 posizione)
    {
        var gabbia = Segno("Gabbia", padre, posizione).gameObject;
        var prigioniero = Segno("Prigioniero", gabbia.transform, posizione).gameObject;
        prigioniero.AddComponent<SpriteRenderer>().sortingOrder = -2;
        prigioniero.GetComponent<SpriteRenderer>().flipX = true;        // guarda da dove arriva il cavaliere
        prigioniero.GetComponent<SpriteRenderer>().sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Companion_Idle.png")
            .OfType<Sprite>().First(sprite => sprite.name == "Companion_Idle_0");
        prigioniero.AddComponent<Animator>().runtimeAnimatorController =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Companion.controller");

        var centro = posizione + Vector2.up * 2f;
        var sbarre = Immagine("Sbarre", "Prova_Gabbia", gabbia.transform, centro, -1).GetComponent<SpriteRenderer>();
        var rotta = Immagine("Rotta", "Prova_GabbiaRotta", gabbia.transform, centro, -3).GetComponent<SpriteRenderer>();
        rotta.enabled = false;
        var bersaglio = gabbia.AddComponent<BoxCollider2D>();
        bersaglio.isTrigger = true;
        bersaglio.offset = new Vector2(0f, 2f);
        bersaglio.size = new Vector2(3.5f, 4f);
        Imposta(gabbia.AddComponent<Gabbia>(), ("sbarre", sbarre), ("rotta", rotta), ("prigioniero", prigioniero));
    }

    /// <summary>Fermata del montacarichi con la leva. Il cavaliere arriva dove sta l'oggetto.</summary>
    internal static void Fermata(Transform padre, string nome, Vector2 posizione, bool sblocca, bool nascosta)
    {
        var fermata = Segno(nome, padre, posizione).gameObject;
        Immagine("Piattaforma", "Prova_Montacarichi", fermata.transform, posizione + Vector2.up * 2.375f, -12);
        var posto = posizione + Vector2.right * 2.5f;
        Immagine("Base", "Giardini_LevaBase", fermata.transform, posto - Vector2.up * 0.0625f, -2);
        var manico = Immagine("Manico", "Giardini_LevaManico", fermata.transform, posto + Vector2.up * 0.25f, -3).transform;
        manico.localRotation = Quaternion.Euler(0f, 0f, 35f);

        var bersaglio = fermata.AddComponent<BoxCollider2D>();
        bersaglio.isTrigger = true;
        bersaglio.offset = new Vector2(2.5f, 1.25f);
        bersaglio.size = new Vector2(2f, 2.5f);
        var montacarichi = fermata.AddComponent<Montacarichi>();
        var dati = new SerializedObject(montacarichi);
        dati.FindProperty("sblocca").boolValue = sblocca;
        dati.FindProperty("nascosta").boolValue = nascosta;
        dati.FindProperty("manico").objectReferenceValue = manico;
        dati.ApplyModifiedPropertiesWithoutUndo();

        float x = posizione.x, y = posizione.y;
        if (sblocca)
            ZonaSuggerimento(padre, x - 2f, x + 5f, "J", "Sblocca il montacarichi",
                Suggerimento.Condizione.MontacarichiBloccato, y, y + 4f);
        ZonaSuggerimento(padre, x - 2f, x + 5f, "J", "Usa il montacarichi",
            Suggerimento.Condizione.MontacarichiPronto, y, y + 4f);
    }

    /// <summary>In fondo all'uscita del castello: camminando nel buio si arriva alla torre.</summary>
    internal static void PassaggioDalCastello(Transform padre, Vector2 posizione)
    {
        var uscita = Segno("PassaggioTorre", padre, posizione).gameObject;
        Imposta(uscita.AddComponent<PassaggioArea>(), ("scena", NomeScena), ("nomeZona", "La torre"),
            ("area", new Rect(0f, 0f, 2.5f, 6f)), ("centro", 1.2f));
    }

    static void Nemico(string nome, Transform padre, float x, float quota, bool versoSinistra = true)
    {
        var nemico = Guardia(nome, padre, x);
        nemico.transform.position = new Vector3(x, quota);
        nemico.GetComponent<SpriteRenderer>().flipX = versoSinistra;
    }

    // ---------- Una volta sola: immagini, prefab e scena

    [MenuItem("Rogue2D/Prepara prefab della torre")]
    public static void PreparaPrefab()
    {
        foreach (string nome in new[] { "Gargoyle_Statua", "Gargoyle_Sveglia", "Gargoyle_AliAperte", "Gargoyle_AliBasse",
            "Gargoyle_Picchiata", "Gargoyle_ATerra", "Gabbia", "GabbiaRotta", "Montacarichi", "Campana", "PortaRe" })
            ImpostaImmagine($"Assets/Sprites/Prova_{nome}.png", nome.StartsWith("Gargoyle"));
        ImpostaImmagine("Assets/Resources/BarraCompanion_Faccia.png", false);

        // Il gargoyle parte dal balestriere, che ha già sangue, corpo e contatto.
        var modello = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Balestriere.prefab");
        var gargoyle = Object.Instantiate(modello);
        Object.DestroyImmediate(gargoyle.GetComponent<Balestriere>());
        gargoyle.name = "Gargoyle";
        gargoyle.GetComponent<Animator>().runtimeAnimatorController = null;
        gargoyle.GetComponent<SpriteRenderer>().sprite = Posa("Statua");
        var corpo = gargoyle.GetComponent<BoxCollider2D>();
        corpo.offset = new Vector2(0f, 1.1f);
        corpo.size = new Vector2(1.4f, 1.9f);
        var mente = gargoyle.AddComponent<Gargoyle>();
        Imposta(mente, ("sangue", gargoyle.GetComponentInChildren<SchizziSangue>()), ("vista", 7f), ("udito", 7f),
            ("altezzaVista", 9f), ("memoria", 3f), ("statua", Posa("Statua")), ("sveglia", Posa("Sveglia")),
            ("aliAperte", Posa("AliAperte")), ("aliBasse", Posa("AliBasse")), ("picchiata", Posa("Picchiata")), ("aTerra", Posa("ATerra")));
        PrefabUtility.SaveAsPrefabAsset(gargoyle, "Assets/Prefabs/Gargoyle.prefab");
        Object.DestroyImmediate(gargoyle);

        var companion = new GameObject("Companion");
        var disegno = companion.AddComponent<SpriteRenderer>();
        disegno.sortingOrder = -1;          // dietro al cavaliere
        disegno.sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Companion_Idle.png").OfType<Sprite>()
            .First(sprite => sprite.name == "Companion_Idle_0");
        disegno.sharedMaterial = modello.GetComponent<SpriteRenderer>().sharedMaterial;
        companion.AddComponent<Animator>().runtimeAnimatorController =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Companion.controller");
        companion.AddComponent<Companion>();
        PrefabUtility.SaveAsPrefabAsset(companion, "Assets/Resources/Companion.prefab");
        Object.DestroyImmediate(companion);

        static Sprite Posa(string nome) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/Prova_Gargoyle_{nome}.png");
    }

    static void ImpostaImmagine(string percorso, bool piediInBasso)
    {
        var importatore = (TextureImporter)AssetImporter.GetAtPath(percorso);
        importatore.textureType = TextureImporterType.Sprite;
        importatore.spriteImportMode = SpriteImportMode.Single;
        importatore.spritePixelsPerUnit = 16f;
        importatore.filterMode = FilterMode.Point;
        importatore.textureCompression = TextureImporterCompression.Uncompressed;
        importatore.mipmapEnabled = false;
        var impostazioni = new TextureImporterSettings();
        importatore.ReadTextureSettings(impostazioni);
        impostazioni.spriteMeshType = SpriteMeshType.FullRect;
        impostazioni.spriteAlignment = (int)(piediInBasso ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
        importatore.SetTextureSettings(impostazioni);
        importatore.SaveAndReimport();
    }
}
