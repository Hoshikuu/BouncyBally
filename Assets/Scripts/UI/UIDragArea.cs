using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Controlador de paneo con inercia y zoom centrado en el cursor para el árbol de habilidades.</summary>
public class UIDragArea : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    [SerializeField] private RectTransform target, viewport;
    private readonly Vector3[] corners = new Vector3[4];
    private Vector2 fixedSize, previousPointer, lastSize, velocity, zoomPointer;
    private Camera zoomCamera; private float minZoom = 0.22f, maxZoom = 2f, targetZoom = 1f, lastNotifiedZoom = -1f, lastDragTime;
    private int dragPointerId; private bool dragging, resetPending;

    public float CurrentZoom => target != null ? target.localScale.x : targetZoom;
    public event Action<float> ZoomChanged;

    public void Configure(RectTransform graph, RectTransform view, Vector2 size, float min, float max) { target = graph; viewport = view; fixedSize = size; minZoom = Mathf.Max(0.22f, min); maxZoom = Mathf.Max(minZoom, max); ResetView(); }

    public void Focus(Vector2 point, float zoom)
    {
        ResetView(); if (target == null || viewport == null) return;
        targetZoom = Mathf.Clamp(zoom, minZoom, maxZoom); target.localScale = new Vector3(targetZoom, targetZoom, 1f);
        target.position += viewport.TransformPoint(viewport.rect.center) - target.TransformPoint(Vector2.Scale(point - target.pivot, target.rect.size));
        ClampPosition(); NotifyZoomChanged();
    }

    private void OnEnable() { if (target != null) targetZoom = target.localScale.x; NotifyZoomChanged(true); }
    private void OnDisable() { dragging = false; velocity = Vector2.zero; if (target != null) targetZoom = target.localScale.x; }

    private void LateUpdate()
    {
        if (target == null || viewport == null) return;
        if (resetPending || lastSize != viewport.rect.size) ResetView();
        float dt = Time.unscaledDeltaTime; if (dt <= 0f || resetPending) return;
        bool moved = false;
        if (!Mathf.Approximately(target.localScale.x, targetZoom)) { float z = Mathf.Lerp(target.localScale.x, targetZoom, 1f - Mathf.Exp(-14f * dt)); ApplyZoom(Mathf.Abs(z - targetZoom) < 0.0001f ? targetZoom : z); moved = true; }
        if (!dragging && velocity.sqrMagnitude > 0.01f) { float decay = Mathf.Exp(-8f * dt); target.anchoredPosition += velocity * ((1f - decay) / 8f); velocity *= decay; moved = true; }
        else if (dragging && Time.unscaledTime - lastDragTime > 0.08f) velocity = Vector2.zero;
        if (moved) ClampPosition();
    }

    public void ResetView()
    {
        dragging = false; velocity = Vector2.zero; resetPending = false; if (target == null || viewport == null) return;
        lastSize = viewport.rect.size; if (lastSize.x <= 0f || lastSize.y <= 0f) { resetPending = true; return; }
        Vector2 size = fixedSize.sqrMagnitude > 0 ? fixedSize : lastSize * 1.5f;
        target.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x); target.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
        target.localScale = Vector3.one; Bounds b = ContentBounds();
        targetZoom = Mathf.Clamp(Mathf.Min(lastSize.x / Mathf.Max(0.001f, b.size.x), lastSize.y / Mathf.Max(0.001f, b.size.y)), minZoom, maxZoom);
        target.localScale = new Vector3(targetZoom, targetZoom, 1f);
        MoveInViewport((Vector3)viewport.rect.center - ContentBounds().center); ClampPosition(); NotifyZoomChanged();
    }

    public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = true; if (e.button == PointerEventData.InputButton.Left) { velocity = Vector2.zero; if (target != null) targetZoom = target.localScale.x; } }

    public void OnBeginDrag(PointerEventData e)
    {
        if (dragging || e.button != PointerEventData.InputButton.Left || target == null) return;
        dragging = RectTransformUtility.ScreenPointToLocalPointInRectangle(target.parent as RectTransform, e.pressPosition, e.pressEventCamera, out previousPointer);
        if (dragging) { dragPointerId = e.pointerId; velocity = Vector2.zero; targetZoom = target.localScale.x; lastDragTime = Time.unscaledTime; e.eligibleForClick = false; }
    }

    public void OnDrag(PointerEventData e)
    {
        if (!dragging || e.pointerId != dragPointerId || !RectTransformUtility.ScreenPointToLocalPointInRectangle(target.parent as RectTransform, e.position, e.pressEventCamera, out Vector2 ptr)) return;
        Vector2 before = target.anchoredPosition; target.anchoredPosition += ptr - previousPointer; previousPointer = ptr;
        float dt = Time.unscaledDeltaTime; if (dt > 0f) velocity = Vector2.Lerp(velocity, (target.anchoredPosition - before) / dt, 1f - Mathf.Exp(-20f * dt));
        lastDragTime = Time.unscaledTime; e.eligibleForClick = false; ClampPosition();
    }

    public void OnEndDrag(PointerEventData e) { if (dragging && e.pointerId == dragPointerId) { e.eligibleForClick = false; dragging = false; if (Time.unscaledTime - lastDragTime > 0.08f) velocity = Vector2.zero; } }

    public void OnScroll(PointerEventData e)
    {
        if (target == null || viewport == null || resetPending || dragging || !RectTransformUtility.RectangleContainsScreenPoint(viewport, e.position, e.enterEventCamera)) return;
        zoomPointer = e.position; zoomCamera = e.enterEventCamera; targetZoom = Mathf.Clamp(targetZoom * Mathf.Exp(e.scrollDelta.y * 0.12f), minZoom, maxZoom); velocity = Vector2.zero;
    }

    private void ApplyZoom(float zoom) { if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(target, zoomPointer, zoomCamera, out Vector2 local)) return; Vector3 before = target.TransformPoint(local); target.localScale = new Vector3(zoom, zoom, 1f); target.position += before - target.TransformPoint(local); ClampPosition(); NotifyZoomChanged(); }
    private void NotifyZoomChanged(bool force = false) { float z = CurrentZoom; if (force || Mathf.Abs(z - lastNotifiedZoom) > 0.0005f) { lastNotifiedZoom = z; ZoomChanged?.Invoke(z); } }
    private Bounds ContentBounds() { target.GetWorldCorners(corners); Bounds b = new Bounds(viewport.InverseTransformPoint(corners[0]), Vector3.zero); for (int i = 1; i < corners.Length; i++) b.Encapsulate(viewport.InverseTransformPoint(corners[i])); return b; }
    private void MoveInViewport(Vector3 offset) { offset.z = 0f; target.position += viewport.TransformVector(offset); }

    private void ClampPosition()
    {
        if (target == null || viewport == null) return; Vector2 before = target.anchoredPosition; Bounds b = ContentBounds(); Rect v = viewport.rect;
        float dx = b.max.x - b.min.x >= v.max.x - v.min.x ? Mathf.Clamp(0f, v.max.x - b.max.x, v.min.x - b.min.x) : Mathf.Clamp(0f, v.min.x - b.min.x, v.max.x - b.max.x);
        float dy = b.max.y - b.min.y >= v.max.y - v.min.y ? Mathf.Clamp(0f, v.max.y - b.max.y, v.min.y - b.min.y) : Mathf.Clamp(0f, v.min.y - b.min.y, v.max.y - b.max.y);
        MoveInViewport(new Vector3(dx, dy, 0f)); Vector2 diff = target.anchoredPosition - before; if (Mathf.Abs(diff.x) > 0.001f) velocity.x = 0f; if (Mathf.Abs(diff.y) > 0.001f) velocity.y = 0f;
    }
}
