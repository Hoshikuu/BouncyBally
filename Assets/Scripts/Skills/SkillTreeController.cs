using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Ventana interactiva del árbol de habilidades: selección, desbloqueos por Prestigio, compra y zoom.</summary>
public class SkillTreeController : MonoBehaviour
{
    [SerializeField] private List<BallDefinition> balls = new List<BallDefinition>();
    [SerializeField] private List<SkillDefinition> skills = new List<SkillDefinition>();
    [SerializeField] private GameManager game;
    [SerializeField] private GameObject window;
    [SerializeField] private RectTransform graph, viewport;
    [SerializeField] private UIDragArea drag;
    [SerializeField] private SkillTreeLines connections;
    [SerializeField] private SkillNodeUI[] nodeViews;
    [SerializeField] private Button closeButton, fitButton, buyButton;
    [SerializeField] private TMP_Text title, description, price, balanceText;

    private readonly Dictionary<SkillDefinition, int> levels = new Dictionary<SkillDefinition, int>();
    private SkillDefinition selected; private bool initialized, openedBefore;

    public static SkillTreeController Instance { get; private set; }
    public static bool IsAnyOpen => Instance != null && Instance.IsOpen;
    public GameObject Window => window;
    public IReadOnlyList<BallDefinition> Balls => balls;
    public bool IsOpen => window != null && window.activeSelf;

    private void Awake() { Instance = this; if (BouncyBallySettings.Current is BouncyBallySettings cfg) { balls = new List<BallDefinition>(cfg.balls ?? new BallDefinition[0]); skills = new List<SkillDefinition>(cfg.skills ?? new SkillDefinition[0]); } }

    public bool Initialize()
    {
        if (initialized) return true;
        foreach (SkillNodeUI node in nodeViews) node?.Bind(this);
        connections?.SetNodes(nodeViews, this);
        SyncPrestigeUnlocks(); SyncNodeVisibility();
        drag.Configure(graph, viewport, game.Settings.graphSize, game.Settings.minimumZoom, game.Settings.maximumZoom); drag.ZoomChanged += OnZoomChanged;
        closeButton.onClick.AddListener(Close); fitButton.onClick.AddListener(Fit); buyButton.onClick.AddListener(BuySelected);
        game.MoneyChanged += Refresh; game.ProgressChanged += Refresh; initialized = true; window.SetActive(false); return true;
    }

    private void Fit() => drag.ResetView();
    public void Close() { if (window != null) window.SetActive(false); }
    public bool IsPrestigeUnlocked(SkillDefinition s) => game != null && game.IsPrestigeUnlockedSkill(s);
    public void SyncPrestigeUnlocks() { if (game != null && skills != null) foreach (SkillDefinition s in skills) if (game.IsPrestigeUnlockedSkill(s) && GetLevel(s) < s.MaxLevel) levels[s] = s.MaxLevel; }

    public void Open()
    {
        if (!initialized) return; window.SetActive(true);
        if (window.GetComponent<Image>() is Image bg) bg.raycastTarget = true; window.transform.SetAsLastSibling();
        SyncPrestigeUnlocks(); SyncNodeVisibility();
        if (!openedBefore) { drag.Focus(new Vector2(0.06f, 0.49f), game.Settings.openingZoom); openedBefore = true; }
        if (selected != null && !IsSkillVisible(selected)) selected = null;
        if (selected == null) selected = skills.Find(s => s != null && s.Prerequisite == null && (s.SectionBall == null || game.IsBallUnlocked(s.SectionBall)));
        SyncView();
    }

    public void ResetLevels() { levels.Clear(); SyncPrestigeUnlocks(); SyncNodeVisibility(); SyncView(); }
    public void ExportSaveState(GameSaveData d) { if (d != null) { d.skillLevels = new List<IntEntrySaveData>(); foreach (var p in levels) if (p.Key != null && p.Value > 0) d.skillLevels.Add(new IntEntrySaveData { key = p.Key.name, value = p.Value }); } }

    public void ImportSaveState(GameSaveData d)
    {
        if (d == null) return; levels.Clear();
        if (d.skillLevels != null && skills != null) foreach (var e in d.skillLevels)
        {
            if (e == null || string.IsNullOrWhiteSpace(e.key) || e.value <= 0) continue;
            SkillDefinition m = skills.Find(s => s != null && (string.Equals(s.name, e.key, System.StringComparison.Ordinal) || string.Equals(s.Title, e.key, System.StringComparison.Ordinal)));
            if (m != null && Mathf.Clamp(e.value, 0, m.MaxLevel) is int lv && lv > 0) levels[m] = lv;
        }
        SyncPrestigeUnlocks(); SyncNodeVisibility(); SyncView();
    }

