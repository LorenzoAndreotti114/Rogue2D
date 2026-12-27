using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Quello che il gioco ricorda passando da un'area all'altra: bracieri accesi e ponte abbassato.
/// Vale per la partita in corso: non è un salvataggio e si azzera cominciandone una nuova.
/// </summary>
[NoAutoStaticsCleanup]     // ci pensa Azzera
public static class StatoPartita
{
    static readonly Dictionary<string, string> bracieri = new Dictionary<string, string>();   // scena, nome della zona

    public static bool PonteAbbassato { get; set; }

    /// <summary>Zone col braciere acceso, nell'ordine in cui si incontrano nel gioco.</summary>
    public static IEnumerable<(string scena, string nome)> Bracieri => bracieri
        .OrderBy(zona => SceneUtility.GetBuildIndexByScenePath(zona.Key))
        .Select(zona => (zona.Key, zona.Value));

    public static bool BraciereAcceso(string scena) => bracieri.ContainsKey(scena);

    public static void AccendiBraciere(string scena, string nomeZona) => bracieri[scena] = nomeZona;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Azzera()
    {
        bracieri.Clear();
        PonteAbbassato = false;
    }
}
