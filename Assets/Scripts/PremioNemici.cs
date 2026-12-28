using UnityEngine;

/// <summary>Fa comparire un oggetto quando tutti i nemici della stanza sono stati battuti.</summary>
public class PremioNemici : MonoBehaviour
{
    [SerializeField, Tooltip("I nemici sono i suoi figli.")] Transform nemici;
    [SerializeField, Tooltip("Spento all'inizio.")] GameObject premio;

    INemico[] daBattere;

    void Awake() => daBattere = nemici.GetComponentsInChildren<INemico>();

    void Update()
    {
        foreach (INemico nemico in daBattere)
            if (nemico.Vivo)
                return;
        premio.SetActive(true);
        enabled = false;
    }
}
