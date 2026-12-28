using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using static CostruttoreAreaProva;

/// <summary>
/// Ricostruisce i giardini grezzi nella scena Giardini: menu Rogue2D > Ricostruisci giardini.
/// Misure in blocchi da 1 unità, come nell'area di prova. Ciò che si aggiunge a mano dentro "Giardini" va perso.
/// Con il solo salto (3 unità in alto, quasi 4 in lungo) si deve arrivare fino alla capriola.
/// </summary>
public static class CostruttoreGiardini
{
    const string NomeScena = "Giardini";
    const int LivelloTerreno = 6;
    // Le decorazioni entrano di 2 pixel nel suolo, dietro l'erba, così non sembrano sospese.
    const float Affondo = 0.125f;

    // Passaggio basso: 2 unità di altezza, ci si passa solo con la capriola.
    const int PassaggioInizio = 86, PassaggioFine = 90;
    // Secondo passaggio basso, sotto una siepe.
    const int ArcoInizio = 114, ArcoFine = 118;
    // Fossato davanti al castello, largo quanto il ponte.
    const int FossatoInizio = 200, FossatoFine = 210, FossatoFondo = -4;
    const int Fine = 230;
    const float CimaInquadrata = 20f;
    // Grotta del segreto, scavata nel muro iniziale: dietro il gradino un passaggio basso, che si fa
    // solo con la capriola, e poi l'arena. Da fuori si vede solo l'inizio del passaggio.
    const int MuroInizio = -52, MuroFine = -14, MuroCima = 24;
    const int ArenaInizio = -42, ArenaFine = -18, NicchiaInizio = -16;
    const int GrottaQuota = 2, SoffittoPassaggio = 4, SoffittoArena = 12;
    // Il terreno attorno alla grotta è un disegno unico, che sfuma nel buio: queste tessere non si disegnano.
    // Disegno, masso e piattaforme vengono da Design/Riferimenti/grotta/anteprima.py: vanno cambiati insieme.
    static readonly RectInt RocciaDisegnata = new RectInt(-46, -4, 33, 25);

    const int PiattaformaCuore = 8;

    [MenuItem("Rogue2D/Ricostruisci giardini")]
    public static void Ricostruisci()
    {
        if (SceneManager.GetActiveScene().name != NomeScena)
        {
            Debug.LogError($"Apri prima la scena {NomeScena}.");
            return;
        }

        var vecchia = GameObject.Find(NomeScena);
        if (vecchia != null)
            Object.DestroyImmediate(vecchia);

        Svuota();
        DisegnaTerreno();

        var radice = new GameObject(NomeScena).transform;
        // Il muro finto si disegna quando della grotta è scavata solo la nicchia che si vede da fuori.
        Scava(NicchiaInizio, MuroFine, GrottaQuota, SoffittoPassaggio);
        var copertura = MuroFinto(radice);
        Scava(ArenaFine, MuroFine, GrottaQuota, SoffittoPassaggio);
        Scava(ArenaInizio, ArenaFine, GrottaQuota, SoffittoArena);
        InternoGrotta();
        var terreno = CreaTerreno(radice, FossatoFine);
        CopiaDavanti(terreno, PassaggioInizio, PassaggioFine);
        foreach (Vector2Int casella in RocciaDisegnata.allPositionsWithin)
            terreno.SetTile((Vector3Int)casella, null);
        Sfondo(radice);
        LimiteAlto(radice);
        Ingresso(Figlio("1_Ingresso", radice));
        Grotta(radice, copertura);
        Cortile(Figlio("2_Cortile", radice));
        Viale(Figlio("3_Viale", radice));
        Ponte(Figlio("4_Ponte", radice));
        Decorazioni(Figlio("Decorazioni", radice));
        Suggerimenti(Figlio("Suggerimenti", radice));

        EditorSceneManager.MarkSceneDirty(radice.gameObject.scene);
    }

