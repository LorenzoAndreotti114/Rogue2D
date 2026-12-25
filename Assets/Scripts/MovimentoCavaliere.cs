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
    static readonly int VersoSinistra = Animator.StringToHash("VersoSinistra");

    [SerializeField, Min(0f), Tooltip("Velocità della corsetta, in unità al secondo (1 unità = 16 pixel).")]
    float velocita = 5.5f;

    // Sotto questa soglia l'input della levetta analogica viene ignorato.
    const float SogliaInput = 0.1f;

    Animator animator;
    InputAction muovi;

    void Awake()
    {
        animator = GetComponent<Animator>();
        muovi = InputSystem.actions.FindAction("Player/Move", throwIfNotFound: true);
    }

    void OnEnable() => muovi.Enable();

    void Update()
    {
        float x = muovi.ReadValue<Vector2>().x;
        // Velocità piena anche in diagonale (per esempio W+D) o con la levetta a metà.
        float direzione = Mathf.Abs(x) > SogliaInput ? Mathf.Sign(x) : 0f;

        transform.Translate(direzione * velocita * Time.deltaTime, 0f, 0f, Space.World);

        animator.SetBool(InCorsa, direzione != 0f);
        // Da fermo resta girato dall'ultimo lato.
        if (direzione != 0f)
            animator.SetBool(VersoSinistra, direzione < 0f);
    }
}
