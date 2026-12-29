using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static CostruttoreAreaProva;
using static CostruttoreArredi;
using static CostruttoreCastello;
using static CostruttoreGiardini;

/// <summary>
/// Sfondo, luci e decorazioni della torre. Solo aspetto, niente collider.
/// La parete è un disegno unico, già arredato e bucato dove si vede la notte; le piattaforme di legno stanno in Torre_Davanti.
/// Disegni e posti di ArrediTorre.json si rifanno insieme con Design/Riferimenti/torre/sfondo.py.
/// </summary>
static class CostruttoreArrediTorre
{
    [Serializable]
    class Arredi
    {
        public Vector2[] torce, finestre, archi, feritoie, rosoni, neri, campane;
    }

    // Zona coperta dai disegni grandi, come in sfondo.py.
    static readonly Vector2 Centro = new Vector2(26f, 32f);
    static readonly Color Luna = new Color(0.5f, 0.66f, 1f);
    internal static readonly Color Notte = new Color(0.72f, 0.82f, 1f);
    internal const float LuceDiFondo = 0.6f;
    // A sinistra del muro della torre e sotto la sala dei gargoyle si è all'aperto.
    const float Aperto = 40f, SottoLaSala = 18f;

    internal static void Decora(Transform padre)
    {
        var arredi = JsonUtility.FromJson<Arredi>(System.IO.File.ReadAllText("Assets/Editor/ArrediTorre.json"));

        Immagine("Parete", "Torre_Parete", padre, Centro, -100);
        // Sopra le tessere (0), sotto ciò che sta davanti (1).
        var davanti = Immagine("Piattaforme", "Torre_Davanti", padre, Centro, 0);
        davanti.transform.position += Vector3.back * 0.1f;

        // Salendo, monti e cima lontana scendono: si sente l'altezza.
        var cieli = Figlio("Cieli", padre);
        Lontano("Castello_Notte", cieli, -112, true, new Vector2(7f, 3.5f), new Vector2(2.5f, -3.5f), new Vector2(0.04f, 0f));
        Lontano("Torre_Monti", cieli, -111, true, new Vector2(7f, 3.5f), new Vector2(0f, 0.625f), new Vector2(0.08f, 0.5f));
        Lontano("Torre_Lontana", cieli, -110, false, new Vector2(10f, 3.5f), new Vector2(1.9f, -2.25f), new Vector2(0.15f, 0.5f));

        var luci = Figlio("LuciNotte", padre);
        LuceAperto(luci);
        foreach (Vector2 posto in arredi.finestre)
        {
            Luce("LuceFinestra", luci, posto + new Vector2(0f, 6f), Luna, 1.6f, 6f);
            Luce("LuceTerra", luci, posto + new Vector2(3f, 1f), Luna, 1.3f, 5f);
            Polvere(luci, posto + new Vector2(0.8f, 6.3f), Color.Lerp(Luna, Color.white, 0.4f));
        }
        foreach (Vector2 posto in arredi.archi)
        {
            Luce("LuceArco", luci, posto + Vector2.up * 3f, Luna, 1.3f, 5.5f);
            Polvere(luci, posto + new Vector2(0.6f, 4.6f), Color.Lerp(Luna, Color.white, 0.4f));
        }
        foreach (Vector2 posto in arredi.feritoie)
            Luce("LuceFeritoia", luci, posto, Luna, 1.3f, 3.5f);
        foreach (Vector2 posto in arredi.rosoni)
        {
            Luce("LuceRosone", luci, posto, Luna, 2.3f, 7.5f);
            Luce("LuceRosoneTerra", luci, posto + new Vector2(3f, -5f), Luna, 1.3f, 6f);
            Polvere(luci, posto + new Vector2(0.8f, 1.5f), Color.Lerp(Luna, Color.white, 0.4f));
        }
        Raggi(luci);

        var torce = Figlio("Torce", padre);
        foreach (Vector2 posto in arredi.torce)
            TorciaMuro(torce, posto, intensita: 2.2f, raggio: 7f);

        var mobili = Figlio("InMovimento", padre);
        foreach (Vector2 posto in arredi.neri)
        {
            var stendardo = Stendardo(mobili, "Castello_StendardoRe", posto);
            // All'aperto il vento è più forte.
            if (posto.x < Aperto && posto.y < SottoLaSala)
                Imposta(stendardo.GetComponent<AnimazioneContinua>(), ("durata", 2.2f));
        }
        // Posto: cima del ceppo a cui è appesa.
        foreach (Vector2 posto in arredi.campane)
            Immagine("Campana", "Torre_Campana", mobili, posto + Vector2.down * 3.5f, -20);
        Foglie(mobili);
    }