    static void Sfondo(Transform padre)
    {
        var sfondo = Segno("Sfondo", padre, Vector2.zero);
        // Dal fondo: quanto ogni livello scorre rispetto alla telecamera. Il cielo è fermo: un sole solo.
        Livello("Cielo", 0f, 0);
        Livello("Lontano", 0.08f, 1);
        Livello("Medio", 0.2f, 2);
        Livello("Vicino", 0.4f, 3);

        void Livello(string nome, float scorrimento, int ordine)
        {
            var livello = Figlio(nome, sfondo).gameObject;
            var disegno = livello.AddComponent<SpriteRenderer>();
            disegno.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/Giardini_Sfondo_{nome}.png");
            disegno.sortingOrder = -100 + ordine;
            // Tre copie affiancate: coprono l'inquadratura in ogni punto dello scorrimento.
            disegno.drawMode = SpriteDrawMode.Tiled;
            disegno.size = Vector2.Scale(disegno.sprite.bounds.size, new Vector2(3f, 1f));
            Imposta(livello.AddComponent<SfondoLontano>(), ("ritardo", new Vector2(scorrimento, 0.1f)));
        }

        // Sopra lo sfondo il cielo continua con lo stesso colore della sua prima riga.
        var telecamera = Camera.main;
        telecamera.clearFlags = CameraClearFlags.SolidColor;
        telecamera.backgroundColor = new Color32(0xFE, 0xB1, 0x65, 0xFF);
        // Da poco dopo il muro iniziale a poco prima della fine del castello.
        Imposta(telecamera.GetComponent<TelecameraSegue>(), ("limiti", new Rect(-20f, -8f, Fine + 14f, CimaInquadrata + 8f)));
        EditorUtility.SetDirty(telecamera);
    }

    // Soffitto invisibile sul bordo dell'inquadratura: con doppio salto e salto a muro si scalerebbero i muri
    // fino in cima, uscendo dall'area.
    static void LimiteAlto(Transform padre)
    {
        const float altezza = MuroCima + 4f - CimaInquadrata;
        var limite = Segno("LimiteAlto", padre, new Vector2((MuroInizio + Fine) * 0.5f, CimaInquadrata + altezza * 0.5f)).gameObject;
        limite.layer = LivelloTerreno;
        limite.AddComponent<BoxCollider2D>().size = new Vector2(Fine - MuroInizio, altezza);
    }

    static void DisegnaTerreno()
    {
        Riempi(MuroInizio, Fine, -16, 0);          // suolo
        Riempi(MuroInizio, MuroFine, 0, MuroCima);            // muro iniziale

        // 1. Ingresso: gradino davanti alla grotta del segreto e due gradini.
        Riempi(MuroFine, -7, 0, GrottaQuota);
        Riempi(9, 12, 0, 1);
        Riempi(12, 16, 0, 2);

        // 2. Cortile: fossa da saltare, poi rovi larghi da superare passando sulla piattaforma.
        Scava(38, 41, -2, 0);
        Riempi(54, 57, 0, 2);
        Riempi(58, 66, 3, 4);
        Scava(59, 65, -2, 0);
        Riempi(77, 81, 0, 2);               // piedistallo della capriola: ferma anche la guardia
        Riempi(PassaggioInizio, PassaggioFine, 2, 24);

        // 3. Viale: piano fino al primo cane, poi rovi con piattaforme su due altezze.
        // Il gradino iniziale e l'isola in mezzo sono al sicuro; la piattaforma alta fa saltare l'isola.
        Riempi(142, 145, 0, 2);
        Scava(146, 151, -2, 0);             // il blocco prima della fossa è il gradino per risalire
        Riempi(147, 149, 3, 4);
        Riempi(151, 155, 0, 2);
        Riempi(151, 153, 5, 6);
        Scava(155, 161, -2, 0);
        Riempi(157, 159, 3, 4);

        // 4. Fossato con un gradino per risalire, poi il selciato davanti al castello, che è un disegno (vedi Facciata).
        Scava(FossatoInizio, FossatoFine, FossatoFondo, 0);
        Riempi(FossatoInizio, FossatoInizio + 2, FossatoFondo, -2);
    }

    // Soffitto irregolare, un masso per salire e tre piattaforme: bastano i salti normali partendo dal masso.
    static void InternoGrotta()
    {
        Riempi(-42, -39, 11, 12);
        Riempi(-36, -34, 11, 12);
        Riempi(-23, -21, 11, 12);
        Riempi(-21, -18, 10, 12);

        Riempi(-42, -40, 2, 4);
        Riempi(-38, -34, 5, 6);
        Riempi(-32, -28, 7, PiattaformaCuore);
        Riempi(-26, -22, 5, 6);
    }

