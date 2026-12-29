using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static CostruttoreAreaProva;
using static CostruttoreCastello;
using static CostruttoreGiardini;

/// <summary>
/// Sfondo, luci e decorazioni di tutto il castello. Solo aspetto, niente collider.
/// La parete è un disegno unico, già arredato e con le finestre bucate: dietro si vedono i cieli.
/// Disegni e posti di ArrediCastello.json si rifanno insieme con Design/Riferimenti/castello/sfondo.py.
/// </summary>
static class CostruttoreArredi
{
    [Serializable]
    class Arredi
    {
        public Vector3[] torce, finestre, archi, feritoie, grate, stendardi, neri, lampadari, gocce, armature;
        public Vector3 centroOvest, centroEst;
    }

    const string Cartella = "Assets/Sprites/";
    // Da qui in su comincia la galleria, dove è già sera; più in alto ancora, nel pozzo, è notte.
    const float QuotaSera = 20f, QuotaNotte = 35f;

    static readonly Color Tramonto = new Color(1f, 0.62f, 0.34f);
    static readonly Color Sera = new Color(0.95f, 0.52f, 0.6f);
    static readonly Color Notte = new Color(0.5f, 0.66f, 1f);
    static readonly Color Fredda = new Color(0.55f, 0.8f, 0.95f);
    // Lo sfondo è un po' più scuro di ciò che sta davanti.
    static readonly Color Penombra = new Color(0.88f, 0.88f, 0.9f);

    internal static Material SenzaLuce => AssetDatabase.LoadAssetAtPath<Material>(
        "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");

    internal static void Decora(Transform padre)
    {
        var arredi = JsonUtility.FromJson<Arredi>(System.IO.File.ReadAllText("Assets/Editor/ArrediCastello.json"));

        Scuro(Immagine("PareteOvest", "Castello_Parete_Ovest", padre, arredi.centroOvest, -100));
        Scuro(Immagine("PareteEst", "Castello_Parete_Est", padre, arredi.centroEst, -100));

        // In altezza ogni cielo sta fermo nel suo piano: salendo si passa dal tramonto alla notte.
        var cieli = Figlio("Cieli", padre);
        Cielo("Giardini_Sfondo_Cielo", 3.25f, 0.03f, -112, cieli);
        Cielo("Giardini_Sfondo_Lontano", 3.25f, 0.08f, -111, cieli);
        Cielo("Castello_Crepuscolo_Cielo", 26.5f, 0.03f, -112, cieli);
        Cielo("Castello_Crepuscolo_Lontano", 26.5f, 0.08f, -111, cieli);
        Cielo("Castello_Notte", 47f, 0.03f, -112, cieli);

        var luci = Figlio("LuciFinestre", padre);
        foreach (Vector2 posto in arredi.finestre)
            Finestra(luci, posto);
        foreach (Vector2 posto in arredi.archi)
            Luce("LuceArco", luci, posto + new Vector2(0f, 2.5f), Sera, 0.9f, 5f);
        foreach (Vector2 posto in arredi.feritoie)
            Luce("LuceFeritoia", luci, posto, ColoreCielo(posto.y), 1f, 3.5f);
        foreach (Vector2 posto in arredi.grate)
        {
            Luce("LuceGrata", luci, posto, Fredda, 0.8f, 3f);
            Luce("LuceGrataTerra", luci, posto + Vector2.down * 4f, Fredda, 0.6f, 6f);
        }
        Raggi(luci, "Terra", new Vector2(51f, 5.5f), Tramonto, 0.13f, 0.55f);
        Raggi(luci, "Galleria", new Vector2(52f, 27f), Sera, 0.09f, 0.4f);
        Raggi(luci, "Fondo", new Vector2(130f, 28f), Sera, 0.09f, 0.4f);

        var torce = Figlio("Torce", padre);
        foreach (Vector2 posto in arredi.torce)
            TorciaMuro(torce, posto, intensita: posto.y < -2f ? 1.9f : 2.3f);

        var mobili = Figlio("InMovimento", padre);
        foreach (Vector2 posto in arredi.stendardi)
            Stendardo(mobili, "Castello_Stendardo", posto);
        foreach (Vector2 posto in arredi.neri)
            Stendardo(mobili, "Castello_StendardoRe", posto);
        foreach (Vector2 posto in arredi.lampadari)
            Lampadario(mobili, posto);
        foreach (Vector3 posto in arredi.gocce)
            Goccia(mobili, posto, posto.y - posto.z);

        // Come l'armatura vuota quando dorme: non si capisce quale si sveglia.
        foreach (Vector2 posto in arredi.armature)
            Immagine("ArmaturaDecorativa", "Armatura_Decorazione", padre, posto, -2).GetComponent<SpriteRenderer>().sprite =
                Fotogrammi("Armatura_Decorazione")[0];
    }

