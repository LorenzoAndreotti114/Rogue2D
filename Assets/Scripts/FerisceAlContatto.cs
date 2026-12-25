using UnityEngine;

/// <summary>Chi ha questo componente ferisce il cavaliere che lo tocca. Il contatto lo cerca DannoCavaliere.</summary>
[RequireComponent(typeof(Collider2D))]
public class FerisceAlContatto : MonoBehaviour
{
    [SerializeField, Min(1), Tooltip("Tacche di vita tolte a ogni contatto.")] int danno = 1;

    public int Danno => danno;
}