    /// <summary>Catena del montacarichi, da "basso" in su per "altezza" unità.</summary>
    internal static void Catena(Transform padre, Vector2 basso, float altezza)
    {
        var disegno = Immagine("Catena", "Torre_Catena", padre, basso + Vector2.up * altezza * 0.5f, -13).GetComponent<SpriteRenderer>();
        disegno.drawMode = SpriteDrawMode.Tiled;
        disegno.size = new Vector2(disegno.sprite.bounds.size.x, altezza);
    }

    static void Lontano(string immagine, Transform padre, int ordine, bool ripeti, Vector2 riferimento, Vector2 scarto, Vector2 ritardo)
    {
        var livello = Immagine(immagine, immagine, padre, riferimento + scarto, ordine);
        var disegno = livello.GetComponent<SpriteRenderer>();
        disegno.sharedMaterial = SenzaLuce;
        if (ripeti)
        {
            disegno.drawMode = SpriteDrawMode.Tiled;
            disegno.size = Vector2.Scale(disegno.sprite.bounds.size, new Vector2(3f, 1f));
        }
        Imposta(livello.AddComponent<SfondoLontano>(), ("riferimento", riferimento), ("scarto", scarto), ("ritardo", ritardo));
    }

    static void LuceAperto(Transform padre)
    {
        var luce = Segno("LuceAperto", padre, Vector2.zero).gameObject.AddComponent<Light2D>();
        luce.lightType = Light2D.LightType.Freeform;
        luce.color = Notte;
        luce.intensity = 0.2f;
        luce.shapeLightFalloffSize = 5f;
        luce.SetShapePath(new[] { new Vector3(-24f, -9f), new Vector3(35f, -9f), new Vector3(35f, 16f), new Vector3(-24f, 16f) });
    }

    // Lo stesso disegno fa da velo chiaro sullo sfondo e da luce su chi ci passa dentro.
    static void Raggi(Transform padre)
    {
        var disegno = Immagine("Raggi", "Torre_Raggi", padre, Centro, -46).GetComponent<SpriteRenderer>();
        disegno.sharedMaterial = SenzaLuce;
        disegno.color = new Color(0.47f, 0.65f, 1f, 0.12f);
        var luce = Segno("LuceRaggi", padre, Centro).gameObject.AddComponent<Light2D>();
        luce.lightType = Light2D.LightType.Sprite;
        luce.color = Luna;
        luce.intensity = 0.55f;
        Imposta(luce, ("m_LightCookieSprite", disegno.sprite));
    }

    // Foglie portate dal vento sul camminamento, dietro ai personaggi. Spariscono prima del muro della torre.
    static void Foglie(Transform padre)
    {
        var particelle = Particelle("Foglie", padre, new Vector2(-19f, 7f), -4, new Color(0.38f, 0.45f, 0.42f), 16f);
        var generale = particelle.main;
        generale.prewarm = true;
        generale.startSize = 2f / 16f;
        var emissione = particelle.emission;
        emissione.rateOverTime = 1.4f;
        var forma = particelle.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = new Vector3(0.5f, 12f, 0f);
        var velocita = particelle.velocityOverLifetime;
        velocita.enabled = true;
        velocita.x = new ParticleSystem.MinMaxCurve(2.6f, 3.5f);
        velocita.y = new ParticleSystem.MinMaxCurve(-0.35f, 0.1f);
        velocita.z = new ParticleSystem.MinMaxCurve(0f, 0f);
    }

    [MenuItem("Rogue2D/Importa grafica della torre")]
    public static void Importa()
    {
        foreach (string nome in new[] { "Parete", "Davanti", "Raggi", "Monti", "Lontana", "Campana", "Medaglione", "Catena" })
            CostruttoreTorre.ImpostaImmagine($"Assets/Sprites/Torre_{nome}.png", false);
        // Ciò che sta a terra ha il perno sull'ultimo pixel in basso.
        foreach (string nome in new[] { "Montacarichi", "PortaRe", "Gabbia", "GabbiaRotta" })
            CostruttoreTorre.ImpostaImmagine($"Assets/Sprites/Torre_{nome}.png", true);
    }
}
