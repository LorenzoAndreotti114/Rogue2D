using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Ricostruisce l'area di prova nella scena aperta: menu Rogue2D > Ricostruisci area di prova.
/// Il terreno è fatto di blocchi da 1 unità: il blocco (x, y) va da x a x+1 e da y a y+1.
/// Tessere, collider, spuntoni e guardie si generano da qui; ciò che si aggiunge a mano dentro "AreaProva" va perso.
/// </summary>
public static class CostruttoreAreaProva
{
    const string Radice = "AreaProva";
    const int LivelloTerreno = 6;
    const int XMin = -56, XMax = 240, YMin = -32, YMax = 80;

    // I metodi internal servono anche a CostruttoreGiardini.
    static readonly bool[,] pieni = new bool[XMax - XMin, YMax - YMin];

    // Numero della tessera secondo gli angoli pieni: 1 = alto sinistra, 2 = alto destra, 4 = basso sinistra, 8 = basso destra.
    static readonly int[] Tessere = { -1, 15, 8, 9, 0, 11, 14, 7, 13, 4, 1, 10, 3, 2, 5, 6 };

    [MenuItem("Rogue2D/Ricostruisci area di prova")]
    public static void Ricostruisci()
    {
        var vecchia = GameObject.Find(Radice);
        if (vecchia != null)
            Object.DestroyImmediate(vecchia);

        Svuota();
        DisegnaTerreno();

        var radice = new GameObject(Radice);
        CreaTerreno(radice.transform);
        CreaPericoli(Figlio("Pericoli", radice.transform));
        CreaNemici(Figlio("Nemici", radice.transform));

        EditorSceneManager.MarkSceneDirty(radice.scene);
    }

    static void DisegnaTerreno()
    {
        Riempi(-22, 74, -16, 0);            // suolo
        Riempi(-22, -10, 0, 24);            // muro iniziale

        // 1. Partenza: spazio libero col manichino.

        // 2. Due fosse con gli spuntoni: una da salto, una da doppio salto.
        Scava(12, 15, -3, 0);
        Scava(19, 25, -3, 0);

        // 3. Arena delle guardie, poi la guardia con lo scudo e il muro di chiusura.
        Riempi(64, 74, 0, 24);
    }

    static void CreaPericoli(Transform padre)
    {
        Spuntoni(padre, 12, 15, -3);
        Spuntoni(padre, 19, 25, -3);
    }

    static void CreaNemici(Transform padre)
    {
        Guardia("Guardia", padre, 34f);
        Guardia("Guardia", padre, 42f);
        Guardia("GuardiaScudo", padre, 55f);
    }

    internal static GameObject Guardia(string nome, Transform padre, float x)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + nome + ".prefab");
        var guardia = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        guardia.transform.position = new Vector3(x, 0f);
        // Guarda verso sinistra, da dove arriva il cavaliere.
        guardia.GetComponent<SpriteRenderer>().flipX = true;
        return guardia;
    }

    internal static void Svuota() => System.Array.Clear(pieni, 0, pieni.Length);
    internal static void Riempi(int x0, int x1, int y0, int y1) => Segna(x0, x1, y0, y1, true);
    internal static void Scava(int x0, int x1, int y0, int y1) => Segna(x0, x1, y0, y1, false);

    static void Segna(int x0, int x1, int y0, int y1, bool pieno)
    {
        for (int x = x0; x < x1; x++)
            for (int y = y0; y < y1; y++)
                pieni[x - XMin, y - YMin] = pieno;
    }

    static bool Pieno(int x, int y) =>
        x >= XMin && x < XMax && y >= YMin && y < YMax && pieni[x - XMin, y - YMin];

    // Dalla colonna inizioCastello in poi il terreno è di pietra, prima è quello dei giardini.
    internal static Tilemap CreaTerreno(Transform padre, int inizioCastello = XMin)
    {
        var oggetto = new GameObject("Terreno", typeof(Grid)) { layer = LivelloTerreno };
        oggetto.transform.SetParent(padre);
        var mappa = new GameObject("Tilemap", typeof(Tilemap), typeof(TilemapRenderer)) { layer = LivelloTerreno };
        mappa.transform.SetParent(oggetto.transform);
        // Ogni tessera sta sull'incrocio di quattro blocchi, quindi la griglia è spostata di mezza unità.
        mappa.transform.localPosition = new Vector3(-0.5f, -0.5f);
        var tilemap = mappa.GetComponent<Tilemap>();
        DisegnaTessere(tilemap, new RectInt(XMin, YMin, XMax - XMin, YMax - YMin), inizioCastello);
        CreaCollider(oggetto);
        return tilemap;
    }

    // Disegna i blocchi pieni in questo momento, solo dentro la zona data.
    internal static void DisegnaTessere(Tilemap tilemap, RectInt zona, int inizioCastello = XMin)
    {
        var castello = CaricaTessere("Pavimento_", "Pavimento_Castello");
        var giardini = inizioCastello > XMin ? CaricaTessere("Giardini_", "Giardini_Terreno") : castello;
        for (int x = zona.xMin; x < zona.xMax; x++)
            for (int y = zona.yMin; y < zona.yMax; y++)
            {
                int angoli = (Pieno(x - 1, y) ? 1 : 0) | (Pieno(x, y) ? 2 : 0)
                    | (Pieno(x - 1, y - 1) ? 4 : 0) | (Pieno(x, y - 1) ? 8 : 0);
                if (Tessere[angoli] >= 0)
                    tilemap.SetTile(new Vector3Int(x, y, 0), (x < inizioCastello ? giardini : castello)[Tessere[angoli]]);
            }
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

    static Dictionary<int, Tile> CaricaTessere(string prefisso, string immagine)
    {
        string cartella = "Assets/Tiles/" + prefisso;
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
                foreach (Object sprite in AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/" + immagine + ".png"))
                    if (sprite is Sprite && sprite.name == immagine + "_" + i)
                        tessera.sprite = (Sprite)sprite;
                AssetDatabase.CreateAsset(tessera, percorso);
            }
            tessere[i] = tessera;
        }
        return tessere;
    }

    internal static void Spuntoni(Transform padre, int x0, int x1, int y)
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

    static GameObject Pericolo(string nome, string sprite, Transform padre, Vector2 posizione)
    {
        var oggetto = new GameObject(nome);
        oggetto.transform.SetParent(padre);
        oggetto.transform.position = posizione;
        var disegno = oggetto.AddComponent<SpriteRenderer>();
        disegno.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/" + sprite + ".png");
        return oggetto;
    }

    internal static Transform Figlio(string nome, Transform padre)
    {
        var figlio = new GameObject(nome).transform;
        figlio.SetParent(padre);
        return figlio;
    }
}
