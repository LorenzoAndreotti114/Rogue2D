using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fa male al cavaliere quando tocca qualcosa con FerisceAlContatto: perde vita, viene spinto via,
/// per un attimo non risponde ai comandi e poi lampeggia finché non può essere ferito di nuovo.
/// Durante la capriola è protetto.
/// </summary>
[RequireComponent(typeof(Animator), typeof(SpriteRenderer), typeof(VitaCavaliere))]
[RequireComponent(typeof(MovimentoCavaliere), typeof(SaltoCavaliere))]
[RequireComponent(typeof(AttaccoCavaliere), typeof(CapriolaCavaliere))]
public class DannoCavaliere : MonoBehaviour
{
    static readonly int InCorsa = Animator.StringToHash("InCorsa");

    [SerializeField, Min(0f), Tooltip("Di quanto viene spinto via, in unità (1 unità = 16 pixel).")]
    float spinta = 1.5f;

    [SerializeField, Min(0.01f), Tooltip("Per quanto non risponde ai comandi (secondi). L'animazione si adatta da sola.")]
    float stordimento = 0.3f;

    [SerializeField, Min(0f), Tooltip("Per quanto non può essere ferito di nuovo, contando anche lo stordimento (secondi).")]
    float protezione = 1f;

    [Header("Corpo che può essere ferito, rispetto ai piedi")]
    [SerializeField] Vector2 centroCorpo = new Vector2(0f, 1.15f);
    [SerializeField, Tooltip("Più stretto della distanza a cui si ferma chi attacca, così colpendo non ci si ferisce.")]
    Vector2 dimensioniCorpo = new Vector2(0.9f, 2.1f);

    [Header("Lampeggio")]
    [SerializeField, Min(0.01f), Tooltip("Durata di ogni fase, trasparente o piena (secondi).")] float ritmo = 0.08f;
    [SerializeField, Range(0f, 1f)] float trasparenza = 0.35f;

    // Durata delle clip Cavaliere_Danno.
    const float DurataClip = 0.3f;

    readonly List<Collider2D> toccati = new List<Collider2D>();

    Animator animator;
    SpriteRenderer disegno;
    VitaCavaliere vita;
    MovimentoCavaliere movimento;
    SaltoCavaliere salto;
    AttaccoCavaliere attacco;
    CapriolaCavaliere capriola;
    MorteCavaliere morte;

    float tempo = float.PositiveInfinity;   // dall'ultimo colpo subito
    float verso;                            // lato verso cui viene spinto
    float distanza;                         // di quanto viene spinto questa volta
    float ripresa;                          // valore di tempo da rimettere dopo una spinta senza danno
    bool soloSpinta;

    /// <summary>Vero finché è stordito dal colpo e non risponde ai comandi.</summary>
    public bool InCorso { get; private set; }

    /// <summary>Vero quando niente può ferirlo.</summary>
    public bool Protetto => tempo < protezione || capriola.InCorso || Morto;

    bool Morto => morte != null && morte.InCorso;

    void Awake()
    {
        animator = GetComponent<Animator>();
        disegno = GetComponent<SpriteRenderer>();
        vita = GetComponent<VitaCavaliere>();
        movimento = GetComponent<MovimentoCavaliere>();
        salto = GetComponent<SaltoCavaliere>();
        attacco = GetComponent<AttaccoCavaliere>();
        capriola = GetComponent<CapriolaCavaliere>();
        morte = GetComponent<MorteCavaliere>();
    }

    void OnDisable()
    {
        if (InCorso)
            Libera();
        tempo = float.PositiveInfinity;
        Mostra(1f);
    }

    void Update()
    {
        if (InCorso)
            Arretra();
        else
            tempo += Time.deltaTime;

        if (!Protetto)
            CercaContatto();

        bool velato = !InCorso && !Morto && tempo < protezione && Mathf.Repeat(tempo - stordimento, 2f * ritmo) < ritmo;
        Mostra(velato ? trasparenza : 1f);
    }

