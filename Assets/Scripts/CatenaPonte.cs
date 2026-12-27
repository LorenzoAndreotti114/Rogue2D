using UnityEngine;

/// <summary>Catena tesa tra questo oggetto, fermo sul muro, e un punto del ponte che si muove.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class CatenaPonte : MonoBehaviour
{
    [SerializeField, Tooltip("Punto del ponte a cui è agganciata.")] Transform aggancio;

    SpriteRenderer disegno;

    void Awake() => disegno = GetComponent<SpriteRenderer>();

    // Dopo che il ponte si è mosso.
    void LateUpdate()
    {
        Vector2 verso = aggancio.position - transform.position;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(verso.y, verso.x) * Mathf.Rad2Deg);
        // Lo sprite parte dal bordo sinistro e si ripete in lunghezza.
        disegno.size = new Vector2(verso.magnitude, disegno.size.y);
    }
}
