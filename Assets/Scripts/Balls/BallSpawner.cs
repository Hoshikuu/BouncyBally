using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BallBatchPhase { Ready, Dropping, CoolingDown }

/// <summary>Máquina de estados por tanda: Ready -> Dropping -> CoolingDown.</summary>
public sealed class BallBatchState
{
    public BallBatchPhase Phase { get; private set; }
    public int Remaining { get; private set; }
    public int Total { get; private set; }
    public float Cooldown { get; private set; }
    public float RemainingCooldown { get; private set; }
    private bool concurrent;

    public float Progress => Phase == BallBatchPhase.Ready ? 1f : Phase == BallBatchPhase.Dropping && !concurrent ? 0f : Mathf.Clamp01(1f - RemainingCooldown / Math.Max(0.01f, Cooldown));
    private static bool Valid(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

    public bool TryBegin(int count, float cooldown, bool rechargeInFlight = false)
    {
        if (Phase != BallBatchPhase.Ready || count < 1 || count > 500 || !Valid(cooldown) || cooldown < 0.25f) return false;
        concurrent = rechargeInFlight; Phase = BallBatchPhase.Dropping; Total = Remaining = count; Cooldown = cooldown; RemainingCooldown = concurrent ? cooldown : 0f; return true;
    }

    public bool CompleteBall()
    {
        if (Phase != BallBatchPhase.Dropping || Remaining == 0) return false;
        if (--Remaining == 0) { if (!concurrent) RemainingCooldown = Cooldown; Phase = RemainingCooldown > 0f ? BallBatchPhase.CoolingDown : BallBatchPhase.Ready; }
        return true;
    }

    public bool AddExtraBall() { if (Phase != BallBatchPhase.Dropping || Remaining == 0) return false; Remaining++; Total++; return true; }

    public void Advance(float seconds, float rate = 1f)
    {
        if ((Phase != BallBatchPhase.CoolingDown && !(Phase == BallBatchPhase.Dropping && concurrent)) || !Valid(seconds) || seconds < 0f || !Valid(rate)) return;
        RemainingCooldown = Math.Max(0f, RemainingCooldown - seconds * Math.Max(0f, rate));
        if (RemainingCooldown == 0f && Phase != BallBatchPhase.Dropping) Phase = BallBatchPhase.Ready;
    }
}

/// <summary>Gestiona las 4 tandas manuales (con división A/B y efectos), la 5ª tanda automática y duplicados.</summary>
public class BallSpawner : MonoBehaviour
{
    public const int MaxBatches = 4, AutoBatchIndex = 4;
    private const int TotalSlots = MaxBatches + 1, MaxCloneDepth = 4;

    [SerializeField] private GaltonBoard board;
    [SerializeField] private SkillTreeController skillTree;
    [SerializeField] private BallDefinition[] batchBalls = new BallDefinition[MaxBatches], secondaryBatchBalls = new BallDefinition[MaxBatches];

    private sealed class Result { public int slot, edges, landed; public double reward; public bool manual; }
    private readonly BallBatchState[] states = new BallBatchState[TotalSlots];
    private readonly Dictionary<int, Result> results = new Dictionary<int, Result>();
    private readonly BatchEffectDefinition[] batchEffects = new BatchEffectDefinition[MaxBatches];
    private readonly float[] effectPityTime = new float[MaxBatches], effectTimeLeft = new float[MaxBatches];

    private GameManager economy;
    private int pendingBalls, nextBatch;
    private BallDefinition[] availableBalls;
    private WaitForSeconds cachedSpawnWait;
    private float cachedSpawnInterval = -1f;
    private bool autoEnabled = true, gamblerEnabled = true;

