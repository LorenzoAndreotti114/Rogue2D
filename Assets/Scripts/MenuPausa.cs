using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Esc ferma il gioco e apre il menu di pausa; di nuovo Esc riprende.</summary>
public class MenuPausa : MenuBase
{
    protected override string Titolo => "Pausa";
    protected override Color Velo => new Color(0f, 0f, 0f, 0.6f);
    protected override (string, Action)[] Voci => new (string, Action)[]
    {
        ("Riprendi", Riprendi),
        ("Comandi", MostraComandi),
        ("Menu iniziale", () => SceneManager.LoadScene(MenuPrincipale.Scena)),
    };

    protected override void Update()
    {
        base.Update();
        if (!PremutoEsc)
            return;
        // Gioco già fermo per un altro menu, come l'elenco dei bracieri.
        if (!Aperto && Time.timeScale == 0f)
            return;
        if (!Aperto)
            Ferma();
        else if (!TornaAlleVoci())
            Riprendi();
    }

    void Ferma()
    {
        FermaGioco(true);
        Apri();
    }

    void Riprendi()
    {
        Chiudi();
        FermaGioco(false);
    }
}
