using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Muove il cavaliere in orizzontale con l'azione Player/Move e aggiorna l'Animator.
/// W e S vengono letti dall'azione ma non spostano il personaggio: la visuale è laterale.
/// </summary>
[RequireComponent(typeof(Animator))]
public class MovimentoCavaliere : MonoBehaviour
{
    static readonly int InCorsa = Animator.StringToHash("InCorsa");
    static readonly int ParametroVersoSinistra = Animator.StringToHash("VersoSinistra");

    [SerializeField, Min(0f), Tooltip("Velocità della corsetta, in unità al secondo (1 unità = 16 pixel).")]
    float velocita = 5.5f;

    // Sotto questa soglia l'input della levetta analogica viene ignorato.
    const float SogliaInput = 0.1f;

    Animator animator;
    InputAction muovi;

    /// <summary>Se è vero il cavaliere non cammina e non si gira (per esempio durante un attacco).</summary>
    public bool Bloccato { get; set; }

    /// <summary>Se è vero il cavaliere cammina ma non si gira (per esempio durante il fendente in salto).</summary>
    public bool VersoBloccato { get; set; }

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
        float direzione = Bloccato ? 0f : Direzione;

        transform.Translate(direzione * velocita * Time.deltaTime, 0f, 0f, Space.World);

        animator.SetBool(InCorsa, direzione != 0f);
        // Da fermo resta girato dall'ultimo lato.
        if (direzione != 0f && !VersoBloccato)
            Gira(direzione < 0f);
    }

    public void Gira(bool versoSinistra)
    {
        VersoSinistra = versoSinistra;
        animator.SetBool(ParametroVersoSinistra, versoSinistra);
    }
}
