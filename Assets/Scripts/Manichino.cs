using UnityEngine;

/// <summary>Manichino di prova: quando viene colpito oscilla, si tinge di rosso e sanguina. Non muore mai.</summary>
[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class Manichino : MonoBehaviour, IColpibile
{
    [SerializeField] SchizziSangue sangue;
    [SerializeField, Min(0f), Tooltip("Inclinazione massima, in gradi.")] float oscillazione = 7f;
    [SerializeField, Min(0.01f)] float durata = 0.5f;
    [SerializeField] Color coloreColpito = new Color(1f, 0.45f, 0.45f);

    const float DurataTinta = 0.1f;

    SpriteRenderer disegno;
    float tempo = float.PositiveInfinity;
    float verso;

    /// <summary>Quanti colpi ha preso da inizio partita.</summary>
    public int ColpiRicevuti { get; private set; }

    void Awake() => disegno = GetComponent<SpriteRenderer>();

    public void Colpisci(Vector2 punto, Vector2 direzione)
    {
        ColpiRicevuti++;
        tempo = 0f;
        verso = direzione.x < 0f ? 1f : -1f;
        sangue.Schizza(punto, direzione);
    }

    void Update()
    {
        if (tempo > durata)
            return;

        tempo += Time.deltaTime;
        float smorzamento = Mathf.Clamp01(1f - tempo / durata);
        float angolo = verso * oscillazione * smorzamento * smorzamento * Mathf.Cos(tempo / durata * 4f * Mathf.PI);
        transform.rotation = Quaternion.Euler(0f, 0f, angolo);
        disegno.color = tempo < DurataTinta ? coloreColpito : Color.white;
    }
}