    static void Ingresso(Transform padre)
    {
        SiepeSolida(padre, new Rect(20f, 0f, 2f, 2f), 0);

        Guardia("Guardia", padre, 29f);
        CreaBraciere(padre, 7.5f, "I giardini");
    }

    static Transform MuroFinto(Transform padre)
    {
        var copertura = Figlio("MuroFinto", padre);
        var oggetto = new GameObject("Tilemap", typeof(Grid), typeof(Tilemap), typeof(TilemapRenderer));
        oggetto.transform.SetParent(copertura);
        oggetto.transform.localPosition = new Vector3(-0.5f, -0.5f);
        oggetto.GetComponent<TilemapRenderer>().sortingOrder = 6;    // davanti a tutto, cavaliere compreso
        // Copre tutta la roccia disegnata, fino alla nicchia che si vede da fuori.
        DisegnaTessere(oggetto.GetComponent<Tilemap>(), new RectInt(RocciaDisegnata.xMin, RocciaDisegnata.yMin,
            NicchiaInizio - RocciaDisegnata.xMin + 1, RocciaDisegnata.height), Fine);
        return copertura;
    }

    // Segreto: tre ondate di nemici attorno al cavaliere e un cuore. Ci si entra solo con la capriola.
    static void Grotta(Transform padre, Transform copertura)
    {
        const float centro = (ArenaInizio + ArenaFine) * 0.5f, larghezza = ArenaFine - ArenaInizio;
        var grotta = Segno("Grotta", padre, new Vector2(centro, GrottaQuota));
        copertura.SetParent(grotta);

        var atmosfera = Atmosfera(grotta);
        // Indizio: qualche radice che pende all'imbocco.
        Disegno("RadiciPendenti", "RadiciPendenti", grotta, new Vector2(MuroFine - 1f, SoffittoPassaggio - 0.5f), -3);

        // Dietro il terreno: aprendosi scendono sotto il pavimento. Sporgono nell'arena, così rotolandoci
        // contro ci si rialza fuori dal passaggio basso.
        var radici = Segno("Radici", grotta, new Vector2(ArenaFine - 0.25f, GrottaQuota)).gameObject;
        radici.layer = LivelloTerreno;
        var barriera = radici.AddComponent<BoxCollider2D>();
        barriera.offset = new Vector2(0f, 1.5f);
        barriera.size = new Vector2(1f, 3f);
        barriera.enabled = false;
        Disegno("Disegno", "Radici", radici.transform, radici.transform.position + Vector3.down * 3.5f, -2);

        var zolle = Segno("Zolle", grotta, grotta.position);
        for (int i = 0; i < 2; i++)
            Disegno("Zolla", "Zolla", zolle, grotta.position, -2).SetActive(false);

        var ondate = Segno("Ondate", grotta, grotta.position);
        Ondata("Cane", "Cane");
        Ondata("Guardia", "Guardia");
        Ondata("GuardiaScudo", "Cane");

        var cuore = Disegno("Cuore", "Cuore", grotta, new Vector2(centro, PiattaformaCuore + 1.25f), 1);
        var luce = Segno("Luce", cuore.transform, cuore.transform.position).gameObject.AddComponent<Light2D>();
        luce.lightType = Light2D.LightType.Point;
        luce.color = new Color(1f, 0.35f, 0.35f);
        luce.intensity = 1f;
        luce.pointLightInnerRadius = 0.5f;
        luce.pointLightOuterRadius = 4f;
        cuore.SetActive(false);

        Imposta(grotta.gameObject.AddComponent<GrottaSegreta>(),
            ("interno", Rect.MinMaxRect(ArenaInizio - centro, 0f, MuroFine - centro, SoffittoArena - GrottaQuota)),
            ("innesco", new Rect(-larghezza * 0.5f, 0f, larghezza * 0.5f + 1f, SoffittoArena - GrottaQuota)),
            ("arena", new Rect(3f - larghezza * 0.5f, 0f, larghezza - 6f, 1f)),
            ("copertura", copertura), ("radici", barriera), ("ondate", ondate), ("zolle", zolle), ("cuore", cuore),
            ("atmosfera", atmosfera));

        // Il primo spunta davanti al cavaliere, il secondo alle spalle.
        void Ondata(params string[] nomi)
        {
            var gruppo = Segno("Ondata", ondate, grotta.position);
            foreach (string nome in nomi)
            {
                var nemico = Guardia(nome, gruppo, centro);
                nemico.transform.position = grotta.position;
                // Chiusi dentro col cavaliere: lo vedono e lo inseguono per tutta l'arena.
                var campi = nome switch
                {
                    "Cane" => new[] { "vista", "udito", "guinzaglio" },
                    "GuardiaScudo" => new[] { "vista", "udito", "raggioGuardia" },
                    _ => new[] { "vista", "udito" },
                };
                var mente = (Component)nemico.GetComponent<INemico>();
                foreach (string campo in campi)
                    Imposta(mente, (campo, larghezza));
                nemico.SetActive(false);
            }
        }
    }

