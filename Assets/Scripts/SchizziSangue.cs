using UnityEngine;

/// <summary>
/// Schizzi di sangue in pixel art: particelle quadrate da 1 a 3 pixel che partono nella
/// direzione del colpo, cadono e restano a terra per un po' prima di svanire.
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class SchizziSangue : MonoBehaviour
{
    [SerializeField, Min(1)] int gocce = 34;
    [SerializeField, Range(0f, 90f), Tooltip("Apertura del getto per lato, in gradi.")] float apertura = 28f;
    [SerializeField, Min(0f)] float velocitaMinima = 2f;
    [SerializeField, Min(0f)] float velocitaMassima = 11f;
    [SerializeField]
    Color32[] colori =
    {
        new Color32(74, 4, 12, 255),
        new Color32(122, 8, 16, 255),
        new Color32(168, 14, 20, 255),
        new Color32(206, 28, 28, 255),
    };

    const float Pixel = 1f / 16f;

    ParticleSystem particelle;

    void Awake() => particelle = GetComponent<ParticleSystem>();

    public void Schizza(Vector2 punto, Vector2 direzione)
    {
        float angolo = Mathf.Atan2(direzione.y, direzione.x) * Mathf.Rad2Deg;
        for (int i = 0; i < gocce; i++)
        {
            // La maggior parte resta vicina all'asse del colpo, le più veloci sono le più piccole.
            float scarto = (Random.value + Random.value - 1f) * apertura;
            float spinta = Random.value;
            float radianti = (angolo + scarto) * Mathf.Deg2Rad;
            var verso = new Vector2(Mathf.Cos(radianti), Mathf.Sin(radianti));
            int lato = spinta > 0.65f ? 1 : Random.Range(1, 4);

            particelle.Emit(new ParticleSystem.EmitParams
            {
                position = punto + Random.insideUnitCircle * 0.15f,
                velocity = verso * Mathf.Lerp(velocitaMinima, velocitaMassima, spinta),
                startSize = lato * Pixel,
                startColor = colori[Random.Range(0, colori.Length)],
                startLifetime = Random.Range(4f, 7f),
            }, 1);
        }
    }
}
