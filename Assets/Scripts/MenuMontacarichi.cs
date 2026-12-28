using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Elenco delle fermate del montacarichi. Finché è aperto il gioco è fermo; Esc o "Resta qui" lo chiudono.</summary>
public class MenuMontacarichi : MenuBase
{
    string attuale;
    Action<(string scena, string oggetto, string nome)> scelta;

    protected override string Titolo => "Montacarichi";
    protected override Color Velo => new Color(0.05f, 0.03f, 0f, 0.6f);
    protected override (string, Action)[] Voci
    {
        get
        {
            var voci = new List<(string, Action)>();
            foreach (var fermata in Montacarichi.Fermate)
                if (fermata.oggetto != attuale)
                    voci.Add((fermata.nome, () => Scegli(fermata)));
            voci.Add(("Resta qui", Termina));
            return voci.ToArray();
        }
    }

    public static void Apri(string fermataAttuale, Action<(string scena, string oggetto, string nome)> scelta)
    {
        var menu = new GameObject(nameof(MenuMontacarichi)).AddComponent<MenuMontacarichi>();
        menu.attuale = fermataAttuale;
        menu.scelta = scelta;
        FermaGioco(true);
        menu.Apri();
    }

    void Scegli((string scena, string oggetto, string nome) fermata)
    {
        Termina();
        scelta(fermata);
    }

    void Termina()
    {
        Elimina();
        FermaGioco(false);
    }

    // Dopo MenuPausa, come nell'elenco dei bracieri.
    void LateUpdate()
    {
        if (Aperto && PremutoEsc)
            Termina();
    }
}
