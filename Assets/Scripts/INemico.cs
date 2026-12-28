using UnityEngine;

/// <summary>Nemico che si può far comparire in un punto a scelta, per esempio in un'ondata.</summary>
public interface INemico
{
    bool Vivo { get; }

    /// <summary>Lo mette in un nuovo posto, vivo e con la vita piena.</summary>
    void Schiera(Vector3 nuovoPosto, bool versoSinistra);
}
