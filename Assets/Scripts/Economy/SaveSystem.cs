using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable] public class BallUpgradesSaveData { public string ballKey; public double value, pin, slot, reward = 1d; public int count; public float speed, cooldown, luck; }
[Serializable] public class FloatEntrySaveData { public string key; public float value; }
[Serializable] public class IntEntrySaveData { public string key; public int value; }
[Serializable] public class PinSaveData { public int row, col, level, tuningStep, tuningPurchases; public string modifierId; }

[Serializable]
public class GameSaveData
{
    public int version = 1;
    public string savedAt = "";
    public double money, runEarned, lastBatch, autoBatchValue, autoBatchMultiplier = 1d, progEarned, progBestBatch;
    public BallUpgradesSaveData globalUpgrades = new BallUpgradesSaveData();
    public List<BallUpgradesSaveData> ballUpgrades = new List<BallUpgradesSaveData>();
    public List<string> unlockedBalls = new List<string>(), unlockedEffects = new List<string>(), ownedModifiers = new List<string>();
    public List<string> claimedGoals = new List<string>(), usedModules = new List<string>(), claimedRewards = new List<string>();
    public int unlockedBatches = 1, splitBatches, autoBatchCount, runSkillLevelsPurchased, prestigeCount, prestigeShards, totalPrestigeShardsEarned;
    public int constructorPlans, boardRows, slotUpgradeLevel, tickets, progCompletedBatches, progManualBatches, progArrivals, progEdgeArrivals;
    public bool autoBatchUnlocked, pinTweakerUnlocked, workshopUnlocked, autoEnabled = true, gamblerBallDisabled;
    public float autoBatchSpeed, autoBatchCooldown;
    public int[] prestigeUpgradeLevels = new int[4];
    public string[] batchBalls = new string[4], secondaryBatchBalls = new string[4], batchEffects = new string[4];
    public List<FloatEntrySaveData> effectChanceBonuses = new List<FloatEntrySaveData>();
    public List<IntEntrySaveData> effectPowerLevels = new List<IntEntrySaveData>(), skillLevels = new List<IntEntrySaveData>(), moduleLevels = new List<IntEntrySaveData>();
    public List<PinSaveData> pins = new List<PinSaveData>();
}

/// <summary>Sistema de guardado JSON en disco con autoguardado periódico y por cambios (debounce).</summary>
public sealed class SaveSystem : MonoBehaviour
{
    private const float AutosaveInterval = 30f, DebounceInterval = 3f;
    public static SaveSystem Instance { get; private set; }
    public static string SaveFilePath => Path.Combine(Application.persistentDataPath, "bouncybally_save.json");
    public static bool HasSaveFile => File.Exists(SaveFilePath);
    public string LastSavedLabel { get; private set; } = "Not saved yet";
    public event Action SaveStateChanged;

    private GameManager game;
    private GaltonBoard board;
    private BallSpawner spawner;
    private SkillTreeController tree;
    private bool initialized, subscribed, isLoading, dirty;
    private float autosaveTimer = AutosaveInterval, debounceTimer;

    private void Awake() { if (Instance != null && Instance != this) { Destroy(this); return; } Instance = this; }

    public void Initialize(GameManager gm, GaltonBoard gb, BallSpawner sp, SkillTreeController st)
    {
        SetSubscriptions(false); game = gm; board = gb != null ? gb : game?.Board; spawner = sp; tree = st;
        SetSubscriptions(true); initialized = game != null; ResetTimers();
    }

    private void Update()
    {
        if (!initialized || isLoading || game == null) return;
        float dt = Time.unscaledDeltaTime; autosaveTimer -= dt; if (dirty) debounceTimer -= dt;
        if (autosaveTimer <= 0f || (dirty && debounceTimer <= 0f)) SaveNow(true);
    }

    private void OnApplicationPause(bool paused) { if (paused && initialized && !isLoading) SaveNow(true); }
    private void OnApplicationQuit() { if (initialized && !isLoading) SaveNow(true); }

