using UnityEngine;

/// <summary>
/// Sfondo quasi fermo rispetto all'inquadratura: segue la telecamera e resta appena indietro.
/// È un'immagine sola più larga dell'inquadratura, quindi il ritardo in orizzontale deve restare piccolo.
/// </summary>
[ExecuteAlways]
[DefaultExecutionOrder(100)]    // dopo TelecameraSegue
public class SfondoLontano : MonoBehaviour
{
    [SerializeField, Tooltip("Posizione della telecamera in cui lo sfondo è al suo posto: metà area, altezza del suolo.")]
    Vector2 riferimento = new Vector2(79.5f, 3.5f);

    [SerializeField, Tooltip("Centro dello sfondo rispetto alla telecamera nel punto di riferimento (unità).")]
    Vector2 scarto = new Vector2(0f, -0.875f);

    [SerializeField, Tooltip("Quanto resta indietro: 0 = incollato alla telecamera, 1 = fermo nel mondo.")]
    Vector2 ritardo = new Vector2(0.03f, 0.1f);

    void LateUpdate()
    {
        var telecamera = Camera.main;
        if (telecamera == null)
            return;
        Vector2 centro = telecamera.transform.position;
        transform.position = centro + scarto - Vector2.Scale(centro - riferimento, ritardo);
    }
}