    // Roccia, parete di fondo, funghi che fanno luce e gocce.
    static AtmosferaGrotta Atmosfera(Transform grotta)
    {
        var padre = Segno("Atmosfera", grotta, grotta.position);
        var fondo = Disegno("Fondo", "GrottaFondo", padre, new Vector2(-30f, 7f), -7).transform;
        Disegno("Parete", "GrottaParete", padre, new Vector2(-28.25f, 7f), -5);
        Disegno("Roccia", "GrottaRoccia", padre, new Vector2(-30f, 8f), 0);
        // Il soffitto del passaggio basso va davanti al cavaliere che rotola.
        Disegno("SoffittoPassaggio", "GrottaSoffitto", padre, new Vector2(-16f, 6f), 5);

        var funghi = Segno("Funghi", padre, grotta.position);
        foreach (var (x, quota) in new[] { (-41f, 4f), (-36f, 6f), (-33.6875f, 2f), (-23f, 6f), (-20f, 2f) })
        {
            var fungo = Disegno("Funghi", "GrottaFunghi", funghi, new Vector2(x, quota), -4);
            float altezza = fungo.GetComponent<SpriteRenderer>().sprite.bounds.extents.y;
            fungo.transform.position += Vector3.up * (altezza - Affondo);
            var luce = fungo.AddComponent<Light2D>();
            luce.lightType = Light2D.LightType.Point;
            luce.color = new Color(0.3f, 0.95f, 1f);
            luce.intensity = 0f;    // la accende AtmosferaGrotta, solo quando si è dentro
            luce.pointLightInnerRadius = 0.3f;
            luce.pointLightOuterRadius = 4.2f;
        }

        // Ogni goccia cade dalla punta di una stalattite: il figlio segna dove si rompe.
        var gocce = Segno("Gocce", padre, grotta.position);
        foreach (var (x, partenza, arrivo) in new[] { (-37.3125f, 9.25f, 6f), (-30.6875f, 10.25f, 8f), (-24f, 10.25f, 6f) })
        {
            var goccia = Disegno("Goccia", "GrottaGoccia", gocce, new Vector2(x, partenza), -3);
            Disegno("Schizzo", "GrottaGoccia", goccia.transform, new Vector2(x, arrivo + 0.125f), -3);
        }

        var atmosfera = padre.gameObject.AddComponent<AtmosferaGrotta>();
        Imposta(atmosfera, ("fondo", fondo), ("funghi", funghi), ("gocce", gocce));
        return atmosfera;
    }

    static void Cortile(Transform padre)
    {
        Rovi(padre, 38, 41, -2, "RoviCorti");
        Guardia("Guardia", padre, 47f);
        Rovi(padre, 59, 65, -2, "Rovi");

        Disegno("Fontana", "Fontana", padre, new Vector2(72f, -0.0625f), -7);    // solo sfondo
        Guardia("Guardia", padre, 71f);

        var capriola = Disegno("OggettoCapriola", "Medaglione", padre, new Vector2(79f, 3.25f), 1);
        Imposta(capriola.AddComponent<OggettoAbilita>(), ("abilita", (int)Abilita.Capriola));
    }