    public bool AutoBatchEnabled => autoEnabled;
    public bool GamblerBallEnabled => gamblerEnabled;
    public static bool IsGamblerBall(BallDefinition b) => b?.CustomBehavior != null && b.CustomBehavior.specialKind == BallSpecialKind.Gambler;
    public bool HasGamblerBallUnlocked() { if (economy == null) return false; foreach (BallDefinition b in Balls) if (IsGamblerBall(b) && economy.IsBallUnlocked(b)) return true; return false; }
    public bool IsFirstArrival(int id) => results.TryGetValue(id, out Result r) && r.landed == 0;
    public event Action ConfigurationChanged;
    public event Action<double> BatchCompleted;
    public event Action<int> BallLanded;

    public IReadOnlyList<BallDefinition> Balls
    {
        get
        {
            if (availableBalls == null)
            {
                var all = new List<BallDefinition>(skillTree.Balls);
                foreach (var extra in Resources.LoadAll<BallDefinition>("ExtraBalls")) if (!all.Contains(extra)) all.Add(extra);
                availableBalls = all.ToArray();
            }
            return availableBalls;
        }
    }

    private void Awake()
    {
        if (batchBalls == null || batchBalls.Length != MaxBatches) Array.Resize(ref batchBalls, MaxBatches);
        if (secondaryBatchBalls == null || secondaryBatchBalls.Length != MaxBatches) Array.Resize(ref secondaryBatchBalls, MaxBatches);
        for (int i = 0; i < TotalSlots; i++) states[i] = new BallBatchState();
    }

    private void Start()
    {
        economy = GameManager.Instance;
        if (economy == null || board == null || skillTree == null) { enabled = false; return; }
        BallDefinition basic = FindBasicBall();
        for (int i = 0; i < MaxBatches; i++)
        {
            if (batchBalls[i] == null || !economy.IsBallUnlocked(batchBalls[i])) batchBalls[i] = basic;
            if (secondaryBatchBalls[i] == null || !economy.IsBallUnlocked(secondaryBatchBalls[i])) secondaryBatchBalls[i] = basic;
        }
        ConfigurationChanged?.Invoke();
    }

    private BallDefinition FindBasicBall() { foreach (BallDefinition t in Balls) if (t != null && t.StartsUnlocked) return t; return null; }

    public bool IsBatchUnlocked(int i) => economy != null && (i == AutoBatchIndex ? economy.AutoBatchUnlocked : i >= 0 && i < MaxBatches && i < economy.UnlockedBatches);
    public bool IsBatchSplit(int i) => economy != null && i >= 0 && i < MaxBatches && IsBatchUnlocked(i) && i < economy.SplitBatches;
    public BallDefinition GetBall(int i) => i == AutoBatchIndex ? FindBasicBall() : (i >= 0 && i < MaxBatches ? batchBalls[i] : null);
    public BallDefinition GetSecondaryBall(int i) => i >= 0 && i < MaxBatches ? (secondaryBatchBalls[i] ?? batchBalls[i]) : null;
    public BallDefinition GetBall(int i, int subSlot) => subSlot == 1 && IsBatchSplit(i) ? GetSecondaryBall(i) : GetBall(i);
    public BallBatchState GetState(int i) => i >= 0 && i < TotalSlots ? states[i] : null;
    public int GetBatchBallCount(int i) => economy == null ? 0 : i == AutoBatchIndex ? economy.GetAutoBatchCount() : GetBall(i) is BallDefinition a ? economy.GetBallCount(a) + (IsBatchSplit(i) && GetSecondaryBall(i) is BallDefinition b ? economy.GetBallCount(b) : 0) : 0;
    public float GetBatchCooldown(int i) => economy == null ? 0f : i == AutoBatchIndex ? economy.GetAutoBatchCooldown() : GetBall(i) is BallDefinition a ? economy.GetCooldown(a) + (IsBatchSplit(i) && GetSecondaryBall(i) is BallDefinition b ? economy.GetCooldown(b) : 0f) : 0f;
    public void ToggleAutoBatch() { if (economy != null && economy.AutoBatchUnlocked) { autoEnabled = !autoEnabled; ConfigurationChanged?.Invoke(); } }
    public void ToggleGamblerBall() { if (!HasGamblerBallUnlocked()) return; gamblerEnabled = !gamblerEnabled; ConfigurationChanged?.Invoke(); }

