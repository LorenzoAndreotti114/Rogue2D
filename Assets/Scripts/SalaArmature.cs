using UnityEngine;

/// <summary>
/// Segreto del castello: come la grotta dei giardini, ma i nemici entrano da due porte con la grata, una per lato.
/// Le armature dell'ultima ondata stanno in sala fin dall'inizio, ferme come decorazioni, e si svegliano al loro turno.
/// </summary>
public class SalaArmature : GrottaSegreta
{
    [Header("Sala")]
    [SerializeField, Tooltip("Ogni figlio è la grata di una porta: la prima a sinistra, la seconda a destra dell'arena.")] Transform grate;
    [SerializeField, Tooltip("Luci della sala: spente da fuori, altrimenti si vedrebbero sul muro finto.")] GameObject luci;
    [SerializeField, Tooltip("Buio attorno alla sala: da dentro nasconde le stanze vicine.")] Transform buio;
    [SerializeField, Min(0f), Tooltip("Di quanto si alza una grata (unità).")] float alzata = 2.5f;
    [SerializeField, Min(0f), Tooltip("Distanza tra due nemici che entrano dalla stessa porta (unità).")] float fila = 1.5f;

    SpriteRenderer[] ombre;
    Vector3[] postiGrate;

    protected override void Awake()
    {
        ombre = buio.GetComponentsInChildren<SpriteRenderer>();
        postiGrate = new Vector3[grate.childCount];
        for (int i = 0; i < postiGrate.Length; i++)
            postiGrate[i] = grate.GetChild(i).position;
        base.Awake();
    }

    protected override void Rivela(float quanto)
    {
        luci.SetActive(quanto > 0f);
        foreach (SpriteRenderer ombra in ombre)
        {
            Color colore = ombra.color;
            colore.a = quanto;
            ombra.color = colore;
        }
    }

    protected override void Riponi(GameObject nemico)
    {
        if (!nemico.TryGetComponent(out ArmaturaVuota armatura))
        {
            base.Riponi(nemico);
            return;
        }
        armatura.Incantata = true;
        armatura.Ripristina();
        nemico.SetActive(!Presa);
    }

    // Se il cavaliere è troppo vicino alla porta del suo lato, il nemico entra dall'altra.
    protected override float Posto(GameObject nemico, float lato)
    {
        if (nemico.TryGetComponent<ArmaturaVuota>(out _))
            return nemico.transform.position.x;
        float x = cavaliere.transform.position.x;
        float porta = lato < 0f ? Arena.xMin : Arena.xMax;
        if (Mathf.Abs(porta - x) >= DistanzaMinima)
            return porta;
        // L'altro nemico entra da lì: questo gli sta un passo avanti.
        return lato < 0f ? Arena.xMax - fila : Arena.xMin + fila;
    }

    protected override bool Schiera(GameObject oggetto, Vector3 posto)
    {
        if (!oggetto.TryGetComponent(out ArmaturaVuota armatura))
            return base.Schiera(oggetto, posto);
        armatura.transform.position = posto;
        armatura.Sveglia();
        return false;
    }

    protected override void Avvisa(float salita, float tremito)
    {
        for (int i = 0; i < Ondata.Length; i++)
        {
            if (Statua(i, out Transform statua))
                statua.position = new Vector3(posti[i] + tremito, statua.position.y);
            else
                Grata(i).position = PostoGrata(i) + Vector3.right * tremito;
        }
    }

    // La grata si alza in fretta e si richiude dietro al nemico.
    protected override void Arrivano(float t)
    {
        for (int i = 0; i < Ondata.Length; i++)
            Grata(i).position = PostoGrata(i) + Vector3.up * (alzata * Mathf.Sin(t * Mathf.PI));
    }

    protected override void NascondiAvvisi()
    {
        for (int i = 0; i < postiGrate.Length; i++)
            grate.GetChild(i).position = postiGrate[i];
    }

    int Porta(int nemico) => posti[nemico] < Arena.center.x ? 0 : 1;
    Transform Grata(int nemico) => grate.GetChild(Porta(nemico));
    Vector3 PostoGrata(int nemico) => postiGrate[Porta(nemico)];

    bool Statua(int i, out Transform statua)
    {
        statua = Ondata[i].transform;
        return statua.TryGetComponent<ArmaturaVuota>(out _);
    }
}
