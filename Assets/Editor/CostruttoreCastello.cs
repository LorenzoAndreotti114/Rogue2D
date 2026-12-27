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
/// Qui il terreno è tutto pieno e le stanze si scavano. Si arriva con la capriola; il salto a muro si trova
/// alla fine della sala d'armi e serve per uscirne e per risalire il pozzo.
/// </summary>
public static class CostruttoreCastello
{
    const string NomeScena = "Castello";

    const int Inizio = -26, Fine = 136, Fondo = -12, Cima = 39;

    // 1. Atrio, con il corridoio da cui si arriva dai giardini.
    const int IngressoInizio = -12, AtrioInizio = -6, AtrioFine = 44, SoffittoSale = 11;
    // Passaggio basso: 2 unità di altezza, ci si passa solo con la capriola.
    const int PassaggioFine = 48;
    // 2. Sala d'armi: finisce contro una parete che si risale solo col salto a muro.
    const int SalaFine = 92, CorridoioQuota = 6;
    // 3. Pozzo, largo 4 unità: saltando da una parete all'altra si guadagnano circa 2,5 unità.
    const int PozzoInizio = 100, PozzoFine = 104, PozzoFondo = 2, PozzoCima = 28;
    const int UscitaFine = 126;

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
        CopiaDavanti(CreaTerreno(radice), AtrioFine, PassaggioFine);
        Ambiente(radice);
        Atrio(Figlio("1_Atrio", radice));
        SalaArmi(Figlio("2_SalaArmi", radice));
        Pozzo(Figlio("3_Pozzo", radice));
        Suggerimenti(Figlio("Suggerimenti", radice));

        EditorSceneManager.MarkSceneDirty(radice.gameObject.scene);
    }

    static void Suggerimenti(Transform padre)
    {
        ZonaSuggerimento(padre, 85f, PozzoFine, "A D Spazio", "Spingi contro il muro in aria, poi salta",
            Suggerimento.Condizione.ConSaltoMuro);
    }

    static void DisegnaTerreno()
    {
        Riempi(Inizio, Fine, Fondo, Cima);

        // 1. Atrio: sporgenza del segreto (serve il doppio salto), poi due gradoni con gli spuntoni in mezzo.
        Scava(IngressoInizio, AtrioInizio, 0, 4);
        Scava(AtrioInizio, AtrioFine, 0, SoffittoSale);
        Riempi(AtrioInizio, -1, 4, 5);
        Riempi(18, 20, 0, 1);
        Riempi(20, 24, 0, 2);
        Riempi(27, 31, 0, 2);               // tra i gradoni 3 unità di spuntoni, da cui si risale saltando
        Scava(AtrioFine, PassaggioFine, 0, 2);

        // 2. Sala d'armi: spuntoni larghi con una piattaforma in mezzo, poi piano fino al piedistallo.
        Scava(PassaggioFine, SalaFine, 0, SoffittoSale);
        Scava(54, 61, -2, 0);
        Riempi(56, 59, 1, 2);
        Riempi(86, 89, 0, 2);               // piedistallo del salto a muro

        // 3. Corridoio in quota, pozzo con due sporgenze per riposare e uscita verso la torre.
        Scava(SalaFine, PozzoInizio, CorridoioQuota, CorridoioQuota + 4);
        Scava(PozzoInizio, PozzoFine, PozzoFondo, PozzoCima + 6);
        Riempi(PozzoFine - 1, PozzoFine, 15, 16);
        Riempi(PozzoInizio, PozzoInizio + 1, 22, 23);
        Scava(PozzoFine, UscitaFine, PozzoCima, PozzoCima + 6);
    }

    static void Atrio(Transform padre)
    {
        // Ultima luce del tramonto che entra dal ponte.
        Luce("LuceIngresso", padre, new Vector2(-11f, 2.5f), new Color(1f, 0.62f, 0.35f), 1.1f, 9f);
        Segno("PostoSegreto", padre, new Vector2(-4f, 5f));

        Guardia("Guardia", padre, 14f);
        Spuntoni(padre, 24, 27, 0);
        Guardia("Guardia", padre, 37f);

        foreach (float x in new[] { 4f, 13f, 22f, 29f, 38f })
            TorciaMuro(padre, new Vector2(x, 5f));
    }

    static void SalaArmi(Transform padre)
    {
        Spuntoni(padre, 54, 61, -2);
        Guardia("Guardia", padre, 68f);
        // Si supera rotolandole alle spalle; non serve sconfiggerla per prendere l'abilità.
        Guardia("GuardiaScudo", padre, 80f);

        // Provvisorio: è il medaglione della capriola con un altro colore.
        var salto = Immagine("OggettoSaltoMuro", "Giardini_Medaglione", padre, new Vector2(87.5f, 3.25f), 1);
        salto.GetComponent<SpriteRenderer>().color = new Color(0.6f, 1f, 0.75f);
        Imposta(salto.AddComponent<OggettoAbilita>(), ("abilita", (int)Abilita.SaltoMuro));
        Luce("LuceOggetto", padre, new Vector2(87.5f, 3.25f), new Color(0.6f, 1f, 0.75f), 0.8f, 3.5f);

        foreach (float x in new[] { 51f, 57.5f, 66f, 74f, 83f })
            TorciaMuro(padre, new Vector2(x, 5f));
    }

    static void Pozzo(Transform padre)
    {
        TorciaMuro(padre, new Vector2(96f, 8f));
        // Nel pozzo le torce segnano la strada verso l'alto.
        foreach (float y in new[] { 5f, 12f, 19f, 26f })
            TorciaMuro(padre, new Vector2((PozzoInizio + PozzoFine) * 0.5f, y));

        Guardia("Guardia", padre, 117f).transform.position = new Vector3(117f, PozzoCima);
        TorciaMuro(padre, new Vector2(110f, PozzoCima + 3.5f));
        TorciaMuro(padre, new Vector2(120f, PozzoCima + 3.5f));
        // Chiaro di luna: dietro la parete comincia la torre.
        Luce("LuceTorre", padre, new Vector2(UscitaFine, PozzoCima + 3f), new Color(0.55f, 0.7f, 1f), 0.9f, 7f);
        Segno("PostoTorre", padre, new Vector2(UscitaFine - 1f, PozzoCima));
    }

    static void Ambiente(Transform padre)
    {
        var area = new Rect(IngressoInizio - 2, Fondo, Fine - IngressoInizio, Cima - Fondo);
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
            ("limiti", new Rect(IngressoInizio - 2, -6f, UscitaFine + 4 - IngressoInizio, 43f)));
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

        var dati = new SerializedObject(torcia.AddComponent<Torcia>());
        var elenco = dati.FindProperty("fiamma");
        elenco.arraySize = fiamma.Length;
        for (int i = 0; i < fiamma.Length; i++)
            elenco.GetArrayElementAtIndex(i).objectReferenceValue = fiamma[i];
        dati.FindProperty("luce").objectReferenceValue = luce;
        dati.ApplyModifiedPropertiesWithoutUndo();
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
