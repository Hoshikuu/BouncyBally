using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Repite una acción mientras se mantiene pulsado el botón izquierdo sobre este control.</summary>
public class UIHoldRepeater : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public Action onRepeat;
    private bool holding;
    private float holdTime;
    private float nextTick;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        holding = true;
        holdTime = 0f;
        nextTick = 0.28f;
    }

    public void OnPointerUp(PointerEventData eventData) => holding = false;
    public void OnPointerExit(PointerEventData eventData) => holding = false;
    private void OnDisable() => holding = false;

    private void Update()
    {
        if (!holding) return;
        holdTime += Time.unscaledDeltaTime;
        if (holdTime >= nextTick)
        {
            nextTick = holdTime + 0.09f;
            onRepeat?.Invoke();
        }
    }
}
