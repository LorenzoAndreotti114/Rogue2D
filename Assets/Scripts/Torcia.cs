using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>Torcia a muro: la fiamma scorre tra i fotogrammi e la luce trema un poco, sfasata da torcia a torcia.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Torcia : MonoBehaviour
{
    [SerializeField] Sprite[] fiamma;
    [SerializeField] Light2D luce;
    [SerializeField, Min(0.01f), Tooltip("Durata di ogni fotogramma (secondi).")] float ritmo = 0.12f;
    [SerializeField, Range(0f, 1f), Tooltip("Di quanto cala la luce al massimo.")] float tremolio = 0.2f;
    [SerializeField, Min(0f), Tooltip("Quanto in fretta trema la luce.")] float frequenza = 3f;

    SpriteRenderer disegno;
    float intensita;
    float fase;

    void Awake()
    {
        disegno = GetComponent<SpriteRenderer>();
        intensita = luce.intensity;
        // Dipende dalla posizione: due torce vicine non tremano insieme.
        fase = transform.position.x * 1.7f + transform.position.y;
    }

    void Update()
    {
        float tempo = Time.time + fase;
        disegno.sprite = fiamma[(int)Mathf.Repeat(tempo / ritmo, fiamma.Length)];
        luce.intensity = intensita * (1f - tremolio * Mathf.PerlinNoise(tempo * frequenza, fase));
    }
}