    // Respiro dopo il sottopassaggio: tratto tranquillo, una guardia e la siepe da passare rotolando.
    // Poi un cane da solo, i rovi con le piattaforme, un cane insieme a una guardia e uno spiazzo.
    static void Viale(Transform padre)
    {
        // Fermata del montacarichi della torre: si vede solo dopo averlo sbloccato.
        CostruttoreTorre.Fermata(padre, "Montacarichi_Giardini", new Vector2(94f, 0f), false, true);
        Guardia("Guardia", padre, 105f);
        // Troppo alta per scavalcarla; sta davanti al cavaliere come il soffitto del primo passaggio.
        SiepeSolida(padre, new Rect(ArcoInizio, 2f, ArcoFine - ArcoInizio, 5f), 5);
        Disegno("Tronco", "Tronco", padre, new Vector2(ArcoInizio + 0.4f, -Affondo), -3);
        Disegno("Tronco", "Tronco", padre, new Vector2(ArcoFine - 0.4f, -Affondo), -3);

        Guardia("Cane", padre, 135f);
        Rovi(padre, 146, 151, -2, "Rovi");
        Rovi(padre, 155, 161, -2, "Rovi");

        // La siepe fa da riparo: dall'altra parte non si viene visti, e da sopra si sceglie quando scendere.
        SiepeSolida(padre, new Rect(165f, 0f, 2f, 2f), 0);
        Guardia("Guardia", padre, 171f);
        Guardia("Cane", padre, 175f);
    }

    // Ostacolo vero: blocca come il terreno.
    static void SiepeSolida(Transform padre, Rect area, int ordine)
    {
        var siepe = Segno("Siepe", padre, area.center).gameObject;
        siepe.layer = LivelloTerreno;
        siepe.AddComponent<BoxCollider2D>().size = area.size;
        // Le foglie sporgono di un pixel per lato.
        Disegno("Disegno", area.height > 2f ? "SiepeAlta" : "Siepe", siepe.transform,
            new Vector2(area.center.x, area.yMin - 0.0625f), ordine);
    }

    // Fossa di rovi: ferisce come gli spuntoni. I rami sono più larghi della fossa e finiscono dietro la terra.
    static void Rovi(Transform padre, int x0, int x1, int fondo, string immagine)
    {
        TerraScura(padre, new Rect(x0, fondo, x1 - x0, -fondo));
        var rovi = Disegno("Rovi", immagine, padre, new Vector2((x0 + x1) * 0.5f, fondo - 0.75f), -2);
        var scatola = rovi.AddComponent<BoxCollider2D>();
        scatola.isTrigger = true;
        scatola.offset = new Vector2(0f, 1.05f);
        scatola.size = new Vector2(x1 - x0 - 0.4f, 0.6f);
        rovi.AddComponent<FerisceAlContatto>();
    }

    // Parete in fondo alle fosse: senza, si vedrebbe il giardino lontano.
    static void TerraScura(Transform padre, Rect area) => Piastrella("TerraScura", "TerraScura", padre, area.center, area.size, -5);

    // Solo da guardare, sempre dietro ai personaggi.
    static void Decorazioni(Transform padre)
    {
        void Metti(string immagine, int ordine, params float[] posti)
        {
            foreach (float x in posti)
                Disegno(immagine, immagine, padre, new Vector2(x, -Affondo), ordine);
        }

        Metti("Albero", -20, 26f, 83.5f, 109f, 138.5f, 163f, 181f);
        Metti("Ciliegio", -20, 5f, 45f, 98f, 128f, 172.5f, 187.5f);
        Metti("Lampione", -11, -5f, 52.5f, 92f, 124f, 168.5f, 184f);
        Metti("Panchina", -10, 32f, 101f, 131.5f, 178f);
        Metti("Vaso", -10, 120f, 198f);
        Metti("Rose", -10, 42.5f, 139.5f, 175.5f);
        Metti("RoseRosa", -9, 24f, 112f, 186f);
        Metti("Papaveri", -9, 1.5f, 95f, 134.5f, 179f);
        Metti("Margherite", -9, 18f, 50f, 122f, 170.5f);
        Metti("Lavanda", -9, 34.5f, 82f, 126f, 162.5f, 182.5f);
        Metti("Tulipani", -9, 84.5f, 136.5f, 188.5f);
        Metti("Gialli", -9, 104f, 129.5f, 180f);
        Metti("Felce", -9, 67f, 164f);
        Metti("Erba", -8, 7.5f, 28.5f, 57.5f, 90.5f, 116f, 133f, 141f, 161.7f, 173.5f, 190f);

        // Sopra gradini e piattaforme.
        void MettiSopra(string immagine, float x, float quota) =>
            Disegno(immagine, immagine, padre, new Vector2(x, quota - Affondo), -9);

        MettiSopra("Gialli", -9f, 2f);
        MettiSopra("Felce", -12f, 2f);
        MettiSopra("RoseRosa", 14f, 2f);
        MettiSopra("Papaveri", 143.5f, 2f);
        MettiSopra("Erba", 148f, 4f);
        MettiSopra("Margherite", 154f, 2f);
        MettiSopra("Gialli", 152f, 6f);
        MettiSopra("Erba", 158f, 4f);
    }

