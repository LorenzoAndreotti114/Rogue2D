using UnityEngine;

/// <summary>Decorazione che ripete i suoi fotogrammi senza fine, sfasata in base alla posizione: due vicine non si muovono insieme.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class AnimazioneContinua : MonoBehaviour
{
    [SerializeField] Sprite[] fotogrammi;
    [SerializeField, Min(0.01f), Tooltip("Durata di tutto il giro (secondi).")] float durata = 3.7f;

    SpriteRenderer disegno;
    float fase;

    void Awake()
    {
        disegno = GetComponent<SpriteRenderer>();
        fase = transform.position.x * 0.17f;
    }

    void Update() =>
        disegno.sprite = fotogrammi[(int)(Mathf.Repeat(Time.time / durata + fase, 1f) * fotogrammi.Length) % fotogrammi.Length];
}