    public bool AssignBall(int index, BallDefinition type, int subSlot = 0)
    {
        if (index < 0 || index >= MaxBatches || !IsBatchUnlocked(index) || type == null || type.RandomOnly || !economy.IsBallUnlocked(type) || states[index].Phase != BallBatchPhase.Ready || (subSlot == 1 && !IsBatchSplit(index))) return false;
        bool known = false; foreach (BallDefinition e in Balls) if (e == type) { known = true; break; }
        if (!known) return false;
        if (subSlot == 1) secondaryBatchBalls[index] = type; else batchBalls[index] = type;
        ConfigurationChanged?.Invoke(); return true;
    }

    public bool CanLaunch(int index)
    {
        BallDefinition a = GetBall(index);
        if (Time.timeScale <= 0 || !isActiveAndEnabled || economy == null || board == null || !board.enabled || !IsBatchUnlocked(index) || a?.Prefab == null || !economy.IsBallUnlocked(a) || states[index].Phase != BallBatchPhase.Ready) return false;
        if (IsBatchSplit(index) && (GetSecondaryBall(index)?.Prefab == null || !economy.IsBallUnlocked(GetSecondaryBall(index)))) return false;
        int totalCount = GetBatchBallCount(index);
        return totalCount > 0 && pendingBalls + totalCount <= economy.Settings.maxActiveBalls && (board.RequestedRows == board.Rows || pendingBalls == 0);
    }

    public bool TryLaunch(int index, bool manual = true)
    {
        if (!CanLaunch(index)) return false;
        if (pendingBalls == 0) board.ApplyPendingExpansion();
        BallBatchState state = states[index];
        if (!state.TryBegin(GetBatchBallCount(index), GetBatchCooldown(index), economy.Settings.rechargeDuringFlight)) return false;

        int id = ++nextBatch; bool isAuto = index == AutoBatchIndex, split = !isAuto && IsBatchSplit(index);
        results.Add(id, new Result { slot = index, manual = !isAuto && manual });
        pendingBalls += state.Total;
        BallDefinition a = GetBall(index), b = split ? GetSecondaryBall(index) : null;
        StartCoroutine(SpawnBatch(a, isAuto ? state.Total : economy.GetBallCount(a), b, split && b != null ? economy.GetBallCount(b) : 0, id, index));
        SoundManager.PlayBatchLaunch(isAuto || !manual); return true;
    }

    private IEnumerator SpawnBatch(BallDefinition a, int cntA, BallDefinition b, int cntB, int id, int slot)
    {
        int total = cntA + cntB, sA = 0, sB = 0;
        for (int i = 0; i < total; i++)
        {
            bool pickA = cntB == 0 || ((i % 2 == 0 && sA < cntA) || sB >= cntB);
            SpawnBallInstance(pickA ? a : b, id, slot); if (pickA) sA++; else sB++;
            if (i + 1 < total)
            {
                float interval = economy.Settings.spawnInterval;
                if (cachedSpawnWait == null || !Mathf.Approximately(cachedSpawnInterval, interval)) cachedSpawnWait = new WaitForSeconds(cachedSpawnInterval = interval);
                yield return cachedSpawnWait;
            }
        }
    }

    private void SpawnBallInstance(BallDefinition type, int id, int slot)
    {
        bool auto = slot == AutoBatchIndex; BallDefinition appearance = type;
        if (!auto) { float surprise = UnityEngine.Random.value, cum = 0f; foreach (BallDefinition c in Balls) if (c.RandomOnly && (gamblerEnabled || !IsGamblerBall(c)) && economy.IsBallUnlocked(c) && (cum += economy.BoostChance(c.CustomBehavior.appearanceChance, type)) > surprise) { appearance = c; break; } }
        float size = appearance.CustomBehavior != null ? appearance.CustomBehavior.sizeFactor : 1f;
        double ballVal = auto ? economy.GetAutoBatchValue() : (appearance != type ? Math.Max(economy.GetBallValue(type), economy.GetBallValue(appearance)) : economy.GetBallValue(type));
        float ballSpd = auto ? economy.GetAutoBatchSpeed() : (appearance != type ? Mathf.Max(economy.GetBallSpeed(type), economy.GetBallSpeed(appearance)) : economy.GetBallSpeed(type));
        BallController ball = Instantiate(appearance.Prefab, board.GetSpawnPosition(Mathf.Max(1f, economy.Settings.ballScale * size * 2f)), Quaternion.identity);
        ball.Stats?.SetDefinitions(type, appearance);
        ball.Setup(board, this, ballVal, ballSpd, economy.GetPinBonus(type), economy.GetSlotBonus(type), appearance, auto ? economy.GetAutoBatchRewardFactor() : economy.GetRewardFactor(type), id, slot);
    }

