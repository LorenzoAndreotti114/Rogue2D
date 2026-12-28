using UnityEngine;

/// <summary>
/// Gargoyle: una statua finché il cavaliere non si avvicina. Poi vola sopra di lui, si ferma un attimo con le ali aperte
/// e scende in picchiata dove lui si trova in quel momento. Se lo manca resta a terra scoperto.
/// In più di uno non scendono mai insieme. Disegni provvisori, uno per posa.
/// </summary>
public class Gargoyle : NemicoBase
{
    enum Stato { Statua, Risveglio, Vola, Mira, Picchiata, ATerra, Risale, Ferito, Morto }

    [Header("Volo")]
    [SerializeField, Min(0.1f), Tooltip("Unità al secondo.")] float velocitaVolo = 5f;
    [SerializeField, Min(1f), Tooltip("Altezza sopra il cavaliere (unità).")] float quota = 4f;
    [SerializeField, Min(0f), Tooltip("Distanza di lato da cui scende (unità).")] float fianco = 3f;
    [SerializeField, Min(1f), Tooltip("Quanto si allontana al massimo dal suo posto (unità).")] float raggio = 14f;
    [SerializeField, Min(0f), Tooltip("Tempo minimo in volo tra una picchiata e l'altra (secondi).")] float pausa = 1f;

    [Header("Picchiata")]
    [SerializeField, Min(0.1f), Tooltip("Sosta con le ali aperte prima di scendere (secondi).")] float preavviso = 0.5f;
    [SerializeField, Min(0.1f), Tooltip("Unità al secondo.")] float velocitaPicchiata = 14f;
    [SerializeField, Min(0f), Tooltip("Per quanto resta scoperto se manca (secondi).")] float scoperto = 1f;

    [Header("Disegni")]
    [SerializeField] Sprite statua;
    [SerializeField, Tooltip("Statua con gli occhi accesi.")] Sprite sveglia;
    [SerializeField] Sprite aliAperte;
    [SerializeField] Sprite aliBasse;
    [SerializeField] Sprite picchiata;
    [SerializeField] Sprite aTerra;

    const float DurataRisveglio = 0.5f;
    const float DurataFerito = 0.35f;
    const float Battito = 0.16f;
    const float Raggio = 0.6f;          // ingombro in volo
    const float DurataMassimaPicchiata = 1.2f;
    const float DurataMassimaVolo = 6f;

    Stato stato;
    Gargoyle[] altri;
    Vector2 direzione;
    float cadutaATerra;
    bool atterrato;

    public override bool Vivo => stato != Stato.Morto;

    public override bool Dormiente => stato == Stato.Statua || stato == Stato.Risveglio;

    /// <summary>Quello che sta facendo, per le prove.</summary>
    public string Azione => stato.ToString();

    bool Scende => stato == Stato.Mira || stato == Stato.Picchiata;

    protected override void Ricomincia()
    {
        altri ??= FindObjectsByType<Gargoyle>();
        Passa(Stato.Statua);
    }

    protected override void Aggiorna()
    {
        switch (stato)
        {
            case Stato.Statua:
                disegno.sprite = statua;
                Guarda();
                if (Allerta)
                    Passa(Stato.Risveglio);
                break;
            case Stato.Risveglio:
                disegno.sprite = sveglia;
                GiraVersoCavaliere();
                if (tempo >= DurataRisveglio)
                    Passa(Stato.Vola);
                break;
            case Stato.Vola: Vola(); break;
            case Stato.Mira:
                disegno.sprite = aliAperte;
                GiraVersoCavaliere();
                if (tempo >= preavviso)
                    Scendi();
                break;
            case Stato.Picchiata: Cala(); break;
            case Stato.ATerra: Riposa(); break;
            case Stato.Risale:
                Batti();
                if (Muovi(Vector2.up, velocitaVolo * Time.deltaTime) < 0.001f || tempo >= 0.7f)
                    Passa(Stato.Vola);
                break;
            case Stato.Ferito:
                if (tempo >= DurataFerito)
                    Passa(Stato.Risale);
                break;
            case Stato.Morto:
                Precipita();
                Svanisci(0.8f);
                break;
        }
    }

