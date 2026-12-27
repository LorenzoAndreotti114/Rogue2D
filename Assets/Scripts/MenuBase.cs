using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Parte comune del menu iniziale e di quello di pausa: titolo, voci e pagina dei comandi.
/// Si usa col mouse oppure con W, S o le frecce e Invio.
/// </summary>
public abstract class MenuBase : MonoBehaviour
{
    static (string tasti, string spiegazione)[] ElencoComandi => new[]
    {
        ("A D", "Muoviti"),
        ("Spazio", "Salta"),
        ("J", "Attacca"),
        ("K", "Capriola, quando l'hai trovata"),
        ("Esc", "Pausa"),
    };

    const float LarghezzaVoce = 130f, AltezzaVoce = 20f, DistanzaVoci = 5f;

    Canvas tela;
    GameObject principale;
    GameObject comandi;
    GameObject selezionato;

    // Anche cambiando scena il gioco deve ripartire.
    protected virtual void OnDestroy()
    {
        if (Time.timeScale == 0f)
            FermaGioco(false);
    }

    // I comandi del cavaliere si spengono: un tasto premuto a gioco fermo non deve valere dopo.
    protected static void FermaGioco(bool fermo)
    {
        Time.timeScale = fermo ? 0f : 1f;
        if (fermo)
            TransizioneArea.Comandi.Disable();
        else
            TransizioneArea.Comandi.Enable();
    }

    protected abstract string Titolo { get; }
    protected abstract Color Velo { get; }
    protected abstract (string nome, Action azione)[] Voci { get; }

    protected bool Aperto => tela != null && tela.gameObject.activeSelf;

    protected static bool PremutoEsc =>
        (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

    protected void Apri()
    {
        if (tela == null)
            Crea();
        tela.gameObject.SetActive(true);
        Mostra(principale);
    }

    protected void Chiudi() => tela.gameObject.SetActive(false);

    /// <summary>Chiude il menu per sempre: per quelli creati ogni volta che servono.</summary>
    protected void Elimina()
    {
        Chiudi();
        Destroy(tela.gameObject);
        Destroy(gameObject);
    }

    /// <summary>Dalla pagina dei comandi torna alle voci; falso se era già lì.</summary>
    protected bool TornaAlleVoci()
    {
        if (!comandi.activeSelf)
            return false;
        Mostra(principale);
        return true;
    }

    protected virtual void Update()
    {
        if (!Aperto)
            return;
        // Un clic a vuoto toglie la selezione: senza, la tastiera non funzionerebbe più.
        var eventi = EventSystem.current;
        if (eventi.currentSelectedGameObject != null)
            selezionato = eventi.currentSelectedGameObject;
        else
            eventi.SetSelectedGameObject(selezionato);
    }

    void Mostra(GameObject pagina)
    {
        principale.SetActive(pagina == principale);
        comandi.SetActive(pagina == comandi);
        selezionato = pagina.GetComponentInChildren<Button>().gameObject;
        EventSystem.current.SetSelectedGameObject(selezionato);
    }

    void Crea()
    {
        tela = ElementiInterfaccia.Tela(GetType().Name, 10);
        if (EventSystem.current == null)
            new GameObject("Eventi", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(tela.transform);

        var velo = ElementiInterfaccia.Riquadro("Velo", tela.transform, Velo);
        velo.rectTransform.anchorMin = Vector2.zero;
        velo.rectTransform.anchorMax = Vector2.one;
        velo.rectTransform.sizeDelta = Vector2.zero;

        principale = Pagina("Voci", Titolo, 30);
        float y = -90f;
        foreach (var (nome, azione) in Voci)
        {
            Voce(nome, azione, principale.transform, y);
            y -= AltezzaVoce + DistanzaVoci;
        }

        comandi = Pagina("Comandi", "Comandi", 22);
        var fondo = ElementiInterfaccia.Riquadro("Fondo", comandi.transform, new Color(0.08f, 0.06f, 0.1f, 0.85f));
        fondo.transform.SetAsFirstSibling();
        InAlto(fondo.rectTransform, 0.5f, 0f, -118f, new Vector2(270f, 188f));
        y = -76f;
        foreach (var (tasti, spiegazione) in ElencoComandi)
        {
            Riga(tasti, spiegazione, comandi.transform, y);
            y -= 21f;
        }
        Voce("Indietro", () => Mostra(principale), comandi.transform, y - 6f);
    }

    GameObject Pagina(string nome, string titolo, int misura)
    {
        var pagina = new GameObject(nome, typeof(RectTransform));
        var rt = (RectTransform)pagina.transform;
        rt.SetParent(tela.transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;

        Text scritta = ElementiInterfaccia.Testo(titolo, rt, misura, ElementiInterfaccia.Chiaro);
        scritta.fontStyle = FontStyle.Bold;
        scritta.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1.5f, -1.5f);
        InAlto(scritta.rectTransform, 0.5f, 0f, -44f, new Vector2(300f, 36f));
        return pagina;
    }

    // Tasti a sinistra del centro, spiegazione a destra.
    static void Riga(string tasti, string spiegazione, Transform padre, float y)
    {
        var fila = new GameObject("Tasti", typeof(RectTransform));
        fila.transform.SetParent(padre, false);
        ElementiInterfaccia.InFila(fila, new RectOffset(), 4f).childAlignment = TextAnchor.MiddleRight;
        foreach (string tasto in tasti.Split(' '))
            ElementiInterfaccia.Tasto(tasto, fila.transform);
        InAlto((RectTransform)fila.transform, 1f, -40f, y, new Vector2(100f, 18f));

        Text testo = ElementiInterfaccia.Testo(spiegazione, padre, 11, ElementiInterfaccia.Chiaro);
        testo.alignment = TextAnchor.MiddleLeft;
        InAlto(testo.rectTransform, 0f, -30f, y, new Vector2(180f, 18f));
    }

    static void Voce(string nome, Action azione, Transform padre, float y)
    {
        var fondo = ElementiInterfaccia.Riquadro(nome, padre, Color.white);
        fondo.raycastTarget = true;
        InAlto(fondo.rectTransform, 0.5f, 0f, y, new Vector2(LarghezzaVoce, AltezzaVoce));

        Text testo = ElementiInterfaccia.Testo(nome, fondo.transform, 12, ElementiInterfaccia.Chiaro);
        testo.rectTransform.anchorMin = Vector2.zero;
        testo.rectTransform.anchorMax = Vector2.one;
        testo.rectTransform.sizeDelta = Vector2.zero;

        var pulsante = fondo.gameObject.AddComponent<Button>();
        ColorBlock colori = pulsante.colors;
        colori.normalColor = new Color(0.1f, 0.08f, 0.11f, 0.85f);
        colori.highlightedColor = colori.selectedColor = ElementiInterfaccia.Rosso;
        colori.pressedColor = ElementiInterfaccia.Rosso * 0.8f + Color.black * 0.2f;
        pulsante.colors = colori;
        pulsante.onClick.AddListener(() => azione());
        fondo.gameObject.AddComponent<SelezionaAlPassaggio>();
    }

    protected void MostraComandi() => Mostra(comandi);

    static void InAlto(RectTransform rt, float perno, float x, float y, Vector2 misura)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(perno, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = misura;
    }

    // Col mouse sopra, la voce diventa quella scelta: così ce n'è sempre una sola accesa.
    class SelezionaAlPassaggio : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData dati) => EventSystem.current.SetSelectedGameObject(gameObject);
    }
}
