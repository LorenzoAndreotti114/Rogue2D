using UnityEngine;

/// <summary>
/// Armatura vuota: sembra una decorazione finché il cavaliere non le passa accanto, poi lo insegue piano
/// con uno spadone lento e largo. Finiti i colpi cade a pezzi e dopo un po' si ricompone:
/// per distruggerla bisogna colpirla ancora mentre è a terra.
/// </summary>
public class ArmaturaVuota : NemicoBase
{
    enum Stato { Decorazione, Risveglio, Guardia, Attacca, Ferita, APezzi, Ricompone, Distrutta }

    [Header("Risveglio")]
    [SerializeField, Min(0f), Tooltip("Distanza a cui si sveglia (unità).")] float distanzaRisveglio = 3.5f;

    [Header("Attacco")]
    [SerializeField, Min(0f)] float velocita = 1.6f;
    [SerializeField, Min(0f), Tooltip("Distanza da cui comincia il colpo (unità).")] float distanzaAttacco = 3f;
    [SerializeField, Min(1), Tooltip("Tacche di vita tolte dal colpo.")] int danno = 1;
    [SerializeField, Min(0f), Tooltip("Pausa dopo un colpo (secondi).")] float riposo = 0.5f;
    [SerializeField, Tooltip("Centro dell'area colpita rispetto ai piedi, guardando a destra.")]
    Vector2 centroColpo = new Vector2(1.9f, 1.9f);
    [SerializeField] Vector2 dimensioniColpo = new Vector2(3.4f, 3.8f);

    [Header("A pezzi")]
    [SerializeField, Min(0f), Tooltip("Da quando cade a quando comincia a ricomporsi (secondi).")] float tempoAPezzi = 3f;
    [SerializeField, Tooltip("Centro e misure del mucchio di pezzi, rispetto ai piedi.")] Vector2 centroPezzi = new Vector2(0.2f, 0.6f);
    [SerializeField] Vector2 dimensioniPezzi = new Vector2(3f, 1.2f);

    // Tempi delle clip Armatura_*, in secondi.
    const float DurataRisveglio = 0.8f;
    const float InizioColpo = 0.8f;     // fin qui è il preavviso
    const float FineColpo = 0.98f;
    const float DurataAttacco = 1.6f;
    const float DurataFerita = 0.42f;
    const float DurataCrollo = 0.95f;
    const float DurataRicomposizione = 1.35f;
    const float DurataDistruzione = 0.8f;
    // All'inizio della ricomposizione i pezzi tremano soltanto: si fa ancora in tempo a colpirla.
    const float UltimaOccasione = 0.4f;

    Stato stato;
    BoxCollider2D scatola;
    Vector2 centroIntera, dimensioniIntera;
    float riposaFinoA;
    bool haColpito;

    public override bool Vivo => stato != Stato.Distrutta;
    public override bool Dormiente => stato == Stato.Decorazione || stato == Stato.Risveglio;

    /// <summary>Se è vero resta una decorazione anche se colpita o avvicinata, finché non la si sveglia.</summary>
    public bool Incantata { get; set; }

    /// <summary>Quello che sta facendo, per le prove.</summary>
    public string Azione => stato.ToString();

    /// <summary>La sveglia, ovunque sia il cavaliere.</summary>
    public void Sveglia()
    {
        Incantata = false;
        if (stato == Stato.Decorazione)
            Passa(Stato.Risveglio);
    }

    protected override void Awake()
    {
        base.Awake();
        scatola = (BoxCollider2D)corpo;
        centroIntera = scatola.offset;
        dimensioniIntera = scatola.size;
    }

    protected override void Ricomincia()
    {
        riposaFinoA = 0f;
        Passa(Stato.Decorazione);
    }

