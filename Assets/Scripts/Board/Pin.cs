using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Límites y coste cuadrático de ajuste direccional (Pin Tweaker) por pin.</summary>
public static class PinTuning
{
    public const int MaxSteps = 4;
    public const float StepSize = 0.05f, MinimumChance = 0.3f, MaximumChance = 0.7f;

    public static double Cost(int purchases, int dir, double first = 50000d, double exp = 1.1d)
    {
        if ((dir != -1 && dir != 1) || purchases < 0 || double.IsNaN(first) || double.IsInfinity(first) || first <= 0 || double.IsNaN(exp) || double.IsInfinity(exp) || exp < 1) return double.PositiveInfinity;
        if (Math.Log(first) + (double)purchases * purchases * Math.Log(exp) > Math.Log(double.MaxValue) - 1) return double.PositiveInfinity;
        double v = first * Math.Pow(exp, (double)purchases * purchases);
        return double.IsInfinity(v) ? double.PositiveInfinity : Math.Ceiling(v < 1e12 ? Math.Round(v, 6) : v);
    }
}

/// <summary>Estado de cada pin: probabilidad izquierda/derecha, nivel, módulo equipado e interacción con puntero.</summary>
public class Pin : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Range(0.3f, 0.7f)] [SerializeField] private float rightChance = 0.5f;
    [SerializeField] private float multiplierBonus = 0f;
    [Min(0f)] [SerializeField] private float bonusPerLevel = 0.1f;
    [Min(1f)] [SerializeField] private float initialUpgradeCost = 10f, upgradeCostMultiplier = 1.6f;
    [Min(0)] [SerializeField] private int level = 0, tuningPurchases;
    [Min(0.01f)] [SerializeField] private float impactDuration = 0.16f;
    [Range(0f, 0.6f)] [SerializeField] private float impactGrow = 0.18f;
    [Range(0f, 1f)] [SerializeField] private float hoverBrightness = 0.3f;
    [SerializeField] private int tuningStep;
    [SerializeField] private TMP_Text modifierSymbol;

    private readonly Dictionary<int, int> batchHits = new Dictionary<int, int>();
    private GaltonBoard board; private SpriteRenderer spriteRenderer; private GaltonColors colorPalette;
    private Vector3 restingScale; private float impactTimer; private bool hovered, selectedInWorkshop, placementClickSequence;

    public PinModifierDefinition Modifier { get; private set; }
    public SpriteRenderer CachedRenderer => spriteRenderer != null ? spriteRenderer : (spriteRenderer = GetComponent<SpriteRenderer>());
    public GaltonBoard Board => board;
    public int TuningStep => tuningStep;
    public int TuningPurchases => tuningPurchases;
    public int Level => level;
    public double BonusPerLevel => Math.Max(0d, bonusPerLevel);
    public double MultiplierBonus => Math.Max(0d, multiplierBonus) + level * BonusPerLevel;
    private static float TuningStepSize => BouncyBallySettings.Current != null ? BouncyBallySettings.Current.tuningStep : PinTuning.StepSize;
    public float RightChance => Mathf.Clamp(rightChance + tuningStep * TuningStepSize, PinTuning.MinimumChance, PinTuning.MaximumChance);
    public float LeftChance => 1f - RightChance;
    private static double PrestigeCostScale => GameManager.Instance != null ? GameManager.Instance.PrestigeCostMultiplier : 1d;
    public double UpgradeCost => Math.Ceiling(Math.Max(1f, initialUpgradeCost) * Math.Pow(Math.Round(Math.Max(1f, upgradeCostMultiplier), 6), level) * PrestigeCostScale);
    public bool CanUpgrade => BonusPerLevel > 0d && GameManager.Instance != null && GameManager.Instance.WorkshopUnlocked && GameManager.Instance.Money >= UpgradeCost && !double.IsNaN(UpgradeCost) && !double.IsInfinity(UpgradeCost);
    public Color CurrentColor => Modifier != null ? GaltonColors.VisiblePinColor(Modifier.color) : colorPalette != null ? colorPalette.ForPin(Level) : GaltonColors.VisiblePinColor(GaltonColors.FallbackColor(1d + MultiplierBonus));

    private void Awake()
    {
        NormalizeTuning(); spriteRenderer = GetComponent<SpriteRenderer>();
        if (BouncyBallySettings.Current != null) transform.localScale = Vector3.one * BouncyBallySettings.Current.pinScale;
        restingScale = transform.localScale; if (spriteRenderer != null) spriteRenderer.sprite = GaltonTheme.Disc;
        if (modifierSymbol != null)
        {
            modifierSymbol.enableAutoSizing = true; modifierSymbol.fontSizeMin = 3.5f; modifierSymbol.fontSizeMax = 6.5f;
            modifierSymbol.fontStyle = FontStyles.Bold; modifierSymbol.textWrappingMode = TextWrappingModes.NoWrap;
            modifierSymbol.overflowMode = TextOverflowModes.Overflow; modifierSymbol.alignment = TextAlignmentOptions.Center;
            modifierSymbol.outlineWidth = 0.22f; if (modifierSymbol.GetComponent<Renderer>() is Renderer r) r.sortingOrder = 10;
        }
        RefreshColor();
    }

    public void BindBoard(GaltonBoard owner) => board = owner;
    public void SetSelected(bool value) { selectedInWorkshop = value; RefreshColor(); }
    public void SetColorPalette(GaltonColors palette) { colorPalette = palette; RefreshColor(); }
    public void ForgetBatch(int batch) => batchHits.Remove(batch);
    public void PlayImpact() => impactTimer = Mathf.Max(0.01f, impactDuration);
    internal void IncreaseLevel() { level++; RefreshColor(); }
    public void SetModifier(PinModifierDefinition modifier) { Modifier = modifier; batchHits.Clear(); RefreshColor(); PlayImpact(); board?.NotifyPinUpgrade(); }

    public double TuningCost(int dir)
    {
        float next = RightChance + dir * TuningStepSize;
        if (next < PinTuning.MinimumChance - 0.0001f || next > PinTuning.MaximumChance + 0.0001f) return double.PositiveInfinity;
        if (BouncyBallySettings.Current is not BouncyBallySettings cfg) return double.PositiveInfinity;
        double baseCost = PinTuning.Cost(tuningPurchases, dir, cfg.tuningFirstCost, Math.Round(cfg.tuningExponent, 6));
        return double.IsInfinity(baseCost) ? double.PositiveInfinity : Math.Ceiling(baseCost * PrestigeCostScale);
    }

    public bool CanTune(int dir) => GameManager.Instance != null && GameManager.Instance.PinTweakerUnlocked && (dir == -1 || dir == 1) &&
        rightChance + (tuningStep + dir) * TuningStepSize is float n && n >= PinTuning.MinimumChance - 0.0001f && n <= PinTuning.MaximumChance + 0.0001f && GameManager.Instance.Money >= TuningCost(dir);

    public bool TryTune(int dir)
    {
        if (!CanTune(dir) || !GameManager.Instance.TrySpendMoney(TuningCost(dir))) return false;
        tuningStep += dir; if (tuningPurchases < int.MaxValue) tuningPurchases++;
        board?.NotifyPinUpgrade(); PlayImpact(); SoundManager.PlayPinUpgrade(); return true;
    }

    public bool TryUpgrade() { if (!CanUpgrade || !GameManager.Instance.TrySpendMoney(UpgradeCost)) return false; IncreaseLevel(); PlayImpact(); SoundManager.PlayPinUpgrade(); board?.NotifyPinUpgrade(); return true; }

    public float GetEffectiveRightChance(int row, int index)
    {
        float baseChance = RightChance; if (Modifier == null || Modifier.effect != PinModifierEffect.Magnet) return baseChance;
        float center = ((board != null && row >= 0 && row < board.Rows ? board.GetRow(row).Count : row + 1) - 1) * 0.5f;
        float pull = Mathf.Clamp(0.18f * (float)(GameManager.Instance?.Inventory != null ? GameManager.Instance.Inventory.GetModulePowerFactor(Modifier) : 1d), 0.1f, 0.42f);
        return Mathf.Clamp(baseChance + (index < center || (Mathf.Approximately(index, center) && baseChance < 0.5f) ? -pull : pull), 0.05f, 0.95f);
    }

    public bool RollModifierChance(float chanceMult = 1f, BallDefinition ball = null)
    {
        if (Modifier == null) return false; GameManager gm = GameManager.Instance;
        float baseC = Mathf.Clamp01(Modifier.chance + (gm?.Inventory != null ? gm.Inventory.GetModuleChanceBonus(Modifier) : 0f));
        return UnityEngine.Random.value < Mathf.Clamp01((gm != null ? gm.BoostChance(baseC, ball) : baseC) * Mathf.Max(1f, chanceMult));
    }

    public double ResolveContactBonus(double bonus, int batch, int alternating, int chain, float chanceMult = 1f, int row = 0, BallDefinition ball = null)
    {
        if (Modifier == null) return bonus;
        float chanceBoost = Mathf.Max(1f, chanceMult); GameManager gm = GameManager.Instance; gm?.Progression?.NotifyModuleUse(Modifier);
        int hits = batchHits[batch] = batchHits.TryGetValue(batch, out int prev) ? prev + 1 : 1;
        double power = gm?.Inventory != null ? gm.Inventory.GetModulePowerFactor(Modifier) : 1d;
        double amt = Modifier.amount * (1d + Mathf.Abs(RightChance - 0.5f) * 2f * Modifier.biasSynergy) * power;
        return Modifier.effect switch
        {
            PinModifierEffect.AddBonus or PinModifierEffect.Accelerator or PinModifierEffect.Magnet or PinModifierEffect.Mirror => bonus + amt,
            PinModifierEffect.LuckyBonus => bonus + (RollModifierChance(chanceBoost, ball) ? amt : 0d),
            PinModifierEffect.Echo => bonus * Math.Max(1d, amt),
            PinModifierEffect.Streak => bonus + (hits % Math.Max(1, Modifier.hitThreshold) == 0 ? amt : 0d),
            PinModifierEffect.Alternating => bonus + amt * alternating,
            PinModifierEffect.Chain => bonus + amt * chain,
            PinModifierEffect.GoldenTouch => bonus + amt * 1.5d,
            PinModifierEffect.Splitter => RollModifierChance(chanceBoost, ball) ? (bonus + amt) * 2.5d : bonus + amt,
            PinModifierEffect.Capacitor => bonus + amt * hits,
            PinModifierEffect.Nova => hits % Math.Max(1, Modifier.hitThreshold) == 0 ? TriggerNova(bonus + amt) : bonus + amt * 0.25d,
            PinModifierEffect.Gravity => bonus + amt * (1.2d + Math.Max(0, row) * 0.25d),
            PinModifierEffect.Vortex => bonus + amt * (1d + 0.35d * (gm?.Inventory != null ? Math.Max(0, gm.Inventory.EquippedCount - 1) : 0)),
            PinModifierEffect.Jackpot => RollModifierChance(chanceBoost, ball) ? (bonus + amt * 4d) * 3d : bonus + amt,
            _ => bonus
        };
    }

    private double TriggerNova(double v) { PlayImpact(); return v; }

    private void NormalizeTuning()
    {
        float step = Mathf.Clamp(TuningStepSize, 0.01f, 0.2f);
        float eff = float.IsNaN(rightChance) || float.IsInfinity(rightChance) ? 0.5f : Mathf.Clamp(rightChance + tuningStep * step, PinTuning.MinimumChance, PinTuning.MaximumChance);
        rightChance = 0.5f; int maxS = Mathf.FloorToInt(0.20001f / step);
        tuningStep = Mathf.Clamp(Mathf.RoundToInt((eff - 0.5f) / step), -maxS, maxS); tuningPurchases = Math.Max(Math.Abs(tuningStep), tuningPurchases);
    }

    private void Update()
    {
        if (impactTimer <= 0f && Modifier == null) return;
        bool reduced = GaltonEffects.ReducedMotion; float impactScale = 1f, ambientScale = 1f;
        if (impactTimer > 0f)
        {
            impactTimer = Mathf.Max(0f, impactTimer - Time.deltaTime);
            float p = 1f - impactTimer / Mathf.Max(0.01f, impactDuration), pulse = Mathf.Sin(p * Mathf.PI);
            impactScale = reduced ? 1f : 1f + pulse * (1f - p * 0.2f) * Mathf.Max(0.24f, impactGrow);
            if (spriteRenderer != null) spriteRenderer.color = Color.Lerp(CurrentColor, Color.white, Mathf.Max(selectedInWorkshop ? 0.65f : hovered ? hoverBrightness : 0f, pulse * 0.55f));
            if (impactTimer <= 0f) RefreshColor();
        }
        if (Modifier != null && !reduced) { float ph = Time.time * 3.1f + transform.position.x * 1.6f + transform.position.y * 1.2f; ambientScale = 1f + 0.055f * Mathf.Sin(ph); if (modifierSymbol != null) modifierSymbol.rectTransform.anchoredPosition = new Vector2(0f, 0.03f * Mathf.Sin(ph * 1.15f)); }
        else if (modifierSymbol != null && modifierSymbol.rectTransform.anchoredPosition != Vector2.zero) modifierSymbol.rectTransform.anchoredPosition = Vector2.zero;
        transform.localScale = restingScale * (impactScale * ambientScale);
    }

    private void OnDisable() { hovered = false; impactTimer = 0f; if (restingScale != Vector3.zero) transform.localScale = restingScale; if (modifierSymbol != null) modifierSymbol.rectTransform.anchoredPosition = Vector2.zero; RefreshColor(); }
    public void RestoreState(int newLevel, int newStep, int newPurchases) { level = Math.Max(0, newLevel); tuningStep = Mathf.Clamp(newStep, -PinTuning.MaxSteps, PinTuning.MaxSteps); tuningPurchases = Math.Max(0, newPurchases); NormalizeTuning(); RefreshColor(); }
    public void OnPointerEnter(PointerEventData e) { hovered = true; RefreshColor(); }
    public void OnPointerExit(PointerEventData e) { hovered = false; RefreshColor(); }

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || GamePresentation.Instance == null) return;
        bool placed = GamePresentation.Instance.SelectPin(this); placementClickSequence = e.clickCount == 1 ? placed : (placementClickSequence | placed);
        if (GameManager.Instance == null || !GameManager.Instance.WorkshopUnlocked || placementClickSequence) return;
