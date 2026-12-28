using UnityEngine;

/// <summary>
/// Zona in cui compare un mini tutorial: uno o più tasti e quello che fanno.
/// Lo mostra <see cref="PannelloSuggerimenti"/> finché il cavaliere resta nella zona.
/// </summary>
public class Suggerimento : MonoBehaviour
{
    public enum Condizione { Sempre, ConCapriola, ConSaltoMuro, LevaPronta, BraciereSpento, BraciereAcceso, ConDoppioSalto, GabbiaChiusa, MontacarichiBloccato, MontacarichiPronto }

    [SerializeField, Tooltip("Zona rispetto a questo oggetto (unità).")] Rect area = new Rect(0f, -5f, 10f, 30f);
    [SerializeField, Tooltip("Scritte dei tasti, separate da spazi.")] string tasti;
    [SerializeField] string spiegazione;
    [SerializeField] Condizione condizione;
    [SerializeField, Tooltip("Serve solo con la condizione LevaPronta.")] Leva leva;
    [SerializeField, Tooltip("Serve solo con le condizioni sul braciere.")] Braciere braciere;

    public string Tasti => tasti;
    public string Spiegazione => spiegazione;

    public bool Vale(DannoCavaliere cavaliere, AbilitaCavaliere abilita)
    {
        bool adatto = condizione switch
        {
            Condizione.ConCapriola => abilita == null || abilita.Ha(Abilita.Capriola),
            Condizione.ConSaltoMuro => abilita == null || abilita.Ha(Abilita.SaltoMuro),
            Condizione.LevaPronta => leva != null && leva.Pronta,
            Condizione.BraciereSpento => braciere != null && !braciere.Acceso,
            Condizione.BraciereAcceso => braciere != null && braciere.Acceso,
            Condizione.ConDoppioSalto => abilita == null || abilita.Ha(Abilita.DoppioSalto),
            Condizione.GabbiaChiusa => !StatoPartita.CompanionLibero,
            Condizione.MontacarichiBloccato => !StatoPartita.MontacarichiSbloccato,
            Condizione.MontacarichiPronto => StatoPartita.MontacarichiSbloccato,
            _ => true,
        };
        return adatto && cavaliere.CorpoTocca(new Rect((Vector2)transform.position + area.position, area.size));
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube((Vector2)transform.position + area.center, area.size);
    }
}
