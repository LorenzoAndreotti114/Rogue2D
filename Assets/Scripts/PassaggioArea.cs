using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Porta verso un'altra area: quando il cavaliere la tocca carica la scena indicata.
/// Vita e abilità restano come sono: le tacche perse non tornano.
/// </summary>
public class PassaggioArea : MonoBehaviour
{
    [SerializeField, Tooltip("Nome della scena da caricare: deve essere nell'elenco delle scene del gioco.")] string scena;
    [SerializeField, Tooltip("Zona che fa passare, rispetto a questo oggetto (unità).")] Rect area = new Rect(0f, 0f, 1f, 5f);

    DannoCavaliere cavaliere;

    void Start() => cavaliere = FindAnyObjectByType<DannoCavaliere>();

    void Update()
    {
        if (cavaliere == null || !cavaliere.CorpoTocca(new Rect((Vector2)transform.position + area.position, area.size)))
            return;
        // Chi sta morendo ricomincia da questa area.
        var vita = cavaliere.GetComponent<VitaCavaliere>();
        if (vita.Attuale == 0)
            return;

        enabled = false;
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
