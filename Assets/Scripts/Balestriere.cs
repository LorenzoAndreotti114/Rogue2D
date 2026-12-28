using UnityEngine;

/// <summary>
/// Balestriere: sta al suo posto, mira per un attimo e tira un dardo dritto, poi ricarica.
/// Tira solo se il dardo può arrivare al cavaliere: chi sta dietro un gradino o molto più in basso è al riparo.
/// </summary>
public class Balestriere : NemicoBase
{
    enum Stato { Ronda, Pronto, Mira, Tira, Ricarica, Ferito, Morto }

    [Header("Ronda")]
    [SerializeField, Min(0f)] float raggioRonda = 1.5f;
    [SerializeField, Min(0f)] float velocitaRonda = 1.2f;
    [SerializeField, Min(0f), Tooltip("Pausa prima di tornare indietro (secondi).")] float pausa = 1.5f;

    [Header("Tiro")]
    [SerializeField] Dardo dardo;
    [SerializeField, Tooltip("Da dove parte il dardo rispetto ai piedi, guardando a destra.")] Vector2 bocca = new Vector2(1.4f, 1.78f);
    [SerializeField, Min(0f), Tooltip("Attesa tra la ricarica e la mira (secondi).")] float attesa = 0.3f;
    [SerializeField, Min(0f), Tooltip("Tira se il cavaliere non è più in basso di così (unità).")] float sottoTiro = 0.7f;
    [SerializeField, Min(0f), Tooltip("Tira se il cavaliere non è più in alto di così: comprende chi sta saltando (unità).")] float sopraTiro = 3f;

    // Tempi delle clip Balestriere_*, in secondi.
    const float DurataMira = 0.5f;
    const float DurataTiro = 0.35f;
    const float DurataRicarica = 1.4f;
    const float DurataFerita = 0.4f;
    const float DurataMorte = 1f;

    Stato stato;
    Dardo inVolo;       // sempre lo stesso: tra un tiro e l'altro ha già finito il suo volo
    bool scarica;       // ha tirato e deve ancora ricaricare

    public override bool Vivo => stato != Stato.Morto;

    protected override void Awake()
    {
        base.Awake();
        inVolo = Instantiate(dardo, transform.parent);
        inVolo.gameObject.SetActive(false);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (inVolo != null)
            Destroy(inVolo.gameObject);
    }

    protected override void Ricomincia()
    {
        inVolo.gameObject.SetActive(false);
        scarica = false;
        Passa(Stato.Ronda);
    }

    protected override void Aggiorna()
    {
        switch (stato)
        {
            case Stato.Ronda:
                Guarda();
                if (Allerta)
                    Passa(Stato.Pronto);
                else
                    Pattuglia(raggioRonda, velocitaRonda, pausa);
                break;
            case Stato.Pronto: Aspetta(); break;
            case Stato.Mira:
                Mostra("Mira");
                // Nella seconda metà la direzione è decisa: chi gli rotola alle spalle lo fa tirare a vuoto.
                if (tempo < DurataMira * 0.5f)
                    GiraVersoCavaliere();
                if (tempo >= DurataMira)
                    Tira();
                break;
            case Stato.Tira:
                if (tempo >= DurataTiro)
                    Passa(Stato.Ricarica);
                break;
            case Stato.Ricarica:
                Mostra("Ricarica");
                if (tempo >= DurataRicarica)
                {
                    scarica = false;
                    Passa(Stato.Pronto);
                }
                break;
            case Stato.Ferito:
                Arretra(DurataFerita);
                if (tempo >= DurataFerita)
                    Passa(scarica ? Stato.Ricarica : Stato.Pronto);
                break;
            case Stato.Morto:
                Svanisci(DurataMorte + 1.5f);
                break;
        }
    }

    void Aspetta()
    {
        Guarda();
        if (!Allerta)
        {
            Passa(Stato.Ronda);
            return;
        }
        Mostra("Idle");
        GiraVersoCavaliere();
        if (tempo >= attesa && SottoTiro())
            Passa(Stato.Mira);
    }

    bool SottoTiro()
    {
        Vector2 scarto = Scarto;
        if (scarto.y < -sottoTiro || scarto.y > sopraTiro)
            return false;
        Vector2 partenza = (Vector2)transform.position + Vector2.up * bocca.y;
        return !Physics2D.Raycast(partenza, new Vector2(Verso, 0f), Mathf.Abs(scarto.x), terreno);
    }

    void Tira()
    {
        scarica = true;
        inVolo.Parti(CentroArea(bocca), Verso, cavaliere);
        Passa(Stato.Tira);
        Mostra("Tiro");
    }

    public override void Colpisci(Vector2 punto, Vector2 direzione)
    {
        if (stato == Stato.Morto)
            return;

        sangue.Schizza(punto, direzione);
        vitaAttuale--;
        versoSpinta = Mathf.Sign(direzione.x);
        // Si gira verso chi lo colpisce.
        disegno.flipX = direzione.x > 0f;
        Avvista();
        if (vitaAttuale <= 0)
        {
            corpo.enabled = false;
            Passa(Stato.Morto);
            Mostra("Morte");
            return;
        }
        Passa(Stato.Ferito);
        Mostra("Danno", true);
    }

    void Passa(Stato nuovo)
    {
        stato = nuovo;
        tempo = 0f;
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + (Vector3)bocca, 0.2f);
    }
}
