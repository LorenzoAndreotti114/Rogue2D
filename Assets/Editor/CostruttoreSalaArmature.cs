using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using static CostruttoreAreaProva;
using static CostruttoreArredi;
using static CostruttoreCastello;
using static CostruttoreGiardini;

/// <summary>
/// Segreto del castello: sala nascosta tra l'atrio e la galleria. Dalla nicchia della sala d'armi si sale
/// per un pozzetto, col salto a muro. I disegni si rifanno con Design/Riferimenti/castello/sala_armature/esporta.py.
/// </summary>
static class CostruttoreSalaArmature
{
    // Sotto c'è il soffitto dell'atrio (11), sopra la fossa di spuntoni della galleria (20).
    const int Inizio = 20, Fine = 44, Quota = 13, Soffitto = 19;
    const int PozzettoInizio = 45, PozzettoFine = 48, NicchiaCima = 10, SoffittoIngresso = 17;
    const int LivelloTerreno = 6;
    const float AltezzaAltare = 1.125f;
    const float Centro = (Inizio + Fine) * 0.5f;
    const float PortaSinistra = Inizio + 2f, PortaDestra = Fine - 2f;
    const float StatuaSinistra = Inizio + 5.5f, StatuaDestra = Fine - 5.5f;

    internal static void ScavaSala()
    {
        Scava(Inizio, Fine, Quota, Soffitto);
        Scava(Fine, PozzettoFine, Quota, SoffittoIngresso);
        Scava(PozzettoInizio, PozzettoFine, NicchiaCima, Quota);
    }

    internal static Transform MuroFinto(Transform padre)
    {
        var copertura = Figlio("MuroFinto", padre);
        var oggetto = new GameObject("Tilemap", typeof(Grid), typeof(Tilemap), typeof(TilemapRenderer));
        oggetto.transform.SetParent(copertura);
        oggetto.transform.localPosition = new Vector3(-0.5f, -0.5f);
        oggetto.GetComponent<TilemapRenderer>().sortingOrder = 6;    // davanti a tutto, cavaliere compreso
        var mappa = oggetto.GetComponent<Tilemap>();
        DisegnaTessere(mappa, new RectInt(Inizio - 1, Quota - 1, PozzettoFine - Inizio + 2, Soffitto - Quota + 2));
        DisegnaTessere(mappa, new RectInt(PozzettoInizio, NicchiaCima, PozzettoFine - PozzettoInizio + 1, Quota - 1 - NicchiaCima));
        return copertura;
    }

