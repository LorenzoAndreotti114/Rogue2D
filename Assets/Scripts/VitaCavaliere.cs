using System;
using UnityEngine;

/// <summary>Vita del cavaliere, in tacche. Chi la mostra ascolta <see cref="Cambiata"/>.</summary>
public class VitaCavaliere : MonoBehaviour
{
    [SerializeField, Min(1), Tooltip("Tacche all'inizio della partita. Un colpo normale ne toglie una.")]
    int tacche = 3;

    /// <summary>Scatta ogni volta che cambia la vita o il numero massimo di tacche.</summary>
    public event Action Cambiata;

    public int Massima { get; private set; }
    public int Attuale { get; private set; }

    void Awake() => Massima = Attuale = tacche;

    public void Togli(int quante = 1) => Imposta(Attuale - quante);

    public void RiempiTutta() => Imposta(Massima);

    /// <summary>Aggiunge una tacca, già piena: è il premio dei segreti.</summary>
    public void AggiungiTacca()
    {
        Massima++;
        Attuale++;
        Cambiata?.Invoke();
    }

    /// <summary>Riprende la vita che aveva nell'area precedente, tacche guadagnate comprese.</summary>
    public void Riprendi(int attuale, int massima)
    {
        Massima = massima;
        Attuale = Mathf.Clamp(attuale, 1, massima);
        Cambiata?.Invoke();
    }

    void Imposta(int valore)
    {
        valore = Mathf.Clamp(valore, 0, Massima);
        if (valore == Attuale)
            return;
        Attuale = valore;
        Cambiata?.Invoke();
    }
}
