using UnityEngine;

/// <summary>
/// Gargoyle: una statua finché il cavaliere non si avvicina. Poi vola sopra di lui, si ferma un attimo con le ali aperte
/// e scende in picchiata dove lui si trova in quel momento. Se lo manca resta a terra scoperto.
/// In più di uno non scendono mai insieme. Sconfitto precipita e va in pezzi.
/// </summary>
public class Gargoyle : NemicoBase
{
    enum Stato { Statua, Risveglio, Decolla, Vola, Mira, Picchiata, ATerra, Risale, Ferito, Cade, Morto }

    [Header("Volo")]
    [SerializeField, Min(0.1f), Tooltip("Unità al secondo.")] float velocitaVolo = 5f;
    [SerializeField, Min(1f), Tooltip("Altezza sopra il cavaliere (unità). Il corpo sta circa 1 unità più su.")] float quota = 2.5f;
    [SerializeField, Min(0f), Tooltip("Distanza di lato da cui scende (unità).")] float fianco = 3f;
    [SerializeField, Min(1f), Tooltip("Quanto si allontana al massimo dal suo posto (unità).")] float raggio = 14f;
    [SerializeField, Min(0f), Tooltip("Tempo minimo in volo tra una picchiata e l'altra (secondi).")] float pausa = 1f;
    [SerializeField, Tooltip("Altezza che non supera mai: chi sale più su non viene inseguito.")] float tetto = 1000f;

    [Header("Picchiata")]
    [SerializeField, Min(0.1f), Tooltip("Sosta con le ali aperte prima di scendere (secondi).")] float preavviso = 0.5f;
    [SerializeField, Min(0.1f), Tooltip("Unità al secondo.")] float velocitaPicchiata = 14f;
    [SerializeField, Min(0f), Tooltip("Per quanto resta scoperto se manca (secondi).")] float scoperto = 1f;

    // Tempi delle clip Gargoyle_*, in secondi.
    const float DurataRisveglio = 0.53f;
    const float DurataDecollo = 0.545f;
    const float StaccoDecollo = 0.34f;      // fin qui i piedi sono ancora appoggiati
    const float DurataSchianto = 0.31f;
    const float DurataRialzata = 0.35f;
    const float DurataFerito = 0.36f;
    const float DurataMorte = 1.08f;

    const float Raggio = 0.6f;               // ingombro in volo
    const float Testa = 1.6f;               // spazio sotto un soffitto: ali e corna gli passano dietro
    const float DurataMassimaPicchiata = 1.2f;
    const float DurataMassimaVolo = 6f;

    // Area che si può colpire e che ferisce al contatto: il corpo con la testa, senza ali né coda. Rispetto ai piedi, guardando a destra.
    static readonly Rect CorpoFermo = new Rect(-0.4f, 0f, 1.2f, 1.6f);
    static readonly Rect CorpoInVolo = new Rect(-0.5f, 0.4f, 1.5f, 1.4f);
    static readonly Rect CorpoInPicchiata = new Rect(-0.3f, 0.1f, 1.1f, 1.2f);    // artigli esclusi: chi si sposta in tempo non va preso
    static readonly Rect CorpoATerra = new Rect(-0.5f, 0f, 1.4f, 1.1f);

    Stato stato;
    Gargoyle[] altri;
    Vector2 direzione;
    float cadutaATerra;
    bool atterrato;
    bool daTerra;               // si rialza da terra: prima si tira su, poi decolla
    BoxCollider2D ingombro;
    float aggiraFinoA;          // sta girando intorno a una sporgenza (in tempo dello stato)
    float fermoDa;              // da quanto non riesce ad avvicinarsi al punto da cui scendere

    public override bool Vivo => stato != Stato.Morto && stato != Stato.Cade;

    public override bool Dormiente => stato == Stato.Statua || stato == Stato.Risveglio;

    /// <summary>Quello che sta facendo, per le prove.</summary>
    public string Azione => stato.ToString();

    // Oltre il tetto il cavaliere è al sicuro.
    bool Insegue => Allerta && cavaliere != null && cavaliere.transform.position.y < tetto;

    bool Scende => stato == Stato.Mira || stato == Stato.Picchiata;

    protected override void Awake()
    {
        base.Awake();
        ingombro = (BoxCollider2D)corpo;
    }

    protected override void Ricomincia()
    {
        altri ??= FindObjectsByType<Gargoyle>();
        Passa(Stato.Statua);
    }

    protected override void Aggiorna()
    {
        Comportati();
        AdattaCorpo();
    }

