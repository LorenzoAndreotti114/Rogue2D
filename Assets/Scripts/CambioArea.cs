using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Carica un'altra area portandosi dietro il cavaliere: tacche guadagnate e abilità restano.</summary>
public static class CambioArea
{
    /// <summary>Entra dall'ingresso dell'area, con la vita che si ha: le tacche perse non tornano.</summary>
    public static void Entra(string scena, VitaCavaliere cavaliere) => Carica(scena, cavaliere, false);

    /// <summary>Arriva accanto al braciere dell'area, con la vita piena. I nemici tornano perché la scena si ricarica.</summary>
    public static void Teletrasporta(string scena, VitaCavaliere cavaliere) => Carica(scena, cavaliere, true);

    static void Carica(string scena, VitaCavaliere cavaliere, bool alBraciere)
    {
        int massima = cavaliere.Massima;
        int attuale = alBraciere ? massima : cavaliere.Attuale;
        var tutte = (Abilita[])Enum.GetValues(typeof(Abilita));
        Abilita[] ottenute = cavaliere.TryGetComponent(out AbilitaCavaliere possedute)
            ? Array.FindAll(tutte, possedute.Ha)
            : tutte;
        SceneManager.sceneLoaded += Consegna;
        SceneManager.LoadScene(scena);

        // Prima che cominci il primo fotogramma. Il punto in cui si riparte dopo la morte è già stato
        // preso dalla scena e resta quello, anche arrivando al braciere.
        void Consegna(Scene nuova, LoadSceneMode modo)
        {
            SceneManager.sceneLoaded -= Consegna;
            var vita = UnityEngine.Object.FindAnyObjectByType<VitaCavaliere>();
            if (vita == null)
                return;
            vita.Riprendi(attuale, massima);
            if (vita.TryGetComponent(out AbilitaCavaliere abilita))
                foreach (Abilita quale in ottenute)
                    abilita.Sblocca(quale);
            var braciere = alBraciere ? UnityEngine.Object.FindAnyObjectByType<Braciere>() : null;
            if (braciere != null)
                vita.transform.position = braciere.Arrivo;
        }
    }
}
