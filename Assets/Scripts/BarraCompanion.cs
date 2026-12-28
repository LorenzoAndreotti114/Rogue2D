using UnityEngine;
using UnityEngine.UI;

/// <summary>Vita del companion, in piccolo sotto quella del cavaliere. Compare quando lo si libera.</summary>
public class BarraCompanion : MonoBehaviour
{
    static readonly Color Pieno = new Color32(0xC8, 0x3A, 0x32, 0xFF);
    static readonly Color Vuoto = new Color32(0x2E, 0x26, 0x30, 0xFF);
    static readonly Color Spento = new Color(0.45f, 0.45f, 0.5f);

    // Misure in pixel del gioco.
    static readonly Vector2 Tacca = new Vector2(8f, 5f);
    const float DurataLampo = 0.09f;

    Companion companion;
    Image faccia;
    Image[] tacche;
    int mostrata;
    float lampo = float.PositiveInfinity;

    public static void Crea(Companion companion)
    {
        var principale = FindAnyObjectByType<BarraVita>();
        if (principale == null)
            return;
        var barra = new GameObject("BarraCompanion", typeof(RectTransform)).AddComponent<BarraCompanion>();
        var rt = (RectTransform)barra.transform;
        var sopra = (RectTransform)principale.transform;
        rt.SetParent(sopra.parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = sopra.anchoredPosition + new Vector2(2f, -sopra.sizeDelta.y - 2f);
        barra.Disegna(companion);
    }

    void Disegna(Companion chi)
    {
        companion = chi;
        faccia = ElementiInterfaccia.Riquadro("Faccia", transform, Color.white);
        faccia.sprite = Resources.Load<Sprite>("BarraCompanion_Faccia");
        Posa(faccia.rectTransform, Vector2.zero, faccia.sprite.rect.size);

        float x = faccia.sprite.rect.width + 1f;
        tacche = new Image[Companion.VitaMassima];
        for (int i = 0; i < tacche.Length; i++)
        {
            var cornice = ElementiInterfaccia.Riquadro("Tacca", transform, ElementiInterfaccia.Scuro);
            // I bordi si sovrappongono: tra due tacche resta un pixel solo.
            Posa(cornice.rectTransform, new Vector2(x + i * (Tacca.x - 1f), -4f), Tacca);
            tacche[i] = ElementiInterfaccia.Riquadro("Pieno", cornice.transform, Pieno);
            Posa(tacche[i].rectTransform, new Vector2(1f, -1f), Tacca - Vector2.one * 2f);
        }
        mostrata = companion.Vita;
        companion.Cambiata += Aggiorna;
        Colora();
    }

    static void Posa(RectTransform rt, Vector2 posizione, Vector2 misura)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = posizione;
        rt.sizeDelta = misura;
    }

    void OnDestroy()
    {
        if (companion != null)
            companion.Cambiata -= Aggiorna;
    }

    void Aggiorna()
    {
        if (companion.Vita < mostrata)
            lampo = 0f;
        mostrata = companion.Vita;
        Colora();
    }

    void Update()
    {
        if (lampo > DurataLampo)
            return;
        lampo += Time.deltaTime;
        Colora();
    }

    void Colora()
    {
        for (int i = 0; i < tacche.Length; i++)
            tacche[i].color = i < mostrata ? Pieno : i == mostrata && lampo < DurataLampo ? Color.white : Vuoto;
        faccia.color = mostrata > 0 ? Color.white : Spento;
    }
}
