using UnityEngine;

/// <summary>Fa rotolare il disegno in base a quanto l'oggetto si sposta in orizzontale.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Rotolamento : MonoBehaviour
{
    [SerializeField, Tooltip("Fotogrammi di un quarto di giro in senso orario: poi il disegno si ripete.")] Sprite[] fotogrammi;
    [SerializeField, Min(0.1f), Tooltip("Raggio su cui rotola (unità).")] float raggio = 0.8f;

    SpriteRenderer disegno;

    void Awake() => disegno = GetComponent<SpriteRenderer>();

    void LateUpdate()
    {
        float quarti = transform.position.x / raggio / (Mathf.PI * 0.5f);
        disegno.sprite = fotogrammi[Mathf.FloorToInt(Mathf.Repeat(quarti, 1f) * fotogrammi.Length) % fotogrammi.Length];
    }
}
