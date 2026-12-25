using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Combo di spada a tre colpi (due fendenti e un affondo) con l'azione Player/Attack.
/// I tempi sono scritti nelle clip, con gli eventi EventoColpo, EventoRecupero ed EventoFine.
/// </summary>
[RequireComponent(typeof(Animator), typeof(MovimentoCavaliere), typeof(SaltoCavaliere))]
public class AttaccoCavaliere : MonoBehaviour
{
    [Serializable]
    public struct Colpo
    {
        [Tooltip("Centro dell'area colpita rispetto ai piedi, col cavaliere girato a destra.")]
        public Vector2 centro;
        public Vector2 dimensioni;
        [Tooltip("Direzione della spinta e del sangue, col cavaliere girato a destra.")]
        public Vector2 direzione;
        [Min(0f), Tooltip("Di quanto avanza il cavaliere mentre colpisce, in unità.")]
        public float avanzamento;
    }

    // Aree misurate sui fotogrammi del colpo (1 unità = 16 pixel).
    [SerializeField]
    Colpo[] colpi =
    {
        new Colpo { centro = new Vector2(1.6f, 1.6f), dimensioni = new Vector2(2.2f, 2.8f), direzione = new Vector2(1f, -0.2f), avanzamento = 0.25f },
        new Colpo { centro = new Vector2(1.6f, 1.8f), dimensioni = new Vector2(2.4f, 3.4f), direzione = new Vector2(0.6f, 1f), avanzamento = 0.25f },
        new Colpo { centro = new Vector2(1.9f, 1.3f), dimensioni = new Vector2(2.6f, 0.9f), direzione = new Vector2(1f, 0.15f), avanzamento = 0.6f },
    };

    [SerializeField, Min(0f), Tooltip("Dopo la fine di un colpo, per quanto si può ancora continuare la combo (secondi).")]
    float attesaCombo = 0.25f;

    [SerializeField, Min(0f), Tooltip("Breve fermo dell'animazione quando il colpo va a segno (secondi).")]
    float fermoImpatto = 0.06f;

    const float DurataAvanzamento = 0.08f;
    // Spazio lasciato tra il centro del cavaliere e il bordo del bersaglio quando avanza.
    const float DistanzaMinima = 0.9f;

    readonly List<Collider2D> toccati = new List<Collider2D>();
    readonly HashSet<IColpibile> giaColpiti = new HashSet<IColpibile>();

    Animator animator;
    MovimentoCavaliere movimento;
    SaltoCavaliere salto;
    InputAction attacca;

    int corrente = -1;      // colpo in corso, -1 se non attacca
    int prossimo;           // colpo che partirà alla prossima pressione
    bool prenotato;         // attacco premuto mentre un colpo era ancora in corso
    bool inRecupero;
    float scadenzaCombo;
    float avanzamentoResiduo;

    void Awake()
    {
        animator = GetComponent<Animator>();
        movimento = GetComponent<MovimentoCavaliere>();
        salto = GetComponent<SaltoCavaliere>();
        attacca = InputSystem.actions.FindAction("Player/Attack", throwIfNotFound: true);
    }

    void OnEnable() => attacca.Enable();

    void OnDisable()
    {
        StopAllCoroutines();
        animator.speed = 1f;
        corrente = -1;
        prenotato = false;
        inRecupero = false;
        avanzamentoResiduo = 0f;
        movimento.Bloccato = false;
    }

    void Update()
    {
        if (attacca.WasPressedThisFrame())
            prenotato = true;

        Avanza();

        if (corrente < 0)
        {
            // Per ora si attacca solo da terra.
            if (salto.InCorso)
                prenotato = false;
            else if (prenotato)
                Inizia(Time.time <= scadenzaCombo ? prossimo : 0);
        }
        else if (inRecupero)
        {
            if (prenotato)
                Inizia(prossimo);
            else if (movimento.Direzione != 0f || salto.Richiesto)
                Termina();
        }
    }

    void Inizia(int indice)
    {
        corrente = indice;
        prossimo = (indice + 1) % colpi.Length;
        prenotato = false;
        inRecupero = false;
        avanzamentoResiduo = 0f;
        movimento.Bloccato = true;

        // Tra un colpo e l'altro ci si può girare.
        float direzione = movimento.Direzione;
        if (direzione != 0f)
            movimento.Gira(direzione < 0f);

        animator.Play($"Attacco{indice + 1}_{(movimento.VersoSinistra ? "Sinistra" : "Destra")}", 0, 0f);
    }

    void Termina()
    {
        corrente = -1;
        inRecupero = false;
        avanzamentoResiduo = 0f;
        // Dopo l'affondo la combo riparte da capo.
        scadenzaCombo = prossimo == 0 ? 0f : Time.time + attesaCombo;
        movimento.Bloccato = false;
        animator.Play(movimento.VersoSinistra ? "Idle_Sinistra" : "Idle_Destra", 0, 0f);
    }

    void Avanza()
    {
        if (avanzamentoResiduo <= 0f)
            return;
        float passo = Mathf.Min(avanzamentoResiduo, colpi[corrente].avanzamento / DurataAvanzamento * Time.deltaTime);
        avanzamentoResiduo -= passo;
        transform.Translate(movimento.VersoSinistra ? -passo : passo, 0f, 0f, Space.World);
    }

    // Chiamato dalla clip nel fotogramma in cui la lama colpisce.
    void EventoColpo()
    {
        if (corrente < 0)
            return;

        Colpo colpo = colpi[corrente];
        avanzamentoResiduo = colpo.avanzamento;

        Area(colpo, out Vector2 centro, out Vector2 direzione);
        Physics2D.OverlapBox(centro, colpo.dimensioni, 0f, ContactFilter2D.noFilter, toccati);

        giaColpiti.Clear();
        foreach (Collider2D bersaglio in toccati)
        {
            if (bersaglio.transform == transform || !bersaglio.TryGetComponent(out IColpibile colpibile) || !giaColpiti.Add(colpibile))
                continue;
            // Punto del bersaglio sulla traiettoria della lama, dal lato del cavaliere.
            var lama = new Vector2(transform.position.x, centro.y);
            Vector2 punto = bersaglio.ClosestPoint(lama);
            colpibile.Colpisci(punto, direzione);

            // L'avanzamento si ferma davanti al bersaglio invece di attraversarlo.
            float spazio = Mathf.Abs(punto.x - transform.position.x) - DistanzaMinima;
            avanzamentoResiduo = Mathf.Clamp(spazio, 0f, avanzamentoResiduo);
        }

        if (giaColpiti.Count > 0 && fermoImpatto > 0f)
            StartCoroutine(FermoImpatto());
    }

    // Da qui il colpo si può concatenare o interrompere camminando.
    void EventoRecupero()
    {
        if (corrente >= 0)
            inRecupero = true;
    }

    void EventoFine()
    {
        if (corrente >= 0)
            Termina();
    }

    IEnumerator FermoImpatto()
    {
        animator.speed = 0f;
        yield return new WaitForSeconds(fermoImpatto);
        animator.speed = 1f;
    }

    void Area(Colpo colpo, out Vector2 centro, out Vector2 direzione)
    {
        var verso = new Vector2(movimento != null && movimento.VersoSinistra ? -1f : 1f, 1f);
        centro = (Vector2)transform.position + colpo.centro * verso;
        direzione = (colpo.direzione * verso).normalized;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        foreach (Colpo colpo in colpi)
        {
            Area(colpo, out Vector2 centro, out _);
            Gizmos.DrawWireCube(centro, colpo.dimensioni);
        }
    }
}
