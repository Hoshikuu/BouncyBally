using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Animación elástica con resorte para botones UI y notificación de hover para tooltips.</summary>
public class UIButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public event Action<bool> HoverChanged;

    private float target = 1f, current = 1f, restingScale = 1f, velocity;
    private bool hovered, animating;
    private Vector3 initial;
    private Button cachedButton;

    // No desactivar el script en Awake/Update para que EventSystem siga enviando hover/clic.
    private void Awake() { initial = transform.localScale; cachedButton = GetComponent<Button>(); }
    private bool IsInteractive => cachedButton == null || cachedButton.IsInteractable();

    public void SetRestingScale(float multiplier)
    {
        restingScale = Mathf.Clamp(multiplier, 0.85f, 1.25f);
        if (GaltonEffects.ReducedMotion) { current = restingScale; velocity = 0f; transform.localScale = initial * restingScale; animating = false; }
        else animating = true;
    }

    private void Update()
    {
        if (!animating) return;
        if (GaltonEffects.ReducedMotion)
        {
            current = restingScale; velocity = 0f; transform.localScale = initial * restingScale; animating = false; return;
        }
        float desired = restingScale * (IsInteractive ? target : 1f);
        float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
        velocity += ((desired - current) * 420f - velocity * 26f) * dt;
        current += velocity * dt;
        if (Mathf.Abs(desired - current) < 0.0005f && Mathf.Abs(velocity) < 0.005f) { current = desired; velocity = 0f; animating = false; }
        transform.localScale = initial * current;
    }

    public void OnPointerEnter(PointerEventData e) { hovered = true; if (IsInteractive) { target = 1.042f; animating = true; } HoverChanged?.Invoke(true); }
    public void OnPointerExit(PointerEventData e) { hovered = false; target = 1f; animating = true; HoverChanged?.Invoke(false); }
    public void OnPointerDown(PointerEventData e) { if (IsInteractive) { target = 0.935f; velocity = -1.2f; animating = true; SoundManager.PlayButtonClick(); } }
    public void OnPointerUp(PointerEventData e) { target = IsInteractive && hovered ? 1.042f : 1f; if (IsInteractive && hovered) velocity = 1.6f; animating = true; }

    private void OnDisable()
    {
        target = 1f; current = restingScale; velocity = 0f; hovered = animating = false;
        if (initial != Vector3.zero) transform.localScale = initial * restingScale;
    }
}
