using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Nodo visual del árbol de habilidades: icono/símbolo, precio, nivel y animación de compra.</summary>
public class SkillNodeUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private SkillDefinition skill;
    [SerializeField] private Button button;
    [SerializeField] private Image background, icon;
    [SerializeField] private TMP_Text statusText, nameText, symbolText;

    private SkillTreeController owner; private UIButtonMotion motion; private Color restingBgColor;
    private float restingScale = 1f, celebrationTimer; private const float CelebrationDuration = 0.38f;
    public SkillDefinition Skill => skill;
    public RectTransform Rect => transform as RectTransform;
    public bool HasSceneReferences => skill != null && button != null && background != null && icon != null && symbolText != null && statusText != null && GetComponent<CanvasRenderer>() != null;
    public void Bind(SkillTreeController controller) { owner = controller; motion = GetComponent<UIButtonMotion>(); }

    // Mantener el componente habilitado para que el EventSystem entregue clics.
    public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left && !e.dragging && e.eligibleForClick && owner != null && skill != null) { owner.Select(skill); if (e.clickCount > 0 && e.clickCount % 2 == 0) owner.Buy(skill); } }

    public void Refresh(SkillTreeController controller, bool selected)
    {
        if (skill == null) return; int level = controller.GetLevel(skill); bool visible = level > 0 || controller.MeetsRequirement(skill);
        gameObject.SetActive(visible); if (!visible) return;
        bool complete = controller.IsComplete(skill), affordable = controller.CanBuy(skill);
        statusText.text = (selected ? "> " : "") + (complete ? $"{(controller.IsPrestigeUnlocked(skill) ? "[P] " : "")}MAX {level}/{skill.MaxLevel}" : $"${GaltonNumbers.Format(controller.GetSkillCost(skill))} | {level}/{skill.MaxLevel}");
        Color baseColor = complete ? Color.Lerp(GaltonTheme.CardSurface, GaltonTheme.Gold, 0.40f) : affordable ? Color.Lerp(GaltonTheme.CardSurface, GaltonTheme.Emerald, 0.45f) : Color.Lerp(GaltonTheme.CardSurface, GaltonTheme.Danger, 0.56f);
        restingBgColor = selected ? Color.Lerp(baseColor, GaltonTheme.Gold, 0.24f) : baseColor;
        if (celebrationTimer <= 0f) background.color = restingBgColor;
        restingScale = selected && !GaltonEffects.ReducedMotion ? 1.07f : 1f;
        if (motion != null) motion.SetRestingScale(restingScale); else if (celebrationTimer <= 0f) transform.localScale = Vector3.one * restingScale;
        statusText.color = complete ? GaltonTheme.Gold : affordable ? GaltonTheme.Ink : GaltonTheme.UnaffordableText;
        if (nameText != null) { nameText.text = skill.Title; nameText.color = GaltonTheme.Ink; }
        Color branch = GaltonTheme.BranchColor(skill); if (icon != null) { if (skill.Icon != null) icon.sprite = skill.Icon; icon.color = branch; }
        if (symbolText != null) { symbolText.text = skill.DisplaySymbol(); symbolText.enabled = skill.Icon == null; symbolText.color = GaltonTheme.TextColorFor(branch, 0.85f); }
    }

    public void PlayPurchaseCelebration() { celebrationTimer = GaltonEffects.ReducedMotion ? 0.14f : CelebrationDuration; if (GaltonEffects.ReducedMotion && background != null) background.color = Color.Lerp(restingBgColor, GaltonTheme.Gold, 0.35f); }

    private void Update()
    {
        if (celebrationTimer <= 0f) return;
        if ((celebrationTimer -= Time.unscaledDeltaTime) <= 0f) { celebrationTimer = 0f; if (background != null) background.color = restingBgColor; if (motion == null) transform.localScale = Vector3.one * restingScale; return; }
        float p = 1f - Mathf.Clamp01(celebrationTimer / CelebrationDuration);
        if (GaltonEffects.ReducedMotion) { if (background != null) background.color = Color.Lerp(restingBgColor, GaltonTheme.Gold, Mathf.Clamp01(celebrationTimer / 0.14f) * 0.35f); return; }
        if (background != null) background.color = Color.Lerp(restingBgColor, GaltonTheme.Gold, (1f - p) * (1f - p) * 0.65f);
        transform.localScale = Vector3.one * (restingScale * (1f + Mathf.Sin(p * Mathf.PI * 2.2f) * 0.22f * (1f - p)));
    }
}
