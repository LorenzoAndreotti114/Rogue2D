using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Quello che il gioco ricorda passando da un'area all'altra: bracieri accesi, ponte abbassato, cuori presi,
/// companion liberato e montacarichi sbloccato.
/// Vale per la partita in corso: non è un salvataggio e si azzera cominciandone una nuova.
/// </summary>
[NoAutoStaticsCleanup]     // ci pensa Azzera
public static class StatoPartita
{
    static readonly Dictionary<string, string> bracieri = new Dictionary<string, string>();   // scena, nome della zona

    static readonly HashSet<string> cuori = new HashSet<string>();

    public static bool PonteAbbassato { get; set; }

    public static bool MontacarichiSbloccato { get; set; }

    /// <summary>Vero da quando si rompe la gabbia del companion.</summary>
    public static bool CompanionLibero { get; set; }

    /// <summary>Tacche del companion; a zero è caduto e torna solo quando muore anche il cavaliere.</summary>
    public static int CompanionVita { get; set; }

    /// <summary>Zone col braciere acceso, nell'ordine in cui si incontrano nel gioco.</summary>
    public static IEnumerable<(string scena, string nome)> Bracieri => bracieri
        .OrderBy(zona => SceneUtility.GetBuildIndexByScenePath(zona.Key))
        .Select(zona => (zona.Key, zona.Value));

    public static bool BraciereAcceso(string scena) => bracieri.ContainsKey(scena);

    public static void AccendiBraciere(string scena, string nomeZona) => bracieri[scena] = nomeZona;

    public static bool CuorePreso(string segreto) => cuori.Contains(segreto);

    public static void PrendiCuore(string segreto) => cuori.Add(segreto);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Azzera()
    {
        bracieri.Clear();
        cuori.Clear();
        PonteAbbassato = false;
        MontacarichiSbloccato = false;
        CompanionLibero = false;
        CompanionVita = 0;
    }
}