    static Color ColoreCielo(float quota) => quota < QuotaSera ? Tramonto : quota < QuotaNotte ? Sera : Notte;

    static void Cielo(string immagine, float quota, float scorrimento, int ordine, Transform padre)
    {
        var livello = Immagine(immagine, immagine, padre, new Vector2(50f, quota), ordine);
        var disegno = livello.GetComponent<SpriteRenderer>();
        disegno.sharedMaterial = SenzaLuce;
        // Tre copie affiancate: coprono l'inquadratura in ogni punto dello scorrimento.
        disegno.drawMode = SpriteDrawMode.Tiled;
        disegno.size = Vector2.Scale(disegno.sprite.bounds.size, new Vector2(3f, 1f));
        Imposta(livello.AddComponent<SfondoLontano>(),
            ("riferimento", new Vector2(50f, quota)), ("scarto", Vector2.zero), ("ritardo", new Vector2(scorrimento, 1f)));
    }

    // Posto: centro della finestra, sul pavimento.
    static void Finestra(Transform padre, Vector2 posto)
    {
        Color colore = ColoreCielo(posto.y);
        float forza = posto.y < QuotaSera ? 1.5f : 1.2f;
        Luce("LuceFinestra", padre, posto + new Vector2(0f, 6f), colore, forza, 6f);
        // Dove il raggio tocca terra.
        Luce("LuceTerra", padre, posto + new Vector2(3.2f, 1.2f), colore, forza, 5f);
        Polvere(padre, posto + new Vector2(0.8f, 6.3f), Color.Lerp(colore, Color.white, 0.4f));
    }

    internal static ParticleSystem Particelle(string nome, Transform padre, Vector2 posto, int ordine, Color colore, float durata)
    {
        var particelle = Segno(nome, padre, posto).gameObject.AddComponent<ParticleSystem>();
        var generale = particelle.main;
        generale.startLifetime = durata;
        generale.startSpeed = 0f;
        generale.startSize = 1f / 16f;
        generale.startColor = colore;
        generale.maxParticles = 40;
        generale.simulationSpace = ParticleSystemSimulationSpace.World;
        var disegno = particelle.GetComponent<ParticleSystemRenderer>();
        disegno.sharedMaterial = SenzaLuce;
        disegno.sortingOrder = ordine;
        return particelle;
    }

    // Granelli che scendono lungo il raggio, con la sua stessa pendenza. Dietro al terreno, che li nasconde alla fine.
    internal static void Polvere(Transform padre, Vector2 posto, Color colore)
    {
        colore.a = 0.45f;
        var particelle = Particelle("Polvere", padre, posto, -45, colore, 18f);
        var generale = particelle.main;
        generale.prewarm = true;
        var emissione = particelle.emission;
        emissione.rateOverTime = 1f;
        var forma = particelle.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = new Vector3(2.4f, 0.5f, 0f);
        var velocita = particelle.velocityOverLifetime;
        velocita.enabled = true;
        velocita.x = new ParticleSystem.MinMaxCurve(0.18f);
        velocita.y = new ParticleSystem.MinMaxCurve(-0.28f);
        velocita.z = new ParticleSystem.MinMaxCurve(0f);
    }

