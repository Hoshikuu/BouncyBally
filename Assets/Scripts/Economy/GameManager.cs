using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>Formatea números grandes con sufijos legibles (K, M, B, T...) y sanea valores negativos.</summary>
public static class GaltonNumbers
{
    private static readonly string[] Units = { "", "K", "M", "B", "T", "Qa", "Qi" };
    public static double NonNegative(double v) => double.IsNaN(v) || v < 0d ? 0d : (double.IsPositiveInfinity(v) ? double.MaxValue : v);

    public static string Format(double v)
    {
        if (double.IsNaN(v)) return "0"; if (double.IsInfinity(v)) return "INF";
        double mag = Math.Abs(v); int u = 0;
        while (mag >= 1000d && u < Units.Length - 1) { mag /= 1000d; u++; }
        if (u == Units.Length - 1 && mag >= 1000d) return v.ToString("0.##E+0", CultureInfo.InvariantCulture);
        double shown = u == 0 ? v : Math.Floor(mag * 100d + 1e-9d) / 100d * Math.Sign(v);
        return shown.ToString(u == 0 ? "#,##0.##" : "0.##", CultureInfo.InvariantCulture) + Units[u];
    }
}

/// <summary>Gestor central de economía, mejoras de partida, suerte, lotes automáticos y prestigio.</summary>
[DefaultExecutionOrder(-200)]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    private static readonly string[] RankRomans = { "0", "I", "II", "III", "IV", "V" };
    private static readonly string[] RankNames = { "NOVICE", "SPARK", "MOMENTUM", "AUTOMATION", "CATALYST", "SINGULARITY" };
    private static readonly int[] PrestigeMaxLevels = { 10, 5, 5, 10 };

    [Header("Economy")]
    [SerializeField] private double money;
    [SerializeField] private BallUpgradesSaveData globalUpgrades = new BallUpgradesSaveData();
    [SerializeField] private GaltonBoard board;
    [Header("HUD Text")]
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private SkillTreeController tree;
    [SerializeField] private PinModuleInventory inventory;
    [SerializeField] private ProgressionSystem progression;
    [SerializeField] private RewardCollection collection;
    [SerializeField] private BallSpawner spawner;

    private readonly HashSet<BallDefinition> unlockedBalls = new HashSet<BallDefinition>();
    private readonly Dictionary<BallDefinition, BallUpgradesSaveData> ballUpgrades = new Dictionary<BallDefinition, BallUpgradesSaveData>();
    private readonly HashSet<BatchEffectDefinition> unlockedEffects = new HashSet<BatchEffectDefinition>();
    private readonly Dictionary<BatchEffectDefinition, float> effectChanceBonus = new Dictionary<BatchEffectDefinition, float>();
    private readonly Dictionary<BatchEffectDefinition, int> effectPowerLevel = new Dictionary<BatchEffectDefinition, int>();
    private readonly Queue<(float time, double amount)> income = new Queue<(float, double)>();
    private Dictionary<string, BallDefinition> ballLookup;

    private double displayedMoney, recentIncome, autoBatchValue, autoBatchMultiplier = 1d;
    private float autoBatchSpeed, autoBatchCooldown, pulseUntil;
    private int autoBatchCount, runSkillLevelsPurchased;
    private bool balanceDirty = true;
    private BallDefinition pulseSource;

    public double Money => money;
    public TMP_Text MoneyText => moneyText;
    public double IncomePerMinute => recentIncome;
    public double LastBatch { get; private set; }
    public double RunEarned { get; private set; }
    public bool PinTweakerUnlocked { get; private set; }
    public bool WorkshopUnlocked { get; private set; }
    public int UnlockedBatches { get; private set; } = 1;
    public bool AutoBatchUnlocked { get; private set; }
    public int SplitBatches { get; private set; }
    public BouncyBallySettings Settings { get; private set; }
    public GaltonBoard Board => board;
    public SkillTreeController Tree => tree;
    public PinModuleInventory Inventory => inventory;
    public ProgressionSystem Progression => progression;
    public RewardCollection Collection => collection;

    public int PrestigeCount { get; private set; }
    public int PrestigeShards { get; private set; }
    public int TotalPrestigeShardsEarned { get; private set; }
    public int[] PrestigeUpgradeLevels { get; } = new int[4];
    public event Action ProgressChanged;
    public event Action MoneyChanged;

    // ---- Prestigio ----
    public int RunSkillLevelsPurchased => runSkillLevelsPurchased;
    public int CurrentBoardRows => board != null ? Math.Max(board.Rows, board.RequestedRows) : (Settings != null ? Settings.startingRows : 3);
    public int UnlockedBallCount
    {
        get
        {
            if (Settings?.balls == null) return Math.Max(1, unlockedBalls.Count);
            int c = 0;
            for (int i = 0; i < Settings.balls.Length; i++)
            {
                BallDefinition b = Settings.balls[i];
                if (b != null && IsBallUnlocked(b) && Array.IndexOf(Settings.balls, b, 0, i) < 0) c++;
            }
            return c;
        }
    }
    public double PrestigeRunThreshold => Math.Ceiling(50000d * Math.Pow(Math.Max(1d, PrestigeMultiplier), 1.90d) * Math.Pow(3.5d, Math.Min(PrestigeCount, 5)) * Math.Pow(1.12d, Math.Max(0, PrestigeCount - 5)));
    public int PrestigeMinSkillLevels => Math.Min(220, 35 + PrestigeCount * 20);
    public int PrestigeMinUnlockedBalls => Math.Min(10, 3 + (PrestigeCount + 1) / 2);
    public int PrestigeMinBoardRows => Math.Min(7, 5 + PrestigeCount / 4);
    public bool MeetsPrestigeMoney => RunEarned >= PrestigeRunThreshold;
    public bool MeetsPrestigeSkills => runSkillLevelsPurchased >= PrestigeMinSkillLevels;
    public bool MeetsPrestigeBalls => UnlockedBallCount >= PrestigeMinUnlockedBalls;
    public bool MeetsPrestigeRows => CurrentBoardRows >= PrestigeMinBoardRows;
    public bool MeetsPrestigeRequirements => MeetsPrestigeMoney && MeetsPrestigeSkills && MeetsPrestigeBalls && MeetsPrestigeRows;
    private int RawMoneyShards => RunEarned < PrestigeRunThreshold ? 0 : Math.Max(2, (int)Math.Floor(Math.Pow(RunEarned / PrestigeRunThreshold, 0.20d) + 1e-9d) + 1);
    private int RowBonusShards => board == null || Settings == null ? 0 : Math.Max(0, (CurrentBoardRows - Settings.startingRows) / 2);
    public int PendingPrestigeShards => !MeetsPrestigeRequirements ? 0 : Math.Max(1, (int)Math.Ceiling((RawMoneyShards + RowBonusShards + runSkillLevelsPurchased / 20) * (1d + PrestigeUpgradeLevels[3] * 0.15d) - 1e-9d));
    public double NextShardThreshold => RunEarned < PrestigeRunThreshold ? PrestigeRunThreshold : Math.Ceiling(PrestigeRunThreshold * Math.Pow(RawMoneyShards, 5d));
    public int PendingPrestigeCores => 2 + Math.Min(6, PrestigeCount);
    public bool CanPrestige => MeetsPrestigeRequirements && PendingPrestigeShards > 0;
    public double PrestigeMultiplier => GetProjectedPrestigeMultiplier(0, 0);
    public double GetProjectedPrestigeMultiplier(int extraShards) => GetProjectedPrestigeMultiplier(extraShards, 1);
    private double GetProjectedPrestigeMultiplier(int extraShards, int extraCount) =>
        (1d + (TotalPrestigeShardsEarned + Math.Max(0, extraShards)) * 0.15d) * (1d + (PrestigeCount + extraCount) * 0.20d) * (PrestigeCount + extraCount >= 5 ? 1.5d : 1d);
    public double PrestigeCostMultiplier => GetProjectedPrestigeCostMultiplier(0, 0);
    public double GetProjectedPrestigeCostMultiplier(int extraShards) => GetProjectedPrestigeCostMultiplier(extraShards, 1);
    private double GetProjectedPrestigeCostMultiplier(int extraShards, int extraCount) =>
        Math.Pow(Math.Max(1d, GetProjectedPrestigeMultiplier(extraShards, extraCount)), 0.90d);

    private double PrestigeValueMult => 1d + PrestigeUpgradeLevels[0] * 0.35d;
    private float PrestigeCooldownBonus => Mathf.Min(0.5f, PrestigeUpgradeLevels[1] * 0.08f);
    private float PrestigeSpeedBonus => PrestigeUpgradeLevels[1] * 0.12f;
    private double PrestigeSkillDiscount => Math.Max(0.30d, (PrestigeCount >= 5 ? 0.75d : PrestigeCount >= 2 ? 0.85d : 1d) * (1d - PrestigeUpgradeLevels[2] * 0.08d));
    private double PrestigeStartCash => (PrestigeCount >= 4 ? 300d : PrestigeCount >= 1 ? 100d : 0d) * (1d + PrestigeUpgradeLevels[0] * 0.25d) * PrestigeCostMultiplier;

    public static string GetPrestigeRankRoman(int c) => c >= 0 && c < RankRomans.Length ? RankRomans[c] : "V+";
    public static string GetPrestigeRankName(int c) => RankNames[Mathf.Clamp(c, 0, RankNames.Length - 1)];
    public static int GetPrestigeUpgradeMaxLevel(int i) => i >= 0 && i < PrestigeMaxLevels.Length ? PrestigeMaxLevels[i] : 1;
    public int GetPrestigeUpgradeCost(int i) => i < 0 || i >= PrestigeUpgradeLevels.Length ? int.MaxValue : (i < 2 ? 1 : 2) * (1 + PrestigeUpgradeLevels[i]);
    public bool CanBuyPrestigeUpgrade(int i) => i >= 0 && i < PrestigeUpgradeLevels.Length && PrestigeUpgradeLevels[i] < GetPrestigeUpgradeMaxLevel(i) && PrestigeShards >= GetPrestigeUpgradeCost(i);

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this; BallPlans.Reset(); Settings = BouncyBallySettings.Current;
        ApplyRunStartDefaults(); Progression.Initialize(this, Inventory, Settings); Collection.Initialize(this, Inventory, Progression, Settings);
    }

    private void Start() { displayedMoney = money; balanceDirty = true; DrawBalance(); }
    private void OnDestroy() { if (Instance == this) Instance = null; }

    private void Update()
    {
        while (income.Count > 0 && Time.time - income.Peek().time >= 60f) { recentIncome = Math.Max(0d, recentIncome - income.Dequeue().amount); balanceDirty = true; }
        if (displayedMoney == money) { if (balanceDirty) { DrawBalance(); balanceDirty = false; } return; }
        double diff = money - displayedMoney;
        displayedMoney = GaltonEffects.ReducedMotion || Math.Abs(diff) < 0.01d ? money : displayedMoney + diff * (1d - Math.Exp(-10d * Time.unscaledDeltaTime));
        DrawBalance(); balanceDirty = false;
    }

    private void DrawBalance() { if (moneyText != null) moneyText.text = $"${GaltonNumbers.Format(displayedMoney)}\n<size=16>${GaltonNumbers.Format(recentIncome)}/min   Last +${GaltonNumbers.Format(LastBatch)}</size>"; }
    public void ReportBatch(double total) { LastBatch = total; DrawBalance(); balanceDirty = moneyText == null; }
    public void TriggerPulse(BallDefinition source) { pulseSource = source; pulseUntil = Time.time + Settings.pulseDuration; }
    public double PulseFactor(BallDefinition ball) => Time.time < pulseUntil && pulseSource != ball ? 1d + pulseSource.RuleAmount : 1d;

    public bool TrySpendMoney(double cost)
    {
        if (!IsFinite(cost) || cost <= 0d || money < cost) return false;
        money -= cost; balanceDirty = true; MoneyChanged?.Invoke(); return true;
    }

    public void AddMoney(double amount)
    {
        if (!IsFinite(amount) || amount <= 0d || !IsFinite(money + amount)) return;
        money += amount; RunEarned += amount; Progression?.NotifyEarned(amount);
        income.Enqueue((Time.time, amount)); recentIncome += amount; balanceDirty = true; MoneyChanged?.Invoke();
    }

    // ---- Consultas por bola y Auto Batch ----
    public bool IsBallUnlocked(BallDefinition type) => type != null && (type.StartsUnlocked || unlockedBalls.Contains(type));
    public float GetLuck(BallDefinition type = null) => Mathf.Clamp(globalUpgrades.luck + (type != null ? GetUpgrades(type).luck : 0f) + PrestigeUpgradeLevels[3] * 0.12f, 0f, 3f);
    public float BoostChance(float baseChance, BallDefinition type = null) { if (baseChance <= 0f) return 0f; float l = GetLuck(type); return Mathf.Clamp01(baseChance * (1f + l) + l * 0.03f); }
    public double GetBallValue(BallDefinition type) => Math.Max(0.1d, (type.StartingValue + globalUpgrades.value + GetUpgrades(type).value) * PrestigeValueMult);
    public int GetBallCount(BallDefinition type) => Mathf.Clamp(type.StartingCount + globalUpgrades.count + GetUpgrades(type).count + (PrestigeCount >= 3 ? 1 : 0), 1, 250);
    public float GetBallSpeed(BallDefinition type) => Mathf.Clamp(type.StartingSpeed + globalUpgrades.speed + GetUpgrades(type).speed + PrestigeSpeedBonus, 0.1f, 10f);
    public double GetPinBonus(BallDefinition type) => globalUpgrades.pin + GetUpgrades(type).pin + PrestigeUpgradeLevels[2] * 0.15d;
    public double GetSlotBonus(BallDefinition type) => globalUpgrades.slot + GetUpgrades(type).slot + PrestigeUpgradeLevels[3] * 0.75d;
    public double GetRewardFactor(BallDefinition type) => globalUpgrades.reward * GetUpgrades(type).reward * PrestigeMultiplier;
    public float GetBaseCooldown(BallDefinition type) => type != null ? Mathf.Clamp(type.BatchCooldown, 0.35f, 12f) : 2.5f;
    public float GetCooldown(BallDefinition type) => Mathf.Max(0.35f, GetBaseCooldown(type) * (1f - Mathf.Clamp(globalUpgrades.cooldown + GetUpgrades(type).cooldown + PrestigeCooldownBonus, 0f, 0.85f)));

    public double GetAutoBatchValue() => Math.Max(0.1d, (Settings.autoBatchBaseValue + globalUpgrades.value + autoBatchValue) * PrestigeValueMult);
    public int GetAutoBatchCount() => Mathf.Clamp(Settings.autoBatchBaseCount + autoBatchCount + (PrestigeCount >= 3 ? 1 : 0), 1, 250);
    public float GetAutoBatchSpeed() => Mathf.Clamp(Settings.autoBatchBaseSpeed + autoBatchSpeed + PrestigeSpeedBonus, 0.1f, 10f);
    public float GetAutoBatchCooldown() => Mathf.Max(1f, Settings.autoBatchBaseCooldown * (1f - Mathf.Clamp(autoBatchCooldown + PrestigeCooldownBonus, 0f, 0.8f)) / (1f + PrestigeUpgradeLevels[1] * 0.12f));
    public double GetAutoBatchRewardFactor() => globalUpgrades.reward * autoBatchMultiplier * PrestigeMultiplier;

    public bool IsBatchEffectUnlocked(BatchEffectDefinition e) => e != null && (e.startsUnlocked || unlockedEffects.Contains(e));
    public float GetEffectChanceBonus(BatchEffectDefinition e) => e != null && effectChanceBonus.TryGetValue(e, out float b) ? b : 0f;
    public int GetEffectPowerLevel(BatchEffectDefinition e) => e != null && effectPowerLevel.TryGetValue(e, out int l) ? l : 0;
    public double GetSkillCost(SkillDefinition s, int lv) => s == null ? 0d : Math.Max(1d, Math.Ceiling(s.CostAt(lv) * PrestigeCostMultiplier * PrestigeSkillDiscount));
    private BallUpgradesSaveData GetUpgrades(BallDefinition t) => ballUpgrades.TryGetValue(t, out var u) ? u : (ballUpgrades[t] = new BallUpgradesSaveData { ballKey = t.name });

    // ---- Colección (Gacha) ----
    public bool CanGrantCollectionReward(RewardDefinition r) => r != null && !string.IsNullOrWhiteSpace(r.id) && IsFinite(r.amount) && r.effect switch
    {
        CollectionRewardEffect.Modifier => r.modifier != null && !Inventory.OwnedModules.Any(x => x != null && x.id == r.modifier.id),
        CollectionRewardEffect.RewardFactor => r.amount >= 1 && IsFinite(globalUpgrades.reward * r.amount),
        CollectionRewardEffect.UnlockBall => r.ball != null && !IsBallUnlocked(r.ball),
        _ => r.amount > 0
    };

    public void ApplyCollectionReward(RewardDefinition r)
    {
        switch (r.effect)
        {
            case CollectionRewardEffect.Modifier: Inventory.Grant(r.modifier); break;
            case CollectionRewardEffect.BallValue: globalUpgrades.value += r.amount; break;
            case CollectionRewardEffect.RewardFactor: globalUpgrades.reward *= Math.Max(1, r.amount); break;
            case CollectionRewardEffect.PinBonus: globalUpgrades.pin += r.amount; break;
            case CollectionRewardEffect.SlotBonus: globalUpgrades.slot += r.amount; break;
            case CollectionRewardEffect.UnlockBall: unlockedBalls.Add(r.ball); break;
            case CollectionRewardEffect.LuckBonus: globalUpgrades.luck += (float)r.amount; break;
            case CollectionRewardEffect.CooldownBoost: globalUpgrades.cooldown += (float)r.amount; break;
            case CollectionRewardEffect.BallSpeed: globalUpgrades.speed += (float)r.amount; break;
            case CollectionRewardEffect.BonusPlans: BallPlans.Add(Math.Max(1, (int)Math.Round(r.amount))); break;
        }
        NotifyStateChanged();
    }

    // ---- Habilidades y desbloqueos permanentes por Prestigio ----
    public bool IsPrestigeUnlockedSkill(SkillDefinition s) => s != null && s.Effect switch
    {
        SkillEffect.Workshop => PrestigeCount >= 1 || PrestigeUpgradeLevels[2] > 0,
        SkillEffect.UnlockBatch => PrestigeCount >= 2 && Mathf.RoundToInt(s.AmountPerLevel) == 2,
        SkillEffect.AutoLaunch => PrestigeCount >= 3,
        SkillEffect.PinTweaker => PrestigeCount >= 5,
        _ => false
    };

    public bool CanApplySkill(SkillDefinition s)
    {
        if (s == null || IsSkillAtCap(s)) return false;
        if (s.Effect == SkillEffect.UnlockBatch) return UnlockedBatches < BallSpawner.MaxBatches;
        if (s.IsAutoBatchSkill) return AutoBatchUnlocked && (s.Effect != SkillEffect.AutoBatchMultiplier ? IsFinite(autoBatchValue + s.AmountPerLevel) : IsFinite(autoBatchMultiplier * Math.Max(1d, s.AmountPerLevel)));
        if (s.Effect == SkillEffect.UnlockBatchEffect) return s.UnlockEffect != null;
        if (s.Effect is SkillEffect.UpgradeBatchEffectChance or SkillEffect.UpgradeBatchEffectPower) return s.TargetEffect != null;
        if (s.IsBoardSkill && (board == null || !board.enabled)) return false;
        if (s.Effect == SkillEffect.Custom) return s.CustomAction != null && s.CustomAction.CanApply(this, s);
        return s.TargetBalls.All(t => t != null && IsBallUnlocked(t));
    }

    public bool IsSkillAtCap(SkillDefinition s) => s != null && s.Effect switch
    {
        SkillEffect.Workshop => WorkshopUnlocked, SkillEffect.PinTweaker => PinTweakerUnlocked, SkillEffect.AutoLaunch => AutoBatchUnlocked,
        SkillEffect.UnlockBatch => UnlockedBatches >= BallSpawner.MaxBatches || IsPrestigeUnlockedSkill(s), SkillEffect.SplitBatch => SplitBatches >= BallSpawner.MaxBatches,
        SkillEffect.BoardRows => board != null && !board.CanExpand,
        SkillEffect.UnlockBall => s.UnlockBall != null && IsBallUnlocked(s.UnlockBall),
        SkillEffect.UnlockBatchEffect => s.UnlockEffect != null && IsBatchEffectUnlocked(s.UnlockEffect),
        SkillEffect.AutoBatchCount => AutoBatchUnlocked && GetAutoBatchCount() >= 250,
        SkillEffect.AutoBatchSpeed => AutoBatchUnlocked && GetAutoBatchSpeed() >= 10f,
        SkillEffect.AutoBatchCooldown => AutoBatchUnlocked && (autoBatchCooldown + PrestigeCooldownBonus >= 0.8f || GetAutoBatchCooldown() <= 1.001f),
        SkillEffect.UpgradeBatchEffectChance => s.TargetEffect != null && s.TargetEffect.baseChance + GetEffectChanceBonus(s.TargetEffect) >= s.TargetEffect.maxEffectiveChance,
        SkillEffect.Luck => s.TargetBalls.Count == 0 ? globalUpgrades.luck >= 2.5f : s.TargetBalls.Any(t => t != null) && s.TargetBalls.Where(t => t != null).All(t => GetUpgrades(t).luck >= 2.5f),
        SkillEffect.Cooldown => s.TargetBalls.Count == 0 ? globalUpgrades.cooldown + PrestigeCooldownBonus >= 0.85f : s.TargetBalls.Any(t => t != null && IsBallUnlocked(t) && GetCooldown(t) <= Mathf.Max(0.4f, GetBaseCooldown(t) * 0.15f) + 0.001f),
        SkillEffect.BallCount => s.TargetBalls.Any(t => t != null && IsBallUnlocked(t) && GetBallCount(t) >= 250),
        SkillEffect.BallSpeed => s.TargetBalls.Any(t => t != null && IsBallUnlocked(t) && GetBallSpeed(t) >= 10f),
        _ => false
    };

    public void ApplySkill(SkillDefinition s)
    {
        runSkillLevelsPurchased++;
        switch (s.Effect)
        {
            case SkillEffect.UnlockBatch: UnlockedBatches = Mathf.Clamp(UnlockedBatches + 1, 1, BallSpawner.MaxBatches); break;
            case SkillEffect.SplitBatch: SplitBatches = Mathf.Clamp(SplitBatches + Math.Max(1, Mathf.RoundToInt(s.AmountPerLevel)), 0, BallSpawner.MaxBatches); break;
            case SkillEffect.Workshop: WorkshopUnlocked = true; break;
            case SkillEffect.PinTweaker: PinTweakerUnlocked = true; break;
            case SkillEffect.AutoLaunch: AutoBatchUnlocked = true; break;
            case SkillEffect.AutoBatchValue: autoBatchValue += s.AmountPerLevel; break;
            case SkillEffect.AutoBatchCount: autoBatchCount += Math.Max(1, Mathf.RoundToInt(s.AmountPerLevel)); break;
            case SkillEffect.AutoBatchSpeed: autoBatchSpeed += s.AmountPerLevel; break;
            case SkillEffect.AutoBatchCooldown: autoBatchCooldown = Mathf.Min(0.8f, autoBatchCooldown + s.AmountPerLevel); break;
            case SkillEffect.AutoBatchMultiplier: autoBatchMultiplier *= Math.Max(1d, s.AmountPerLevel); break;
            case SkillEffect.UnlockBatchEffect: if (s.UnlockEffect != null) unlockedEffects.Add(s.UnlockEffect); break;
            case SkillEffect.UpgradeBatchEffectChance: if (s.TargetEffect != null) effectChanceBonus[s.TargetEffect] = GetEffectChanceBonus(s.TargetEffect) + s.AmountPerLevel; break;
            case SkillEffect.UpgradeBatchEffectPower: if (s.TargetEffect != null) effectPowerLevel[s.TargetEffect] = GetEffectPowerLevel(s.TargetEffect) + 1; break;
            case SkillEffect.BoardRows: board.RequestExpansion(); break;
            case SkillEffect.SlotMultiplier: board.UpgradeSlots(); break;
            case SkillEffect.UnlockBall: unlockedBalls.Add(s.UnlockBall); break;
            case SkillEffect.Custom: s.CustomAction.Apply(this, s); break;
            default:
                if (s.TargetBalls.Count == 0) ApplyBonus(globalUpgrades, s.Effect, s.AmountPerLevel);
                else foreach (BallDefinition t in s.TargetBalls) if (t != null) ApplyBonus(GetUpgrades(t), s.Effect, s.AmountPerLevel);
                break;
        }
        NotifyStateChanged();
    }

    private static void ApplyBonus(BallUpgradesSaveData st, SkillEffect e, float amt)
    {
        switch (e)
        {
            case SkillEffect.BallValue: st.value += amt; break;
            case SkillEffect.BallCount: st.count += Math.Max(1, Mathf.RoundToInt(amt)); break;
            case SkillEffect.BallSpeed: st.speed += amt; break;
            case SkillEffect.PinBonus: st.pin += amt; break;
            case SkillEffect.SlotBonus: st.slot += amt; break;
            case SkillEffect.Cooldown: st.cooldown += amt; break;
            case SkillEffect.Luck: st.luck += amt; break;
            case SkillEffect.RewardMultiplier: st.reward *= Math.Max(1d, amt); break;
        }
    }

    // ---- Prestigio y reinicio completo de partida ----
    public bool TryBuyPrestigeUpgrade(int index)
    {
        if (!CanBuyPrestigeUpgrade(index)) return false;
        PrestigeShards -= GetPrestigeUpgradeCost(index); PrestigeUpgradeLevels[index]++;
        if (index == 2) { WorkshopUnlocked = true; tree?.SyncPrestigeUnlocks(); }
        NotifyStateChanged(); return true;
    }

    public bool TryPrestige()
    {
        if (!CanPrestige) return false;
        int gained = PendingPrestigeShards, cores = PendingPrestigeCores;
        PrestigeCount++; PrestigeShards += gained; TotalPrestigeShardsEarned += gained;
        ResetRunState(true);
        progression?.AddBonusTickets(cores);
        return true;
    }

    public void ResetFullSaveState() { PrestigeCount = PrestigeShards = TotalPrestigeShardsEarned = 0; Array.Clear(PrestigeUpgradeLevels, 0, PrestigeUpgradeLevels.Length); ResetRunState(false); }

    private void ResetRunState(bool keepPrestige)
    {
        spawner?.CancelAllActiveBalls();
        ApplyRunStartDefaults();
        RunEarned = LastBatch = recentIncome = 0d; runSkillLevelsPurchased = SplitBatches = autoBatchCount = 0;
        autoBatchValue = autoBatchSpeed = autoBatchCooldown = pulseUntil = 0f; autoBatchMultiplier = 1d; pulseSource = null;
        income.Clear(); globalUpgrades = new BallUpgradesSaveData(); ballUpgrades.Clear();
        unlockedBalls.Clear(); unlockedEffects.Clear(); effectChanceBonus.Clear(); effectPowerLevel.Clear();

        BallPlans.Reset();
        inventory?.ResetAll(); progression?.ResetAll(); collection?.ResetAll();
        board?.ResetRun(keepPrestige && PrestigeCount >= 4 ? 1 : 0);
        tree?.ResetLevels(); spawner?.ResetForPrestige(keepPrestige);
        displayedMoney = money; DrawBalance(); balanceDirty = moneyText == null; NotifyStateChanged();
    }

    private void ApplyRunStartDefaults()
    {
        money = (Settings != null ? Settings.startingMoney : 0d) + PrestigeStartCash;
        UnlockedBatches = PrestigeCount >= 2 ? 2 : 1; AutoBatchUnlocked = PrestigeCount >= 3;
        WorkshopUnlocked = PrestigeCount >= 1 || PrestigeUpgradeLevels[2] > 0; PinTweakerUnlocked = PrestigeCount >= 5;
    }

    private void NotifyStateChanged() { ProgressChanged?.Invoke(); MoneyChanged?.Invoke(); }
    private static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    private static double CleanDouble(double v, double fb = 0d, bool pos = false) => !IsFinite(v) || (pos ? v <= 0d : v < 0d) ? fb : v;
    private static float CleanFloat(float v, float fb = 0f) => float.IsNaN(v) || float.IsInfinity(v) ? fb : v;

    // ---- Guardado / Carga JSON ----
    public void ExportSaveState(GameSaveData d)
    {
        if (d == null) return;
        d.money = money; d.runEarned = RunEarned; d.lastBatch = LastBatch;
        d.globalUpgrades = CloneSave(string.Empty, globalUpgrades);
        d.ballUpgrades = ballUpgrades.Where(p => p.Key != null && p.Value != null).Select(p => CloneSave(p.Key.name, p.Value)).ToList();
        d.unlockedBalls = unlockedBalls.Where(b => b != null).Select(b => b.name).ToList();
        d.unlockedBatches = UnlockedBatches; d.splitBatches = SplitBatches;
        d.autoBatchUnlocked = AutoBatchUnlocked; d.pinTweakerUnlocked = PinTweakerUnlocked; d.workshopUnlocked = WorkshopUnlocked;
        d.autoBatchValue = autoBatchValue; d.autoBatchCount = autoBatchCount; d.autoBatchSpeed = autoBatchSpeed;
        d.autoBatchCooldown = autoBatchCooldown; d.autoBatchMultiplier = autoBatchMultiplier;
        d.unlockedEffects = unlockedEffects.Where(e => e != null && !string.IsNullOrWhiteSpace(e.id)).Select(e => e.id).ToList();
        d.effectChanceBonuses = effectChanceBonus.Where(p => p.Key != null && !string.IsNullOrWhiteSpace(p.Key.id)).Select(p => new FloatEntrySaveData { key = p.Key.id, value = p.Value }).ToList();
        d.effectPowerLevels = effectPowerLevel.Where(p => p.Key != null && !string.IsNullOrWhiteSpace(p.Key.id)).Select(p => new IntEntrySaveData { key = p.Key.id, value = p.Value }).ToList();
        d.runSkillLevelsPurchased = runSkillLevelsPurchased; d.prestigeCount = PrestigeCount; d.prestigeShards = PrestigeShards;
        d.totalPrestigeShardsEarned = TotalPrestigeShardsEarned; d.prestigeUpgradeLevels = (int[])PrestigeUpgradeLevels.Clone();
    }

    public void ImportSaveState(GameSaveData d)
    {
        if (d == null) return;
        money = displayedMoney = CleanDouble(d.money, Settings != null ? Settings.startingMoney : 0d);
        RunEarned = CleanDouble(d.runEarned); LastBatch = CleanDouble(d.lastBatch); recentIncome = 0d; income.Clear(); pulseSource = null; pulseUntil = 0f;
        globalUpgrades = Sanitize(d.globalUpgrades); ballUpgrades.Clear(); unlockedBalls.Clear();
        if (d.ballUpgrades != null) foreach (var e in d.ballUpgrades) if (e != null && ResolveBall(e.ballKey) is BallDefinition b) ballUpgrades[b] = Sanitize(e);
        if (d.unlockedBalls != null) foreach (string k in d.unlockedBalls) if (ResolveBall(k) is BallDefinition b) unlockedBalls.Add(b);

        UnlockedBatches = Mathf.Clamp(d.unlockedBatches, 1, BallSpawner.MaxBatches); SplitBatches = Mathf.Clamp(d.splitBatches, 0, BallSpawner.MaxBatches);
        AutoBatchUnlocked = d.autoBatchUnlocked; PinTweakerUnlocked = d.pinTweakerUnlocked; WorkshopUnlocked = d.workshopUnlocked;
        autoBatchValue = CleanDouble(d.autoBatchValue); autoBatchCount = d.autoBatchCount; autoBatchSpeed = CleanFloat(d.autoBatchSpeed);
        autoBatchCooldown = Mathf.Clamp(CleanFloat(d.autoBatchCooldown), 0f, 0.8f); autoBatchMultiplier = CleanDouble(d.autoBatchMultiplier, 1d, true);

        unlockedEffects.Clear(); effectChanceBonus.Clear(); effectPowerLevel.Clear();
        if (d.unlockedEffects != null) foreach (string id in d.unlockedEffects) if (ResolveEffect(id) is BatchEffectDefinition ef) unlockedEffects.Add(ef);
        if (d.effectChanceBonuses != null) foreach (var e in d.effectChanceBonuses) if (e != null && ResolveEffect(e.key) is BatchEffectDefinition ef && !float.IsNaN(e.value) && !float.IsInfinity(e.value)) effectChanceBonus[ef] = e.value;
        if (d.effectPowerLevels != null) foreach (var e in d.effectPowerLevels) if (e != null && e.value > 0 && ResolveEffect(e.key) is BatchEffectDefinition ef) effectPowerLevel[ef] = e.value;

        runSkillLevelsPurchased = Math.Max(0, d.runSkillLevelsPurchased); PrestigeCount = Math.Max(0, d.prestigeCount);
        PrestigeShards = Math.Max(0, d.prestigeShards); TotalPrestigeShardsEarned = Math.Max(0, d.totalPrestigeShardsEarned);
        for (int i = 0; i < PrestigeUpgradeLevels.Length; i++) PrestigeUpgradeLevels[i] = Mathf.Clamp(d.prestigeUpgradeLevels != null && i < d.prestigeUpgradeLevels.Length ? d.prestigeUpgradeLevels[i] : 0, 0, GetPrestigeUpgradeMaxLevel(i));
        DrawBalance(); balanceDirty = moneyText == null; NotifyStateChanged();
    }

    private static BallUpgradesSaveData CloneSave(string key, BallUpgradesSaveData s) => new BallUpgradesSaveData { ballKey = key ?? string.Empty, value = s.value, count = s.count, speed = s.speed, pin = s.pin, slot = s.slot, reward = s.reward, cooldown = s.cooldown, luck = s.luck };
    private static BallUpgradesSaveData Sanitize(BallUpgradesSaveData d) => d == null ? new BallUpgradesSaveData() : new BallUpgradesSaveData { ballKey = d.ballKey, value = CleanDouble(d.value), count = d.count, speed = CleanFloat(d.speed), pin = CleanDouble(d.pin), slot = CleanDouble(d.slot), reward = CleanDouble(d.reward, 1d, true), cooldown = CleanFloat(d.cooldown), luck = CleanFloat(d.luck) };

    internal BallDefinition ResolveBall(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        if (ballLookup == null)
        {
            ballLookup = new Dictionary<string, BallDefinition>(StringComparer.Ordinal);
            void Index(IEnumerable<BallDefinition> l) { if (l != null) foreach (var b in l) if (b != null) { ballLookup.TryAdd(b.name, b); if (!string.IsNullOrEmpty(b.Title)) ballLookup.TryAdd(b.Title, b); } }
            Index(Settings?.balls); Index(Resources.LoadAll<BallDefinition>("ExtraBalls")); Index(spawner?.Balls);
        }
        return ballLookup.TryGetValue(key, out BallDefinition match) ? match : null;
    }

    internal BatchEffectDefinition ResolveEffect(string id, BouncyBallySettings fallback = null) =>
        string.IsNullOrWhiteSpace(id) || (Settings ?? fallback)?.batchEffects is not BatchEffectDefinition[] arr ? null
        : arr.FirstOrDefault(e => e != null && string.Equals(e.id, id, StringComparison.Ordinal));
}