    public void RecordResult(int id, int column, double reward)
    {
        if (results.TryGetValue(id, out Result r)) { r.landed++; r.reward += reward; if (column == 0 || column == board.Rows) r.edges++; }
        board?.NotifySlotLand(column); BallLanded?.Invoke(column);
    }

    public void BallFinished(int id)
    {
        if (!results.TryGetValue(id, out Result r) || !states[r.slot].CompleteBall()) return;
        pendingBalls = Mathf.Max(0, pendingBalls - 1);
        if (states[r.slot].Remaining == 0) { results.Remove(id); board.EndBatch(id); economy.ReportBatch(r.reward); economy.Progression.NotifyBatch(r.reward, r.landed, r.edges, r.manual); BatchCompleted?.Invoke(r.reward); }
        if (pendingBalls == 0) board.ApplyPendingExpansion();
    }

    public BatchEffectDefinition GetBatchEffect(int index) => index >= 0 && index < MaxBatches ? batchEffects[index] : null;
    public bool IsEffectActive(int slot) => slot >= 0 && slot < MaxBatches && ActiveEffect(slot) != null && effectTimeLeft[slot] > 0f;
    public float GetEffectTimeLeft(int slot) => slot >= 0 && slot < MaxBatches ? Mathf.Max(0f, effectTimeLeft[slot]) : 0f;
    private BatchEffectDefinition ActiveEffect(int slot) => GetBatchEffect(slot) is BatchEffectDefinition ef && economy != null && economy.IsBatchEffectUnlocked(ef) ? ef : null;
    private bool IsTimedActive(int slot, BatchEffectType t) => ActiveEffect(slot) is BatchEffectDefinition ef && ef.effectType == t && effectTimeLeft[slot] > 0f;

    public List<BatchEffectDefinition> GetAvailableEffects()
    {
        var list = new List<BatchEffectDefinition>();
        if ((economy != null ? economy.Settings : BouncyBallySettings.Current)?.batchEffects is BatchEffectDefinition[] arr && economy != null)
            foreach (var ef in arr) if (ef != null && economy.IsBatchEffectUnlocked(ef) && !list.Contains(ef)) list.Add(ef);
        return list;
    }

    public bool AssignBatchEffect(int index, BatchEffectDefinition effect)
    {
        if (index < 0 || index >= MaxBatches || !IsBatchUnlocked(index) || states[index].Phase != BallBatchPhase.Ready || (effect != null && !economy.IsBatchEffectUnlocked(effect))) return false;
        batchEffects[index] = effect; effectPityTime[index] = effectTimeLeft[index] = 0f; ConfigurationChanged?.Invoke(); return true;
    }