    // Una goccia ogni tanto dal soffitto: sparisce arrivando a terra.
    static void Goccia(Transform padre, Vector2 posto, float altezza)
    {
        const float gravita = 9f;
        var particelle = Particelle("Goccia", padre, posto + Vector2.down * 0.5f, -3, new Color(0.6f, 0.8f, 0.9f, 0.8f),
            Mathf.Sqrt(2f * (altezza - 0.5f) / gravita));
        var generale = particelle.main;
        generale.startSize3D = true;
        generale.startSizeX = 1f / 16f;
        generale.startSizeY = 3f / 16f;
        generale.startSizeZ = 1f;
        generale.duration = 2.6f + Mathf.Repeat(posto.x * 0.37f, 1.6f);     // ognuna col suo ritmo
        var forma = particelle.shape;
        forma.enabled = false;
        var emissione = particelle.emission;
        emissione.rateOverTime = 0f;
        emissione.SetBursts(new[] { new ParticleSystem.Burst(Mathf.Repeat(posto.x * 0.61f, 2f), 1) });
        var spinta = particelle.forceOverLifetime;
        spinta.enabled = true;
        spinta.space = ParticleSystemSimulationSpace.World;
        spinta.x = new ParticleSystem.MinMaxCurve(0f);
        spinta.y = new ParticleSystem.MinMaxCurve(-gravita);
        spinta.z = new ParticleSystem.MinMaxCurve(0f);
    }

    // Lo stesso disegno fa da velo chiaro sullo sfondo e da luce su chi ci passa dentro.
    static void Raggi(Transform padre, string nome, Vector2 centro, Color colore, float velo, float forza)
    {
        var disegno = Immagine("Raggi" + nome, "Castello_Raggi_" + nome, padre, centro, -46).GetComponent<SpriteRenderer>();
        disegno.sharedMaterial = SenzaLuce;
        disegno.color = new Color(colore.r, colore.g + 0.07f, colore.b + 0.07f, velo);

        var luce = Segno("LuceRaggi" + nome, padre, centro).gameObject.AddComponent<Light2D>();
        luce.lightType = Light2D.LightType.Sprite;
        luce.color = colore;
        luce.intensity = forza;
        Imposta(luce, ("m_LightCookieSprite", disegno.sprite));
    }

    // Posto: centro dell'asta.
    internal static GameObject Stendardo(Transform padre, string immagine, Vector2 posto)
    {
        var onda = Fotogrammi(immagine);
        var stendardo = Immagine("Stendardo", immagine, padre, posto + Vector2.down * 2.5f, -92);
        stendardo.GetComponent<SpriteRenderer>().sprite = onda[0];
        ImpostaElenco(stendardo.AddComponent<AnimazioneContinua>(), "fotogrammi", onda);
        Scuro(stendardo);
        return stendardo;
    }

    // Posto: punta della catena disegnata sulla parete.
    static void Lampadario(Transform padre, Vector2 posto)
    {
        var fiamme = Fotogrammi("Castello_Lampadario");
        var lampadario = Immagine("Lampadario", "Castello_Lampadario", padre, posto + Vector2.down * 1.1875f, -48);
        lampadario.GetComponent<SpriteRenderer>().sprite = fiamme[0];
        var luce = Luce("Luce", lampadario.transform, posto + Vector2.down * 1.2f, new Color(1f, 0.74f, 0.45f), 2f, 7.5f);
        var componente = lampadario.AddComponent<Torcia>();
        Imposta(componente, ("luce", luce));
        ImpostaElenco(componente, "fiamma", fiamme);
    }

    internal static void Scuro(GameObject oggetto) => oggetto.GetComponent<SpriteRenderer>().color = Penombra;

    // In ordine di numero: "_10" viene dopo "_9".
    internal static Sprite[] Fotogrammi(string immagine) =>
        AssetDatabase.LoadAllAssetsAtPath(Cartella + immagine + ".png").OfType<Sprite>()
            .OrderBy(sprite => int.Parse(sprite.name.Substring(sprite.name.LastIndexOf('_') + 1))).ToArray();
}
