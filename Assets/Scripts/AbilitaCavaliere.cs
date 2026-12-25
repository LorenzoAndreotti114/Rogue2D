using UnityEngine;

public enum Abilita { Capriola, DoppioSalto, SaltoMuro }

/// <summary>
/// Abilità che il cavaliere ha già ottenuto. Senza questo componente le ha tutte (area di prova).
/// Restano anche dopo la morte.
/// </summary>
public class AbilitaCavaliere : MonoBehaviour
{
    [SerializeField] bool capriola;
    [SerializeField] bool doppioSalto;
    [SerializeField] bool saltoMuro;

    public bool Ha(Abilita quale) => quale switch
    {
        Abilita.Capriola => capriola,
        Abilita.DoppioSalto => doppioSalto,
        _ => saltoMuro,
    };

    public void Sblocca(Abilita quale)
    {
        switch (quale)
        {
            case Abilita.Capriola: capriola = true; break;
            case Abilita.DoppioSalto: doppioSalto = true; break;
            case Abilita.SaltoMuro: saltoMuro = true; break;
        }
    }
}
