using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Capriola con tuffo, solo da terra, con l'azione Player/Capriola.
/// Finché è in corso il cavaliere non cammina, non si gira, non salta e non attacca.
/// Rotolando passa sotto gli ostacoli bassi; se alla fine non può rialzarsi, continua finché c'è spazio.
/// </summary>
[RequireComponent(typeof(Animator), typeof(MovimentoCavaliere), typeof(SaltoCavaliere))]
public class CapriolaCavaliere : MonoBehaviour
{
    static readonly int InCorsa = Animator.StringToHash("InCorsa");

    [SerializeField, Min(0f), Tooltip("Distanza coperta, in unità (1 unità = 16 pixel).")]
    float distanza = 6f;

    [SerializeField, Min(0.1f), Tooltip("Durata in secondi. L'animazione si adatta da sola.")]
    float durata = 0.6f;

    [SerializeField, Range(0f, 1f), Tooltip("0 = velocità costante; più è alto, più il tuffo è veloce e la fine è lenta.")]
    float slancio = 0.25f;

    [SerializeField, Min(0f), Tooltip("La capriola premuta poco prima di poterla fare resta valida per questo tempo (secondi).")]
    float memoriaTasto = 0.1f;

    // Durata delle clip Cavaliere_Capriola.
    const float DurataClip = 0.6f;

    Animator animator;
    MovimentoCavaliere movimento;
    SaltoCavaliere salto;
    AbilitaCavaliere abilita;
    InputAction capriola;

    float scadenzaTasto = float.NegativeInfinity;
    float avanzamento;      // da 0 a 1

    /// <summary>Vero dal tuffo a quando si rialza. In questo tempo i nemici non devono ferire né fermare il cavaliere.</summary>
    public bool InCorso { get; private set; }

    /// <summary>La capriola è stata premuta da poco e aspetta di partire.</summary>
    public bool Richiesta => Time.time <= scadenzaTasto;

    void Awake()
    {
        animator = GetComponent<Animator>();
        movimento = GetComponent<MovimentoCavaliere>();
        salto = GetComponent<SaltoCavaliere>();
        abilita = GetComponent<AbilitaCavaliere>();
        capriola = InputSystem.actions.FindAction("Player/Capriola", throwIfNotFound: true);
    }

    void OnEnable() => capriola.Enable();

    void OnDisable() => Interrompi();

    /// <summary>Annulla la capriola in corso e quella prenotata.</summary>
    public void Interrompi()
    {
        scadenzaTasto = float.NegativeInfinity;
        if (InCorso)
            Libera();
    }

    void Update()
    {
        // In aria, o senza l'abilità, il tasto non fa niente.
        if (capriola.WasPressedThisFrame() && salto.ATerra && (abilita == null || abilita.Ha(Abilita.Capriola)))
            scadenzaTasto = Time.time + memoriaTasto;

        if (InCorso)
            Avanza();
        // Durante un attacco si aspetta che AttaccoCavaliere liberi il movimento.
        else if (Richiesta && !salto.InCorso && !movimento.Bloccato)
            Inizia();
    }

    void Inizia()
    {
        scadenzaTasto = float.NegativeInfinity;
        InCorso = true;
        avanzamento = 0f;

        float direzione = movimento.Direzione;
        if (direzione != 0f)
            movimento.Gira(direzione < 0f);
        movimento.Bloccato = true;
        movimento.Rannicchiato = true;

        animator.speed = DurataClip / durata;
        animator.Play(movimento.VersoSinistra ? "Capriola_Sinistra" : "Capriola_Destra", 0, 0f);
    }

    void Avanza()
    {
        // Il terreno è finito: si cade, e l'animazione la sceglie SaltoCavaliere.
        if (!salto.ATerra)
        {
            Libera();
            return;
        }

        float passo;
        if (avanzamento < 1f)
        {
            float prima = Percorso(avanzamento);
            avanzamento = Mathf.Min(1f, avanzamento + Time.deltaTime / durata);
            passo = (Percorso(avanzamento) - prima) * distanza;
        }
        else
        {
            passo = distanza / durata * Time.deltaTime;
        }
        float partenza = transform.position.x;
        movimento.Sposta(movimento.VersoSinistra ? -passo : passo);

        if (avanzamento < 1f)
            return;
        // Sotto un soffitto basso continua rannicchiato, a meno che non sia bloccato da un muro.
        if (movimento.PuoStareInPiedi() || Mathf.Approximately(transform.position.x, partenza))
            Termina();
        else
            animator.speed = 0f;
    }

    float Percorso(float t) => (1f + slancio) * t - slancio * t * t;

    void Termina()
    {
        Libera();
        // Se si tiene premuta una direzione si riprende subito la corsa.
        float direzione = movimento.Direzione;
        if (direzione != 0f)
            movimento.Gira(direzione < 0f);
        animator.SetBool(InCorsa, direzione != 0f);
        string stato = direzione != 0f ? "Corsetta" : "Idle";
        animator.Play($"{stato}_{(movimento.VersoSinistra ? "Sinistra" : "Destra")}", 0, 0f);
    }

    void Libera()
    {
        InCorso = false;
        animator.speed = 1f;
        movimento.Bloccato = false;
        movimento.Rannicchiato = false;
    }
}
