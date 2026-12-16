using TMPro;
using UnityEngine;

/// <summary>Ranura inferior que muestra su multiplicador y rebota al recibir una bola.</summary>
public class SlotView : MonoBehaviour
{
    [SerializeField] private TMP_Text multiplierText;
    private SpriteRenderer plate; private Color basePlateColor;
    private Vector3 restPos, restScale = Vector3.one;
    private bool scaleCaptured, landIsEdge; private float landTimer, landDuration = 0.24f;

    public void Setup(double multiplier, GaltonColors colors, float width, float height)
    {
        if (plate == null) plate = GetComponent<SpriteRenderer>();
        if (!scaleCaptured) { restScale = transform.localScale; scaleCaptured = true; }
        landTimer = 0f; transform.localScale = restScale; restPos = transform.localPosition;
        float lw = width / Mathf.Max(0.01f, restScale.x), lh = height / Mathf.Max(0.01f, restScale.y);
        multiplierText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, lw * 0.92f);
        multiplierText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, lh * 0.85f);
        multiplierText.text = "x" + GaltonNumbers.Format(multiplier);
        basePlateColor = Color.Lerp(GaltonTheme.Surface, colors != null ? colors.ForSlot(multiplier) : GaltonColors.FallbackColor(multiplier), 0.78f);
        multiplierText.color = GaltonTheme.TextColorFor(basePlateColor, 0.92f);
        if (plate != null) { plate.size = new Vector2(lw, lh); plate.color = basePlateColor; }
    }

    public void PlayLand(bool isEdge) { if (gameObject.activeInHierarchy) { landIsEdge = isEdge; landTimer = landDuration = isEdge ? 0.30f : 0.24f; } }

    private void Update()
    {
        if (landTimer <= 0f) return; landTimer = Mathf.Max(0f, landTimer - Time.deltaTime);
        float t = 1f - landTimer / Mathf.Max(0.01f, landDuration), flash = Mathf.Sin(Mathf.Min(1f, t * 2f) * Mathf.PI) * (landIsEdge ? 0.55f : 0.30f);
        if (!GaltonEffects.ReducedMotion)
        {
            float decay = 1f - t, spring = Mathf.Sin(t * Mathf.PI * 2.2f) * decay * decay, dip = -Mathf.Sin(Mathf.Min(1f, t * 2.4f) * Mathf.PI) * (landIsEdge ? 0.14f : 0.08f) * decay;
            transform.localPosition = new Vector3(restPos.x, restPos.y + dip, restPos.z);
            transform.localScale = new Vector3(restScale.x * (1f + (landIsEdge ? 0.20f : 0.12f) * spring), restScale.y * (1f - (landIsEdge ? 0.28f : 0.18f) * spring), restScale.z);
        }
        if (plate != null) plate.color = Color.Lerp(basePlateColor, Color.white, flash);
        if (landTimer <= 0f) { transform.localPosition = restPos; transform.localScale = restScale; if (plate != null) plate.color = basePlateColor; }
    }
}
