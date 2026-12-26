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
    const int LivelloTerreno = 6;
    // Le decorazioni entrano di 2 pixel nel suolo, dietro l'erba, così non sembrano sospese.
    const float Affondo = 0.125f;

    // Passaggio basso: 2 unità di altezza, ci si passa solo con la capriola.
    const int PassaggioInizio = 86, PassaggioFine = 90;
    // Secondo passaggio basso, sotto una siepe.
    const int ArcoInizio = 114, ArcoFine = 118;
    // Fossato davanti al castello, largo quanto il ponte.
    const int FossatoInizio = 155, FossatoFine = 165, FossatoFondo = -4;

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

        Svuota();
        DisegnaTerreno();

        var radice = new GameObject(NomeScena).transform;
        CopiaDavanti(CreaTerreno(radice, FossatoFine));
        Sfondo(radice);
        Ingresso(Figlio("1_Ingresso", radice));
        Cortile(Figlio("2_Cortile", radice));
        Viale(Figlio("3_Viale", radice));
        Ponte(Figlio("4_Ponte", radice));
        Decorazioni(Figlio("Decorazioni", radice));

        EditorSceneManager.MarkSceneDirty(radice.gameObject.scene);
    }

    static void Sfondo(Transform padre)
    {
        var sfondo = Segno("Sfondo", padre, Vector2.zero);
        // Dal fondo: quanto ogni livello scorre rispetto alla telecamera. Il cielo è fermo: un sole solo.
        Livello("Cielo", 0f, 0);
        Livello("Lontano", 0.08f, 1);
        Livello("Medio", 0.2f, 2);
        Livello("Vicino", 0.4f, 3);

        void Livello(string nome, float scorrimento, int ordine)
        {
            var livello = Figlio(nome, sfondo).gameObject;
            var disegno = livello.AddComponent<SpriteRenderer>();
            disegno.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/Giardini_Sfondo_{nome}.png");
            disegno.sortingOrder = -100 + ordine;
            // Tre copie affiancate: coprono l'inquadratura in ogni punto dello scorrimento.
            disegno.drawMode = SpriteDrawMode.Tiled;
            disegno.size = Vector2.Scale(disegno.sprite.bounds.size, new Vector2(3f, 1f));
            Imposta(livello.AddComponent<SfondoLontano>(), ("ritardo", new Vector2(scorrimento, 0.1f)));
        }

        // Sopra lo sfondo il cielo continua con lo stesso colore della sua prima riga.
        var telecamera = Camera.main;
        telecamera.clearFlags = CameraClearFlags.SolidColor;
        telecamera.backgroundColor = new Color32(0xFE, 0xB1, 0x65, 0xFF);
        EditorUtility.SetDirty(telecamera);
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
        Rovi(padre, 38, 41, -2, "RoviCorti");
        Guardia("Guardia", padre, 47f);
        Rovi(padre, 59, 65, -2, "Rovi");

        Disegno("Fontana", "Fontana", padre, new Vector2(72f, -0.0625f), -7);    // solo sfondo
        Guardia("Guardia", padre, 71f);

        var capriola = Disegno("OggettoCapriola", "Medaglione", padre, new Vector2(79f, 3.25f), 1);
        Imposta(capriola.AddComponent<OggettoAbilita>(), ("abilita", (int)Abilita.Capriola));
    }

    // Respiro dopo il sottopassaggio: tratto tranquillo, una guardia, la siepe da passare rotolando e uno spiazzo.
    static void Viale(Transform padre)
    {
        Segno("PostoScorciatoia", padre, new Vector2(94f, 0f));
        Guardia("Guardia", padre, 105f);
        // Troppo alta per scavalcarla; sta davanti al cavaliere come il soffitto del primo passaggio.
        SiepeSolida(padre, new Rect(ArcoInizio, 2f, ArcoFine - ArcoInizio, 5f), 5);
        Disegno("Tronco", "Tronco", padre, new Vector2(ArcoInizio + 0.4f, -Affondo), -3);
        Disegno("Tronco", "Tronco", padre, new Vector2(ArcoFine - 0.4f, -Affondo), -3);
    }

    // Ostacolo vero: blocca come il terreno.
    static void SiepeSolida(Transform padre, Rect area, int ordine)
    {
        var siepe = Segno("Siepe", padre, area.center).gameObject;
        siepe.layer = LivelloTerreno;
        siepe.AddComponent<BoxCollider2D>().size = area.size;
        // Le foglie sporgono di un pixel per lato.
        Disegno("Disegno", area.height > 2f ? "SiepeAlta" : "Siepe", siepe.transform,
            new Vector2(area.center.x, area.yMin - 0.0625f), ordine);
    }

    // Fossa di rovi: ferisce come gli spuntoni. I rami sono più larghi della fossa e finiscono dietro la terra.
    static void Rovi(Transform padre, int x0, int x1, int fondo, string immagine)
    {
        TerraScura(padre, new Rect(x0, fondo, x1 - x0, -fondo));
        var rovi = Disegno("Rovi", immagine, padre, new Vector2((x0 + x1) * 0.5f, fondo - 0.75f), -2);
        var scatola = rovi.AddComponent<BoxCollider2D>();
        scatola.isTrigger = true;
        scatola.offset = new Vector2(0f, 1.05f);
        scatola.size = new Vector2(x1 - x0 - 0.4f, 0.6f);
        rovi.AddComponent<FerisceAlContatto>();
    }

    // Parete in fondo alle fosse: senza, si vedrebbe il giardino lontano.
    static void TerraScura(Transform padre, Rect area) => Piastrella("TerraScura", "TerraScura", padre, area.center, area.size, -5);

    // Solo da guardare, sempre dietro ai personaggi.
    static void Decorazioni(Transform padre)
    {
        void Metti(string immagine, int ordine, params float[] posti)
        {
            foreach (float x in posti)
                Disegno(immagine, immagine, padre, new Vector2(x, -Affondo), ordine);
        }

        Metti("Albero", -20, 26f, 83.5f, 109f, 136f);
        Metti("Ciliegio", -20, 5f, 45f, 98f, 128f);
        Metti("Lampione", -11, -5f, 52.5f, 92f, 124f);
        Metti("Panchina", -10, 32f, 101f);
        Metti("Vaso", -10, 120f, 147f);
        Metti("Rose", -10, 42.5f, 139f);
        Metti("RoseRosa", -9, 24f, 112f);
        Metti("Papaveri", -9, 1.5f, 95f, 153f);
        Metti("Margherite", -9, 18f, 50f, 122f);
        Metti("Lavanda", -9, 34.5f, 82f, 126f, 131f);
        Metti("Tulipani", -9, 84.5f, 141f);
        Metti("Gialli", -9, -9f, 104f);
        Metti("Felce", -9, -12.5f, 67f);
        Metti("Erba", -8, 7.5f, 28.5f, 57.5f, 90.5f, 116f, 133f, 145f);
        Disegno("RoseRosa", "RoseRosa", padre, new Vector2(14f, 2f - Affondo), -9);
    }

    static void Ponte(Transform padre)
    {
        var guardiano = Guardia("GuardiaScudo", padre, 142f).GetComponent<GuardiaScudo>();

        // Un quarto di unità in più: il bordo del muro del castello è in parte trasparente.
        TerraScura(padre, new Rect(FossatoInizio, FossatoFondo, FossatoFine - FossatoInizio + 0.25f, -FossatoFondo));
        const float larghezzaAcqua = FossatoFine - FossatoInizio - 2;
        Piastrella("Acqua", "Acqua", padre, new Vector2(FossatoFine - larghezzaAcqua * 0.5f, FossatoFondo),
            new Vector2(larghezzaAcqua, 1.5f), 3);

        // Cerniera sul bordo del castello; il ponte abbassato va verso sinistra.
        const float lunghezza = FossatoFine - FossatoInizio, spessore = 0.5f;
        var cerniera = Figlio("PonteLevatoio", padre);
        cerniera.position = new Vector3(FossatoFine, 0f);
        cerniera.gameObject.layer = LivelloTerreno;
        Disegno("Assi", "Ponte", cerniera, new Vector2(FossatoFine - lunghezza * 0.5f, -spessore), 2);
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
        Disegno("Base", "LevaBase", leva, new Vector2(150f, -0.0625f), -2);
        // Si inclina attorno al fondo dell'asta, nascosto dietro la base.
        var manico = Disegno("Manico", "LevaManico", leva, new Vector2(150f, 0.25f), -3).transform;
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

    // Sprite Giardini_<immagine>: appoggiato in basso al centro, tranne medaglione e terra scura che sono centrati.
    static GameObject Disegno(string nome, string immagine, Transform padre, Vector2 posizione, int ordine)
    {
        var oggetto = Segno(nome, padre, posizione).gameObject;
        var disegno = oggetto.AddComponent<SpriteRenderer>();
        disegno.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Giardini_" + immagine + ".png");
        disegno.sortingOrder = ordine;
        return oggetto;
    }

    static void Piastrella(string nome, string immagine, Transform padre, Vector2 posizione, Vector2 misura, int ordine)
    {
        var disegno = Disegno(nome, immagine, padre, posizione, ordine).GetComponent<SpriteRenderer>();
        disegno.drawMode = SpriteDrawMode.Tiled;
        disegno.size = misura;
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
            else if (valore is Vector2 vettore)
                campo.vector2Value = vettore;
            else
                campo.enumValueIndex = (int)valore;
        }
        dati.ApplyModifiedPropertiesWithoutUndo();
    }
}