#if ENABLE_INPUT_SYSTEM
        bool ctrl = Keyboard.current != null && (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed);
        bool shift = Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        if (ctrl && board != null) { if (board.TryUpgradeMaxAffordable() > 0) SoundManager.PlayPinUpgrade(); }
        else if (shift && board != null) { int row = board.GetPinRow(this); if (row >= 0 && board.TryUpgradeRow(row)) SoundManager.PlayPinUpgrade(); }
        else
#endif
        if (e.clickCount % 2 == 0) TryUpgrade();
    }

    private void RefreshColor()
    {
        if (spriteRenderer != null) spriteRenderer.color = Color.Lerp(CurrentColor, Color.white, selectedInWorkshop ? 0.65f : hovered ? hoverBrightness : 0f);
        if (modifierSymbol == null) return;
        bool hasMod = Modifier != null; if (modifierSymbol.gameObject.activeSelf != hasMod) modifierSymbol.gameObject.SetActive(hasMod);
        if (!hasMod) { if (restingScale != Vector3.zero) transform.localScale = restingScale; return; }
        modifierSymbol.text = Modifier.symbol; Color fg = GaltonTheme.TextColorFor(CurrentColor, 1f);
        modifierSymbol.color = fg; modifierSymbol.outlineColor = fg.grayscale > 0.5f ? new Color32(14, 13, 12, 235) : new Color32(250, 248, 245, 225);
    }
}
