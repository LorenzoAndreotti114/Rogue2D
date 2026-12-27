using UnityEngine;

/// <summary>
/// Leva che abbassa il ponte quando la spada la colpisce.
/// Finché il suo guardiano è vivo resta bloccata: trema e basta.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Leva : MonoBehaviour, IColpibile
{
    [SerializeField] GuardiaScudo guardiano;
    [SerializeField] PonteLevatoio ponte;
    [SerializeField, Tooltip("Parte che si inclina.")] Transform manico;
    [SerializeField, Tooltip("Compare sopra la leva quando si può azionare.")] SpriteRenderer freccia;
    [SerializeField, Tooltip("Inclinazione da ferma; azionata va dal lato opposto (gradi).")] float inclinazione = 35f;
    [SerializeField, Min(0.01f), Tooltip("Durata dello scatto (secondi).")] float durata = 0.25f;

    const float DurataTremito = 0.3f;
    const float AmpiezzaTremito = 6f;
    const float OndeggioFreccia = 0.15f;
    const float DurataOndeggio = 1f;

    Vector3 postoFreccia;

    float tempo = float.PositiveInfinity;   // dall'ultimo colpo

    public bool Azionata { get; private set; }

    /// <summary>Vero quando un colpo abbasserebbe il ponte.</summary>
    public bool Pronta => !Azionata && (guardiano == null || !guardiano.Viva);

    void Awake()
    {
        Inclina(inclinazione);
        postoFreccia = freccia.transform.localPosition;
        freccia.enabled = false;
    }

    // Tornando nei giardini il ponte già abbassato resta giù.
    void Start()
    {
        if (!StatoPartita.PonteAbbassato)
            return;
        Azionata = true;
        Inclina(-inclinazione);
        ponte.MettiAbbassato();
    }

    public void Colpisci(Vector2 punto, Vector2 direzione)
    {
        if (Azionata)
            return;
        tempo = 0f;
        if (!Pronta)
            return;
        Azionata = true;
        StatoPartita.PonteAbbassato = true;
        ponte.Abbassa();
    }

    void Update()
    {
        freccia.enabled = Pronta;
        freccia.transform.localPosition = postoFreccia
            + Vector3.up * (OndeggioFreccia * Mathf.Sin(Time.time / DurataOndeggio * 2f * Mathf.PI));

        if (tempo > Mathf.Max(durata, DurataTremito))
            return;
        tempo += Time.deltaTime;

        if (Azionata)
        {
            Inclina(Mathf.Lerp(inclinazione, -inclinazione, tempo / durata));
            return;
        }
        float resto = Mathf.Clamp01(1f - tempo / DurataTremito);
        Inclina(inclinazione + AmpiezzaTremito * resto * Mathf.Sin(tempo / DurataTremito * 6f * Mathf.PI));
    }

    void Inclina(float gradi) => manico.localRotation = Quaternion.Euler(0f, 0f, gradi);
}
