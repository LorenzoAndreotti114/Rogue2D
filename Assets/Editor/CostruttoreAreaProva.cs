using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Ricostruisce l'area di prova nella scena aperta: menu Rogue2D > Ricostruisci area di prova.
/// Il terreno è fatto di blocchi da 1 unità: il blocco (x, y) va da x a x+1 e da y a y+1.
/// Tessere, collider, spuntoni e palle chiodate si generano da qui; ciò che si aggiunge a mano dentro "AreaProva" va perso.
/// </summary>
public static class CostruttoreAreaProva
{
    const string Radice = "AreaProva";
    const int LivelloTerreno = 6;
    const int XMin = -30, XMax = 180, YMin = -24, YMax = 40;

    static readonly bool[,] pieni = new bool[XMax - XMin, YMax - YMin];

    // Numero della tessera secondo gli angoli pieni: 1 = alto sinistra, 2 = alto destra, 4 = basso sinistra, 8 = basso destra.
    static readonly int[] Tessere = { -1, 15, 8, 9, 0, 11, 14, 7, 13, 4, 1, 10, 3, 2, 5, 6 };

    [MenuItem("Rogue2D/Ricostruisci area di prova")]
    public static void Ricostruisci()
    {
        var vecchia = GameObject.Find(Radice);
        if (vecchia != null)
            Object.DestroyImmediate(vecchia);

        System.Array.Clear(pieni, 0, pieni.Length);
        DisegnaTerreno();

        var radice = new GameObject(Radice);
        CreaTerreno(radice.transform);
        CreaPericoli(Figlio("Pericoli", radice.transform));
        CreaNemici(Figlio("Nemici", radice.transform));

        EditorSceneManager.MarkSceneDirty(radice.scene);
    }

    static void DisegnaTerreno()
    {
        Riempi(-22, 172, -16, 0);           // suolo
        Riempi(-22, -10, 0, 24);            // muro iniziale

        // 1. Partenza: spazio libero col manichino.

        // 2. Gradoni e piattaforma sospesa.
        Riempi(14, 17, 0, 2);
        Riempi(20, 23, 0, 4);
        Riempi(26, 29, 0, 6);
        Riempi(32, 35, 8, 9);

        // 3. Fosse: salto, doppio salto, pilastrini.
        Scava(34, 37, -3, 0);
        Scava(41, 47, -3, 0);
        Riempi(53, 55, 1, 2);
        Riempi(58, 60, 3, 4);

        // Galleria sotto terra: si entra cadendo dai pilastrini, si esce dal pozzetto col salto a muro.
        Scava(50, 63, -5, 0);
        Scava(50, 88, -10, -5);
        Scava(84, 88, -5, 0);

        // 4. Corridoio delle palle chiodate; sopra il tetto c'è una strada più lunga.
        Riempi(65, 82, 4, 6);

        // 5. Prima arena.
        Riempi(92, 96, 4, 5);
        Riempi(100, 104, 6, 7);

        // 6. Pozzo da risalire col salto a muro, con uscita in alto a destra.
        Riempi(109, 111, 3, 18);
        Riempi(115, 117, 0, 13);

        // 7. Piattaforme alte; chi cade continua sotto, tra gli spuntoni.
        Riempi(121, 124, 12, 13);
        Riempi(128, 130, 14, 15);
        Riempi(134, 137, 11, 12);

        // 8. Pilastri: uno da scalare, uno sospeso, uno basso.
        Riempi(141, 143, 0, 7);
        Riempi(146, 147, 4, 13);
        Riempi(150, 152, 0, 4);

        // 9. Arena finale e muro di chiusura.
        Riempi(155, 158, 4, 5);
        Riempi(162, 172, 0, 24);
    }

