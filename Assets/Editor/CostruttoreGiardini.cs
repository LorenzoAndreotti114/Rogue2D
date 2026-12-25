using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using static CostruttoreAreaProva;

/// <summary>
/// Ricostruisce i giardini grezzi nella scena Giardini: menu Rogue2D > Ricostruisci giardini.
/// Misure in blocchi da 1 unità, come nell'area di prova. Ciò che si aggiunge a mano dentro "Giardini" va perso.
/// Con il solo salto (3 unità in alto, quasi 4 in lungo) si deve arrivare fino alla capriola.
/// </summary>
public static class CostruttoreGiardini
{
    const string NomeScena = "Giardini";
    const string Segnaposto = "Assets/Sprites/Prova_Blocco.png";
    const int LivelloTerreno = 6;

    // Passaggio basso: 2 unità di altezza, ci si passa solo con la capriola.
    const int PassaggioInizio = 86, PassaggioFine = 90;
    // Secondo passaggio basso, sotto una siepe.
    const int ArcoInizio = 114, ArcoFine = 118;
    // Fossato davanti al castello, largo quanto il ponte.
    const int FossatoInizio = 155, FossatoFine = 165, FossatoFondo = -4;

    static readonly Color Siepe = new Color(0.25f, 0.5f, 0.25f);
    static readonly Color Acqua = new Color(0.25f, 0.5f, 0.8f, 0.55f);
    static readonly Color Pietra = new Color(0.6f, 0.62f, 0.68f);
    static readonly Color PietraScura = new Color(0.36f, 0.37f, 0.41f);
    static readonly Color Legno = new Color(0.55f, 0.36f, 0.2f);
    static readonly Color Oro = new Color(1f, 0.82f, 0.25f);

    [MenuItem("Rogue2D/Ricostruisci giardini")]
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
        CreaSegnaposto();

        Svuota();
        DisegnaTerreno();

        var radice = new GameObject(NomeScena).transform;
        CopiaDavanti(CreaTerreno(radice));
        Ingresso(Figlio("1_Ingresso", radice));
        Cortile(Figlio("2_Cortile", radice));
        Viale(Figlio("3_Viale", radice));
        Ponte(Figlio("4_Ponte", radice));

