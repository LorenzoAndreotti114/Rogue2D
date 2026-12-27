using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Solo per le prove, da togliere quando ci saranno i nemici: H toglie una tacca.</summary>
[RequireComponent(typeof(VitaCavaliere))]
public class ProvaVita : MonoBehaviour
{
    VitaCavaliere vita;

    void Awake() => vita = GetComponent<VitaCavaliere>();

    void Update()
    {
        if (Time.timeScale > 0f && Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
            vita.Togli();
    }
}
