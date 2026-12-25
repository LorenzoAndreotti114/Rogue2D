using UnityEngine;

/// <summary>Va avanti e indietro tra il punto di partenza e quello di arrivo, rallentando agli estremi.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class OstacoloMobile : MonoBehaviour
{
    [SerializeField, Tooltip("Punto di arrivo rispetto alla partenza, in unità.")] Vector2 spostamento = new Vector2(0f, 3f);
    [SerializeField, Min(0.1f), Tooltip("Durata di andata e ritorno (secondi).")] float durata = 2f;
    [SerializeField, Range(0f, 1f), Tooltip("Da che punto del giro comincia, per sfasare ostacoli vicini.")] float fase;

    Rigidbody2D corpo;
    Vector2 partenza;

    void Awake()
    {
        corpo = GetComponent<Rigidbody2D>();
        partenza = transform.position;
    }

    void FixedUpdate()
    {
        float giro = Time.fixedTime / durata + fase;
        corpo.MovePosition(partenza + spostamento * (0.5f - 0.5f * Mathf.Cos(giro * 2f * Mathf.PI)));
    }

    void OnDrawGizmos()
    {
        Vector3 inizio = Application.isPlaying ? (Vector3)partenza : transform.position;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(inizio, inizio + (Vector3)spostamento);
    }
}
