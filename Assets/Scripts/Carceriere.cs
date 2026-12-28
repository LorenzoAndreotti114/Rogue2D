using UnityEngine;

/// <summary>
/// Carceriere delle prigioni: frusta la catena rasoterra, che arriva lontano e va saltata.
/// Dopo ogni frustata resta piegato a riprendere fiato: è il momento di colpirlo.
/// Mentre frusta i colpi lo feriscono ma non lo fermano.
/// </summary>
public class Carceriere : NemicoBase
{
    enum Stato { Ronda, Insegue, Attacca, Fiato, Rialzata, Ferito, Morto }

    [Header("Movimento")]
    [SerializeField, Min(0f)] float raggioRonda = 3f;
    [SerializeField, Min(0f)] float velocitaRonda = 1.1f;
    [SerializeField, Min(0f)] float velocitaInseguimento = 1.8f;
    [SerializeField, Min(0f), Tooltip("Pausa ai bordi della ronda (secondi).")] float pausa = 1.2f;

    [Header("Catena")]
    [SerializeField, Min(0f), Tooltip("Distanza da cui comincia la frustata (unità).")] float distanzaAttacco = 5.8f;
    [SerializeField, Min(0f), Tooltip("Lunghezza della catena tesa (unità).")] float portata = 6.5f;
    [SerializeField, Min(0f), Tooltip("Altezza da superare saltando (unità).")] float altezzaCatena = 0.7f;
    [SerializeField, Min(1), Tooltip("Tacche di vita tolte dalla catena.")] int danno = 1;

    // Tempi delle clip Carceriere_*, in secondi.
    const float InizioColpo = 0.75f;    // la catena parte: fin qui è il preavviso
    const float FineColpo = 1f;         // poi torna indietro e non ferisce più
    const float DurataAttacco = 1.6f;
    const float DurataFiato = 1f;
    const float DurataRialzata = 0.42f;
    const float DurataFerita = 0.39f;
    const float DurataMorte = 1.11f;

    Stato stato;
    bool haColpito;

    public override bool Vivo => stato != Stato.Morto;

    protected override void Ricomincia() => Passa(Stato.Ronda);

    protected override void Aggiorna()
    {
        switch (stato)
        {
            case Stato.Ronda:
                Guarda();
                if (Allerta)
                    Passa(Stato.Insegue);
                else
                    Pattuglia(raggioRonda, velocitaRonda, pausa);
                break;
            case Stato.Insegue: Insegui(); break;
            case Stato.Attacca:
                Mostra("Attacco");
                if (tempo < InizioColpo)
                    Preannuncia(CentroCatena, DimensioniCatena, InizioColpo - tempo);
                if (!haColpito && tempo >= InizioColpo && tempo < FineColpo)
                    haColpito = ColpisciArea(CentroCatena, DimensioniCatena, danno);
                if (tempo >= DurataAttacco)
                    Passa(Stato.Fiato);
                break;
            case Stato.Fiato:
                Mostra("Fiato");
                if (tempo >= DurataFiato)
                    Passa(Stato.Rialzata);
                break;
            case Stato.Rialzata:
                Mostra("Rialzata");
                if (tempo >= DurataRialzata)
                    Riparti();
                break;
            case Stato.Ferito:
                Arretra(DurataFerita);
                if (tempo >= DurataFerita)
                    Riparti();
                break;
            case Stato.Morto:
                Svanisci(DurataMorte + 1.5f);
                break;
        }
    }

    Vector2 CentroCatena => new Vector2(portata * 0.5f, altezzaCatena * 0.5f);
    Vector2 DimensioniCatena => new Vector2(portata, altezzaCatena);

    void Riparti()
    {
        Avvista();
        Passa(Stato.Insegue);
    }

    void Insegui()
    {
        Guarda();
        if (!Allerta)
        {
            Passa(Stato.Ronda);
            return;
        }
        GiraVersoCavaliere();
        Vector2 scarto = Scarto;
        // Aspetta che lui sia alla sua altezza: chi sta su una piattaforma non lo prenderebbe.
        if (Mathf.Abs(scarto.x) <= distanzaAttacco)
        {
            if (Mathf.Abs(scarto.y) < 1f)
                Passa(Stato.Attacca);
            else
                Mostra("Idle");
            return;
        }
        Mostra(Cammina(velocitaInseguimento) ? "Camminata" : "Idle");
    }

    public override void Colpisci(Vector2 punto, Vector2 direzione)
    {
        if (stato == Stato.Morto)
            return;

        sangue.Schizza(punto, direzione);
        vitaAttuale--;
        versoSpinta = Mathf.Sign(direzione.x);
        Avvista();
        if (vitaAttuale <= 0)
        {
            disegno.flipX = direzione.x > 0f;
            corpo.enabled = false;
            Passa(Stato.Morto);
            Mostra("Morte");
            return;
        }
        if (stato == Stato.Attacca)
            return;
        // Si gira verso chi lo colpisce.
        disegno.flipX = direzione.x > 0f;
        Passa(Stato.Ferito);
        Mostra("Danno", true);
    }

    void Passa(Stato nuovo)
    {
        stato = nuovo;
        tempo = 0f;
        haColpito = false;
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        if (disegno == null)
            disegno = GetComponent<SpriteRenderer>();
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(CentroArea(CentroCatena), DimensioniCatena);
    }
}