    internal static void Sala(Transform padre, Transform copertura)
    {
        var sala = Segno("SalaArmature", padre, new Vector2(Centro, Quota));
        copertura.SetParent(sala);

        // Disegno unico, con porte, nicchie, colonne e altare; attorno è trasparente, sotto c'è l'atrio.
        Scuro(Immagine("Parete", "Castello_Sala_Parete", sala, new Vector2(34f, 14.5f), -99));

        var luci = Segno("Luci", sala, sala.position);
        foreach (float x in new[] { Centro - 3.4f, Centro + 3.4f })
            TorciaMuro(luci, new Vector2(x, Quota + 3.3f), intensita: 2.9f, raggio: 8.5f);
        TorciaMuro(luci, new Vector2(46.5f, Quota + 1.5f), intensita: 2f, raggio: 6f);
        foreach (float x in new[] { StatuaSinistra + 0.35f, StatuaDestra - 0.35f })
            Luce("LuceNicchia", luci, new Vector2(x, Quota + 2.4f), new Color(1f, 0.72f, 0.45f), 0.6f, 3.5f);
        Candele(luci, new Vector2(Centro, Quota + AltezzaAltare));

        // Richiamo per chi passa nella sala d'armi: torcia nella nicchia, sempre accesa, e luce che filtra
        // dal muro finto. Il raggio svanisce insieme al muro quando si sale.
        var richiamo = Segno("Richiamo", sala, new Vector2(PozzettoInizio + 1.5f, 7f));
        TorciaMuro(richiamo, new Vector2(PozzettoInizio + 0.25f, 8f), intensita: 2.6f, raggio: 6f);
        var raggio = Immagine("Raggio", "Castello_LuceNicchia", copertura, new Vector2(PozzettoInizio + 1.5f, 8.5f), -46);
        raggio.GetComponent<SpriteRenderer>().sharedMaterial = SenzaLuce;

        // Grate delle porte: salendo spariscono dietro l'arco.
        var grate = Segno("Grate", sala, sala.position);
        foreach (float x in new[] { PortaSinistra, PortaDestra })
        {
            var centro = new Vector2(x, Quota + 1.5f);
            Segno("Apertura", sala, centro).gameObject.AddComponent<SpriteMask>().sprite =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Castello_Sala_Apertura.png");
            var grata = Immagine("Grata", "Castello_Sala_Grata", grate, centro, -10).GetComponent<SpriteRenderer>();
            grata.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            Scuro(grata.gameObject);
        }

        // Saracinesca che chiude l'uscita: scende dal soffitto dell'ingresso, dietro il terreno.
        const float altezza = SoffittoIngresso - Quota;
        var uscita = Segno("Saracinesca", sala, new Vector2(Fine + 0.5f, Quota)).gameObject;
        uscita.layer = LivelloTerreno;
        var barriera = uscita.AddComponent<BoxCollider2D>();
        barriera.offset = new Vector2(0f, altezza * 0.5f);
        barriera.size = new Vector2(1f, altezza);
        barriera.enabled = false;
        var disegno = Segno("Disegno", uscita.transform, uscita.transform.position);
        Immagine("Ferro", "Castello_Sala_Saracinesca", disegno, disegno.position + Vector3.up * (altezza * 0.5f), -2);

        var ondate = Segno("Ondate", sala, sala.position);
        Ondata(("Balestriere", Centro), ("Balestriere", Centro));
        Ondata(("GuardiaScudo", Centro), ("Balestriere", Centro));
        Ondata(("ArmaturaVuota", StatuaSinistra), ("ArmaturaVuota", StatuaDestra));

        var cuore = Immagine("Cuore", "Castello_Cuore", sala, new Vector2(Centro, Quota + 1.95f), 1);
        Luce("Luce", cuore.transform, cuore.transform.position, new Color(1f, 0.35f, 0.35f), 1f, 4f);
        cuore.SetActive(false);

        const float larghezza = Fine - Inizio, altezzaSala = Soffitto - Quota;
        Imposta(sala.gameObject.AddComponent<SalaArmature>(),
            ("interno", Rect.MinMaxRect(Inizio - Centro, NicchiaCima + 0.5f - Quota, PozzettoFine - Centro, altezzaSala)),
            ("innesco", new Rect(-larghezza * 0.5f, 0f, larghezza * 0.5f + 1f, altezzaSala)),
            ("arena", Rect.MinMaxRect(PortaSinistra - Centro, 0f, PortaDestra - Centro, 1f)),
            ("copertura", copertura), ("radici", barriera), ("scomparsaRadici", new Vector2(0f, altezza)),
            ("ondate", ondate), ("cuore", cuore), ("grate", grate), ("luci", luci.gameObject), ("buio", Buio(sala)));

        // Il primo entra davanti al cavaliere, il secondo alle spalle.
        void Ondata(params (string nome, float x)[] posti)
        {
            var gruppo = Segno("Ondata", ondate, sala.position);
            foreach (var (nome, x) in posti)
            {
                var nemico = Guardia(nome, gruppo, x);
                nemico.transform.position = new Vector3(x, Quota);
                nemico.GetComponent<SpriteRenderer>().flipX = x >= Centro;
                // Chiusi dentro col cavaliere: lo vedono e lo inseguono per tutta la sala.
                var mente = (Component)nemico.GetComponent<INemico>();
                foreach (string campo in new[] { "vista", "udito", nome == "GuardiaScudo" ? "raggioGuardia" : "guinzaglio" })
                    Imposta(mente, (campo, larghezza));
                // Le armature si vedono da subito.
                nemico.SetActive(nome == "ArmaturaVuota");
            }
        }
    }

    // Copre le stanze vicine lasciando vedere un'unità di pietra attorno alla sala e al pozzetto.
    static Transform Buio(Transform sala)
    {
        var buio = Segno("Buio", sala, sala.position);
        const float sinistra = Inizio - 1f, destra = PozzettoFine + 1f, basso = Quota - 1f, alto = Soffitto + 1f, largo = 30f;
        var nero = new Color(0f, 0f, 0f, 0f);
        Pieno("Sopra", buio, Rect.MinMaxRect(sinistra - largo, alto, destra + largo, alto + largo), nero, 7);
        Pieno("Sinistra", buio, Rect.MinMaxRect(sinistra - largo, basso - largo, sinistra, alto), nero, 7);
        Pieno("Destra", buio, Rect.MinMaxRect(destra, basso - largo, destra + largo, alto), nero, 7);
        Pieno("Sotto", buio, Rect.MinMaxRect(sinistra, basso - largo, PozzettoInizio - 1f, basso), nero, 7);
        Pieno("SottoNicchia", buio, Rect.MinMaxRect(PozzettoInizio - 1f, basso - largo, destra, 6f), nero, 7);
        return buio;
    }

    // Fiammelle sull'altare. Posto: centro della sua cima.
    static void Candele(Transform padre, Vector2 posto)
    {
        var fiamme = Fotogrammi("Castello_Sala_Candele");
        var candele = Immagine("Candele", "Castello_Sala_Candele", padre, posto, -49);
        var disegno = candele.GetComponent<SpriteRenderer>();
        disegno.sprite = fiamme[0];
        disegno.sharedMaterial = SenzaLuce;
        var luce = Luce("Luce", candele.transform, posto + Vector2.up * 0.7f, new Color(1f, 0.72f, 0.4f), 1.5f, 4f);
        var componente = candele.AddComponent<Torcia>();
        Imposta(componente, ("luce", luce));
        ImpostaElenco(componente, "fiamma", fiamme);
    }

    // Rettangolo di colore pieno: un quadrato bianco di 1 unità, allargato.
    static void Pieno(string nome, Transform padre, Rect area, Color colore, int ordine)
    {
        var oggetto = Segno(nome, padre, area.center).gameObject;
        var disegno = oggetto.AddComponent<SpriteRenderer>();
        disegno.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Prova_Bianco.png");
        disegno.color = colore;
        disegno.sortingOrder = ordine;
        oggetto.transform.localScale = new Vector3(area.width, area.height, 1f);
    }
}
