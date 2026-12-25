using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Disegna la vita del cavaliere come barra a tacche, accanto al riquadro con l'elmo.
/// Una tacca persa lampeggia di bianco e si svuota; l'ultima rimasta pulsa.
/// </summary>
public class BarraVita : MonoBehaviour
{
    [SerializeField] VitaCavaliere vita;
    [SerializeField, Tooltip("Le tacche vengono create qui dentro, da sinistra a destra.")] RectTransform contenitore;

    [Header("Grafica")]
    [SerializeField] Sprite tacca;
    [SerializeField, Tooltip("L'ultima tacca, che chiude la barra.")] Sprite taccaFine;
    [SerializeField] Sprite pieno;
    [SerializeField] Sprite pienoChiaro;
    [SerializeField] Color coloreLampo = new Color(1f, 0.957f, 0.878f);

    [Header("Tempi, in secondi")]
    [SerializeField, Min(0f)] float durataLampo = 0.09f;
    [SerializeField, Min(0.01f)] float durataSvuotamento = 0.14f;
    [SerializeField, Min(0.01f), Tooltip("Quanto dura ogni fase, chiara o scura, dell'ultima tacca.")] float durataPulsazione = 0.26f;

    // Punto in cui il rosso comincia dentro la tacca, dall'angolo in alto a sinistra (pixel).
    static readonly Vector2 PosizionePieno = new Vector2(0f, -2f);

    class Tacca
    {
        public Image Cornice;
        public Image Pieno;
        public bool Piena;
        public float TempoPersa;
    }

    readonly List<Tacca> tacche = new List<Tacca>();

    void OnEnable() => vita.Cambiata += Aggiorna;

    void OnDisable() => vita.Cambiata -= Aggiorna;

    // In Start, quando VitaCavaliere ha già fatto Awake.
    void Start() => Aggiorna();

    void Aggiorna()
    {
        while (tacche.Count < vita.Massima)
            tacche.Add(Crea(tacche.Count));

        for (int i = 0; i < tacche.Count; i++)
        {
            Tacca t = tacche[i];
            t.Cornice.sprite = i == tacche.Count - 1 ? taccaFine : tacca;
            bool piena = i < vita.Attuale;
            if (t.Piena && !piena)
                t.TempoPersa = 0f;
            t.Piena = piena;
        }
    }

    Tacca Crea(int indice)
    {
        Image cornice = CreaImmagine("Tacca", contenitore, tacca, new Vector2(indice * tacca.rect.width, 0f));
        Image rosso = CreaImmagine("Pieno", cornice.rectTransform, pieno, PosizionePieno);
        return new Tacca { Cornice = cornice, Pieno = rosso, TempoPersa = float.PositiveInfinity };
    }

    static Image CreaImmagine(string nome, RectTransform padre, Sprite sprite, Vector2 posizione)
    {
        var immagine = new GameObject(nome, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        RectTransform rt = immagine.rectTransform;
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = posizione;
        rt.sizeDelta = sprite.rect.size;
        immagine.sprite = sprite;
        immagine.raycastTarget = false;
        return immagine;
    }

    // Dopo tutti gli Update, così la barra mostra già la vita di questo fotogramma.
    void LateUpdate()
    {
        bool chiaro = vita.Attuale == 1 && Mathf.Repeat(Time.time, 2f * durataPulsazione) < durataPulsazione;
        float larghezza = pieno.rect.width;

        foreach (Tacca t in tacche)
        {
            float resto = 1f;
            bool lampo = false;
            if (!t.Piena)
            {
                t.TempoPersa += Time.deltaTime;
                lampo = t.TempoPersa < durataLampo;
                resto = 1f - Mathf.Clamp01((t.TempoPersa - durataLampo) / durataSvuotamento);
            }

            t.Pieno.enabled = resto > 0f;
            // Senza sprite l'immagine è un rettangolo di colore pieno.
            t.Pieno.sprite = lampo ? null : t.Piena && chiaro ? pienoChiaro : pieno;
            t.Pieno.color = lampo ? coloreLampo : Color.white;
            t.Pieno.rectTransform.sizeDelta = new Vector2(Mathf.Ceil(resto * larghezza), pieno.rect.height);
        }
    }
}
