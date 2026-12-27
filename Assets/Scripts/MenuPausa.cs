using System;
using UnityEngine;
using UnityEngine.InputSystem;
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
        if (!Aperto)
            Ferma();
        else if (!TornaAlleVoci())
            Riprendi();
    }

    void Ferma()
    {
        Imposta(true);
        Apri();
    }

    void Riprendi()
    {
        Chiudi();
        Imposta(false);
    }

    // Anche cambiando scena il gioco deve ripartire.
    void OnDestroy()
    {
        if (Time.timeScale == 0f)
            Imposta(false);
    }

    // I comandi del cavaliere si spengono: un tasto premuto in pausa non deve valere dopo.
    static void Imposta(bool fermo)
    {
        Time.timeScale = fermo ? 0f : 1f;
        InputActionMap giocatore = InputSystem.actions.FindActionMap("Player", throwIfNotFound: true);
        if (fermo)
            giocatore.Disable();
        else
            giocatore.Enable();
    }
}