    static void Ponte(Transform padre)
    {
        var guardiano = Guardia("GuardiaScudo", padre, 187f).GetComponent<GuardiaScudo>();

        // Un quarto di unità in più: il bordo del muro del castello è in parte trasparente.
        TerraScura(padre, new Rect(FossatoInizio, FossatoFondo, FossatoFine - FossatoInizio + 0.25f, -FossatoFondo));
        const float larghezzaAcqua = FossatoFine - FossatoInizio - 2;
        Piastrella("Acqua", "Acqua", padre, new Vector2(FossatoFine - larghezzaAcqua * 0.5f, FossatoFondo),
            new Vector2(larghezzaAcqua, 1.5f), 3);

        // Cerniera sul bordo del castello; il ponte abbassato va verso sinistra.
        const float lunghezza = FossatoFine - FossatoInizio, spessore = 0.5f;
        var cerniera = Figlio("PonteLevatoio", padre);
        cerniera.position = new Vector3(FossatoFine, 0f);
        cerniera.gameObject.layer = LivelloTerreno;
        Disegno("Assi", "Ponte", cerniera, new Vector2(FossatoFine - lunghezza * 0.5f, -0.75f), 2);
        var aggancio = Segno("Aggancio", cerniera, new Vector2(FossatoFine - lunghezza + 0.625f, 0f));
        var piano = cerniera.gameObject.AddComponent<BoxCollider2D>();
        piano.offset = new Vector2(-lunghezza, -spessore) * 0.5f;
        piano.size = new Vector2(lunghezza, spessore);
        piano.enabled = false;

        var barriera = Segno("Sbarramento", padre, new Vector2(FossatoInizio + 0.25f, 6f));
        barriera.gameObject.layer = LivelloTerreno;
        var sbarramento = barriera.gameObject.AddComponent<BoxCollider2D>();
        sbarramento.size = new Vector2(0.5f, 12f);
        sbarramento.enabled = false;

        var ponte = cerniera.gameObject.AddComponent<PonteLevatoio>();
        Imposta(ponte, ("piano", piano), ("sbarramento", sbarramento));
        // Alzato anche nell'editor, come all'inizio della partita.
        cerniera.rotation = Quaternion.Euler(0f, 0f, -90f);

        // Catena dalla punta del ponte alla carrucola sul muro; passa dietro al cavaliere.
        var puleggia = new Vector2(FossatoFine - 0.375f, 9.4f);
        Disegno("Carrucola", "Carrucola", padre, puleggia + new Vector2(0.0625f, -0.5625f), 3);
        var catena = Disegno("Catena", "Catena", padre, puleggia, -4);
        var maglie = catena.GetComponent<SpriteRenderer>();
        maglie.drawMode = SpriteDrawMode.Tiled;
        maglie.size = new Vector2(Vector2.Distance(puleggia, aggancio.position), maglie.sprite.bounds.size.y);
        Imposta(catena.AddComponent<CatenaPonte>(), ("aggancio", aggancio));

        var leva = Segno("Leva", padre, new Vector2(195f, 0f));
        Disegno("Base", "LevaBase", leva, new Vector2(195f, -0.0625f), -2);
        // Si inclina attorno al fondo dell'asta, nascosto dietro la base.
        var manico = Disegno("Manico", "LevaManico", leva, new Vector2(195f, 0.25f), -3).transform;
        manico.localRotation = Quaternion.Euler(0f, 0f, 35f);
        var bersaglio = leva.gameObject.AddComponent<BoxCollider2D>();
        bersaglio.isTrigger = true;
        bersaglio.offset = new Vector2(0f, 1.25f);
        bersaglio.size = new Vector2(2f, 2.5f);
        var freccia = Disegno("Freccia", "Freccia", leva, new Vector2(195f, 3.4f), 4).GetComponent<SpriteRenderer>();
        freccia.enabled = false;
        Imposta(leva.gameObject.AddComponent<Leva>(), ("guardiano", guardiano), ("ponte", ponte), ("manico", manico),
            ("freccia", freccia));

        Uscita(padre);
    }