    public float GetEffectChance(int slot) => ActiveEffect(slot) is BatchEffectDefinition ef ? Mathf.Min(ef.maxEffectiveChance, economy.BoostChance(ef.baseChance + economy.GetEffectChanceBonus(ef) + ef.pityGainPerSecond * effectPityTime[slot], GetBall(slot))) : 0f;
    public float GetSpeedMultiplier(int slot) => IsTimedActive(slot, BatchEffectType.Overclock) ? Mathf.Max(1f, batchEffects[slot].overclockSpeedMultiplier + economy.GetEffectPowerLevel(batchEffects[slot]) * 0.2f) : 1f;
    public float GetRechargeMultiplier(int slot) => IsTimedActive(slot, BatchEffectType.Overclock) ? Mathf.Max(1f, batchEffects[slot].overclockRechargeMultiplier + economy.GetEffectPowerLevel(batchEffects[slot]) * 0.35f) : 1f;
    public int GetRageBounces(int slot) => IsTimedActive(slot, BatchEffectType.BouncyRage) ? Mathf.Clamp(1 + batchEffects[slot].extraBounces + economy.GetEffectPowerLevel(batchEffects[slot]), 1, 8) : 1;
    public float GetRageTriggerBoost(int slot) => IsTimedActive(slot, BatchEffectType.BouncyRage) ? Mathf.Max(1f, batchEffects[slot].extraBounceTriggerBoost) : 1f;

    public void NotifyPinHit(BallController ball, int batchSlot, int batchId, int row, int column, bool right, float chanceMult = 1f)
    {
        if (ball == null || economy == null) return;
        BallBase stats = ball.Stats; bool firstTouch = stats == null || !stats.HasTouchedPin; stats?.MarkPinTouched();
        BatchEffectDefinition effect = ActiveEffect(batchSlot); if (effect == null) return;
        float chance = Mathf.Clamp01(GetEffectChance(batchSlot) * Mathf.Max(1f, chanceMult));
        if (chance <= 0f || UnityEngine.Random.value >= chance) return;
        if (effect.effectType == BatchEffectType.Dupliball)
        {
            if ((stats?.Appearance != null && stats.Appearance.RandomOnly) || (stats?.Definition != null && stats.Definition.RandomOnly)) return;
            if ((stats?.Behavior?.CanMultiDuplicate == true || (firstTouch && ball.CloneDepth == 0)) && TrySpawnDuplicate(ball, effect, batchSlot, batchId, row, column, right))
                SoundManager.PlayEffectTrigger((int)BatchEffectType.Dupliball);
        }
        else { bool wasActive = effectTimeLeft[batchSlot] > 0f; effectTimeLeft[batchSlot] = Mathf.Max(effectTimeLeft[batchSlot], effect.duration); effectPityTime[batchSlot] = 0f; if (!wasActive) SoundManager.PlayEffectTrigger((int)effect.effectType); }
    }

    public bool TrySpawnMirrorDuplicate(BallController source, int slot, int batchId, int row, int column, bool right) => TrySpawnDuplicate(source, null, slot, batchId, row, column, right);

    private bool TrySpawnDuplicate(BallController source, BatchEffectDefinition effect, int slot, int batchId, int row, int column, bool right)
    {
        if (source == null || economy == null || slot < 0 || slot >= TotalSlots || pendingBalls >= economy.Settings.maxActiveBalls || source.CloneDepth >= MaxCloneDepth) return false;
        BallDefinition type = source.Type; BallBase stats = source.Stats;
        if (type?.Prefab == null || stats == null || !results.ContainsKey(batchId)) return false;
        bool multiDup = stats.Behavior != null && stats.Behavior.CanMultiDuplicate;
        if ((!multiDup && stats.HasDuplicated) || !states[slot].AddExtraBall()) return false;
        pendingBalls++;
        float gain = multiDup ? 1f : (effect != null ? Mathf.Min(1f, effect.duplicateGainFactor + economy.GetEffectPowerLevel(effect) * 0.15f) : 0.75f);
        BallController clone = Instantiate(type.Prefab, source.transform.position, Quaternion.identity);
        BallBase cs = clone.GetComponent<BallBase>();
        cs?.SetDefinitions(stats.Definition ?? type, stats.Appearance ?? type);
        clone.Setup(board, this, stats.BaseValue, source.BaseSpeed, source.PinBonus, source.SlotBonus, type, source.PayoutFactor, batchId, slot, row, column, true, !right, source.CloneDepth + 1);
        if (cs != null) { cs.SetupDuplicate(stats.MultiplierBonus, gain, effect != null ? effect.duplicateAlpha : 0.75f); cs.MarkPinTouched(); if (!multiDup) cs.MarkDuplicated(); }
        if (!multiDup) stats.MarkDuplicated();
        return true;
    }