    void Vola()
    {
        Batti();
        Guarda();
        if (!Allerta || cavaliere == null)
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
        Vector2 meta = (Vector2)cavaliere.transform.position + new Vector2(lato * fianco, quota);
        meta = Posto + Vector2.ClampMagnitude(meta - Posto, raggio);
        Vector2 manca = meta - (Vector2)transform.position;
        float passo = Mathf.Min(manca.magnitude, velocitaVolo * Time.deltaTime);
        // Prima di lato e poi in verticale: contro una sporgenza scivola lungo il bordo.
        if (passo > 0f)
        {
            Vector2 spostamento = manca.normalized * passo;
            Muovi(new Vector2(Mathf.Sign(spostamento.x), 0f), Mathf.Abs(spostamento.x));
            Muovi(new Vector2(0f, Mathf.Sign(spostamento.y)), Mathf.Abs(spostamento.y));
        }

        bool inPosizione = manca.magnitude < 0.6f || tempo >= DurataMassimaVolo;
        if (tempo >= pausa && inPosizione && VistaLibera() && !AltroScende())
            Passa(Stato.Mira);
    }

    bool VistaLibera()
    {
        Vector2 partenza = Centro, arrivo = (Vector2)cavaliere.transform.position + Vector2.up;
        return !Physics2D.Linecast(partenza, arrivo, terreno);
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
        direzione = ((Vector2)cavaliere.transform.position + Vector2.up * 0.6f - Centro).normalized;
        disegno.flipX = direzione.x < 0f;
        Passa(Stato.Picchiata);
    }

    void Cala()
    {
        disegno.sprite = picchiata;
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
        disegno.sprite = aTerra;
        if (!atterrato)
        {
            // Finita contro un muro o nel vuoto la picchiata prosegue in caduta.
            cadutaATerra += 40f * Time.deltaTime;
            atterrato = Cadi(cadutaATerra * Time.deltaTime);
            tempo = 0f;
            return;
        }
        if (tempo >= scoperto)
            Passa(Stato.Risale);
    }

    void Precipita()
    {
        disegno.sprite = aTerra;
        if (atterrato)
            return;
        cadutaATerra += 40f * Time.deltaTime;
        atterrato = Cadi(cadutaATerra * Time.deltaTime);
    }

    // Vero quando i piedi toccano terra.
    bool Cadi(float passo)
    {
        RaycastHit2D suolo = Physics2D.Raycast((Vector2)transform.position + Vector2.up * 0.6f, Vector2.down, 0.6f + passo, terreno);
        transform.Translate(0f, suolo ? 0.6f - suolo.distance : -passo, 0f, Space.World);
        return suolo;
    }

    Vector2 Centro => (Vector2)transform.position + Vector2.up * 0.65f;

    // Si sposta fermandosi contro il terreno; restituisce la strada fatta.
    float Muovi(Vector2 verso, float passo)
    {
        const float margine = 0.02f;
        RaycastHit2D muro = Physics2D.CircleCast(Centro, Raggio, verso, passo + margine, terreno);
        // Già a contatto e in allontanamento: il muro non conta.
        if (muro && Vector2.Dot(muro.normal, verso) < 0f)
            passo = Mathf.Min(passo, Mathf.Max(0f, muro.distance - margine));
        transform.Translate(verso * passo, Space.World);
        return passo;
    }

    void Batti() => disegno.sprite = Mathf.Repeat(Time.time, 2f * Battito) < Battito ? aliAperte : aliBasse;

    public override void Colpisci(Vector2 punto, Vector2 direzioneColpo)
    {
        if (stato == Stato.Morto)
            return;
        sangue.Schizza(punto, direzioneColpo);
        vitaAttuale--;
        Avvista();
        if (vitaAttuale <= 0)
        {
            corpo.enabled = false;
            Passa(Stato.Morto);
            return;
        }
        disegno.sprite = aTerra;
        Passa(Stato.Ferito);
    }

    void Passa(Stato nuovo)
    {
        stato = nuovo;
        tempo = 0f;
        cadutaATerra = 0f;
        atterrato = false;
        // Da statua si può toccare senza farsi male.
        contatto.enabled = nuovo != Stato.Statua && nuovo != Stato.Risveglio;
    }
}