    // Mini tutorial: ognuno compare dove il tasto serve per la prima volta.
    static void Suggerimenti(Transform padre)
    {
        ZonaSuggerimento(padre, -14f, 5f, "A D", "Muoviti", Suggerimento.Condizione.Sempre);
        ZonaSuggerimento(padre, 11f, 22f, "Spazio", "Salta", Suggerimento.Condizione.Sempre);
        ZonaSuggerimento(padre, 23f, 34f, "J", "Attacca, fino a 3 colpi di fila", Suggerimento.Condizione.Sempre);
        ZonaSuggerimento(padre, 76f, PassaggioFine + 1f, "K", "Capriola: passi sotto gli ostacoli e attraverso i nemici",
            Suggerimento.Condizione.ConCapriola);
        var leva = ZonaSuggerimento(padre, 189f, FossatoInizio, "J", "Colpisci la leva", Suggerimento.Condizione.LevaPronta);
        Imposta(leva, ("leva", Object.FindAnyObjectByType<Leva>()));
    }

    internal static Suggerimento ZonaSuggerimento(Transform padre, float inizio, float fine, string tasti, string spiegazione,
        Suggerimento.Condizione condizione, float basso = -5f, float alto = 20f)
    {
        var zona = Segno("Suggerimento", padre, new Vector2(inizio, 0f)).gameObject.AddComponent<Suggerimento>();
        Imposta(zona, ("area", new Rect(0f, basso, fine - inizio, alto - basso)), ("tasti", tasti), ("spiegazione", spiegazione),
            ("condizione", (int)condizione));
        return zona;
    }

    // Un braciere per area, vicino all'inizio, col suo suggerimento. L'immagine Braciere.png ha 17 fotogrammi:
    // i primi 9 vanno da spento ad acceso, gli altri sono la fiamma in ciclo.
    internal static void CreaBraciere(Transform padre, float x, string nomeZona)
    {
        const int Accensione = 9;
        var immagini = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Braciere.png")
            .OfType<Sprite>().OrderBy(sprite => sprite.rect.x).ToArray();

        var oggetto = Segno("Braciere", padre, new Vector2(x, 0f)).gameObject;
        var disegno = oggetto.AddComponent<SpriteRenderer>();
        disegno.sprite = immagini[0];
        disegno.sortingOrder = -7;
        var bersaglio = oggetto.AddComponent<BoxCollider2D>();
        bersaglio.isTrigger = true;
        bersaglio.offset = new Vector2(0f, 1.5f);
        bersaglio.size = new Vector2(2.25f, 3f);

        var luce = Segno("Luce", oggetto.transform, new Vector2(x, 3.5f)).gameObject.AddComponent<Light2D>();
        luce.lightType = Light2D.LightType.Point;
        luce.color = new Color(0.35f, 0.8f, 1f);
        luce.intensity = 1.2f;
        luce.pointLightInnerRadius = 0.5f;
        luce.pointLightOuterRadius = 6f;

        var braciere = oggetto.AddComponent<Braciere>();
        Imposta(braciere, ("nomeZona", nomeZona), ("luce", luce));
        ImpostaElenco(braciere, "accensione", immagini.Take(Accensione).ToArray());
        ImpostaElenco(braciere, "fiamma", immagini.Skip(Accensione).ToArray());

        foreach (var (condizione, spiegazione) in new[]
        {
            (Suggerimento.Condizione.BraciereSpento, "Colpisci il braciere"),
            (Suggerimento.Condizione.BraciereAcceso, "Vai in un'altra zona"),
        })
            Imposta(ZonaSuggerimento(padre, x - 2.5f, x + 2.5f, "J", spiegazione, condizione), ("braciere", braciere));
    }

    internal static void ImpostaElenco(Component componente, string nome, Object[] valori)
    {
        var dati = new SerializedObject(componente);
        var elenco = dati.FindProperty(nome);
        elenco.arraySize = valori.Length;
        for (int i = 0; i < valori.Length; i++)
            elenco.GetArrayElementAtIndex(i).objectReferenceValue = valori[i];
        dati.ApplyModifiedPropertiesWithoutUndo();
    }

