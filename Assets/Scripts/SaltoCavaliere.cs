using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Salto e doppio salto con l'azione Player/Jump, gravità e atterraggio sul livello Terreno.
/// Se c'è SaltoMuroCavaliere attivo, in aria ci si può appendere ai muri.
/// In aria il fotogramma dipende dalla velocità verticale, così l'animazione segue salti e cadute di ogni durata.
/// </summary>
[RequireComponent(typeof(Animator), typeof(MovimentoCavaliere))]
public class SaltoCavaliere : MonoBehaviour
{
    static readonly int ParametroFase = Animator.StringToHash("FaseSalto");
    static readonly int AriaDestra = Animator.StringToHash("SaltoAria_Destra");
    static readonly int AriaSinistra = Animator.StringToHash("SaltoAria_Sinistra");

    [SerializeField, Min(0.1f), Tooltip("Altezza del salto, in unità (1 unità = 16 pixel).")]
    float altezza = 3f;

    [SerializeField, Min(0.1f), Tooltip("Durata del salto in aria su terreno piano (secondi).")]
    float durata = 0.72f;

    [SerializeField, Min(0.1f), Tooltip("Altezza del secondo salto, da dove si preme il tasto in aria (unità).")]
    float altezzaDoppio = 2.5f;

    [SerializeField, Min(0f), Tooltip("Piegamento sulle gambe prima di staccarsi da terra (secondi).")]
    float stacco = 0.05f;

    [SerializeField, Min(0f), Tooltip("Il salto premuto poco prima di toccare terra resta valido per questo tempo (secondi).")]
    float memoriaTasto = 0.1f;

    [SerializeField, Min(0.1f), Tooltip("Velocità massima di caduta, in unità al secondo.")]
    float cadutaMassima = 20f;

    [SerializeField] LayerMask terreno = 1 << 6;

    [SerializeField, Min(0.1f), Tooltip("Larghezza dell'appoggio dei piedi, in unità.")]
    float larghezzaPiedi = 0.8f;

    // Il controllo del terreno parte da poco sopra i piedi.
    const float AltezzaControllo = 0.5f;
    const float SpessoreControllo = 0.1f;
    const float Tolleranza = 0.03f;
    // Altezza della testa sopra i piedi, per fermarsi contro i soffitti.
    const float AltezzaTesta = 2.3f;

    Animator animator;
    MovimentoCavaliere movimento;
    SaltoMuroCavaliere muro;
    AbilitaCavaliere abilita;
    InputAction salta;

    float velocitaVerticale;
    float scadenzaTasto = float.NegativeInfinity;
    float fineStacco;
    bool inStacco;
    bool doppioUsato;       // un solo doppio salto finché non si tocca terra

    public bool ATerra { get; private set; } = true;

    /// <summary>Vero dal piegamento sulle gambe fino all'atterraggio.</summary>
    public bool InCorso => inStacco || !ATerra;

    /// <summary>Vero dal secondo salto finché non tocca terra o un muro.</summary>
    public bool InDoppioSalto => doppioUsato && !ATerra;

    /// <summary>Vero mentre è appeso a un muro o ci scivola sopra.</summary>
    public bool SulMuro => muro != null && muro.Attaccato;

    /// <summary>Il salto è stato premuto da poco e aspetta di partire.</summary>
    public bool Richiesto => Time.time <= scadenzaTasto;

    bool HaDoppioSalto => abilita == null || abilita.Ha(Abilita.DoppioSalto);

    float Gravita => 8f * altezza / (durata * durata);
    float VelocitaIniziale => 4f * altezza / durata;
    float VelocitaDoppio => Mathf.Sqrt(2f * Gravita * altezzaDoppio);

    void Awake()
    {
        animator = GetComponent<Animator>();
        movimento = GetComponent<MovimentoCavaliere>();
        muro = GetComponent<SaltoMuroCavaliere>();
        abilita = GetComponent<AbilitaCavaliere>();
        salta = InputSystem.actions.FindAction("Player/Jump", throwIfNotFound: true);
    }

    void OnEnable() => salta.Enable();

    void OnDisable()
    {
        inStacco = false;
        doppioUsato = false;
        ATerra = true;
        velocitaVerticale = 0f;
        scadenzaTasto = float.NegativeInfinity;
    }

    /// <summary>Annulla la presa al muro, il piegamento o la salita in corso: se è in aria comincia a cadere.</summary>
    public void Interrompi()
    {
        if (SulMuro)
            muro.Stacca();
        inStacco = false;
        velocitaVerticale = Mathf.Min(velocitaVerticale, 0f);
        scadenzaTasto = float.NegativeInfinity;
        movimento.DirezioneForzata = 0f;
    }

    void Update()
    {
        if (salta.WasPressedThisFrame())
            scadenzaTasto = Time.time + memoriaTasto;

        if (ATerra)
            AggiornaATerra();
        if (!ATerra)
            AggiornaInAria();
    }

