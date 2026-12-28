using UnityEngine;

/// <summary>
/// Dardo del balestriere: vola dritto, ferisce il cavaliere e si ferma contro i muri.
/// Chi sta rotolando lo lascia passare. Lo sprite punta a destra.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Dardo : MonoBehaviour
{
    [SerializeField, Min(0.1f), Tooltip("Unità al secondo.")] float velocita = 12f;
    [SerializeField, Min(0.1f), Tooltip("Distanza dopo cui sparisce (unità).")] float portata = 18f;
    [SerializeField, Min(1), Tooltip("Tacche di vita tolte.")] int danno = 1;
    [SerializeField] Vector2 dimensioni = new Vector2(0.9f, 0.2f);
    [SerializeField, Min(0f), Tooltip("Per quanto resta piantato nel muro (secondi).")] float piantato = 0.6f;
    [SerializeField] LayerMask terreno = 1 << 6;

    DannoCavaliere cavaliere;
    float verso;
    float percorso;
    float tempoPiantato;
    bool fermo;

    public void Parti(Vector2 da, float lato, DannoCavaliere bersaglio)
    {
        transform.position = da;
        GetComponent<SpriteRenderer>().flipX = lato < 0f;
        cavaliere = bersaglio;
        verso = lato;
        percorso = 0f;
        tempoPiantato = 0f;
        fermo = false;
        gameObject.SetActive(true);
    }

    void Update()
    {
        if (fermo)
        {
            tempoPiantato += Time.deltaTime;
            if (tempoPiantato >= piantato)
                gameObject.SetActive(false);
            return;
        }

        float passo = velocita * Time.deltaTime;
        Vector2 prima = transform.position;
        // Il companion gli rotola incontro: scappando il dardo lo raggiungerebbe.
        float tratto = velocita * 0.2f;
        RaycastHit2D davanti = Physics2D.Raycast(prima, Vector2.right * verso, tratto, terreno);
        if (davanti)
            tratto = davanti.distance;
        Companion.Avverti(new Rect(prima.x + Mathf.Min(0f, verso * tratto), prima.y - dimensioni.y * 0.5f, tratto, dimensioni.y), 0f, -verso);
        RaycastHit2D muro = Physics2D.Raycast(prima, Vector2.right * verso, passo + dimensioni.x * 0.5f, terreno);
        if (muro)
            passo = Mathf.Max(0f, muro.distance - dimensioni.x * 0.5f);
        transform.Translate(verso * passo, 0f, 0f, Space.World);
        percorso += passo;

        // Tutto il tratto percorso: anche con pochi fotogrammi al secondo non salta oltre il cavaliere.
        var misura = new Vector2(dimensioni.x + passo, dimensioni.y);
        Vector2 centro = prima + new Vector2(verso * passo * 0.5f, 0f);
        var area = new Rect(centro - misura * 0.5f, misura);
        Companion.ColpisciArea(area, danno);
        if (cavaliere != null && !cavaliere.Protetto && cavaliere.CorpoTocca(area))
        {
            cavaliere.Subisci(danno, transform.position.x - verso);
            gameObject.SetActive(false);
        }
        else if (muro)
            fermo = true;
        else if (percorso >= portata)
            gameObject.SetActive(false);
    }
}
