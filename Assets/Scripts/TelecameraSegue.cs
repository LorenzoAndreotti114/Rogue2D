using UnityEngine;

/// <summary>
/// La telecamera segue il cavaliere restando dentro i limiti dell'area.
/// In verticale si sposta quando lui è a terra o sul muro, così un salto sul posto non fa ballare l'inquadratura.
/// </summary>
[RequireComponent(typeof(Camera))]
public class TelecameraSegue : MonoBehaviour
{
    [SerializeField] SaltoCavaliere bersaglio;

    [SerializeField, Tooltip("Centro dell'inquadratura rispetto ai piedi del cavaliere, in unità.")]
    Vector2 scarto = new Vector2(0f, 3.5f);

    [SerializeField, Min(0f), Tooltip("Ritardo con cui segue in orizzontale (secondi).")] float ritardoOrizzontale = 0.1f;
    [SerializeField, Min(0f), Tooltip("Ritardo con cui segue in verticale (secondi).")] float ritardoVerticale = 0.2f;

    [SerializeField, Min(0f), Tooltip("In aria la telecamera sale solo oltre questa altezza sopra l'ultimo appoggio (unità).")]
    float salitaLibera = 4f;
    [SerializeField, Min(0f), Tooltip("In aria la telecamera scende solo oltre questa distanza sotto l'ultimo appoggio (unità).")]
    float discesaLibera = 1f;

    [SerializeField, Tooltip("Parte di mondo che si può inquadrare.")] Rect limiti = new Rect(-20f, -14f, 60f, 40f);

    // Oltre questa distanza (per esempio ricominciando dopo la morte) si sposta di colpo.
    const float DistanzaSalto = 20f;

    Camera telecamera;
    float quota;            // ultima altezza seguita
    Vector2 velocita;

    /// <summary>Parte di mondo che si può inquadrare, in coordinate mondo.</summary>
    public Rect Limiti { get => limiti; set => limiti = value; }

    void Awake() => telecamera = GetComponent<Camera>();

    void Start()
    {
        quota = bersaglio.transform.position.y;
        Sistema(Meta());
    }

    void LateUpdate()
    {
        Vector2 meta = Meta();
        Vector2 attuale = transform.position;
        if ((meta - attuale).sqrMagnitude > DistanzaSalto * DistanzaSalto)
        {
            quota = bersaglio.transform.position.y;
            velocita = Vector2.zero;
            Sistema(Meta());
            return;
        }
        Sistema(new Vector2(
            Mathf.SmoothDamp(attuale.x, meta.x, ref velocita.x, ritardoOrizzontale),
            Mathf.SmoothDamp(attuale.y, meta.y, ref velocita.y, ritardoVerticale)));
    }

    Vector2 Meta()
    {
        Vector2 piedi = bersaglio.transform.position;
        quota = bersaglio.ATerra || bersaglio.SulMuro
            ? piedi.y
            : Mathf.Clamp(quota, piedi.y - salitaLibera, piedi.y + discesaLibera);

        float mezzaAltezza = telecamera.orthographicSize;
        float mezzaLarghezza = mezzaAltezza * telecamera.aspect;
        return new Vector2(
            Limita(piedi.x + scarto.x, limiti.xMin + mezzaLarghezza, limiti.xMax - mezzaLarghezza),
            Limita(quota + scarto.y, limiti.yMin + mezzaAltezza, limiti.yMax - mezzaAltezza));
    }

    // Se l'area è più piccola dell'inquadratura resta al centro.
    static float Limita(float valore, float minimo, float massimo) =>
        minimo > massimo ? (minimo + massimo) * 0.5f : Mathf.Clamp(valore, minimo, massimo);

    void Sistema(Vector2 posizione) =>
        transform.position = new Vector3(posizione.x, posizione.y, transform.position.z);

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(limiti.center, limiti.size);
    }
}
