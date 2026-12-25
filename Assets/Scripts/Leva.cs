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
    [SerializeField, Tooltip("Inclinazione da ferma; azionata va dal lato opposto (gradi).")] float inclinazione = 35f;
    [SerializeField, Min(0.01f), Tooltip("Durata dello scatto (secondi).")] float durata = 0.25f;

    const float DurataTremito = 0.3f;
    const float AmpiezzaTremito = 6f;

    float tempo = float.PositiveInfinity;   // dall'ultimo colpo

    public bool Azionata { get; private set; }

    void Awake() => Inclina(inclinazione);

    public void Colpisci(Vector2 punto, Vector2 direzione)
    {
        if (Azionata)
            return;
        tempo = 0f;
        if (guardiano != null && guardiano.Viva)
            return;
        Azionata = true;
        ponte.Abbassa();
    }

    void Update()
    {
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
