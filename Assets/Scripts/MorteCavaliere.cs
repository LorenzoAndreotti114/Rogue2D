using System;
using UnityEngine;

/// <summary>
/// Quando la vita finisce il cavaliere non risponde più ai comandi e cade a terra.
/// Dopo una breve attesa ricomincia dal punto di partenza, con la vita piena.
/// </summary>
[RequireComponent(typeof(Animator), typeof(VitaCavaliere))]
[RequireComponent(typeof(MovimentoCavaliere), typeof(SaltoCavaliere))]
[RequireComponent(typeof(AttaccoCavaliere), typeof(CapriolaCavaliere))]
public class MorteCavaliere : MonoBehaviour
{
    [SerializeField, Min(0f), Tooltip("Per quanto resta a terra, finita l'animazione, prima di ricominciare (secondi).")]
    float attesa = 1f;

    // Durata delle clip Cavaliere_Morte.
    const float DurataClip = 1.32f;

    Animator animator;
    VitaCavaliere vita;
    MovimentoCavaliere movimento;
    SaltoCavaliere salto;
    AttaccoCavaliere attacco;
    CapriolaCavaliere capriola;

    Vector3 partenza;
    bool cade;          // morto in aria: l'animazione aspetta che tocchi terra
    float tempo;        // dall'inizio dell'animazione

    /// <summary>Vero da quando la vita finisce a quando si ricomincia.</summary>
    public bool InCorso { get; private set; }

    /// <summary>Scatta quando si ricomincia: i nemici tornano al loro posto.</summary>
    public event Action Ricominciato;

    void Awake()
    {
        animator = GetComponent<Animator>();
        vita = GetComponent<VitaCavaliere>();
        movimento = GetComponent<MovimentoCavaliere>();
        salto = GetComponent<SaltoCavaliere>();
        attacco = GetComponent<AttaccoCavaliere>();
        capriola = GetComponent<CapriolaCavaliere>();
        partenza = transform.position;
    }

    void OnEnable() => vita.Cambiata += Controlla;

    void OnDisable() => vita.Cambiata -= Controlla;

    void Controlla()
    {
        if (vita.Attuale == 0 && !InCorso)
            Muori();
    }

    void Muori()
    {
        capriola.Interrompi();
        attacco.Interrompi();
        salto.Interrompi();

        InCorso = true;
        movimento.Bloccato = true;
        cade = !salto.ATerra;
        if (cade)
            Mostra("Danno");
        else
            Crolla();
    }

    void Crolla()
    {
        cade = false;
        tempo = 0f;
        Mostra("Morte");
    }

    void Update()
    {
        if (!InCorso)
            return;

        if (cade)
        {
            if (salto.ATerra)
                Crolla();
            return;
        }

        tempo += Time.deltaTime;
        if (tempo >= DurataClip + attesa)
            Ricomincia();
    }

    void Ricomincia()
    {
        InCorso = false;
        transform.position = partenza;
        movimento.Bloccato = false;
        movimento.Gira(false);
        vita.RiempiTutta();
        Mostra("Idle");
        Ricominciato?.Invoke();
    }

    void Mostra(string stato) => animator.Play($"{stato}_{(movimento.VersoSinistra ? "Sinistra" : "Destra")}", 0, 0f);
}
