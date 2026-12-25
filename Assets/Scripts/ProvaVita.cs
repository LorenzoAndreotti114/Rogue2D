using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Solo per le prove, da togliere quando ci saranno i nemici: H toglie una tacca, a vita vuota la riempie.</summary>
[RequireComponent(typeof(VitaCavaliere))]
public class ProvaVita : MonoBehaviour
{
    VitaCavaliere vita;

    void Awake() => vita = GetComponent<VitaCavaliere>();

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.hKey.wasPressedThisFrame)
            return;

        if (vita.Attuale > 0)
            vita.Togli();
        else
            vita.RiempiTutta();
    }
}
