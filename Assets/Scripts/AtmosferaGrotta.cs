using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// La grotta del segreto quando ci si è dentro: i funghi fanno luce, le gocce cadono e il fondo scorre piano.
/// Da fuori è tutto spento, altrimenti la luce si vedrebbe sul muro finto e svelerebbe il segreto.
/// </summary>
public class AtmosferaGrotta : MonoBehaviour
{
    [SerializeField, Tooltip("Parete più lontana.")] Transform fondo;
    [SerializeField, Tooltip("Ogni figlio ha la sua luce.")] Transform funghi;
    [SerializeField, Tooltip("Ogni figlio è una goccia nel punto da cui cade; suo figlio è lo schizzo, dove si rompe.")] Transform gocce;

    [SerializeField, Min(0f)] float intensita = 1.1f;
    [SerializeField, Range(0f, 1f), Tooltip("Quanto varia la luce.")] float variazione = 0.15f;
    [SerializeField, Min(0.1f), Tooltip("Ogni quanto varia (secondi).")] float durataLuce = 3f;
    [SerializeField, Min(0.1f), Tooltip("Ogni quanto cade ogni goccia (secondi).")] float durataGoccia = 2.7f;
    [SerializeField, Range(0f, 1f), Tooltip("Quanto il fondo segue la telecamera: 0 = fermo nel mondo.")] float scorrimento = 0.1f;

    // Il disegno del fondo è più largo della grotta di 2 unità per lato.
    const float ScorrimentoMassimo = 1.5f;
    const float Gravita = 18f;
    const float DurataSchizzo = 0.12f;

    Light2D[] luci;
    Vector3 postoFondo;
    Vector3[] partenze, arrivi;
    float quanto;

    void Awake()
    {
        luci = funghi.GetComponentsInChildren<Light2D>(true);
        postoFondo = fondo.position;
        partenze = new Vector3[gocce.childCount];
        arrivi = new Vector3[gocce.childCount];
        for (int i = 0; i < partenze.Length; i++)
        {
            partenze[i] = gocce.GetChild(i).position;
            arrivi[i] = gocce.GetChild(i).GetChild(0).position;
        }
    }

    /// <summary>0 = vista da fuori, tutto spento; 1 = ci si è dentro.</summary>
    public void Mostra(float quanto)
    {
        this.quanto = quanto;
        enabled = quanto > 0f;
        funghi.gameObject.SetActive(enabled);
        gocce.gameObject.SetActive(enabled);
    }

    void LateUpdate()
    {
        for (int i = 0; i < luci.Length; i++)
            luci[i].intensity = quanto * intensita * (1f + variazione * Mathf.Sin(2f * Mathf.PI * (Time.time / durataLuce + i * 0.37f)));

        float lontano = (Camera.main.transform.position.x - postoFondo.x) * scorrimento;
        fondo.position = postoFondo + Vector3.right * Mathf.Clamp(lontano, -ScorrimentoMassimo, ScorrimentoMassimo);

        for (int i = 0; i < partenze.Length; i++)
            Cade(gocce.GetChild(i), partenze[i], arrivi[i], Mathf.Repeat(Time.time + durataGoccia * i * 0.37f, durataGoccia));
    }

    static void Cade(Transform goccia, Vector3 partenza, Vector3 arrivo, float tempo)
    {
        float durata = Mathf.Sqrt(2f * (partenza.y - arrivo.y) / Gravita);
        Transform schizzo = goccia.GetChild(0);
        goccia.position = partenza + Vector3.down * (0.5f * Gravita * Mathf.Min(tempo, durata) * Mathf.Min(tempo, durata));
        goccia.GetComponent<SpriteRenderer>().enabled = tempo < durata;
        schizzo.GetComponent<SpriteRenderer>().enabled = tempo >= durata && tempo < durata + DurataSchizzo;
        schizzo.position = arrivo + Vector3.right * 0.125f;
    }
}
