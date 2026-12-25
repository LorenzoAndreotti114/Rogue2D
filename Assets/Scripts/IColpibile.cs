using UnityEngine;

/// <summary>Qualunque cosa la spada possa colpire.</summary>
public interface IColpibile
{
    /// <param name="punto">Dove la lama tocca il bersaglio, in coordinate mondo.</param>
    /// <param name="direzione">Verso in cui spinge il colpo.</param>
    void Colpisci(Vector2 punto, Vector2 direzione);
}