    static void CreaPericoli(Transform padre)
    {
        Spuntoni(padre, 34, 37, -3);
        Spuntoni(padre, 41, 47, -3);
        Spuntoni(padre, 66, 68, -10);
        Spuntoni(padre, 73, 76, -10);
        Spuntoni(padre, 121, 123, 0);
        Spuntoni(padre, 127, 130, 0);
        Spuntoni(padre, 134, 136, 0);
        Spuntoni(padre, 144, 149, 0);

        // Corridoio: salgono e scendono fuori tempo tra loro.
        Palla(padre, new Vector2(69f, 0.8f), new Vector2(0f, 2.4f), 2f, 0f);
        Palla(padre, new Vector2(73.5f, 0.8f), new Vector2(0f, 2.4f), 2f, 0.33f);
        Palla(padre, new Vector2(78f, 0.8f), new Vector2(0f, 2.4f), 2f, 0.66f);
        // Galleria.
        Palla(padre, new Vector2(70.5f, -9.2f), new Vector2(0f, 3.4f), 2.4f, 0f);
        Palla(padre, new Vector2(80f, -9.2f), new Vector2(0f, 3.4f), 1.8f, 0.5f);
        // Tra le piattaforme alte.
        Palla(padre, new Vector2(126f, 12f), new Vector2(0f, 5f), 2.6f, 0f);
        Palla(padre, new Vector2(132f, 11f), new Vector2(0f, 5f), 2.6f, 0.5f);
    }

    static void CreaNemici(Transform padre)
    {
        Guardia(padre, 95f);
        Guardia(padre, 104f);
        Guardia(padre, 157f);
    }

