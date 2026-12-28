using UnityEngine;

/// <summary>Gabbia in cui è rinchiuso il companion: dopo qualche colpo di spada si rompe e lui esce.</summary>
[RequireComponent(typeof(Collider2D))]
public class Gabbia : MonoBehaviour, IColpibile
{
    [SerializeField, Min(1), Tooltip("Colpi che servono per romperla.")] int colpi = 3;
    [SerializeField, Tooltip("Sbarre intere, davanti al prigioniero.")] SpriteRenderer sbarre;
    [SerializeField, Tooltip("Quello che resta quando è rotta.")] SpriteRenderer rotta;
    [SerializeField, Tooltip("Il prigioniero, solo disegnato.")] GameObject prigioniero;

    const float DurataTremito = 0.3f, AmpiezzaTremito = 0.12f;

    Vector3 posto;
    int restano;
    float tempo = float.PositiveInfinity;   // dall'ultimo colpo

    public bool Aperta { get; private set; }

    void Awake()
    {
        posto = sbarre.transform.localPosition;
        restano = colpi;
        // Tornando nella torre, o dopo la morte, chi è già libero resta libero.
        Mostra(StatoPartita.CompanionLibero);
    }

    public void Colpisci(Vector2 punto, Vector2 direzione)
    {
        if (Aperta)
            return;
        tempo = 0f;
        if (--restano > 0)
            return;
        Mostra(true);
        StatoPartita.CompanionLibero = true;
        StatoPartita.CompanionVita = Companion.VitaMassima;
        Companion.Accompagna(prigioniero.transform.position);
    }

    void Mostra(bool aperta)
    {
        Aperta = aperta;
        sbarre.enabled = !aperta;
        rotta.enabled = aperta;
        prigioniero.SetActive(!aperta);
    }

    void Update()
    {
        if (tempo > DurataTremito)
            return;
        tempo += Time.deltaTime;
        float resto = Mathf.Clamp01(1f - tempo / DurataTremito);
        sbarre.transform.localPosition = posto
            + Vector3.right * (AmpiezzaTremito * resto * Mathf.Sin(tempo / DurataTremito * 6f * Mathf.PI));
    }
}
