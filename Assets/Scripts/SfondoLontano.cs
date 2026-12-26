using UnityEngine;

/// <summary>
/// Livello dello sfondo: segue la telecamera e resta indietro di una parte del suo movimento.
/// Il disegno si ripete in orizzontale (SpriteRenderer in modalità Tiled), quindi può scorrere senza fine.
/// </summary>
[ExecuteAlways]
[DefaultExecutionOrder(100)]    // dopo TelecameraSegue
[RequireComponent(typeof(SpriteRenderer))]
public class SfondoLontano : MonoBehaviour
{
    [SerializeField, Tooltip("Posizione della telecamera in cui lo sfondo è al suo posto: metà area, altezza del suolo.")]
    Vector2 riferimento = new Vector2(79.5f, 3.5f);

    [SerializeField, Tooltip("Centro dello sfondo rispetto alla telecamera nel punto di riferimento (unità).")]
    Vector2 scarto = new Vector2(0f, -0.875f);

    [SerializeField, Tooltip("Quanto resta indietro: 0 = incollato alla telecamera, 1 = fermo nel mondo.")]
    Vector2 ritardo = new Vector2(0f, 0.1f);

    SpriteRenderer disegno;

    void OnEnable() => disegno = GetComponent<SpriteRenderer>();

    void LateUpdate()
    {
        var telecamera = Camera.main;
        if (telecamera == null || disegno.sprite == null)
            return;
        Vector2 centro = telecamera.transform.position;
        Vector2 indietro = Vector2.Scale(centro - riferimento, ritardo);

        // Il disegno si ripete ogni "passo": basta spostarlo al massimo di mezzo passo per lato.
        float passo = disegno.sprite.bounds.size.x;
        indietro.x = Mathf.Repeat(indietro.x + passo * 0.5f, passo) - passo * 0.5f;
        transform.position = centro + scarto - indietro;
    }
}
