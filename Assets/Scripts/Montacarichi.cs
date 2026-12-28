using Unity.Scripting.LifecycleManagement;
using UnityEngine;

/// <summary>
/// Fermata del montacarichi della torre, con la sua leva. Si sblocca per sempre colpendo la leva in cima;
/// poi, da ogni fermata, un colpo apre l'elenco e si sceglie dove andare.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Montacarichi : MonoBehaviour, IColpibile
{
    /// <summary>Tutte le fermate: scena, nome dell'oggetto e nome nell'elenco.</summary>
    [NoAutoStaticsCleanup]      // non cambia mai
    public static readonly (string scena, string oggetto, string nome)[] Fermate =
    {
        ("Torre", "Montacarichi_Cima", "Cima della torre"),
        ("Torre", "Montacarichi_Base", "Braciere della torre"),
        ("Giardini", "Montacarichi_Giardini", "I giardini"),
    };

    [SerializeField, Tooltip("Vero per la fermata in cima: la sua leva lo sblocca.")] bool sblocca;
    [SerializeField, Tooltip("Vero se la fermata si vede solo dopo averlo sbloccato.")] bool nascosta;
    [SerializeField, Tooltip("Parte che si inclina.")] Transform manico;

    const float Inclinazione = 35f, DurataScatto = 0.25f, PausaTraColpi = 0.9f;

    float tempo = float.PositiveInfinity;
    float ultimoColpo = float.NegativeInfinity;
    bool inViaggio;

    public bool Sblocca => sblocca;

    void Awake()
    {
        if (nascosta && !StatoPartita.MontacarichiSbloccato)
            gameObject.SetActive(false);
        Inclina(StatoPartita.MontacarichiSbloccato ? -Inclinazione : Inclinazione);
    }

    public void Colpisci(Vector2 punto, Vector2 direzione)
    {
        // Come per i bracieri: i colpi di fila dopo lo sblocco non aprono subito l'elenco.
        bool seguito = Time.time - ultimoColpo < PausaTraColpi;
        ultimoColpo = Time.time;
        if (inViaggio || seguito)
            return;
        if (StatoPartita.MontacarichiSbloccato)
        {
            MenuMontacarichi.Apri(name, Parti);
            return;
        }
        tempo = 0f;
        if (sblocca)
            StatoPartita.MontacarichiSbloccato = true;
    }

    void Parti((string scena, string oggetto, string nome) fermata)
    {
        var cavaliere = FindAnyObjectByType<VitaCavaliere>();
        if (cavaliere.Attuale == 0)
            return;
        inViaggio = true;
        TransizioneArea.Comandi.Disable();
        TransizioneArea.Avvia(fermata.nome, () =>
        {
            inViaggio = false;
            if (fermata.scena != gameObject.scene.name)
            {
                CambioArea.EntraDa(fermata.scena, cavaliere, fermata.oggetto);
                return;
            }
            Porta(cavaliere.transform, fermata.oggetto);
        });
    }

    /// <summary>Mette il cavaliere, e chi lo accompagna, davanti a una fermata di questa scena.</summary>
    public static void Porta(Transform cavaliere, string oggetto)
    {
        var fermata = GameObject.Find(oggetto);
        if (fermata == null)
            return;
        cavaliere.position = fermata.transform.position;
        Companion.Accompagna(cavaliere.position);
    }

    void Update()
    {
        if (tempo > DurataScatto)
            return;
        tempo += Time.deltaTime;
        float t = Mathf.Clamp01(tempo / DurataScatto);
        // Bloccato trema e basta.
        Inclina(StatoPartita.MontacarichiSbloccato
            ? Mathf.Lerp(Inclinazione, -Inclinazione, t)
            : Inclinazione + 6f * (1f - t) * Mathf.Sin(t * 6f * Mathf.PI));
    }

    void Inclina(float gradi) => manico.localRotation = Quaternion.Euler(0f, 0f, gradi);
}