    void Comportati()
    {
        switch (stato)
        {
            case Stato.Statua:
                Mostra("Statua");
                Guarda();
                if (Insegue)
                    Passa(Stato.Risveglio);
                break;
            case Stato.Risveglio:
                Mostra("Risveglio");
                GiraVersoCavaliere();
                if (tempo >= DurataRisveglio)
                    Passa(Stato.Decolla);
                break;
            case Stato.Decolla: Decolla(); break;
            case Stato.Vola: Vola(); break;
            case Stato.Mira:
                Mostra("Mira");
                GiraVersoCavaliere();
                if (tempo >= preavviso)
                    Scendi();
                break;
            case Stato.Picchiata: Cala(); break;
            case Stato.ATerra: Riposa(); break;
            case Stato.Risale:
                Mostra("Volo");
                if (Muovi(Vector2.up, velocitaVolo * Time.deltaTime) < 0.001f || tempo >= 0.7f)
                    Passa(Stato.Vola);
                break;
            case Stato.Ferito:
                if (tempo >= DurataFerito)
                    Passa(Stato.Risale);
                break;
            case Stato.Cade: Precipita(); break;
            case Stato.Morto:
                Svanisci(DurataMorte + 1.5f);
                break;
        }
    }

    // Prima apre le ali e si dà la spinta, poi si alza.
    void Decolla()
    {
        float attesa = daTerra ? DurataRialzata : 0f;
        if (tempo < attesa)
        {
            Mostra("Rialzata");
            return;
        }
        Mostra("Decollo");
        if (tempo >= attesa + StaccoDecollo)
            Muovi(Vector2.up, velocitaVolo * Time.deltaTime);
        if (tempo >= attesa + DurataDecollo)
            Passa(Stato.Vola);
    }

    void Vola()
    {
        Mostra("Volo");
        Guarda();
        if (!Insegue)
        {
            // Perso il cavaliere torna sulla sua mensola e ridiventa di pietra.
            Vector2 casa = Posto - (Vector2)transform.position;
            if (casa.magnitude < 0.15f)
            {
                transform.position = Posto;
                Passa(Stato.Statua);
                return;
            }
            disegno.flipX = casa.x < 0f;
            transform.Translate(Vector2.ClampMagnitude(casa, velocitaVolo * Time.deltaTime), Space.World);
            return;
        }

        GiraVersoCavaliere();
        // Dal lato in cui si trova già.
        float lato = Scarto.x > 0f ? -1f : 1f;
        // Col soffitto basso non può stargli sopra: resta più lontano e scende quasi di piatto, senza finirgli addosso.
        bool soffittoBasso = Physics2D.Raycast((Vector2)cavaliere.transform.position + Vector2.up, Vector2.up, quota + Testa - 1f, terreno);
        float distanza = soffittoBasso ? fianco + 1.5f : tempo < aggiraFinoA ? 0f : fianco;
        Vector2 meta = (Vector2)cavaliere.transform.position + new Vector2(lato * distanza, quota);
        meta = Posto + Vector2.ClampMagnitude(meta - Posto, raggio);
        Vector2 manca = meta - (Vector2)transform.position;
        float passo = Mathf.Min(manca.magnitude, velocitaVolo * Time.deltaTime);
        // Prima di lato e poi in verticale: contro una sporgenza scivola lungo il bordo.
        if (passo > 0f)
        {
            Vector2 spostamento = manca.normalized * passo;
            float fatto = Mathf.Abs(Muovi(new Vector2(Mathf.Sign(spostamento.x), 0f), Mathf.Abs(spostamento.x)));
            float inVerticale = Muovi(new Vector2(0f, Mathf.Sign(spostamento.y)), Mathf.Abs(spostamento.y));
            // Una sporgenza gli sbarra la strada: si sposta sopra il cavaliere finché non l'ha passata.
            if (Mathf.Abs(manca.y) > 0.6f && inVerticale < Mathf.Abs(spostamento.y) * 0.5f)
                aggiraFinoA = tempo + 0.4f;
            fermoDa = fatto + inVerticale < passo * 0.2f ? fermoDa + Time.deltaTime : 0f;
        }

        bool inPosizione = manca.magnitude < 0.6f || fermoDa >= 0.25f || tempo >= DurataMassimaVolo;
        if (tempo >= pausa && inPosizione && VistaLibera() && !AltroScende())
            Passa(Stato.Mira);
    }

    // Libera per tutto il corpo, non solo per lo sguardo: altrimenti si schianterebbe sulla prima sporgenza.
    bool VistaLibera()
    {
        Vector2 strada = (Vector2)cavaliere.transform.position + Vector2.up - Centro;
        return !Physics2D.CircleCast(Centro, Raggio * 0.9f, strada, Mathf.Max(0f, strada.magnitude - Raggio), terreno);
    }

    bool AltroScende()
    {
        foreach (Gargoyle altro in altri)
            if (altro != null && altro != this && altro.Scende)
                return true;
        return false;
    }

    void Scendi()
    {
        // La direzione si decide adesso: spostandosi lo si schiva.
        // Quasi alla stessa altezza mira più in alto: scendendo batterebbe contro il bordo del suo piano.
        float mira = Centro.y - cavaliere.transform.position.y < 2f ? Raggio + 0.05f : 0.6f;
        direzione = ((Vector2)cavaliere.transform.position + Vector2.up * mira - Centro).normalized;
        disegno.flipX = direzione.x < 0f;
        Passa(Stato.Picchiata);
    }

