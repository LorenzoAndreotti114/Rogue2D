using UnityEngine;
using UnityEngine.UI;

/// <summary>Mostra in basso al centro il suggerimento della zona in cui si trova il cavaliere.</summary>
public class PannelloSuggerimenti : MonoBehaviour
{
    [SerializeField, Min(0.01f), Tooltip("Durata della comparsa e della scomparsa (secondi).")] float dissolvenza = 0.2f;
    [SerializeField, Tooltip("Distanza dal fondo dello schermo (pixel del gioco).")] float altezza = 14f;

    Suggerimento[] suggerimenti;
    Suggerimento mostrato;
    DannoCavaliere cavaliere;
    AbilitaCavaliere abilita;
    CanvasGroup pannello;

    void Start()
    {
        suggerimenti = FindObjectsByType<Suggerimento>();
        cavaliere = FindAnyObjectByType<DannoCavaliere>();
        if (cavaliere == null || suggerimenti.Length == 0)
        {
            enabled = false;
            return;
        }
        abilita = cavaliere.GetComponent<AbilitaCavaliere>();

        // Sopra il gioco, sotto il menu di pausa.
        var tela = ElementiInterfaccia.Tela("Suggerimenti", 5);
        var riquadro = ElementiInterfaccia.Riquadro("Riquadro", tela.transform, new Color(0.08f, 0.06f, 0.1f, 0.8f));
        RectTransform rt = riquadro.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, altezza);
        ElementiInterfaccia.InFila(riquadro.gameObject, new RectOffset(8, 8, 4, 4), 5f);
        var misura = riquadro.gameObject.AddComponent<ContentSizeFitter>();
        misura.horizontalFit = misura.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        pannello = riquadro.gameObject.AddComponent<CanvasGroup>();
        pannello.alpha = 0f;
    }

    void Update()
    {
        Suggerimento adatto = null;
        foreach (Suggerimento s in suggerimenti)
            if (s.Vale(cavaliere, abilita))
            {
                adatto = s;
                break;
            }

        // Il testo cambia solo quando quello vecchio è sparito.
        if (adatto != null && adatto != mostrato && pannello.alpha <= 0f)
            Scrivi(adatto);
        float meta = adatto != null && adatto == mostrato ? 1f : 0f;
        pannello.alpha = Mathf.MoveTowards(pannello.alpha, meta, Time.deltaTime / dissolvenza);
    }

    void Scrivi(Suggerimento nuovo)
    {
        mostrato = nuovo;
        foreach (Transform vecchio in pannello.transform)
        {
            vecchio.gameObject.SetActive(false);
            Destroy(vecchio.gameObject);
        }
        ElementiInterfaccia.TastiESpiegazione(nuovo.Tasti, nuovo.Spiegazione, pannello.transform);
    }
}