        EditorSceneManager.MarkSceneDirty(radice.gameObject.scene);
    }

    static void DisegnaTerreno()
    {
        Riempi(-26, 185, -16, 0);           // suolo
        Riempi(-26, -14, 0, 24);            // muro iniziale

        // 1. Ingresso: sporgenza del segreto (serve più del salto semplice) e due gradini.
        Riempi(-14, -7, 3, 5);
        Riempi(9, 12, 0, 1);
        Riempi(12, 16, 0, 2);

        // 2. Cortile: fossa da saltare, poi rovi larghi da superare passando sulla piattaforma.
        Scava(38, 41, -2, 0);
        Riempi(54, 57, 0, 2);
        Riempi(58, 66, 3, 4);
        Scava(59, 65, -2, 0);
        Riempi(77, 81, 0, 2);               // piedistallo della capriola: ferma anche la guardia
        Riempi(PassaggioInizio, PassaggioFine, 2, 24);

        // 3. Viale piano: siepi e guardia si mettono in Viale().

        // 4. Fossato con un gradino per risalire, poi il castello con l'ingresso aperto.
        Scava(FossatoInizio, FossatoFine, FossatoFondo, 0);
        Riempi(FossatoInizio, FossatoInizio + 2, FossatoFondo, -2);
        Riempi(FossatoFine, 185, 5, 24);
        Riempi(175, 185, 0, 24);
    }

    static void Ingresso(Transform padre)
    {
        SiepeSolida(padre, new Rect(20f, 0f, 2f, 2f), 0);

        Guardia("Guardia", padre, 29f);
        Segno("PostoSegreto", padre, new Vector2(-11f, 5f));
    }

    static void Cortile(Transform padre)
    {
        Spuntoni(padre, 38, 41, -2);
        Guardia("Guardia", padre, 47f);
        Spuntoni(padre, 59, 65, -2);

        // Fontana: solo sfondo.
        var fontana = Figlio("Fontana", padre);
        Blocco("Vasca", fontana, new Rect(69f, 0f, 6f, 1f), PietraScura, -2);
        Blocco("Colonna", fontana, new Rect(71.5f, 1f, 1f, 2.5f), PietraScura, -2);
        Blocco("Getto", fontana, new Rect(71.75f, 3.5f, 0.5f, 1f), Acqua, -2);
        Guardia("Guardia", padre, 71f);

        var capriola = Blocco("OggettoCapriola", padre, new Rect(78.5f, 2.75f, 1f, 1f), Oro, 1);
        Imposta(capriola.AddComponent<OggettoAbilita>(), ("abilita", (int)Abilita.Capriola));
    }

    // Respiro dopo il sottopassaggio: tratto tranquillo, una guardia, la siepe da passare rotolando e uno spiazzo.
    static void Viale(Transform padre)
    {
        Segno("PostoScorciatoia", padre, new Vector2(94f, 0f));
        Guardia("Guardia", padre, 105f);
        // Troppo alta per scavalcarla; sta davanti al cavaliere come il soffitto del primo passaggio.
        SiepeSolida(padre, new Rect(ArcoInizio, 2f, ArcoFine - ArcoInizio, 5f), 5);
    }

    // Ostacolo vero: blocca come il terreno.
    static void SiepeSolida(Transform padre, Rect area, int ordine)
    {
        var siepe = Blocco("Siepe", padre, area, Siepe, ordine);
        siepe.layer = LivelloTerreno;
        siepe.AddComponent<BoxCollider2D>().size = area.size;
    }

    static void Ponte(Transform padre)
    {
        var guardiano = Guardia("GuardiaScudo", padre, 142f).GetComponent<GuardiaScudo>();

        Blocco("Acqua", padre, new Rect(FossatoInizio + 2, FossatoFondo, FossatoFine - FossatoInizio - 2, 1.5f), Acqua, 3);

        // Cerniera sul bordo del castello; il ponte abbassato va verso sinistra.
        const float lunghezza = FossatoFine - FossatoInizio, spessore = 0.5f;
        var cerniera = Figlio("PonteLevatoio", padre);
        cerniera.position = new Vector3(FossatoFine, 0f);
        cerniera.gameObject.layer = LivelloTerreno;
        Blocco("Assi", cerniera, new Rect(FossatoInizio, -spessore, lunghezza, spessore), Legno, 2);
        var piano = cerniera.gameObject.AddComponent<BoxCollider2D>();
        piano.offset = new Vector2(-lunghezza, -spessore) * 0.5f;
        piano.size = new Vector2(lunghezza, spessore);
        piano.enabled = false;

        var barriera = Segno("Sbarramento", padre, new Vector2(FossatoInizio + 0.25f, 6f));
        barriera.gameObject.layer = LivelloTerreno;
        var sbarramento = barriera.gameObject.AddComponent<BoxCollider2D>();
        sbarramento.size = new Vector2(0.5f, 12f);
        sbarramento.enabled = false;

        var ponte = cerniera.gameObject.AddComponent<PonteLevatoio>();
        Imposta(ponte, ("piano", piano), ("sbarramento", sbarramento));
        // Alzato anche nell'editor, come all'inizio della partita.
        cerniera.rotation = Quaternion.Euler(0f, 0f, -90f);

        var leva = Segno("Leva", padre, new Vector2(150f, 0f));
        Blocco("Base", leva, new Rect(149.5f, 0f, 1f, 0.4f), Pietra, 0);
        var manico = Segno("Manico", leva, new Vector2(150f, 0.3f));
        Blocco("Asta", manico, new Rect(149.875f, 0.3f, 0.25f, 1.6f), Oro, -1);
        manico.localRotation = Quaternion.Euler(0f, 0f, 35f);
        var bersaglio = leva.gameObject.AddComponent<BoxCollider2D>();
        bersaglio.isTrigger = true;
        bersaglio.offset = new Vector2(0f, 1f);
        bersaglio.size = new Vector2(1.6f, 2f);
        Imposta(leva.gameObject.AddComponent<Leva>(), ("guardiano", guardiano), ("ponte", ponte), ("manico", manico));
    }

    // Il soffitto del passaggio va disegnato davanti: a metà capriola le gambe sono più alte del passaggio.
    static void CopiaDavanti(Tilemap terreno)
    {
        var oggetto = new GameObject("Davanti", typeof(Tilemap), typeof(TilemapRenderer));
        oggetto.transform.SetParent(terreno.transform.parent, false);
        oggetto.transform.localPosition = terreno.transform.localPosition;
        oggetto.GetComponent<TilemapRenderer>().sortingOrder = 5;
        var davanti = oggetto.GetComponent<Tilemap>();
        for (int x = PassaggioInizio; x <= PassaggioFine; x++)
            for (int y = 2; y <= 6; y++)
                davanti.SetTile(new Vector3Int(x, y, 0), terreno.GetTile(new Vector3Int(x, y, 0)));
    }

    // Rettangolo colorato in coordinate mondo; l'oggetto sta al centro.
    static GameObject Blocco(string nome, Transform padre, Rect area, Color colore, int ordine)
    {
        var oggetto = Segno(nome, padre, area.center).gameObject;
        var disegno = oggetto.AddComponent<SpriteRenderer>();
        disegno.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Segnaposto);
        disegno.drawMode = SpriteDrawMode.Tiled;
        disegno.size = area.size;
        disegno.color = colore;
        disegno.sortingOrder = ordine;
        return oggetto;
    }

    static Transform Segno(string nome, Transform padre, Vector2 posizione)
    {
        var segno = Figlio(nome, padre);
        segno.position = posizione;
        return segno;
    }

    static void Imposta(Component componente, params (string nome, object valore)[] campi)
    {
        var dati = new SerializedObject(componente);
        foreach (var (nome, valore) in campi)
        {
            SerializedProperty campo = dati.FindProperty(nome);
            if (valore is Object riferimento)
                campo.objectReferenceValue = riferimento;
            else
                campo.enumValueIndex = (int)valore;
        }
        dati.ApplyModifiedPropertiesWithoutUndo();
    }

    // Quadratino chiaro col bordo più scuro, da colorare: sparirà con la grafica vera.
    static void CreaSegnaposto()
    {
        if (File.Exists(Segnaposto))
            return;
        const int lato = 16;
        var immagine = new Texture2D(lato, lato, TextureFormat.RGBA32, false);
        for (int x = 0; x < lato; x++)
            for (int y = 0; y < lato; y++)
                immagine.SetPixel(x, y, x == 0 || y == 0 ? new Color(0.75f, 0.75f, 0.75f) : Color.white);
        File.WriteAllBytes(Segnaposto, immagine.EncodeToPNG());
        Object.DestroyImmediate(immagine);
        AssetDatabase.ImportAsset(Segnaposto);

        var importatore = (TextureImporter)AssetImporter.GetAtPath(Segnaposto);
        importatore.textureType = TextureImporterType.Sprite;
        importatore.spritePixelsPerUnit = lato;
        importatore.filterMode = FilterMode.Point;
        importatore.textureCompression = TextureImporterCompression.Uncompressed;
        var impostazioni = new TextureImporterSettings();
        importatore.ReadTextureSettings(impostazioni);
        impostazioni.spriteMode = (int)SpriteImportMode.Single;
        impostazioni.spriteMeshType = SpriteMeshType.FullRect;
        importatore.SetTextureSettings(impostazioni);
        importatore.SaveAndReimport();
    }
}
