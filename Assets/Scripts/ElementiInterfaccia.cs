using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pezzi comuni di menu e suggerimenti, creati da codice: tela, testi, riquadri e tasti.
/// Aspetto provvisorio: carattere di Unity e rettangoli di colore pieno. Misure in pixel del gioco (altezza 240).
/// </summary>
public static class ElementiInterfaccia
{
    public static Color Chiaro => new Color32(0xF2, 0xE6, 0xCF, 0xFF);
    public static Color Scuro => new Color32(0x1A, 0x14, 0x1C, 0xFF);
    public static Color Rosso => new Color32(0x8B, 0x32, 0x2E, 0xFF);

    public static Canvas Tela(string nome, int ordine)
    {
        var tela = new GameObject(nome, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
        tela.renderMode = RenderMode.ScreenSpaceOverlay;
        tela.sortingOrder = ordine;
        // Come la barra della vita.
        var scala = tela.GetComponent<CanvasScaler>();
        scala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scala.referenceResolution = new Vector2(427f, 240f);
        scala.matchWidthOrHeight = 1f;
        return tela;
    }

    public static Image Riquadro(string nome, Transform padre, Color colore)
    {
        var riquadro = new GameObject(nome, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        riquadro.transform.SetParent(padre, false);
        riquadro.color = colore;
        riquadro.raycastTarget = false;
        return riquadro;
    }

    public static Text Testo(string contenuto, Transform padre, int misura, Color colore)
    {
        var testo = new GameObject("Testo", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        testo.transform.SetParent(padre, false);
        testo.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        testo.fontSize = misura;
        testo.color = colore;
        testo.alignment = TextAnchor.MiddleCenter;
        testo.horizontalOverflow = HorizontalWrapMode.Overflow;
        testo.verticalOverflow = VerticalWrapMode.Overflow;
        testo.raycastTarget = false;
        testo.text = contenuto;
        return testo;
    }

    /// <summary>Tasto della tastiera con la sua scritta, largo quanto serve.</summary>
    public static void Tasto(string scritta, Transform padre)
    {
        var bordo = Riquadro("Tasto", padre, Scuro);
        // Più spesso sotto: sembra un tasto in rilievo.
        InFila(bordo.gameObject, new RectOffset(1, 1, 1, 3), 0f);
        var faccia = Riquadro("Faccia", bordo.transform, Chiaro);
        InFila(faccia.gameObject, new RectOffset(5, 5, 1, 1), 0f);
        Testo(scritta, faccia.transform, 10, Scuro).fontStyle = FontStyle.Bold;
    }

    /// <summary>Tasti separati da spazi, seguiti da quello che fanno.</summary>
    public static void TastiESpiegazione(string tasti, string spiegazione, Transform padre)
    {
        foreach (string tasto in tasti.Split(' '))
            Tasto(tasto, padre);
        Testo(spiegazione, padre, 11, Chiaro);
    }

    public static HorizontalLayoutGroup InFila(GameObject oggetto, RectOffset margini, float distanza)
    {
        var fila = oggetto.AddComponent<HorizontalLayoutGroup>();
        fila.padding = margini;
        fila.spacing = distanza;
        fila.childAlignment = TextAnchor.MiddleCenter;
        fila.childForceExpandWidth = fila.childForceExpandHeight = false;
        return fila;
    }
}
