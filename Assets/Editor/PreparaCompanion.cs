using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Una volta sola, o quando cambiano i disegni: prepara animazioni, controller e prefab del companion,
/// il cucciolo di gargoyle. Gli originali sono in Design/Riferimenti/cucciolo_animazioni.
/// </summary>
public static class PreparaCompanion
{
    // Il corpo è un po' a destra nel fotogramma da 64x64; da terra i piedi sono 16 pixel sopra il bordo basso.
    static readonly Vector2 Piedi = new Vector2(35f / 64f, 16f / 64f);

    // Durata di ogni fotogramma in millisecondi, come in lavoro/monta.py.
    static readonly (string nome, bool ciclo, int[] tempi)[] Tempi =
    {
        ("Gabbia", true, new[] { 260, 160, 160, 260, 160, 160 }),
        ("Decollo", false, new[] { 70, 60, 60, 60, 60, 60 }),
        ("Volo", true, new[] { 70, 55, 55, 70, 70, 60, 60 }),
        ("Attacco", false, new[] { 60, 60, 70, 110, 60, 60, 50, 50, 50, 60, 60, 60, 60 }),
        ("Statua", false, new[] { 45, 45, 45, 60, 505 }),
        ("Risveglio", false, new[] { 70, 70, 70 }),
        ("Danno", false, new[] { 50, 50, 70, 90, 60, 60, 60 }),
        ("Caduta", true, new[] { 80, 80 }),
        ("ATerra", false, new[] { 60, 70, 80, 900 }),
    };

    /// <summary>Il primo fotogramma del prigioniero.</summary>
    internal static Sprite NellaGabbia => PreparaGargoyle.Sprites("Companion", "Gabbia")[0];

    internal static RuntimeAnimatorController Controller =>
        AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/Companion.controller");

    [MenuItem("Rogue2D/Prepara companion")]
    public static void Prepara()
    {
        AnimatorController controller = PreparaGargoyle.Animazioni("Companion", Tempi, Piedi);
        // Toglie gli stati che non servono più.
        AnimatorStateMachine stati = controller.layers[0].stateMachine;
        foreach (AnimatorState stato in stati.states.Select(s => s.state).Where(s => Tempi.All(t => t.nome != s.name)).ToArray())
            stati.RemoveState(stato);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        CostruttoreTorre.ImpostaImmagine("Assets/Resources/BarraCompanion_Faccia.png", false);

        var modello = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Balestriere.prefab");
        var companion = new GameObject("Companion");
        var disegno = companion.AddComponent<SpriteRenderer>();
        disegno.sortingOrder = -1;          // dietro al cavaliere
        disegno.sprite = PreparaGargoyle.Sprites("Companion", "Volo")[0];
        disegno.sharedMaterial = modello.GetComponent<SpriteRenderer>().sharedMaterial;
        companion.AddComponent<Animator>().runtimeAnimatorController = controller;
        companion.AddComponent<Companion>();
        PrefabUtility.SaveAsPrefabAsset(companion, "Assets/Resources/Companion.prefab");
        Object.DestroyImmediate(companion);
    }
}
