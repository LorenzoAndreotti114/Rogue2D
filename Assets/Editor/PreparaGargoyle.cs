using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Una volta sola, o quando cambiano i disegni: taglia le strisce Gargoyle_*.png, crea animazioni e controller
/// e aggiorna il prefab senza rifarlo, così i gargoyle già nelle scene restano al loro posto.
/// </summary>
public static class PreparaGargoyle
{
    const int Lato = 64;
    // I piedi sono 8 pixel sopra il bordo basso del fotogramma.
    static readonly Vector2 Piedi = new Vector2(0.5f, 8f / Lato);

    // Durata di ogni fotogramma in millisecondi, come in Design/Riferimenti/gargoyle_animazioni/lavoro/monta.py.
    static readonly (string nome, bool ciclo, int[] tempi)[] Tempi =
    {
        ("Statua", false, new[] { 1000 }),
        ("Risveglio", false, new[] { 60, 60, 60, 70, 90, 70, 60, 60 }),
        ("Decollo", false, new[] { 50, 50, 50, 50, 60, 45, 45, 45, 50, 50, 50 }),
        ("Volo", true, new[] { 65, 50, 45, 45, 50, 60, 60, 60, 60, 60, 60, 65 }),
        ("Mira", false, new[] { 80, 80, 80, 80, 70, 60, 60 }),
        ("Picchiata", true, new[] { 50, 50, 50, 50 }),
        ("Schianto", false, new[] { 45, 45, 50, 50, 60, 60 }),
        ("ATerra", true, new[] { 140, 140, 140, 140 }),
        ("Rialzata", false, new[] { 70, 70, 70, 70, 70 }),
        ("Danno", false, new[] { 50, 100, 70, 70, 70 }),
        ("Caduta", true, new[] { 60, 60, 60 }),
        ("Morte", false, new[] { 60, 70, 50, 50, 70, 80, 80, 80, 80, 80, 80, 300 }),
    };

    // Schegge di pietra al posto del sangue.
    static readonly Color32[] Pietra =
    {
        new Color32(51, 72, 84, 255), new Color32(78, 102, 107, 255), new Color32(105, 135, 144, 255), new Color32(148, 177, 183, 255),
    };

    [MenuItem("Rogue2D/Prepara gargoyle")]
    public static void Prepara()
    {
        AnimatorController controller = Animazioni("Gargoyle", Tempi, Piedi);

        const string percorsoPrefab = "Assets/Prefabs/Gargoyle.prefab";
        GameObject gargoyle = PrefabUtility.LoadPrefabContents(percorsoPrefab);
        gargoyle.GetComponent<Animator>().runtimeAnimatorController = controller;
        gargoyle.GetComponent<SpriteRenderer>().sprite = Sprites("Gargoyle", "Statua")[0];
        // Come da statua; poi lo adatta Gargoyle secondo la posa.
        var corpo = gargoyle.GetComponent<BoxCollider2D>();
        corpo.offset = new Vector2(0.2f, 0.8f);
        corpo.size = new Vector2(1.2f, 1.6f);

        var mente = new SerializedObject(gargoyle.GetComponent<Gargoyle>());
        mente.FindProperty("quota").floatValue = 2.5f;
        mente.ApplyModifiedPropertiesWithoutUndo();

        var schegge = new SerializedObject(gargoyle.GetComponentInChildren<SchizziSangue>());
        SerializedProperty colori = schegge.FindProperty("colori");
        colori.arraySize = Pietra.Length;
        for (int i = 0; i < Pietra.Length; i++)
            colori.GetArrayElementAtIndex(i).colorValue = Pietra[i];
        schegge.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(gargoyle, percorsoPrefab);
        PrefabUtility.UnloadPrefabContents(gargoyle);
    }

