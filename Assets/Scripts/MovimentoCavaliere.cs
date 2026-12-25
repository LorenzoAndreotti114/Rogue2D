using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Muove il cavaliere in orizzontale con l'azione Player/Move e aggiorna l'Animator.
/// Muri e lati delle piattaforme (livello Terreno) lo fermano.
/// W e S vengono letti dall'azione ma non spostano il personaggio: la visuale è laterale.
/// </summary>
[RequireComponent(typeof(Animator))]
public class MovimentoCavaliere : MonoBehaviour
{
    static readonly int InCorsa = Animator.StringToHash("InCorsa");
    static readonly int ParametroVersoSinistra = Animator.StringToHash("VersoSinistra");

    [SerializeField, Min(0f), Tooltip("Velocità della corsetta, in unità al secondo (1 unità = 16 pixel).")]
    float velocita = 5.5f;

    [SerializeField] LayerMask terreno = 1 << 6;

    [SerializeField, Min(0.1f), Tooltip("Distanza dal centro del corpo a cui un muro ferma il cavaliere, in unità.")]
    float mezzaLarghezza = 0.6f;

    // Sotto questa soglia l'input della levetta analogica viene ignorato.
    const float SogliaInput = 0.1f;

    // Fascia del corpo che urta i muri, dai piedi in su. Parte poco sopra i piedi per non toccare il pavimento.
    const float BassoCorpo = 0.1f;
    const float AltoCorpo = 2.3f;
    const float AltoRannicchiato = 1.7f;
    const float SpessoreControllo = 0.02f;
    // Entro questa distanza il muro conta come toccato.
    const float TolleranzaContatto = 0.05f;

    Animator animator;
    InputAction muovi;

    /// <summary>Se è vero il cavaliere non cammina e non si gira (per esempio durante un attacco).</summary>
    public bool Bloccato { get; set; }

    /// <summary>Se è vero il cavaliere cammina ma non si gira (per esempio durante il fendente in salto).</summary>
    public bool VersoBloccato { get; set; }

    /// <summary>Se è vero il corpo è più basso e passa sotto gli ostacoli alti 2 unità (durante la capriola).</summary>
    public bool Rannicchiato { get; set; }

    /// <summary>Se non è 0 il cavaliere va da questo lato (-1 o 1) qualunque sia l'input (per esempio staccandosi da un muro).</summary>
    public float DirezioneForzata { get; set; }

    /// <summary>Lato verso cui si sta muovendo o spingendo: -1, 0 oppure 1.</summary>
    public float DirezioneEffettiva => Bloccato ? 0f : DirezioneForzata != 0f ? DirezioneForzata : Direzione;

    /// <summary>Lato chiesto dall'input in questo momento: -1, 0 oppure 1.</summary>
    public float Direzione
    {
        get
        {
            float x = muovi.ReadValue<Vector2>().x;
            // Velocità piena anche in diagonale (per esempio W+D) o con la levetta a metà.
            return Mathf.Abs(x) > SogliaInput ? Mathf.Sign(x) : 0f;
        }
    }

    public bool VersoSinistra { get; private set; }

    void Awake()
    {
        animator = GetComponent<Animator>();
        muovi = InputSystem.actions.FindAction("Player/Move", throwIfNotFound: true);
    }

    void OnEnable() => muovi.Enable();

    void Update()
    {
        float direzione = DirezioneEffettiva;

        Sposta(direzione * velocita * Time.deltaTime);

        animator.SetBool(InCorsa, direzione != 0f);
        // Da fermo resta girato dall'ultimo lato.
        if (direzione != 0f && !VersoBloccato)
            Gira(direzione < 0f);
    }

    /// <summary>Sposta il cavaliere in orizzontale, fermandolo contro i muri.</summary>
    public void Sposta(float passo)
    {
        if (passo == 0f)
            return;
        float lato = Mathf.Sign(passo);
        float consentito = Mathf.Clamp(SpazioLibero(lato, Mathf.Abs(passo)), 0f, Mathf.Abs(passo));
        transform.Translate(lato * consentito, 0f, 0f, Space.World);
    }

    /// <summary>
    /// Se il corpo sporge dentro il lato di una piattaforma (succede scendendo da un bordo, perché i piedi
    /// sono più stretti del corpo) lo spinge fuori un po' alla volta.
    /// </summary>
    public void SpingiFuori()
    {
        float massimo = velocita * Time.deltaTime;
        float destra = Mathf.Min(0f, SpazioLibero(1f, 0f));
        float sinistra = Mathf.Min(0f, SpazioLibero(-1f, 0f));
        transform.Translate(Mathf.Clamp(destra - sinistra, -massimo, massimo), 0f, 0f, Space.World);
    }

    /// <summary>Vero se dal lato indicato (-1 o 1) c'è un muro a contatto, all'altezza data sopra i piedi.</summary>
    public bool ToccaMuro(float lato, float altezza)
    {
        return Physics2D.Raycast((Vector2)transform.position + Vector2.up * altezza, Vector2.right * lato,
            mezzaLarghezza + TolleranzaContatto, terreno).collider != null;
    }

    /// <summary>Falso se sopra la testa c'è qualcosa che impedisce di stare in piedi.</summary>
    public bool PuoStareInPiedi()
    {
        var centro = (Vector2)transform.position + Vector2.up * ((BassoCorpo + AltoCorpo) * 0.5f);
        // Un po' più stretto del corpo: un muro a contatto non conta.
        var dimensioni = new Vector2(2f * (mezzaLarghezza - SpessoreControllo), AltoCorpo - BassoCorpo);
        return Physics2D.OverlapBox(centro, dimensioni, 0f, terreno) == null;
    }

    // Spazio tra il fianco del cavaliere e il muro, al massimo pari a distanza; negativo se il corpo è già dentro.
    float SpazioLibero(float lato, float distanza)
    {
        float alto = Rannicchiato ? AltoRannicchiato : AltoCorpo;
        var centro = (Vector2)transform.position + Vector2.up * ((BassoCorpo + alto) * 0.5f);
        var dimensioni = new Vector2(SpessoreControllo, alto - BassoCorpo);
        RaycastHit2D colpito = Physics2D.BoxCast(centro, dimensioni, 0f, Vector2.right * lato, mezzaLarghezza + distanza, terreno);
        if (colpito.collider == null)
            return distanza;
        return colpito.distance + SpessoreControllo * 0.5f - mezzaLarghezza;
    }

    public void Gira(bool versoSinistra)
    {
        VersoSinistra = versoSinistra;
        animator.SetBool(ParametroVersoSinistra, versoSinistra);
    }
}