    private void SyncNodeVisibility() { if (nodeViews != null) foreach (SkillNodeUI n in nodeViews) if (n?.Skill != null) n.gameObject.SetActive(IsSkillVisible(n.Skill)); }
    private void SyncView() { if (selected != null && !IsSkillVisible(selected)) selected = null; Refresh(); if (drag != null) OnZoomChanged(drag.CurrentZoom); }
    private bool IsSkillVisible(SkillDefinition s) => s != null && (GetLevel(s) > 0 || MeetsRequirement(s));
    public int GetLevel(SkillDefinition s) => s != null && levels.TryGetValue(s, out int v) ? v : 0;
    public bool IsComplete(SkillDefinition s) => s != null && (GetLevel(s) >= s.MaxLevel || (game != null && game.IsSkillAtCap(s)));
    public double GetSkillCost(SkillDefinition s) => s == null ? 0d : (game != null ? game.GetSkillCost(s, GetLevel(s)) : s.CostAt(GetLevel(s)));

    public bool MeetsRequirement(SkillDefinition s) => s != null && game != null && (s.SectionBall == null || game.IsBallUnlocked(s.SectionBall)) &&
        (s.Prerequisite == null || (skills.Contains(s.Prerequisite) && (GetLevel(s.Prerequisite) >= s.PrerequisiteLevel || IsComplete(s.Prerequisite))));

    public bool CanBuy(SkillDefinition s)
    {
        if (s == null || game == null || !skills.Contains(s) || IsComplete(s) || !MeetsRequirement(s) || !game.CanApplySkill(s)) return false;
        if (s.Effect == SkillEffect.UnlockBall && (s.UnlockBall == null || !balls.Contains(s.UnlockBall) || s.UnlockBall.Prefab == null || game.IsBallUnlocked(s.UnlockBall))) return false;
        if (s.Effect == SkillEffect.UnlockBatchEffect && s.UnlockEffect == null) return false;
        if ((s.Effect is SkillEffect.UpgradeBatchEffectChance or SkillEffect.UpgradeBatchEffectPower) && s.TargetEffect == null) return false;
        double cost = GetSkillCost(s); return cost > 0 && !double.IsInfinity(cost) && !double.IsNaN(cost) && game.Money >= cost;
    }

    public void Select(SkillDefinition s) { if (skills.Contains(s) && IsSkillVisible(s)) { selected = s; SyncView(); } }
    public void Buy(SkillDefinition s) { Select(s); BuySelected(); }

    private void BuySelected()
    {
        if (!CanBuy(selected)) return; SkillDefinition bought = selected; if (!game.TrySpendMoney(GetSkillCost(bought))) return;
        levels[bought] = GetLevel(bought) + 1; game.ApplySkill(bought); SoundManager.PlaySkillBuy(); Refresh();
        if (nodeViews != null) foreach (var n in nodeViews) if (n != null && n.Skill == bought) { n.PlayPurchaseCelebration(); break; }
        game.Board?.Effects?.PlayCelebration(game.Board.GetSpawnPosition(), GaltonTheme.Accent, 0.45f, 0.28f);
    }

    private void Refresh()
    {
        if (!initialized || !IsOpen || game == null) return; SyncPrestigeUnlocks();
        if (balanceText != null) balanceText.text = "CASH: $" + GaltonNumbers.Format(game.Money);
        foreach (SkillNodeUI node in nodeViews) if (node != null) node.Refresh(this, node.Skill == selected);
        if (drag != null) OnZoomChanged(drag.CurrentZoom); if (connections != null) connections.SetVerticesDirty();
        if (selected != null && !IsSkillVisible(selected)) selected = null; if (selected == null) return;

        title.text = selected.Title;
        string req = !MeetsRequirement(selected) ? $" [LOCKED: Requires {(selected.Prerequisite != null ? selected.Prerequisite.Title + (selected.PrerequisiteLevel > 1 ? " Lv " + selected.PrerequisiteLevel : "") : "ball unlock")}]" : "";
        description.text = $"{selected.Description}{req}\n{selected.Details(GetLevel(selected), IsComplete(selected), game.Board)}" + (IsPrestigeUnlocked(selected) ? "\n<color=#F0BF3A>[Unlocked permanently via Prestige]</color>" : "");

        bool canBuy = CanBuy(selected), complete = IsComplete(selected), locked = !complete && (!MeetsRequirement(selected) || !game.CanApplySkill(selected));
        GaltonTheme.StyleButton(buyButton, price, complete ? "MAXED" : locked ? "LOCKED" : "$" + GaltonNumbers.Format(GetSkillCost(selected)),
            complete ? GaltonTheme.Gold : locked ? GaltonTheme.SkillLocked : canBuy ? GaltonTheme.Emerald : Color.Lerp(GaltonTheme.CardSurface, GaltonTheme.Danger, 0.56f),
            complete ? GaltonTheme.Background : locked ? GaltonTheme.SkillLockedText : canBuy ? GaltonTheme.Ink : GaltonTheme.UnaffordableText, canBuy);
    }

    private void OnZoomChanged(float zoom) { if (connections != null) connections.SetZoom(zoom); }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null; if (!initialized) return;
        if (drag != null) drag.ZoomChanged -= OnZoomChanged; if (game != null) { game.MoneyChanged -= Refresh; game.ProgressChanged -= Refresh; }
        if (closeButton != null) closeButton.onClick.RemoveListener(Close); if (fitButton != null) fitButton.onClick.RemoveListener(Fit); if (buyButton != null) buyButton.onClick.RemoveListener(BuySelected);
    }
}
