using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Elenco delle zone col braciere acceso. Finché è aperto il gioco è fermo; Esc o "Resta qui" lo chiudono.</summary>
public class MenuTeletrasporto : MenuBase
{
    string scenaAttuale;
    Action<string, string> scelta;

    protected override string Titolo => "Bracieri";
    protected override Color Velo => new Color(0f, 0.03f, 0.08f, 0.6f);
    protected override (string, Action)[] Voci
    {
        get
        {
            var voci = new List<(string, Action)>();
            foreach (var (scena, nome) in StatoPartita.Bracieri)
                voci.Add((scena == scenaAttuale ? nome + " (sei qui)" : nome, () => Scegli(scena, nome)));
            voci.Add(("Resta qui", Termina));
            return voci.ToArray();
        }
    }

    /// <param name="scelta">Riceve scena e nome della zona scelta, a gioco già ripartito.</param>
    public static void Apri(string scenaAttuale, Action<string, string> scelta)
    {
        var menu = new GameObject(nameof(MenuTeletrasporto)).AddComponent<MenuTeletrasporto>();
        menu.scenaAttuale = scenaAttuale;
        menu.scelta = scelta;
        FermaGioco(true);
        menu.Apri();
    }

    void Scegli(string scena, string nome)
    {
        Termina();
        scelta(scena, nome);
    }

    void Termina()
    {
        Elimina();
        FermaGioco(false);
    }

    // Dopo MenuPausa, che nello stesso fotogramma deve trovare il gioco ancora fermo: così Esc non apre anche la pausa.
    void LateUpdate()
    {
        if (Aperto && PremutoEsc)
            Termina();
    }
}