    public void CancelAllActiveBalls()
    {
        StopAllCoroutines();
        for (int i = BallController.ActiveControllers.Count - 1; i >= 0; i--) if (BallController.ActiveControllers[i] is BallController c && c.gameObject.scene == gameObject.scene) c.CancelForReset();
        results.Clear(); pendingBalls = 0;
    }

    public void ResetForPrestige(bool keepPreferences = true) => ResetSlotsState(null, null, true, keepPreferences ? gamblerEnabled : true);

    public void ExportSaveState(GameSaveData data)
    {
        if (data == null) return;
        data.batchBalls = Array.ConvertAll(batchBalls, b => b != null ? b.name : string.Empty);
        data.secondaryBatchBalls = Array.ConvertAll(secondaryBatchBalls, b => b != null ? b.name : string.Empty);
        data.batchEffects = Array.ConvertAll(batchEffects, e => e != null ? e.id : string.Empty);
        data.autoEnabled = autoEnabled;
        data.gamblerBallDisabled = !gamblerEnabled;
    }

    public void ImportSaveState(GameSaveData data, BouncyBallySettings settings)
    {
        if (data == null) return; if (economy == null) economy = GameManager.Instance;
        ResetSlotsState(data, settings ?? economy?.Settings ?? BouncyBallySettings.Current, data.autoEnabled, !data.gamblerBallDisabled);
    }

    private void ResetSlotsState(GameSaveData data, BouncyBallySettings cfg, bool autoOn, bool gamblerOn)
    {
        CancelAllActiveBalls(); BallDefinition basic = FindBasicBall();
        for (int i = 0; i < TotalSlots; i++) states[i] = new BallBatchState();
        for (int i = 0; i < MaxBatches; i++)
        {
            BallDefinition r1 = economy != null && data?.batchBalls != null && i < data.batchBalls.Length ? economy.ResolveBall(data.batchBalls[i]) : null;
            BallDefinition r2 = economy != null && data?.secondaryBatchBalls != null && i < data.secondaryBatchBalls.Length ? economy.ResolveBall(data.secondaryBatchBalls[i]) : null;
            batchBalls[i] = r1 != null && !r1.RandomOnly && economy.IsBallUnlocked(r1) ? r1 : basic;
            secondaryBatchBalls[i] = r2 != null && !r2.RandomOnly && economy.IsBallUnlocked(r2) ? r2 : basic;
            BatchEffectDefinition refx = economy != null && data?.batchEffects != null && i < data.batchEffects.Length ? economy.ResolveEffect(data.batchEffects[i], cfg) : null;
            batchEffects[i] = refx != null && economy.IsBatchEffectUnlocked(refx) ? refx : null;
            effectPityTime[i] = effectTimeLeft[i] = 0f;
        }
        autoEnabled = autoOn; gamblerEnabled = gamblerOn; ConfigurationChanged?.Invoke();
    }

    private void Update()
    {
        if (economy == null || skillTree == null || states == null || states[0] == null) return;
        float dt = Time.deltaTime;
        for (int i = 0; i < MaxBatches; i++)
        {
            if (ActiveEffect(i) is BatchEffectDefinition ef && ef.IsTimed) { if (effectTimeLeft[i] > 0f) effectTimeLeft[i] = Mathf.Max(0f, effectTimeLeft[i] - dt); else if (ef.pityGainPerSecond > 0f && IsBatchUnlocked(i)) effectPityTime[i] += dt; }
            states[i].Advance(dt, GetRechargeMultiplier(i));
            if (IsTimedActive(i, BatchEffectType.Overclock)) TryLaunch(i, false);
        }
        states[AutoBatchIndex].Advance(dt);
        if (economy.AutoBatchUnlocked && autoEnabled) TryLaunch(AutoBatchIndex, false);
    }
}