    /// <summary>Taglia le strisce "chi"_*.png e ne fa animazioni e stati del controller, il primo è quello iniziale. Quello che c'è già resta lo stesso oggetto.</summary>
    internal static AnimatorController Animazioni(string chi, (string nome, bool ciclo, int[] tempi)[] elenco, Vector2 piedi)
    {
        string percorsoController = $"Assets/Animations/{chi}.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(percorsoController);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(percorsoController);
        var stati = controller.layers[0].stateMachine;

        foreach (var (nome, ciclo, tempi) in elenco)
        {
            Taglia($"Assets/Sprites/{chi}_{nome}.png", $"{chi}_{nome}", tempi.Length, piedi);
            AnimationClip clip = Clip(chi, nome, ciclo, tempi);
            AnimatorState stato = stati.states.Select(s => s.state).FirstOrDefault(s => s.name == nome);
            if (stato == null)
                stato = stati.AddState(nome);
            stato.motion = clip;
            if (nome == elenco[0].nome)
                stati.defaultState = stato;
        }
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    internal static Sprite[] Sprites(string chi, string nome) => AssetDatabase.LoadAllAssetsAtPath($"Assets/Sprites/{chi}_{nome}.png").OfType<Sprite>()
        .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();

    static AnimationClip Clip(string chi, string nome, bool ciclo, int[] tempi)
    {
        string percorso = $"Assets/Animations/{chi}_{nome}.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(percorso);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, percorso);
        }
        clip.frameRate = 100f;

        Sprite[] sprites = Sprites(chi, nome);
        var chiavi = new ObjectReferenceKeyframe[tempi.Length + 1];
        float inizio = 0f;
        for (int i = 0; i < tempi.Length; i++)
        {
            chiavi[i] = new ObjectReferenceKeyframe { time = inizio, value = sprites[i] };
            inizio += tempi[i] * 0.001f;
        }
        // Ripetuto alla fine: altrimenti l'ultimo fotogramma non durerebbe.
        chiavi[tempi.Length] = new ObjectReferenceKeyframe { time = inizio - 0.01f, value = sprites[tempi.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), chiavi);

        AnimationClipSettings impostazioni = AnimationUtility.GetAnimationClipSettings(clip);
        impostazioni.loopTime = ciclo;
        AnimationUtility.SetAnimationClipSettings(clip, impostazioni);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    static void Taglia(string percorso, string nome, int fotogrammi, Vector2 piedi)
    {
        var importatore = (TextureImporter)AssetImporter.GetAtPath(percorso);
        importatore.textureType = TextureImporterType.Sprite;
        importatore.spriteImportMode = SpriteImportMode.Multiple;
        importatore.spritePixelsPerUnit = 16f;
        importatore.filterMode = FilterMode.Point;
        importatore.textureCompression = TextureImporterCompression.Uncompressed;
        importatore.mipmapEnabled = false;
        importatore.SaveAndReimport();

        var fabbrica = new SpriteDataProviderFactories();
        fabbrica.Init();
        ISpriteEditorDataProvider dati = fabbrica.GetSpriteEditorDataProviderFromObject(importatore);
        dati.InitSpriteEditorDataProvider();
        SpriteRect[] vecchi = dati.GetSpriteRects();
        var nuovi = new SpriteRect[fotogrammi];
        for (int i = 0; i < fotogrammi; i++)
        {
            string nomeSprite = $"{nome}_{i}";
            // Stesso identificativo se c'era già: i riferimenti restano validi.
            SpriteRect vecchio = vecchi.FirstOrDefault(v => v.name == nomeSprite);
            nuovi[i] = new SpriteRect
            {
                name = nomeSprite,
                spriteID = vecchio != null ? vecchio.spriteID : GUID.Generate(),
                rect = new Rect(i * Lato, 0f, Lato, Lato),
                alignment = SpriteAlignment.Custom,
                pivot = piedi,
            };
        }
        dati.SetSpriteRects(nuovi);
        dati.GetDataProvider<ISpriteNameFileIdDataProvider>()
            .SetNameFileIdPairs(nuovi.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        dati.Apply();
        importatore.SaveAndReimport();
    }
}
