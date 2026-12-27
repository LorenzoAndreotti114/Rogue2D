using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Porta verso un'altra area: quando il cavaliere la tocca i comandi si spengono, lui cammina da solo fino
/// al centro della porta, sparisce nel buio e si passa alla scena indicata.
/// Vita e abilità restano come sono: le tacche perse non tornano.
/// </summary>
public class PassaggioArea : MonoBehaviour
{
    [SerializeField, Tooltip("Nome della scena da caricare: deve essere nell'elenco delle scene del gioco.")] string scena;
    [SerializeField, Tooltip("Zona che fa passare, rispetto a questo oggetto (unità).")] Rect area = new Rect(0f, 0f, 1f, 5f);

    [SerializeField, Tooltip("Nome della zona, mostrato durante il passaggio.")] string nomeZona;
    [SerializeField, Tooltip("Centro della porta, dove il cavaliere si ferma, rispetto a questo oggetto (unità).")] float centro = 0.5f;
    [SerializeField, Min(0.01f), Tooltip("In quanto tempo il cavaliere sparisce nel buio (secondi).")] float sparizione = 0.5f;

    static readonly Color Buio = new Color(0.05f, 0.05f, 0.09f);

    DannoCavaliere cavaliere;
    MovimentoCavaliere movimento;
    SaltoCavaliere salto;
    SpriteRenderer disegno;
    float lato;         // da che parte deve camminare; 0 quando è arrivato
    float tempo;        // da quando è arrivato
    bool entrando;
    bool passato;

    void Start()
    {
        cavaliere = FindAnyObjectByType<DannoCavaliere>();
        if (cavaliere == null)
            return;
        movimento = cavaliere.GetComponent<MovimentoCavaliere>();
        salto = cavaliere.GetComponent<SaltoCavaliere>();
        disegno = cavaliere.GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (entrando)
        {
            Entra();
            return;
        }
        if (cavaliere == null || !cavaliere.CorpoTocca(new Rect((Vector2)transform.position + area.position, area.size)))
            return;
        // Chi sta morendo ricomincia da questa area.
        if (cavaliere.GetComponent<VitaCavaliere>().Attuale == 0)
            return;

        entrando = true;
        lato = Mathf.Sign(Distanza);
        TransizioneArea.Comandi.Disable();
    }

    float Distanza => transform.position.x + centro - cavaliere.transform.position.x;

    void Entra()
    {
        // Chiudendo la pausa i comandi si riaccendono.
        if (!passato && Time.timeScale > 0f && TransizioneArea.Comandi.enabled)
            TransizioneArea.Comandi.Disable();
        if (lato == 0f)
            return;

        // Una capriola può portarlo oltre il centro: allora torna indietro.
        if (Mathf.Abs(Distanza) > 1f)
            lato = Mathf.Sign(Distanza);
        bool arrivato = Distanza * lato <= 0.05f;
        movimento.DirezioneForzata = arrivato ? 0f : lato;
        if (!arrivato || movimento.Bloccato || !salto.ATerra)
            return;
        lato = 0f;
        TransizioneArea.Avvia(nomeZona, Passa);
    }

    // Dopo DannoCavaliere, che ogni fotogramma rimette la trasparenza del disegno.
    void LateUpdate()
    {
        if (!entrando || lato != 0f)
            return;
        tempo += Time.deltaTime;
        float t = Mathf.Clamp01(tempo / sparizione);
        Color colore = Color.Lerp(Color.white, Buio, t * 2f);
        colore.a = Mathf.Clamp01(2f - t * 2f);
        disegno.color = colore;
    }

    void OnDestroy()
    {
        // Uscendo a metà (per esempio dal menu di pausa) i comandi non devono restare spenti.
        if (entrando && !passato)
            TransizioneArea.Comandi.Enable();
    }

    void Passa()
    {
        passato = true;
        var vita = cavaliere.GetComponent<VitaCavaliere>();
        Porta(vita.Attuale, vita.Massima, cavaliere.GetComponent<AbilitaCavaliere>());
        SceneManager.LoadScene(scena);
    }

    // Consegna vita e abilità al cavaliere della scena nuova, prima che cominci il primo fotogramma.
    static void Porta(int attuale, int massima, AbilitaCavaliere possedute)
    {
        var tutte = (Abilita[])Enum.GetValues(typeof(Abilita));
        Abilita[] ottenute = possedute == null ? tutte : Array.FindAll(tutte, possedute.Ha);
        SceneManager.sceneLoaded += Consegna;

        void Consegna(Scene nuova, LoadSceneMode modo)
        {
            SceneManager.sceneLoaded -= Consegna;
            var vita = FindAnyObjectByType<VitaCavaliere>();
            if (vita == null)
                return;
            vita.Riprendi(attuale, massima);
            if (vita.TryGetComponent(out AbilitaCavaliere abilita))
                foreach (Abilita quale in ottenute)
                    abilita.Sblocca(quale);
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube((Vector2)transform.position + area.center, area.size);
    }
}
