using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Menu iniziale, nella scena Menu.</summary>
public class MenuPrincipale : MenuBase
{
    public const string Scena = "Menu";

    [SerializeField, Tooltip("Scena con cui comincia la partita.")] string primaArea = "Giardini";
    [SerializeField, Tooltip("Nome della prima zona, mostrato quando comincia la partita.")] string nomePrimaArea = "I giardini";

    bool cominciata;

    protected override string Titolo => Application.productName;
    protected override Color Velo => new Color(0f, 0f, 0f, 0.25f);
    protected override (string, Action)[] Voci => new (string, Action)[]
    {
        ("Gioca", Gioca),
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

    void Gioca()
    {
        // Un secondo clic durante la dissolvenza non deve far ripartire tutto.
        if (cominciata)
            return;
        cominciata = true;
        StatoPartita.Azzera();
        TransizioneArea.Avvia(nomePrimaArea, () => SceneManager.LoadScene(primaArea), sopraIMenu: true);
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