    public bool SaveNow(bool isAutosave = false)
    {
        if (game == null || isLoading) return false;
        var data = new GameSaveData { constructorPlans = BallPlans.Count, savedAt = DateTime.Now.ToString("HH:mm:ss") };
        game.ExportSaveState(data); game.Inventory?.ExportSaveState(data); board?.ExportSaveState(data);
        tree?.ExportSaveState(data); spawner?.ExportSaveState(data); game.Progression?.ExportSaveState(data); game.Collection?.ExportSaveState(data);

        string path = SaveFilePath, temp = path + ".tmp";
        try { Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(temp, JsonUtility.ToJson(data, true)); if (File.Exists(path)) File.Delete(path); File.Move(temp, path); }
        catch (Exception ex) { Debug.LogWarning("SaveSystem: Failed to save game: " + ex.Message); return false; }
        ResetTimers(); LastSavedLabel = (isAutosave ? "Autosaved " : "Saved ") + data.savedAt; SaveStateChanged?.Invoke(); return true;
    }

    public bool TryLoad()
    {
        if (game == null || !HasSaveFile) return false;
        GameSaveData data;
        try { string json = File.ReadAllText(SaveFilePath); data = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<GameSaveData>(json); if (data == null) return false; }
        catch (Exception ex) { Debug.LogWarning("SaveSystem: Failed to load save file: " + ex.Message); return false; }

        isLoading = true;
        try
        {
            BouncyBallySettings cfg = game.Settings != null ? game.Settings : BouncyBallySettings.Current;
            game.ImportSaveState(data); BallPlans.SetCount(data.constructorPlans);
            game.Inventory?.ImportSaveState(data, cfg); board?.ImportSaveState(data, game.Inventory, cfg);
            tree?.ImportSaveState(data); spawner?.ImportSaveState(data, cfg); game.Progression?.ImportSaveState(data); game.Collection?.ImportSaveState(data);
        }
        finally { isLoading = false; }
        ResetTimers(); LastSavedLabel = string.IsNullOrEmpty(data.savedAt) ? "Loaded save" : $"Loaded ({data.savedAt})"; SaveStateChanged?.Invoke(); return true;
    }

    public void DeleteSaveAndReset()
    {
        isLoading = true;
        try
        {
            try { if (File.Exists(SaveFilePath)) File.Delete(SaveFilePath); if (File.Exists(SaveFilePath + ".tmp")) File.Delete(SaveFilePath + ".tmp"); }
            catch (Exception ex) { Debug.LogWarning("SaveSystem: Failed to delete save file: " + ex.Message); }
            game?.ResetFullSaveState();
        }
        finally { isLoading = false; }
        ResetTimers(); LastSavedLabel = "New game"; SaveStateChanged?.Invoke();
    }

    private void ResetTimers() { dirty = false; debounceTimer = 0f; autosaveTimer = AutosaveInterval; }
    private void OnStateDirty() { if (initialized && !isLoading) { dirty = true; debounceTimer = DebounceInterval; } }

    private void SetSubscriptions(bool bind)
    {
        if (bind == subscribed) return; subscribed = bind;
        if (game != null)
        {
            if (bind) { game.ProgressChanged += OnStateDirty; game.MoneyChanged += OnStateDirty; } else { game.ProgressChanged -= OnStateDirty; game.MoneyChanged -= OnStateDirty; }
            if (game.Inventory != null) { if (bind) game.Inventory.Changed += OnStateDirty; else game.Inventory.Changed -= OnStateDirty; }
            if (game.Progression != null) { if (bind) game.Progression.Changed += OnStateDirty; else game.Progression.Changed -= OnStateDirty; }
            if (game.Collection != null) { if (bind) game.Collection.Changed += OnStateDirty; else game.Collection.Changed -= OnStateDirty; }
        }
        if (board != null) { if (bind) board.Changed += OnStateDirty; else board.Changed -= OnStateDirty; }
        if (spawner != null) { if (bind) spawner.ConfigurationChanged += OnStateDirty; else spawner.ConfigurationChanged -= OnStateDirty; }
        if (bind) BallPlans.Changed += OnStateDirty; else BallPlans.Changed -= OnStateDirty;
    }

    private void OnDestroy() { SetSubscriptions(false); if (Instance == this) Instance = null; }
}