    void AggiornaATerra()
    {
        // Il terreno è finito sotto i piedi: si cade.
        if (!TrovaTerreno(Tolleranza, out _))
        {
            inStacco = false;
            ATerra = false;
            velocitaVerticale = 0f;
            return;
        }

        if (inStacco)
        {
            if (Time.time >= fineStacco)
            {
                inStacco = false;
                ATerra = false;
                velocitaVerticale = VelocitaIniziale;
                // Una seconda pressione durante il piegamento non deve sprecare il doppio salto.
                scadenzaTasto = float.NegativeInfinity;
            }
        }
        // Durante un attacco si aspetta che AttaccoCavaliere liberi il movimento.
        else if (Richiesto && !movimento.Bloccato)
        {
            scadenzaTasto = float.NegativeInfinity;
            inStacco = true;
            fineStacco = Time.time + stacco;
            animator.Play(movimento.VersoSinistra ? "SaltoStacco_Sinistra" : "SaltoStacco_Destra", 0, 0f);
        }
    }

    void AggiornaInAria()
    {
        if (SulMuro)
        {
            if (!Richiesto)
            {
                Scivola();
                return;
            }
            scadenzaTasto = float.NegativeInfinity;
            velocitaVerticale = Mathf.Sqrt(2f * Gravita * muro.AltezzaSalto);
            muro.Salta();
        }
        else if (muro != null && muro.ProvaPresa(velocitaVerticale) && !TrovaTerreno(muro.DistanzaDaTerra, out _))
        {
            muro.Attacca();
            velocitaVerticale = 0f;
            doppioUsato = false;
            return;
        }

        movimento.SpingiFuori();

        // Se si cade durante un attacco da terra si aspetta la fine del colpo; il fendente in salto invece non lo impedisce.
        if (Richiesto && !doppioUsato && HaDoppioSalto && !movimento.Bloccato)
            ProvaDoppioSalto();

        float dt = Time.deltaTime;
        float spostamento = velocitaVerticale * dt - 0.5f * Gravita * dt * dt;
        velocitaVerticale = Mathf.Max(velocitaVerticale - Gravita * dt, -cadutaMassima);

        if (spostamento < 0f && TrovaTerreno(-spostamento, out float quota))
        {
            Atterra(quota);
            return;
        }
        if (spostamento > 0f && TrovaSoffitto(spostamento, out float spazio))
        {
            spostamento = spazio;
            velocitaVerticale = 0f;
        }

        transform.Translate(0f, spostamento, 0f, Space.World);
        MostraAria();
    }

    void Scivola()
    {
        float discesa = muro.Scivola();
        if (TrovaTerreno(discesa, out float quota))
        {
            muro.Stacca();
            Atterra(quota);
            return;
        }
        transform.Translate(0f, -discesa, 0f, Space.World);
    }

    void ProvaDoppioSalto()
    {
        // Se si sta per toccare terra il tasto vale per il salto normale, che partirà all'atterraggio.
        float caduta = -velocitaVerticale * memoriaTasto + 0.5f * Gravita * memoriaTasto * memoriaTasto;
        if (velocitaVerticale < 0f && TrovaTerreno(caduta, out _))
        {
            scadenzaTasto = Time.time + memoriaTasto;
            return;
        }

        scadenzaTasto = float.NegativeInfinity;
        doppioUsato = true;
        // Premuto subito dopo lo stacco non deve rallentare la salita.
        velocitaVerticale = Mathf.Max(velocitaVerticale, VelocitaDoppio);
    }

    void MostraAria()
    {
        // 0 allo stacco, 0,5 nel punto più alto, 1 all'atterraggio.
        float fase = 0.5f - 0.5f * velocitaVerticale / VelocitaIniziale;
        animator.SetFloat(ParametroFase, Mathf.Clamp(fase, 0f, 0.999f));

        // Se si cade durante un attacco o si colpisce in salto, si lascia finire il colpo.
        int stato = movimento.VersoSinistra ? AriaSinistra : AriaDestra;
        if (!movimento.Bloccato && !movimento.VersoBloccato && animator.GetCurrentAnimatorStateInfo(0).shortNameHash != stato)
            animator.Play(stato, 0, 0f);
    }

    void Atterra(float quota)
    {
        Vector3 posizione = transform.position;
        posizione.y = quota;
        transform.position = posizione;
        velocitaVerticale = 0f;
        ATerra = true;
        doppioUsato = false;
        movimento.DirezioneForzata = 0f;

        if (movimento.Bloccato)
            return;
        // Se si sta correndo si riprende subito la corsa, senza piegarsi.
        string stato = movimento.Direzione != 0f ? "Corsetta" : "SaltoAtterraggio";
        animator.Play($"{stato}_{(movimento.VersoSinistra ? "Sinistra" : "Destra")}", 0, 0f);
    }

    bool TrovaTerreno(float distanza, out float quota)
    {
        var origine = (Vector2)transform.position + Vector2.up * (AltezzaControllo + SpessoreControllo * 0.5f);
        RaycastHit2D colpito = Physics2D.BoxCast(origine, new Vector2(larghezzaPiedi, SpessoreControllo), 0f,
            Vector2.down, AltezzaControllo + distanza, terreno);
        quota = colpito.point.y;
        return colpito.collider != null;
    }

    bool TrovaSoffitto(float distanza, out float spazio)
    {
        // Parte da metà del corpo, così non può cominciare già dentro il soffitto.
        float partenza = AltezzaTesta * 0.5f;
        var origine = (Vector2)transform.position + Vector2.up * (partenza - SpessoreControllo * 0.5f);
        RaycastHit2D colpito = Physics2D.BoxCast(origine, new Vector2(larghezzaPiedi, SpessoreControllo), 0f,
            Vector2.up, partenza + distanza, terreno);
        spazio = Mathf.Max(0f, colpito.distance - partenza);
        return colpito.collider != null;
    }
}
