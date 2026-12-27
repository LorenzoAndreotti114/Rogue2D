using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Braciere del teletrasporto, uno per area. Un colpo di spada lo accende;
/// colpendolo da acceso si apre l'elenco delle zone in cui si può andare.
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class Braciere : MonoBehaviour, IColpibile
{
    [SerializeField, Tooltip("Nome della zona nell'elenco.")] string nomeZona;
    [SerializeField, Tooltip("Dal braciere spento alla fiamma: il primo fotogramma è quello spento.")] Sprite[] accensione;
    [SerializeField, Tooltip("Fiamma accesa, in ciclo.")] Sprite[] fiamma;
    [SerializeField] Light2D luce;
    [SerializeField, Min(0.01f), Tooltip("Durata di ogni fotogramma (secondi).")] float ritmo = 0.09f;
    [SerializeField, Tooltip("Dove compare chi arriva, rispetto al braciere (unità).")] Vector2 arrivo = new Vector2(-2.25f, 0f);

    // Più lungo della distanza tra due colpi della combo: i colpi che seguono l'accensione non aprono l'elenco.
    const float PausaTraColpi = 0.9f;

    SpriteRenderer disegno;
    float intensita;
    float tempo;            // dall'accensione
    float ultimoColpo = float.NegativeInfinity;
    bool inViaggio;

    string Scena => gameObject.scene.name;

    public bool Acceso { get; private set; }

    /// <summary>Dove compare chi si teletrasporta qui, in coordinate mondo.</summary>
    public Vector3 Arrivo => transform.position + (Vector3)arrivo;

    void Awake()
    {
        disegno = GetComponent<SpriteRenderer>();
        intensita = luce.intensity;
        Acceso = StatoPartita.BraciereAcceso(Scena);
        // Già acceso in precedenza: niente vampata.
        tempo = Acceso ? accensione.Length * ritmo : 0f;
        Mostra();
    }

    public void Colpisci(Vector2 punto, Vector2 direzione)
    {
        bool seguito = Time.time - ultimoColpo < PausaTraColpi;
        ultimoColpo = Time.time;
        if (inViaggio || seguito)
            return;
        if (Acceso)
        {
            MenuTeletrasporto.Apri(Scena, Parti);
            return;
        }
        Acceso = true;
        StatoPartita.AccendiBraciere(Scena, nomeZona);
    }

    void Parti(string scena, string nome)
    {
        var cavaliere = FindAnyObjectByType<VitaCavaliere>();
        if (cavaliere.Attuale == 0)
            return;
        inViaggio = true;
        TransizioneArea.Comandi.Disable();
        TransizioneArea.Avvia(nome, () => CambioArea.Teletrasporta(scena, cavaliere));
    }

    void Update()
    {
        if (!Acceso)
            return;
        tempo += Time.deltaTime;
        Mostra();
    }

    void Mostra()
    {
        int fotogramma = (int)(tempo / ritmo);
        disegno.sprite = fotogramma < accensione.Length
            ? accensione[fotogramma]
            : fiamma[(fotogramma - accensione.Length) % fiamma.Length];
        float quanto = Mathf.Clamp01(tempo / (accensione.Length * ritmo));
        luce.intensity = Acceso ? intensita * quanto * (1f - 0.2f * Mathf.PerlinNoise(tempo * 3f, 0f)) : 0f;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(Arrivo, 0.25f);
    }
}