    protected override void Aggiorna()
    {
        switch (stato)
        {
            case Stato.Decorazione:
                Mostra("Decorazione");
                if (Incantata)
                    break;
                Guarda();
                if (Allerta && Mathf.Abs(Scarto.x) <= distanzaRisveglio)
                    Passa(Stato.Risveglio);
                break;
            case Stato.Risveglio:
                Mostra("Risveglio");
                if (tempo >= DurataRisveglio)
                {
                    Avvista();
                    Passa(Stato.Guardia);
                }
                break;
            case Stato.Guardia: Insegui(); break;
            case Stato.Attacca:
                Mostra("Attacco");
                if (tempo < InizioColpo)
                    Preannuncia(centroColpo, dimensioniColpo, InizioColpo - tempo);
                if (!haColpito && tempo >= InizioColpo && tempo < FineColpo)
                    haColpito = ColpisciArea(centroColpo, dimensioniColpo, danno);
                if (tempo >= DurataAttacco)
                {
                    riposaFinoA = Time.time + riposo;
                    Passa(Stato.Guardia);
                }
                break;
            case Stato.Ferita:
                Arretra(DurataFerita);
                if (tempo >= DurataFerita)
                    Passa(Stato.Guardia);
                break;
            case Stato.APezzi:
                Mostra("Crollo");
                if (tempo >= tempoAPezzi)
                    Passa(Stato.Ricompone);
                break;
            case Stato.Ricompone:
                Mostra("Ricomposizione");
                if (tempo >= DurataRicomposizione)
                {
                    vitaAttuale = vita;
                    Avvista();
                    Passa(Stato.Guardia);
                }
                break;
            case Stato.Distrutta:
                Svanisci(DurataDistruzione + 1.2f);
                break;
        }
    }

    void Insegui()
    {
        Guarda();
        if (!Allerta)
        {
            // Perso il cavaliere torna al suo posto e resta lì in guardia.
            if (Mathf.Abs(DaPosto) < 0.2f)
            {
                Mostra("Idle");
                return;
            }
            disegno.flipX = DaPosto > 0f;
            Mostra(Cammina(velocita) ? "Camminata" : "Idle");
            return;
        }

        GiraVersoCavaliere();
        if (Time.time < riposaFinoA)
        {
            Mostra("Idle");
            return;
        }
        Vector2 scarto = Scarto;
        if (Mathf.Abs(scarto.x) <= distanzaAttacco)
        {
            // Se lui è su una piattaforma sopra la testa lo aspetta invece di colpire l'aria.
            if (Mathf.Abs(scarto.y) < dimensioniColpo.y)
                Passa(Stato.Attacca);
            else
                Mostra("Idle");
            return;
        }
        Mostra(Cammina(velocita) ? "Camminata" : "Idle");
    }

    public override void Colpisci(Vector2 punto, Vector2 direzione)
    {
        switch (stato)
        {
            case Stato.Decorazione when !Incantata:
                // Il primo colpo la sveglia e basta.
                sangue.Schizza(punto, direzione);
                Passa(Stato.Risveglio);
                break;
            case Stato.Guardia:
            case Stato.Attacca:
            case Stato.Ferita:
                Ferisci(punto, direzione);
                break;
            case Stato.APezzi when tempo >= DurataCrollo:
            case Stato.Ricompone when tempo < UltimaOccasione:
                sangue.Schizza(punto, direzione);
                corpo.enabled = false;
                Passa(Stato.Distrutta);
                Mostra("Distruzione");
                break;
        }
    }

    void Ferisci(Vector2 punto, Vector2 direzione)
    {
        sangue.Schizza(punto, direzione);
        vitaAttuale--;
        versoSpinta = Mathf.Sign(direzione.x);
        // Si gira verso chi la colpisce.
        disegno.flipX = direzione.x > 0f;
        Avvista();
        if (vitaAttuale <= 0)
        {
            Passa(Stato.APezzi);
            return;
        }
        Passa(Stato.Ferita);
        Mostra("Danno", true);
    }

    void Passa(Stato nuovo)
    {
        stato = nuovo;
        tempo = 0f;
        haColpito = false;
        // Toccarla fa male solo quando è in piedi e sveglia.
        contatto.enabled = nuovo == Stato.Guardia || nuovo == Stato.Attacca || nuovo == Stato.Ferita;
        bool aTerra = nuovo == Stato.APezzi || nuovo == Stato.Ricompone;
        scatola.offset = aTerra ? new Vector2(centroPezzi.x * Verso, centroPezzi.y) : centroIntera;
        scatola.size = aTerra ? dimensioniPezzi : dimensioniIntera;
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, distanzaRisveglio);
        if (disegno == null)
            disegno = GetComponent<SpriteRenderer>();
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(CentroArea(centroColpo), dimensioniColpo);
    }
}
