using UnityEngine;

/// <summary>
/// Presa sui muri e salto a muro. In aria, spingendo contro un muro, il cavaliere ci resta attaccato,
/// poi scivola piano verso il basso; col salto si stacca dal lato opposto.
/// La verticale la gestisce SaltoCavaliere, che chiama questi metodi. Senza l'abilità in AbilitaCavaliere non ci si attacca.
/// </summary>
[RequireComponent(typeof(Animator), typeof(MovimentoCavaliere))]
public class SaltoMuroCavaliere : MonoBehaviour
{
    [SerializeField, Min(0f), Tooltip("Per quanto resta fermo prima di iniziare a scivolare (secondi).")]
    float tenuta = 0.25f;

    [SerializeField, Min(0f), Tooltip("Velocità massima di scivolata, in unità al secondo.")]
    float velocitaScivolata = 2.5f;

    [SerializeField, Min(0f), Tooltip("Quanto in fretta la scivolata prende velocità, in unità al secondo quadrato.")]
    float accelerazione = 3f;

    [SerializeField, Min(0.1f), Tooltip("Altezza del salto dal muro, in unità.")]
    float altezzaSalto = 3f;

    [SerializeField, Min(0f), Tooltip("Dopo il salto, per quanto l'input non può riportare verso il muro (secondi).")]
    float spintaObbligata = 0.2f;

    [SerializeField, Min(0f), Tooltip("Per quanto va tenuta la direzione opposta al muro per lasciarsi cadere (secondi).")]
    float attesaDistacco = 0.15f;

    [SerializeField, Min(0f), Tooltip("Salendo più in fretta di così non ci si attacca: si finisce prima di salire (unità al secondo).")]
    float salitaMassimaPresa = 4f;

    [SerializeField, Min(0f), Tooltip("Sotto questa distanza da terra non ci si attacca (unità).")]
    float distanzaDaTerra = 0.5f;

    // Il muro deve toccare sia le mani sia i piedi, altrimenti il piede resterebbe appoggiato nel vuoto.
    const float AltezzaMani = 1.9f;
    const float AltezzaPiedi = 0.3f;

    Animator animator;
    MovimentoCavaliere movimento;
    AbilitaCavaliere abilita;

    float lato;             // lato del muro: -1 sinistra, 1 destra
    float inizioPresa;
    float velocita;         // velocità attuale della scivolata
    float tempoDistacco;    // da quanto si tiene la direzione opposta
    float fineSpinta;

    public bool Attaccato { get; private set; }
    public float AltezzaSalto => altezzaSalto;
    public float DistanzaDaTerra => distanzaDaTerra;

    void Awake()
    {
        animator = GetComponent<Animator>();
        movimento = GetComponent<MovimentoCavaliere>();
        abilita = GetComponent<AbilitaCavaliere>();
    }

    void OnDisable()
    {
        if (Attaccato)
            Stacca();
        movimento.DirezioneForzata = 0f;
    }

    void Update()
    {
        // Finita la spinta obbligata lo slancio continua finché non si preme una direzione.
        if (movimento.DirezioneForzata != 0f && Time.time >= fineSpinta && movimento.Direzione != 0f)
            movimento.DirezioneForzata = 0f;
    }

    /// <summary>Vero se il cavaliere, in aria, sta spingendo contro un muro a cui si può attaccare.</summary>
    public bool ProvaPresa(float velocitaVerticale)
    {
        // VersoBloccato: il fendente in salto va finito prima.
        if (!isActiveAndEnabled || movimento.Bloccato || movimento.VersoBloccato || velocitaVerticale > salitaMassimaPresa)
            return false;
        if (abilita != null && !abilita.Ha(Abilita.SaltoMuro))
            return false;
        float direzione = movimento.DirezioneEffettiva;
        return direzione != 0f && ToccaConManiEPiedi(direzione);
    }

    bool ToccaConManiEPiedi(float latoMuro) =>
        movimento.ToccaMuro(latoMuro, AltezzaMani) && movimento.ToccaMuro(latoMuro, AltezzaPiedi);

    public void Attacca()
    {
        lato = movimento.DirezioneEffettiva;
        Attaccato = true;
        inizioPresa = Time.time;
        velocita = 0f;
        tempoDistacco = 0f;
        movimento.DirezioneForzata = 0f;
        movimento.Gira(lato < 0f);
        movimento.Bloccato = true;

        // La clip tiene il mantello basso per la durata della tenuta, poi passa da sola a MuroScivolata.
        animator.Play(lato < 0f ? "MuroPresa_Sinistra" : "MuroPresa_Destra", 0, 0f);
    }

    /// <summary>Aggiorna la scivolata e restituisce di quanto si scende in questo fotogramma. Può lasciare il muro.</summary>
    public float Scivola()
    {
        tempoDistacco = movimento.Direzione == -lato ? tempoDistacco + Time.deltaTime : 0f;
        if (tempoDistacco > attesaDistacco || !ToccaConManiEPiedi(lato))
        {
            Stacca();
            return 0f;
        }

        if (Time.time >= inizioPresa + tenuta)
            velocita = Mathf.MoveTowards(velocita, velocitaScivolata, accelerazione * Time.deltaTime);
        return velocita * Time.deltaTime;
    }

    /// <summary>Si stacca saltando dal lato opposto al muro.</summary>
    public void Salta()
    {
        Stacca();
        movimento.DirezioneForzata = -lato;
        fineSpinta = Time.time + spintaObbligata;
        movimento.Gira(lato > 0f);
    }

    public void Stacca()
    {
        Attaccato = false;
        movimento.Bloccato = false;
    }
}
