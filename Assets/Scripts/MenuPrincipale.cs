using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Menu iniziale, nella scena Menu.</summary>
public class MenuPrincipale : MenuBase
{
    public const string Scena = "Menu";

    [SerializeField, Tooltip("Scena con cui comincia la partita.")] string primaArea = "Giardini";

    protected override string Titolo => Application.productName;
    protected override Color Velo => new Color(0f, 0f, 0f, 0.25f);
    protected override (string, Action)[] Voci => new (string, Action)[]
    {
        ("Gioca", () => SceneManager.LoadScene(primaArea)),
        ("Comandi", MostraComandi),
        ("Esci", Esci),
    };

    void Start() => Apri();

    protected override void Update()
    {
        base.Update();
        if (PremutoEsc)
            TornaAlleVoci();
    }

    static void Esci()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
