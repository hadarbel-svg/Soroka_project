using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Tells when someone points at a button or almost touches it, before pressing. Does not change how the button works.</summary>
public class PointedAt : MonoBehaviour, IPointerEnterHandler
{
    public Action WhenPointedAt { get; set; }

    public void OnPointerEnter(PointerEventData eventData) => WhenPointedAt?.Invoke();
}