    void Cala()
    {
        Mostra("Picchiata");
        float passo = velocitaPicchiata * Time.deltaTime;
        for (float avanti = 0.9f; avanti < 3f; avanti += 0.9f)
            Companion.Avverti(new Rect(Centro + direzione * avanti - Vector2.one * Raggio, Vector2.one * (2f * Raggio)),
                avanti / velocitaPicchiata, direzione.x < 0f ? -1f : 1f);
        float fatto = Muovi(direzione, passo);
        Companion.ColpisciArea(new Rect(Centro - Vector2.one * Raggio, Vector2.one * (2f * Raggio)), contatto.Danno);
        // Se lo ha preso risale: restandogli addosso lo ferirebbe subito un'altra volta.
        if (cavaliere.InCorso)
            Passa(Stato.Risale);
        else if (fatto < passo * 0.5f || tempo >= DurataMassimaPicchiata)
            Passa(Stato.ATerra);
    }

    void Riposa()
    {
        if (!atterrato)
        {
            // Finita contro un muro o nel vuoto la picchiata prosegue in caduta.
            cadutaATerra += 40f * Time.deltaTime;
            atterrato = Cadi(cadutaATerra * Time.deltaTime);
            tempo = 0f;
            return;
        }
        Mostra(tempo < DurataSchianto ? "Schianto" : "ATerra");
        // Mentre si rialza è ancora scoperto.
        if (tempo >= scoperto - DurataRialzata)
        {
            Passa(Stato.Decolla);
            daTerra = true;
        }
    }

    void Precipita()
    {
        Mostra("Caduta");
        cadutaATerra += 40f * Time.deltaTime;
        if (!Cadi(cadutaATerra * Time.deltaTime))
            return;
        Passa(Stato.Morto);
        Mostra("Morte");
    }

    // Vero quando i piedi toccano terra.
    bool Cadi(float passo)
    {
        RaycastHit2D suolo = Physics2D.Raycast((Vector2)transform.position + Vector2.up * 0.6f, Vector2.down, 0.6f + passo, terreno);
        transform.Translate(0f, suolo ? 0.6f - suolo.distance : -passo, 0f, Space.World);
        return suolo;
    }

    Vector2 Centro => (Vector2)transform.position + Vector2.up * 0.7f;

    // Si sposta fermandosi contro il terreno; restituisce la strada fatta.
    float Muovi(Vector2 verso, float passo)
    {
        const float margine = 0.02f;
        RaycastHit2D muro = Physics2D.CircleCast(Centro, Raggio, verso, passo + margine, terreno);
        // Già a contatto e in allontanamento: il muro non conta.
        if (muro && Vector2.Dot(muro.normal, verso) < 0f)
            passo = Mathf.Min(passo, Mathf.Max(0f, muro.distance - margine));
        if (verso.y > 0f)
        {
            float piedi = transform.position.y;
            RaycastHit2D soffitto = Physics2D.CircleCast(Centro, 0.5f, Vector2.up, Testa + 1f, terreno);
            float massimo = Mathf.Min(tetto, soffitto ? soffitto.point.y : tetto) - Testa;
            passo = Mathf.Min(passo, Mathf.Max(0f, massimo - piedi) / verso.y);
        }
        transform.Translate(verso * passo, Space.World);
        return passo;
    }

    // Il corpo cambia forma con la posa e si specchia col disegno.
    void AdattaCorpo()
    {
        Rect area = stato switch
        {
            Stato.Vola or Stato.Mira or Stato.Risale or Stato.Ferito => CorpoInVolo,
            Stato.Picchiata => CorpoInPicchiata,
            Stato.ATerra => CorpoATerra,
            _ => CorpoFermo,
        };
        ingombro.size = area.size;
        ingombro.offset = new Vector2(area.center.x * Verso, area.center.y);
    }

    public override void Colpisci(Vector2 punto, Vector2 direzioneColpo)
    {
        if (!Vivo)
            return;
        sangue.Schizza(punto, direzioneColpo);
        vitaAttuale--;
        Avvista();
        if (vitaAttuale <= 0)
        {
            corpo.enabled = false;
            Passa(Stato.Cade);
            return;
        }
        Passa(Stato.Ferito);
        Mostra("Danno", true);
    }

    void Passa(Stato nuovo)
    {
        stato = nuovo;
        tempo = 0f;
        cadutaATerra = 0f;
        atterrato = false;
        daTerra = false;
        aggiraFinoA = 0f;
        fermoDa = 0f;
        // Da statua si può toccare senza farsi male.
        contatto.enabled = nuovo != Stato.Statua && nuovo != Stato.Risveglio;
    }
}