    void CercaContatto()
    {
        Physics2D.OverlapBox((Vector2)transform.position + centroCorpo, dimensioniCorpo, 0f, ContactFilter2D.noFilter, toccati);
        foreach (Collider2D toccato in toccati)
        {
            if (toccato.TryGetComponent(out FerisceAlContatto nemico) && nemico.isActiveAndEnabled)
            {
                Subisci(nemico.Danno, toccato.bounds.center.x);
                return;
            }
        }
    }

    /// <summary>Vero se il corpo che può essere ferito tocca quest'area, in coordinate mondo.</summary>
    public bool CorpoTocca(Rect area)
    {
        Vector2 minimo = (Vector2)transform.position + centroCorpo - dimensioniCorpo * 0.5f;
        return area.Overlaps(new Rect(minimo, dimensioniCorpo));
    }

    /// <param name="origine">Posizione orizzontale di chi ferisce: il cavaliere viene spinto dal lato opposto.</param>
    public void Subisci(int danno, float origine)
    {
        if (Protetto)
            return;

        attacco.Interrompi();
        salto.Interrompi();

        soloSpinta = false;
        Spingi(transform.position.x < origine ? -1f : 1f, spinta);

        vita.Togli(danno);
        // Era l'ultima tacca: la spinta resta, animazione e comandi li gestisce MorteCavaliere.
        if (!Morto)
            Stordisci();
    }

    /// <summary>Spinge via il cavaliere senza ferirlo, per esempio con uno scudo. Vale anche mentre lampeggia.</summary>
    /// <param name="lato">Verso della spinta: -1 o 1.</param>
    public void Respingi(float lato, float quanto)
    {
        if (InCorso || Morto || capriola.InCorso)
            return;

        attacco.Interrompi();
        salto.Interrompi();
        soloSpinta = true;
        ripresa = tempo;
        Spingi(lato, quanto);
        Stordisci();
    }

    void Spingi(float lato, float quanto)
    {
        InCorso = true;
        tempo = 0f;
        verso = lato;
        distanza = quanto;
        // Guarda chi l'ha colpito, così la spinta è sempre all'indietro.
        movimento.Gira(verso > 0f);
    }

    void Stordisci()
    {
        movimento.Bloccato = true;
        animator.speed = DurataClip / stordimento;
        animator.Play(movimento.VersoSinistra ? "Danno_Sinistra" : "Danno_Destra", 0, 0f);
    }

    void Arretra()
    {
        float prima = Percorso(tempo);
        tempo += Time.deltaTime;
        movimento.Sposta(verso * distanza * (Percorso(tempo) - prima));
        if (tempo >= stordimento)
            Termina();
    }

    // Da 0 a 1: parte veloce e rallenta.
    float Percorso(float t)
    {
        float resto = 1f - Mathf.Clamp01(t / stordimento);
        return 1f - resto * resto;
    }

    void Libera()
    {
        InCorso = false;
        if (Morto)
            return;
        animator.speed = 1f;
        movimento.Bloccato = false;
    }

    void Termina()
    {
        // Senza danno non lampeggia: riprende la protezione che aveva prima, se ne aveva.
        if (soloSpinta)
            tempo = ripresa;
        Libera();
        // In aria l'animazione la sceglie SaltoCavaliere.
        if (Morto || !salto.ATerra)
            return;
        float direzione = movimento.Direzione;
        if (direzione != 0f)
            movimento.Gira(direzione < 0f);
        animator.SetBool(InCorsa, direzione != 0f);
        string stato = direzione != 0f ? "Corsetta" : "Idle";
        animator.Play($"{stato}_{(movimento.VersoSinistra ? "Sinistra" : "Destra")}", 0, 0f);
    }

    void Mostra(float alfa)
    {
        Color colore = disegno.color;
        colore.a = alfa;
        disegno.color = colore;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube((Vector2)transform.position + centroCorpo, dimensioniCorpo);
    }
}