    static void Guardia(Transform padre, float x)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Guardia.prefab");
        var guardia = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        guardia.transform.position = new Vector3(x, 0f);
        // Guarda verso sinistra, da dove arriva il cavaliere.
        guardia.GetComponent<SpriteRenderer>().flipX = true;
    }

    static void Riempi(int x0, int x1, int y0, int y1) => Segna(x0, x1, y0, y1, true);
    static void Scava(int x0, int x1, int y0, int y1) => Segna(x0, x1, y0, y1, false);

    static void Segna(int x0, int x1, int y0, int y1, bool pieno)
    {
        for (int x = x0; x < x1; x++)
            for (int y = y0; y < y1; y++)
                pieni[x - XMin, y - YMin] = pieno;
    }

    static bool Pieno(int x, int y) =>
        x >= XMin && x < XMax && y >= YMin && y < YMax && pieni[x - XMin, y - YMin];

    static void CreaTerreno(Transform padre)
    {
        var oggetto = new GameObject("Terreno", typeof(Grid)) { layer = LivelloTerreno };
        oggetto.transform.SetParent(padre);
        var mappa = new GameObject("Tilemap", typeof(Tilemap), typeof(TilemapRenderer)) { layer = LivelloTerreno };
        mappa.transform.SetParent(oggetto.transform);
        // Ogni tessera sta sull'incrocio di quattro blocchi, quindi la griglia è spostata di mezza unità.
        mappa.transform.localPosition = new Vector3(-0.5f, -0.5f);
        var tessere = CaricaTessere();
        var tilemap = mappa.GetComponent<Tilemap>();
        for (int x = XMin; x < XMax; x++)
            for (int y = YMin; y < YMax; y++)
            {
                int angoli = (Pieno(x - 1, y) ? 1 : 0) | (Pieno(x, y) ? 2 : 0)
                    | (Pieno(x - 1, y - 1) ? 4 : 0) | (Pieno(x, y - 1) ? 8 : 0);
                if (Tessere[angoli] >= 0)
                    tilemap.SetTile(new Vector3Int(x, y, 0), tessere[Tessere[angoli]]);
            }
        CreaCollider(oggetto);
    }

    // Unisce i blocchi in pochi rettangoli: prima in larghezza, poi in altezza.
    static void CreaCollider(GameObject oggetto)
    {
        var usati = new bool[XMax - XMin, YMax - YMin];
        bool Libero(int x, int y) => Pieno(x, y) && !usati[x - XMin, y - YMin];

        for (int y = YMin; y < YMax; y++)
            for (int x = XMin; x < XMax; x++)
            {
                if (!Libero(x, y))
                    continue;
                int fineX = x;
                while (Libero(fineX, y))
                    fineX++;
                int fineY = y + 1;
                while (RigaLibera(x, fineX, fineY))
                    fineY++;
                for (int i = x; i < fineX; i++)
                    for (int j = y; j < fineY; j++)
                        usati[i - XMin, j - YMin] = true;

                var scatola = oggetto.AddComponent<BoxCollider2D>();
                scatola.offset = new Vector2((x + fineX) * 0.5f, (y + fineY) * 0.5f);
                scatola.size = new Vector2(fineX - x, fineY - y);
            }

        bool RigaLibera(int x0, int x1, int y)
        {
            for (int x = x0; x < x1; x++)
                if (!Libero(x, y))
                    return false;
            return true;
        }
    }

    static Dictionary<int, Tile> CaricaTessere()
    {
        const string cartella = "Assets/Tiles/Pavimento_";
        var tessere = new Dictionary<int, Tile>();
        for (int i = 0; i < 16; i++)
        {
            if (i == 12)    // vuota
                continue;
            string percorso = cartella + (i == 3 ? "Superficie" : i == 6 ? "Pieno" : "Bordo_" + i) + ".asset";
            var tessera = AssetDatabase.LoadAssetAtPath<Tile>(percorso);
            if (tessera == null)
            {
                tessera = ScriptableObject.CreateInstance<Tile>();
                tessera.colliderType = Tile.ColliderType.None;
                foreach (Object sprite in AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Pavimento_Castello.png"))
                    if (sprite is Sprite && sprite.name == "Pavimento_Castello_" + i)
                        tessera.sprite = (Sprite)sprite;
                AssetDatabase.CreateAsset(tessera, percorso);
            }
            tessere[i] = tessera;
        }
        return tessere;
    }

    static void Spuntoni(Transform padre, int x0, int x1, int y)
    {
        var oggetto = Pericolo("Spuntoni", "Prova_Spuntoni", padre, new Vector2((x0 + x1) * 0.5f, y + 0.5f));
        var disegno = oggetto.GetComponent<SpriteRenderer>();
        disegno.drawMode = SpriteDrawMode.Tiled;
        disegno.size = new Vector2(x1 - x0, 1f);
        // Un po' più piccolo del disegno: sfiorare le punte non fa male.
        var scatola = oggetto.AddComponent<BoxCollider2D>();
        scatola.isTrigger = true;
        scatola.offset = new Vector2(0f, -0.2f);
        scatola.size = new Vector2(x1 - x0 - 0.4f, 0.6f);
        oggetto.AddComponent<FerisceAlContatto>();
    }

    static void Palla(Transform padre, Vector2 posizione, Vector2 spostamento, float durata, float fase)
    {
        var oggetto = Pericolo("PallaChiodata", "Prova_PallaChiodata", padre, posizione);
        var cerchio = oggetto.AddComponent<CircleCollider2D>();
        cerchio.isTrigger = true;
        cerchio.radius = 0.55f;
        oggetto.AddComponent<FerisceAlContatto>();
        var corpo = oggetto.AddComponent<Rigidbody2D>();
        corpo.bodyType = RigidbodyType2D.Kinematic;
        corpo.interpolation = RigidbodyInterpolation2D.Interpolate;
        var dati = new SerializedObject(oggetto.AddComponent<OstacoloMobile>());
        dati.FindProperty("spostamento").vector2Value = spostamento;
        dati.FindProperty("durata").floatValue = durata;
        dati.FindProperty("fase").floatValue = fase;
        dati.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject Pericolo(string nome, string sprite, Transform padre, Vector2 posizione)
    {
        var oggetto = new GameObject(nome);
        oggetto.transform.SetParent(padre);
        oggetto.transform.position = posizione;
        var disegno = oggetto.AddComponent<SpriteRenderer>();
        disegno.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/" + sprite + ".png");
        return oggetto;
    }

    static Transform Figlio(string nome, Transform padre)
    {
        var figlio = new GameObject(nome).transform;
        figlio.SetParent(padre);
        return figlio;
    }
}
