using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Inizio della partita e passaggio tra due aree: lo schermo sfuma al nero, si carica la scena nuova, compare il nome della zona
/// e poi il nero si dirada. Finché lo schermo è nero i comandi del cavaliere sono spenti.
/// </summary>
public class TransizioneArea : MonoBehaviour
{
    // Sopra il gioco e la barra della vita, sotto il menu di pausa (10).
    const int Ordine = 8, OrdineSopraIMenu = 20;
    const float VersoNero = 0.6f, Comparsa = 0.4f, Lettura = 1f, Schiarita = 0.7f;

    /// <summary>Comandi del cavaliere: tutti quelli del gioco, tranne menu e pausa.</summary>
    public static InputActionMap Comandi => InputSystem.actions.FindActionMap("Player", throwIfNotFound: true);

    CanvasGroup velo;
    CanvasGroup titolo;

    /// <param name="nome">Nome della zona da mostrare.</param>
    /// <param name="carica">Carica la scena nuova: chiamata quando lo schermo è tutto nero.</param>
    /// <param name="sopraIMenu">Vero se si parte da un menu, che va coperto anche lui.</param>
    public static void Avvia(string nome, Action carica, bool sopraIMenu = false)
    {
        var tela = ElementiInterfaccia.Tela("Transizione", sopraIMenu ? OrdineSopraIMenu : Ordine);
        var transizione = tela.gameObject.AddComponent<TransizioneArea>();
        transizione.Crea(nome);
        transizione.StartCoroutine(transizione.Passa(carica));
    }

    void Crea(string nome)
    {
        var nero = ElementiInterfaccia.Riquadro("Nero", transform, new Color32(0x0A, 0x0A, 0x10, 0xFF));
        nero.rectTransform.anchorMin = Vector2.zero;
        nero.rectTransform.anchorMax = Vector2.one;
        nero.rectTransform.sizeDelta = Vector2.zero;
        velo = nero.gameObject.AddComponent<CanvasGroup>();
        velo.alpha = 0f;

        Text scritta = ElementiInterfaccia.Testo(nome, nero.transform, 22, ElementiInterfaccia.Chiaro);
        scritta.fontStyle = FontStyle.Bold;
        titolo = scritta.gameObject.AddComponent<CanvasGroup>();
        titolo.alpha = 0f;
        var linea = ElementiInterfaccia.Riquadro("Linea", scritta.transform, new Color32(0xD9, 0xA4, 0x41, 0xFF));
        linea.rectTransform.sizeDelta = new Vector2(80f, 1f);
        linea.rectTransform.anchoredPosition = new Vector2(0f, -17f);
    }

    IEnumerator Passa(Action carica)
    {
        yield return Sfuma(velo, 1f, VersoNero);
        DontDestroyOnLoad(gameObject);
        carica();
        yield return null;      // la scena nuova parte dal fotogramma dopo
        GetComponent<Canvas>().sortingOrder = Ordine;
        Comandi.Disable();
        yield return Sfuma(titolo, 1f, Comparsa);
        yield return new WaitForSeconds(Lettura);
        Comandi.Enable();
        yield return Sfuma(velo, 0f, Schiarita);
        Destroy(gameObject);
    }

    static IEnumerator Sfuma(CanvasGroup gruppo, float meta, float durata)
    {
        while (gruppo.alpha != meta)
        {
            yield return null;
            // Il primo fotogramma dopo il caricamento può essere lungo.
            gruppo.alpha = Mathf.MoveTowards(gruppo.alpha, meta, Mathf.Min(Time.deltaTime, 0.05f) / durata);
        }
    }
}