    // Corpo di guardia visto di fronte, largo 14 unità: il cavaliere ci cammina davanti ed entra nell'arco.
    static void Uscita(Transform padre)
    {
        // Come il bordo del selciato, che è in parte trasparente.
        const float inizio = FossatoFine + 0.125f;
        const float arco = inizio + 6.375f;
        Disegno("Facciata", "IngressoCastello", padre, new Vector2(inizio + 7f, 0f), -6);
        // L'alone è già nel disegno: la luce serve solo a far tremare un poco la pietra.
        CostruttoreCastello.TorciaMuro(padre, new Vector2(inizio + 4f, 3.125f), -5, 0.35f, 3f);
        CostruttoreCastello.TorciaMuro(padre, new Vector2(inizio + 8.75f, 3.125f), -5, 0.35f, 3f);

        // Oltre l'arco non si va.
        var fine = Segno("FineArea", padre, new Vector2(arco + 4f, 12f)).gameObject;
        fine.layer = LivelloTerreno;
        fine.AddComponent<BoxCollider2D>().size = new Vector2(1f, 24f);

        // Alta quanto l'inquadratura: nemmeno saltando si passa oltre la porta.
        var uscita = Segno("PassaggioCastello", padre, new Vector2(arco - 1f, 0f)).gameObject;
        Imposta(uscita.AddComponent<PassaggioArea>(), ("scena", "Castello"), ("nomeZona", "Il castello"),
            ("area", new Rect(0f, 0f, 4.5f, 24f)), ("centro", 1f));
    }

    // Il soffitto del passaggio, che comincia a quella quota, va disegnato davanti: a metà capriola le gambe sono più alte.
    internal static void CopiaDavanti(Tilemap terreno, int inizio, int fine, int soffitto = 2)
    {
        var oggetto = new GameObject("Davanti", typeof(Tilemap), typeof(TilemapRenderer));
        oggetto.transform.SetParent(terreno.transform.parent, false);
        oggetto.transform.localPosition = terreno.transform.localPosition;
        oggetto.GetComponent<TilemapRenderer>().sortingOrder = 5;
        var davanti = oggetto.GetComponent<Tilemap>();
        for (int x = inizio; x <= fine; x++)
            for (int y = soffitto; y <= soffitto + 4; y++)
                davanti.SetTile(new Vector3Int(x, y, 0), terreno.GetTile(new Vector3Int(x, y, 0)));
    }

    // Sprite Giardini_<immagine>: appoggiato in basso al centro, tranne medaglione e terra scura che sono centrati.
    static GameObject Disegno(string nome, string immagine, Transform padre, Vector2 posizione, int ordine)
    {
        var oggetto = Segno(nome, padre, posizione).gameObject;
        var disegno = oggetto.AddComponent<SpriteRenderer>();
        disegno.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Giardini_" + immagine + ".png");
        disegno.sortingOrder = ordine;
        return oggetto;
    }

    static void Piastrella(string nome, string immagine, Transform padre, Vector2 posizione, Vector2 misura, int ordine)
    {
        var disegno = Disegno(nome, immagine, padre, posizione, ordine).GetComponent<SpriteRenderer>();
        disegno.drawMode = SpriteDrawMode.Tiled;
        disegno.size = misura;
    }

    internal static Transform Segno(string nome, Transform padre, Vector2 posizione)
    {
        var segno = Figlio(nome, padre);
        segno.position = posizione;
        return segno;
    }

    internal static void Imposta(Component componente, params (string nome, object valore)[] campi)
    {
        var dati = new SerializedObject(componente);
        foreach (var (nome, valore) in campi)
        {
            SerializedProperty campo = dati.FindProperty(nome);
            if (valore is Object riferimento)
                campo.objectReferenceValue = riferimento;
            else if (valore is Vector2 vettore)
                campo.vector2Value = vettore;
            else if (valore is string testo)
                campo.stringValue = testo;
            else if (valore is float numero)
                campo.floatValue = numero;
            else if (valore is Rect area)
                campo.rectValue = area;
            else
                campo.enumValueIndex = (int)valore;
        }
        dati.ApplyModifiedPropertiesWithoutUndo();
    }
}
