using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Combo di spada a tre colpi (due fendenti e un affondo) con l'azione Player/Attack.
/// In salto parte invece un solo fendente, che colpisce in un'area a mezzaluna.
/// I tempi sono scritti nelle clip, con gli eventi EventoColpo, EventoRecupero ed EventoFine.
/// </summary>
[RequireComponent(typeof(Animator), typeof(MovimentoCavaliere), typeof(SaltoCavaliere))]
[RequireComponent(typeof(CapriolaCavaliere))]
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

    [Serializable]
    public struct Mezzaluna
    {
        [Tooltip("Centro dell'arco rispetto ai piedi, col cavaliere girato a destra.")]
        public Vector2 centro;
        [Min(0f), Tooltip("Distanza dal centro al bordo esterno, in unità.")]
        public float raggio;
        [Min(0f), Tooltip("Spessore nel punto più largo, in unità.")]
        public float spessore;
        [Min(0f), Tooltip("Tolleranza oltre il disegno: chi sembra toccato viene colpito.")]
        public float margine;
        [Tooltip("Dove punta il punto più largo, in gradi (0 = davanti, 90 = in alto).")]
        public float inclinazione;
        [Range(10f, 170f), Tooltip("Gradi dal punto più largo a ciascuna delle due punte.")]
        public float apertura;
        [Tooltip("Direzione della spinta e del sangue, col cavaliere girato a destra.")]
        public Vector2 direzione;
    }

    // Aree misurate sui fotogrammi del colpo (1 unità = 16 pixel).
    [SerializeField]
    Colpo[] colpi =
    {
        new Colpo { centro = new Vector2(1.6f, 1.6f), dimensioni = new Vector2(2.2f, 2.8f), direzione = new Vector2(1f, -0.2f), avanzamento = 0.25f },
        new Colpo { centro = new Vector2(1.6f, 1.8f), dimensioni = new Vector2(2.4f, 3.4f), direzione = new Vector2(0.6f, 1f), avanzamento = 0.25f },
        new Colpo { centro = new Vector2(1.9f, 1.3f), dimensioni = new Vector2(2.6f, 0.9f), direzione = new Vector2(1f, 0.15f), avanzamento = 0.6f },
    };

    // Area approvata a parte: non coincide del tutto con la scia disegnata in Cavaliere_AttaccoSalto.
    [SerializeField]
    Mezzaluna fendenteInSalto = new Mezzaluna
    {
        centro = new Vector2(0.25f, 1.375f), raggio = 2.125f, spessore = 0.96f, margine = 0.2f,
        inclinazione = 10f, apertura = 85f, direzione = new Vector2(1f, -0.4f),
    };

    [SerializeField, Min(0f), Tooltip("Dopo la fine di un colpo, per quanto si può ancora continuare la combo (secondi).")]
    float attesaCombo = 0.25f;

    [SerializeField, Min(0f), Tooltip("Breve fermo dell'animazione quando il colpo va a segno (secondi).")]
    float fermoImpatto = 0.06f;

    const float DurataAvanzamento = 0.08f;
    // Spazio lasciato tra il centro del cavaliere e il bordo del bersaglio quando avanza.
    const float DistanzaMinima = 0.9f;

    // La mezzaluna è approssimata con una fila di cerchi, dal punto più largo verso le punte.
    const int CerchiPerLato = 8;

    readonly List<Collider2D> toccati = new List<Collider2D>();
    readonly HashSet<IColpibile> giaColpiti = new HashSet<IColpibile>();

    Animator animator;
    MovimentoCavaliere movimento;
    SaltoCavaliere salto;
    CapriolaCavaliere capriola;
    DannoCavaliere danno;
    MorteCavaliere morte;
    InputAction attacca;

    int corrente = -1;      // colpo in corso, -1 se non attacca
    int prossimo;           // colpo che partirà alla prossima pressione
    bool prenotato;         // attacco premuto mentre un colpo era ancora in corso
    bool inRecupero;
    float scadenzaCombo;
    float avanzamentoResiduo;

    bool inSalto;           // fendente in salto in corso
    bool colpoUscito;       // la lama è già partita
    bool areaAttiva;        // la mezzaluna sta colpendo
    bool saltoConsumato;    // un solo fendente per salto

    void Awake()
    {
        animator = GetComponent<Animator>();
        movimento = GetComponent<MovimentoCavaliere>();
        salto = GetComponent<SaltoCavaliere>();
        capriola = GetComponent<CapriolaCavaliere>();
        danno = GetComponent<DannoCavaliere>();
        morte = GetComponent<MorteCavaliere>();
        attacca = InputSystem.actions.FindAction("Player/Attack", throwIfNotFound: true);
    }

    void OnEnable() => attacca.Enable();

    void OnDisable() => Interrompi();

    /// <summary>Annulla il colpo in corso e quello prenotato, e lascia libero il movimento.</summary>
    public void Interrompi()
    {
        StopAllCoroutines();
        animator.speed = 1f;
        corrente = -1;
        prenotato = false;
        inRecupero = false;
        avanzamentoResiduo = 0f;
        movimento.Bloccato = false;
        inSalto = false;
        areaAttiva = false;
        movimento.VersoBloccato = false;
    }

    void Update()
    {
        if (attacca.WasPressedThisFrame())
            prenotato = true;

        if (salto.ATerra)
            saltoConsumato = false;

        // Finché è stordito da un colpo subito, o morto, i tasti premuti non contano.
        if ((danno != null && danno.InCorso) || (morte != null && morte.InCorso))
        {
            prenotato = false;
            return;
        }

        // Appesi a un muro non si attacca; staccandosi si ha di nuovo il fendente in salto.
        if (salto.SulMuro)
        {
            prenotato = false;
            saltoConsumato = false;
            return;
        }

        // Premuto durante la capriola: il colpo parte appena ci si rialza.
        if (capriola.InCorso)
            return;

        Avanza();

        if (inSalto)
        {
            AggiornaInSalto();
        }
        else if (corrente < 0)
        {
            if (!salto.ATerra)
            {
                if (prenotato && !saltoConsumato)
                    IniziaInSalto();
                prenotato = false;
            }
            // Premuto mentre si piega sulle gambe: il fendente parte appena si stacca da terra.
            else if (prenotato && !salto.InCorso)
                Inizia(Time.time <= scadenzaCombo ? prossimo : 0);
        }
        else if (inRecupero)
        {
            if (prenotato)
                Inizia(prossimo);
            else if (movimento.Direzione != 0f || salto.Richiesto || capriola.Richiesta)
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

    void IniziaInSalto()
    {
        inSalto = true;
        saltoConsumato = true;
        colpoUscito = false;
        // In aria ci si sposta ancora, ma non ci si gira a metà del colpo.
        movimento.VersoBloccato = true;
        animator.Play(movimento.VersoSinistra ? "AttaccoSalto_Sinistra" : "AttaccoSalto_Destra", 0, 0f);
    }

    void AggiornaInSalto()
    {
        prenotato = false;
        if (salto.ATerra)
        {
            // Atterrando il fendente si interrompe; se la lama non era ancora uscita, il colpo si fa da terra.
            prenotato = !colpoUscito;
            TerminaInSalto();
        }
        else if (areaAttiva)
        {
            ColpisciMezzaluna();
        }
    }

    // L'animazione successiva la sceglie SaltoCavaliere.
    void TerminaInSalto()
    {
        inSalto = false;
        areaAttiva = false;
        movimento.VersoBloccato = false;
    }

    void ColpisciMezzaluna()
    {
        int primaDi = giaColpiti.Count;
        Vector2 direzione = (fendenteInSalto.direzione * Verso).normalized;

        for (int i = 0; i <= CerchiPerLato * 2; i++)
        {
            Cerchio(i, out Vector2 centro, out float raggio);
            Physics2D.OverlapCircle(centro, raggio, ContactFilter2D.noFilter, toccati);
            foreach (Collider2D bersaglio in toccati)
            {
                if (bersaglio.transform != transform && bersaglio.TryGetComponent(out IColpibile colpibile) && giaColpiti.Add(colpibile))
                    colpibile.Colpisci(bersaglio.ClosestPoint(centro), direzione);
            }
        }

        if (giaColpiti.Count > primaDi && fermoImpatto > 0f)
            StartCoroutine(FermoImpatto());
    }

    // Cerchio 0 nel punto più largo, poi alternati verso le due punte.
    void Cerchio(int indice, out Vector2 centro, out float raggio)
    {
        float quota = (indice + 1) / 2 / (float)CerchiPerLato * (indice % 2 == 0 ? 1f : -1f);
        float spessore = fendenteInSalto.spessore * Mathf.Cos(quota * 0.5f * Mathf.PI);
        float angolo = (fendenteInSalto.inclinazione + quota * fendenteInSalto.apertura) * Mathf.Deg2Rad;
        var raggioVettore = new Vector2(Mathf.Cos(angolo), Mathf.Sin(angolo)) * (fendenteInSalto.raggio - spessore * 0.5f);
        centro = (Vector2)transform.position + (fendenteInSalto.centro + raggioVettore) * Verso;
        raggio = spessore * 0.5f + fendenteInSalto.margine;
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
        movimento.Sposta(movimento.VersoSinistra ? -passo : passo);
    }

    // Chiamato dalla clip nel fotogramma in cui la lama colpisce.
    void EventoColpo()
    {
        if (inSalto)
        {
            // La mezzaluna resta attiva fino a EventoRecupero, seguendo il cavaliere.
            colpoUscito = true;
            areaAttiva = true;
            giaColpiti.Clear();
            ColpisciMezzaluna();
            return;
        }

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
        areaAttiva = false;
        if (corrente >= 0)
            inRecupero = true;
    }

    void EventoFine()
    {
        if (inSalto)
            TerminaInSalto();
        else if (corrente >= 0)
            Termina();
    }

    IEnumerator FermoImpatto()
    {
        animator.speed = 0f;
        yield return new WaitForSeconds(fermoImpatto);
        animator.speed = 1f;
    }

    // Specchia le misure quando il cavaliere è girato a sinistra.
    Vector2 Verso => new Vector2(movimento != null && movimento.VersoSinistra ? -1f : 1f, 1f);

    void Area(Colpo colpo, out Vector2 centro, out Vector2 direzione)
    {
        centro = (Vector2)transform.position + colpo.centro * Verso;
        direzione = (colpo.direzione * Verso).normalized;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        foreach (Colpo colpo in colpi)
        {
            Area(colpo, out Vector2 centro, out _);
            Gizmos.DrawWireCube(centro, colpo.dimensioni);
        }

        Gizmos.color = Color.yellow;
        for (int i = 0; i <= CerchiPerLato * 2; i++)
        {
            Cerchio(i, out Vector2 centro, out float raggio);
            Gizmos.DrawWireSphere(centro, raggio);
        }
    }
}
