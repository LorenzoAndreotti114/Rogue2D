using UnityEngine;

/// <summary>
/// Ponte incernierato sul lato del castello: parte alzato in verticale e si abbassa verso sinistra.
/// L'oggetto sta sulla cerniera e il ponte, da abbassato, si estende verso le x negative.
/// </summary>
public class PonteLevatoio : MonoBehaviour
{
    [SerializeField, Tooltip("Piano su cui si cammina, attivo solo a ponte abbassato.")] Collider2D piano;
    [SerializeField, Tooltip("Ferma il cavaliere sul bordo mentre il ponte scende, così non ci finisce sotto.")] Collider2D sbarramento;
    [SerializeField, Min(0.01f), Tooltip("Durata della discesa (secondi).")] float durata = 1.5f;

    const float GradiAlzato = -90f;

    float tempo;
    bool inMovimento;

    public bool Abbassato { get; private set; }

    void Awake()
    {
        piano.enabled = false;
        sbarramento.enabled = false;
        Ruota(GradiAlzato);
    }

    public void Abbassa()
    {
        if (inMovimento || Abbassato)
            return;
        inMovimento = true;
        tempo = 0f;
        sbarramento.enabled = true;
    }

    void Update()
    {
        if (!inMovimento)
            return;
        tempo += Time.deltaTime;
        float t = Mathf.Clamp01(tempo / durata);
        // Cade sempre più in fretta, come un peso.
        Ruota(GradiAlzato * (1f - t * t));
        if (t >= 1f)
            MettiAbbassato();
    }

    /// <summary>Abbassato del tutto, senza vederlo scendere.</summary>
    public void MettiAbbassato()
    {
        Ruota(0f);
        inMovimento = false;
        Abbassato = true;
        piano.enabled = true;
        sbarramento.enabled = false;
    }

    void Ruota(float gradi) => transform.localRotation = Quaternion.Euler(0f, 0f, gradi);
}
