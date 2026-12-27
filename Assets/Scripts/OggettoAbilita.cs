using UnityEngine;

/// <summary>Oggetto sospeso che dà un'abilità al cavaliere che lo tocca, poi sparisce.</summary>
public class OggettoAbilita : MonoBehaviour
{
    [SerializeField] Abilita abilita;
    [SerializeField, Tooltip("Area in cui si raccoglie, centrata sull'oggetto (unità).")] Vector2 area = Vector2.one;
    [SerializeField, Min(0f), Tooltip("Di quanto sale e scende (unità).")] float ondeggio = 0.15f;

    const float DurataOndeggio = 2f;

    DannoCavaliere cavaliere;
    Vector3 posto;

    void Start()
    {
        cavaliere = FindAnyObjectByType<DannoCavaliere>();
        posto = transform.position;
        // Tornando in un'area già visitata non deve ricomparire.
        if (cavaliere != null && cavaliere.TryGetComponent(out AbilitaCavaliere possedute) && possedute.Ha(abilita))
            gameObject.SetActive(false);
    }

    void Update()
    {
        transform.position = posto + Vector3.up * (ondeggio * Mathf.Sin(Time.time / DurataOndeggio * 2f * Mathf.PI));

        if (cavaliere == null || !cavaliere.CorpoTocca(new Rect((Vector2)posto - area * 0.5f, area)))
            return;
        if (cavaliere.TryGetComponent(out AbilitaCavaliere possedute))
            possedute.Sblocca(abilita);
        gameObject.SetActive(false);
    }
}
