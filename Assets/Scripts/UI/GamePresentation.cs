using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Coordinador principal de la interfaz: HUD, menús, atajos de teclado, guardado y Prestigio.</summary>
[DefaultExecutionOrder(200)]
public class GamePresentation : MonoBehaviour
{
    public static GamePresentation Instance { get; private set; }

    private static readonly string[] PrestigeNames = { "Midas Resonance", "Chrono Overdrive", "Cosmic Architect", "Starlight Fortune" };
    private static readonly string[] PrestigeDescs = {
        "+35% Ball Value & +25% Head-Start Cash / Lv", "-8% Cooldown, +12% Speed & +12% Auto-Fire / Lv",
        "-8% Skill Cost, +0.15 Pin Bonus & Workshop / Lv", "+12% Luck, +0.75 Slot Bonus & +15% Shards / Lv"
    };
    private static readonly string[] ActiveMilestoneTexts = {
        "Active Milestones: None yet (Ascend once to unlock Spark!)", "Active: Spark (Scaled Head-Start, Workshop)",
        "Active: Spark + Momentum (2 Batches, -15% Skill Cost)", "Active: Momentum + Automation (Auto-Batch, +1 Ball/Batch)",
        "Active: Automation + Catalyst (Bigger Head-Start, +20% Global, +1 Row)", "Active: All Milestones + Singularity (Pin Tweaker, x1.5 Global, -25% Skill Cost)"
    };
    private static readonly string[] NextMilestoneTexts = {
        "Next Milestone (Ascension 1): Scaled Head-Start & Permanent Pin Workshop!", "Next Milestone (Ascension 2): 2 Starting Batches & -15% Skill Cost!",
        "Next Milestone (Ascension 3): Permanent Auto-Batch & +1 Ball/Batch!", "Next Milestone (Ascension 4): Bigger Head-Start, +1 Board Row & +20% Global!",
        "Next Milestone (Ascension 5): Permanent Pin Tweaker, x1.5 Global & -25% Skill Cost!", "All Milestones Unlocked! Keep ascending for +20% Global & +Cores!"
    };

    [SerializeField] private GameManager game;
    [SerializeField] private BallSpawner spawner;
    [SerializeField] private SkillTreeController tree;
    [SerializeField] private PinWorkshopUI workshop;
    [SerializeField] private ProgressionUI progression;
    [SerializeField] private BatchConfigurationUI batchConfiguration;
    [SerializeField] private GameObject menu, settings;
    [SerializeField] private OptionsUI optionsUI;
    [SerializeField] private RectTransform batchContent;
    [SerializeField] private BallBatchCard[] cards;
    [SerializeField] private Button pinButton, skillsButton, settingsButton, playButton, menuSettingsButton, quitButton;
    [SerializeField] private Button goalsButton, landingsButton, optionsButton, backSettingsButton, mainMenuButton, prestigeButton;
    [SerializeField] private TMP_Text gameTitle, optionsLabel, playLabel;
    [Header("HUD & Windows")]
    [SerializeField] private Button hudGoalsButton, hudLandingsButton, hudPrestigeNoticeButton;
    [SerializeField] private TMP_Text hudPrestigeNoticeLabel;
    [SerializeField] private GameObject prestigeWindow;
    [SerializeField] private TMP_Text prestigeSummaryText, prestigeAscendLabel;
    [SerializeField] private Button prestigeAscendButton, prestigeCloseButton;
    [SerializeField] private Button[] prestigeUpgradeButtons;
    [SerializeField] private TMP_Text[] prestigeUpgradeTitles, prestigeUpgradeButtonLabels;
    [SerializeField] private SaveSystem saveSystem;
    [SerializeField] private Button saveGameButton, resetSaveButton;
    [SerializeField] private TMP_Text saveGameLabel, resetSaveLabel, saveStatusText;

    private bool initialized, played, settingsFromMenu, returnToWorkshop, returnToHud, hasPrestigeBtnColor, prestigeFromHud, notifiedCanPrestige;
    private Color prestigeBtnBaseColor = Color.white;
    private float prestigeCardTimer = -1f, prestigeSurgeTimer = -1f, hudPrestigePopTimer = -1f, moneyPunchTimer = -1f, saveFlashTimer = -1f, resetConfirmTimer = -1f;
    private int lastNotifiedPendingShards = -1;
    private double lastMoneyObserved;

    private void Awake() => Instance = this;

    private void Start()
    {
        tree.Initialize(); workshop.Initialize(); progression.Initialize(); batchConfiguration.Initialize();
        if (optionsUI != null) { optionsUI.Initialize(); optionsUI.BackRequested += CloseOptions; }
        foreach (BallBatchCard card in cards) card.Initialize();

        prestigeButton?.onClick.AddListener(OpenPrestigeFromSettings);
        hudPrestigeNoticeButton?.onClick.AddListener(OpenPrestigeFromHud);
        if (prestigeButton?.image != null) { prestigeBtnBaseColor = prestigeButton.image.color; hasPrestigeBtnColor = true; }
        prestigeCloseButton?.onClick.AddListener(ClosePrestige); prestigeAscendButton?.onClick.AddListener(DoPrestige);
        if (prestigeUpgradeButtons != null) for (int i = 0; i < prestigeUpgradeButtons.Length; i++) { int idx = i; prestigeUpgradeButtons[i]?.onClick.AddListener(() => BuyPrestigeUpgrade(idx)); }
        if (prestigeWindow != null) prestigeWindow.SetActive(false);

        skillsButton?.onClick.AddListener(OpenSkills); pinButton?.onClick.AddListener(OpenWorkshop);
        settingsButton?.onClick.AddListener(() => OpenSettings(false)); playButton?.onClick.AddListener(Play);
        menuSettingsButton?.onClick.AddListener(() => OpenSettings(true)); quitButton?.onClick.AddListener(QuitGame);
        goalsButton?.onClick.AddListener(() => { returnToHud = false; progression.OpenGoals(); });
        landingsButton?.onClick.AddListener(() => { returnToHud = false; progression.OpenStats(); });
        hudGoalsButton?.onClick.AddListener(() => { if (CanOpenQuickHud()) { returnToHud = true; progression.OpenGoals(); } });
        hudLandingsButton?.onClick.AddListener(() => { if (CanOpenQuickHud()) { returnToHud = true; progression.OpenStats(); } });
        optionsButton?.onClick.AddListener(OpenOptions); backSettingsButton?.onClick.AddListener(CloseSettings); mainMenuButton?.onClick.AddListener(ShowMainMenu);
        saveGameButton?.onClick.AddListener(OnSaveGameClicked); resetSaveButton?.onClick.AddListener(OnResetSaveClicked);

        lastMoneyObserved = game != null ? game.Money : 0d;
        game.ProgressChanged += Refresh; game.MoneyChanged += OnMoneyChanged; spawner.BatchCompleted += BatchCompleted;
        initialized = true;

        bool hasGoals = game.Settings.challenges != null && game.Settings.challenges.Length > 0;
        goalsButton.gameObject.SetActive(hasGoals); if (hudGoalsButton != null) hudGoalsButton.gameObject.SetActive(hasGoals);
        if (gameTitle != null && !string.IsNullOrEmpty(game.Settings.gameTitle)) gameTitle.text = game.Settings.gameTitle;
        if (saveSystem != null) { saveSystem.Initialize(game, game?.Board, spawner, tree); saveSystem.SaveStateChanged += UpdateSaveStatusUI; if (saveSystem.TryLoad()) RefreshAllAfterLoad(); }
        notifiedCanPrestige = game != null && game.CanPrestige;
        Refresh(); ShowMainMenu(); UpdateSaveStatusUI();
    }

    private bool CanOpenQuickHud() => initialized && !menu.activeSelf && !settings.activeSelf && (optionsUI == null || !optionsUI.IsOpen);
    public bool SelectPin(Pin pin) => initialized && workshop.Select(pin);
    public void RequestLaunch(int batchIndex) { if (initialized) spawner.TryLaunch(batchIndex); }
    private void OpenWorkshop() { CloseWindows(); workshop.Open(); }
    private void OpenSkills() { if (!menu.activeSelf && !settings.activeSelf && !progression.IsOpen && (prestigeWindow == null || !prestigeWindow.activeSelf) && (optionsUI == null || !optionsUI.IsOpen)) { CloseWindows(); tree.Open(); } }
    public void OpenBatchConfiguration(GameObject root) { if (CanOpenQuickHud()) { CloseWindows(); root.SetActive(true); root.transform.SetAsLastSibling(); } }
    public void OpenGacha() { if (initialized && game.WorkshopUnlocked) { returnToWorkshop = true; returnToHud = false; progression.OpenGacha(); } }

    public void ShowDataWindow(GameObject root)
    {
        if (!initialized || root == null) return;
        bool fromWs = returnToWorkshop, fromHud = returnToHud; CloseWindows();
        returnToWorkshop = fromWs; returnToHud = fromHud; settings.SetActive(false); root.SetActive(true); root.transform.SetAsLastSibling(); Time.timeScale = 0;
    }

    public void CloseDataWindow()
    {
        if (!initialized) return; progression.CloseAll();
        if (returnToWorkshop) { returnToWorkshop = returnToHud = false; Time.timeScale = 1; workshop.Open(); }
        else if (returnToHud) { returnToHud = false; Time.timeScale = 1; } else OpenSettings(settingsFromMenu);
    }

    public void OpenSettings(bool fromMenu)
    {
        if (!initialized) return; returnToWorkshop = returnToHud = false; settingsFromMenu = fromMenu; resetConfirmTimer = -1f;
        if (resetSaveLabel != null) resetSaveLabel.text = "Reset Save";
        CloseWindows(); settings.SetActive(true); settings.transform.SetAsLastSibling(); UpdateSaveStatusUI(); Time.timeScale = 0;
    }

    private void CloseSettings() { settings.SetActive(false); if (!settingsFromMenu) Time.timeScale = 1; }
    private void OpenOptions() { if (initialized && optionsUI != null) { CloseWindows(); settings.SetActive(false); optionsUI.Open(); Time.timeScale = 0; } }
    public void CloseOptions() { optionsUI?.Close(); OpenSettings(settingsFromMenu); }
    public void ShowMainMenu() { if (initialized) { CloseWindows(); settings.SetActive(false); menu.SetActive(true); menu.transform.SetAsLastSibling(); UpdatePlayButtonLabel(); Time.timeScale = 0; } }
    private void Play() { played = true; menu.SetActive(false); settings.SetActive(false); Time.timeScale = 1; }
    private void CloseWindows() { batchConfiguration.Close(); tree.Close(); workshop.Close(); progression.CloseAll(); if (prestigeWindow != null) prestigeWindow.SetActive(false); optionsUI?.Close(); }

    private void QuitGame()
    {
        saveSystem?.SaveNow(true);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Refresh()
    {
        if (!initialized) return;
        pinButton.gameObject.SetActive(game.WorkshopUnlocked);
        if (hudGoalsButton != null) hudGoalsButton.gameObject.SetActive(game.Settings.challenges != null && game.Settings.challenges.Length > 0);
        foreach (BallBatchCard card in cards) card?.SetVisible(spawner.IsBatchUnlocked(card.BatchIndex));
        RefreshPrestige();
        RefreshPrestigeNotice(false);
    }

    // ---- Prestigio ----
    private void OpenPrestigeFromSettings() => OpenPrestige(false);
    private void OpenPrestigeFromHud() { if (CanOpenQuickHud()) OpenPrestige(true); }

    private void OpenPrestige(bool fromHud)
    {
        if (!initialized || prestigeWindow == null) return;
        prestigeFromHud = fromHud;
        if (game != null && game.CanPrestige) notifiedCanPrestige = true;
        CloseWindows(); settings.SetActive(false); prestigeWindow.SetActive(true); prestigeWindow.transform.SetAsLastSibling(); Time.timeScale = 0;
        prestigeCardTimer = GaltonEffects.ReducedMotion ? -1f : 0f;
        if (prestigeCardTimer >= 0f && prestigeUpgradeButtons != null) foreach (var b in prestigeUpgradeButtons) if (b != null) b.transform.localScale = new Vector3(0.86f, 0.86f, 1f);
        RefreshPrestige();
    }

    private void ClosePrestige()
    {
        prestigeCardTimer = prestigeSurgeTimer = -1f;
        if (prestigeWindow != null) prestigeWindow.SetActive(false);
        if (prestigeFromHud) { prestigeFromHud = false; Time.timeScale = 1; } else OpenSettings(settingsFromMenu);
    }
    private void BuyPrestigeUpgrade(int index) { if (initialized && game != null && game.TryBuyPrestigeUpgrade(index)) { RefreshPrestige(); Refresh(); } }

    private void DoPrestige()
    {
        if (!initialized || game == null || !game.TryPrestige()) return;
        SoundManager.PlayPrestige(); game.Board?.Effects?.TriggerPostPulse(0.95f);
        game.Board?.Effects?.PlayCelebration(game.Board.GetSpawnPosition(), GaltonTheme.Gold, 1f, 0.95f);
        lastMoneyObserved = game.Money; if (!GaltonEffects.ReducedMotion) prestigeSurgeTimer = 0f;
        workshop?.Close(); workshop?.Refresh(); progression?.BoardChanged(); RefreshPrestige(); Refresh();
    }

    private void RefreshPrestige()
    {
        if (!initialized || prestigeWindow == null || !prestigeWindow.activeSelf || game == null) return;
        static string ReqTag(bool ok, string text) => ok ? $"<color=#4ADE80>[OK] {text}</color>" : $"<color=#FBBF24>{text}</color>";
        int c = game.PrestigeCount, pending = game.PendingPrestigeShards, cores = game.PendingPrestigeCores;
        string mult = $"x{game.PrestigeMultiplier:0.##}{(game.CanPrestige ? $" -> x{game.GetProjectedPrestigeMultiplier(pending):0.##}" : "")} Global";
        string costScale = $"x{game.PrestigeCostMultiplier:0.##}{(game.CanPrestige ? $" -> x{game.GetProjectedPrestigeCostMultiplier(pending):0.##}" : "")} Costs";
        string thrText = GaltonNumbers.Format(game.PrestigeRunThreshold), earnedText = GaltonNumbers.Format(game.RunEarned);
        string reqMoney = $"${earnedText}/${thrText}", reqSkills = $"Skills {game.RunSkillLevelsPurchased}/{game.PrestigeMinSkillLevels}";
        string reqBalls = $"Balls {game.UnlockedBallCount}/{game.PrestigeMinUnlockedBalls}", reqRows = $"Rows {game.CurrentBoardRows}/{game.PrestigeMinBoardRows}";
        string rewardLine = game.CanPrestige
            ? $"Shards: {game.PrestigeShards}   |   Pending: +{pending} {(pending == 1 ? "Shard" : "Shards")} (+{cores} Cores)   |   Next Shard: ${GaltonNumbers.Format(game.NextShardThreshold)}"
            : $"Shards: {game.PrestigeShards}   |   Pending: +0 Shards (Meet all 4 Ascension requirements below)";
        prestigeSummaryText.text =
            $"ASCENSION RANK: {GameManager.GetPrestigeRankRoman(c)} - {GameManager.GetPrestigeRankName(c)} ({mult} | {costScale})" +
            $"\n{rewardLine}" +
            $"\nRequirements: {ReqTag(game.MeetsPrestigeMoney, reqMoney)}  |  {ReqTag(game.MeetsPrestigeSkills, reqSkills)}  |  {ReqTag(game.MeetsPrestigeBalls, reqBalls)}  |  {ReqTag(game.MeetsPrestigeRows, reqRows)}" +
            $"\n{ActiveMilestoneTexts[Mathf.Clamp(c, 0, 5)]}\n{NextMilestoneTexts[Mathf.Clamp(c, 0, 5)]}" +
            "\n<size=13>Ascension resets Cash, Skills, Pins, Goals & Gachas; scales costs coherently with Global Mult; keeps Shards, Rank, Upgrades & Prestige Skills.</size>";

        string ascText;
        if (game.CanPrestige) ascText = $"ASCEND NOW | +{pending} {(pending == 1 ? "SHARD" : "SHARDS")} & +{cores} CORES";
        else
        {
            var missing = new List<string>(4);
            if (!game.MeetsPrestigeMoney) missing.Add(reqMoney);
            if (!game.MeetsPrestigeSkills) missing.Add(reqSkills);
            if (!game.MeetsPrestigeBalls) missing.Add(reqBalls);
            if (!game.MeetsPrestigeRows) missing.Add(reqRows);
            ascText = "LOCKED · " + string.Join("  |  ", missing);
        }
        GaltonTheme.StyleButton(prestigeAscendButton, prestigeAscendLabel, ascText,
            game.CanPrestige ? GaltonTheme.Violet : GaltonTheme.CardSurface, game.CanPrestige ? GaltonTheme.Ink : GaltonTheme.Muted, game.CanPrestige);

        for (int i = 0; i < 4 && prestigeUpgradeButtons != null && i < prestigeUpgradeButtons.Length; i++)
        {
            if (prestigeUpgradeButtons[i] == null) continue;
            int lv = game.PrestigeUpgradeLevels[i], maxLv = GameManager.GetPrestigeUpgradeMaxLevel(i), cost = game.GetPrestigeUpgradeCost(i);
            bool maxed = lv >= maxLv, canBuy = game.CanBuyPrestigeUpgrade(i);
            if (prestigeUpgradeTitles != null && i < prestigeUpgradeTitles.Length && prestigeUpgradeTitles[i] != null)
                prestigeUpgradeTitles[i].text = $"{PrestigeNames[i]} (Lv {lv}/{maxLv})\n<size=14>{PrestigeDescs[i]}</size>";
            TMP_Text lbl = prestigeUpgradeButtonLabels != null && i < prestigeUpgradeButtonLabels.Length ? prestigeUpgradeButtonLabels[i] : null;
            GaltonTheme.StyleButton(prestigeUpgradeButtons[i], lbl, maxed ? "MAXED" : $"BUY | {cost} {(cost == 1 ? "SHARD" : "SHARDS")}",
                maxed ? GaltonTheme.Gold : canBuy ? GaltonTheme.Emerald : GaltonTheme.CardSurface, maxed ? GaltonTheme.Background : canBuy ? GaltonTheme.Ink : GaltonTheme.Muted, canBuy);
        }
    }

    private void RefreshPrestigeNotice(bool allowAlert)
    {
        if (hudPrestigeNoticeButton == null || game == null) return;
        bool ready = game.CanPrestige;
        if (hudPrestigeNoticeButton.gameObject.activeSelf != ready) hudPrestigeNoticeButton.gameObject.SetActive(ready);
        if (!ready) { notifiedCanPrestige = false; lastNotifiedPendingShards = -1; hudPrestigePopTimer = -1f; return; }
        int pending = game.PendingPrestigeShards;
        if (pending != lastNotifiedPendingShards)
        {
            lastNotifiedPendingShards = pending;
            if (hudPrestigeNoticeLabel != null)
                hudPrestigeNoticeLabel.text = $"ASCENSION READY!\n<size=13>+{pending} {(pending == 1 ? "SHARD" : "SHARDS")} · CLICK TO ASCEND</size>";
        }
        if (!notifiedCanPrestige && allowAlert && played && menu != null && !menu.activeSelf && Time.timeScale > 0f)
        {
            notifiedCanPrestige = true;
            if (!GaltonEffects.ReducedMotion) hudPrestigePopTimer = 0f;
            SoundManager.PlayCapsuleReveal();
            if (game.Board != null)
            {
                Vector3 pos = game.Board.GetPinPosition(0, 0) + Vector3.up * 0.9f;
                game.Board.Effects?.SpawnSpecialCallout(pos, "ASCENSION READY!", GaltonTheme.Gold);
                game.Board.Effects?.PlayCelebration(pos, GaltonTheme.Gold, 0.55f, 0.30f);
            }
        }
    }

    private void OnMoneyChanged() { if (game != null) { if (game.Money - lastMoneyObserved >= Math.Max(25d, lastMoneyObserved * 0.15d) && !GaltonEffects.ReducedMotion) moneyPunchTimer = 0f; lastMoneyObserved = game.Money; } RefreshPrestige(); RefreshPrestigeNotice(true); }
    private void BatchCompleted(double val) { if (val > 0 && game.Board != null) game.Board.Effects?.PlaySlot(game.Board.GetSpawnPosition(), GaltonTheme.Accent, val); }

    private void Update()
    {
        if (!initialized) return; float dt = Time.unscaledDeltaTime;
        if (saveFlashTimer > 0f && (saveFlashTimer -= dt) <= 0f) { saveFlashTimer = -1f; if (saveGameLabel != null) saveGameLabel.text = "Save Game"; }
        if (resetConfirmTimer > 0f && (resetConfirmTimer -= dt) <= 0f) { resetConfirmTimer = -1f; if (resetSaveLabel != null) resetSaveLabel.text = "Reset Save"; }
        UpdateAnimations(dt);

        bool typing = EventSystem.current?.currentSelectedGameObject != null && (EventSystem.current.currentSelectedGameObject.GetComponentInParent<TMP_InputField>() != null || EventSystem.current.currentSelectedGameObject.GetComponentInParent<InputField>() != null);
#if ENABLE_INPUT_SYSTEM
        bool rightClick = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame, escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (!typing && Time.timeScale > 0 && Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame) RequestLaunch(0); if (Keyboard.current.digit2Key.wasPressedThisFrame) RequestLaunch(1);
            if (Keyboard.current.digit3Key.wasPressedThisFrame) RequestLaunch(2); if (Keyboard.current.digit4Key.wasPressedThisFrame) RequestLaunch(3);
        }
#else
        bool rightClick = false, escape = false;
#endif
        if (rightClick && !typing) { if (tree.IsOpen) tree.Close(); else OpenSkills(); }
        if (!escape) return;
        if (optionsUI != null && optionsUI.IsOpen) CloseOptions(); else if (prestigeWindow != null && prestigeWindow.activeSelf) ClosePrestige();
        else if (tree.IsOpen) tree.Close(); else if (batchConfiguration.IsOpen) batchConfiguration.Close();
        else if (progression.IsOpen) CloseDataWindow(); else if (settings.activeSelf) CloseSettings(); else OpenSettings(menu.activeSelf);
    }

    private void UpdateAnimations(float dt)
    {
        bool reduced = GaltonEffects.ReducedMotion;
        if (prestigeButton != null && prestigeButton.gameObject.activeInHierarchy && game != null)
        {
            if (game.CanPrestige) { float p = reduced ? 0f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f); prestigeButton.transform.localScale = Vector3.one * (1f + p * 0.06f); if (prestigeButton.image != null) prestigeButton.image.color = Color.Lerp(GaltonTheme.Violet, GaltonTheme.Gold, p * 0.45f); }
            else { prestigeButton.transform.localScale = Vector3.one; if (hasPrestigeBtnColor && prestigeButton.image != null) prestigeButton.image.color = prestigeBtnBaseColor; }
        }
        if (hudPrestigeNoticeButton != null && hudPrestigeNoticeButton.gameObject.activeInHierarchy && game != null && game.CanPrestige)
        {
            float p = reduced ? 0f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
            float pop = 0f;
            if (hudPrestigePopTimer >= 0f)
            {
                if (reduced) hudPrestigePopTimer = -1f;
                else
                {
                    float t = Mathf.Clamp01((hudPrestigePopTimer += dt) / 0.42f);
                    pop = t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI) * 0.16f;
                    if (t >= 1f) hudPrestigePopTimer = -1f;
                }
            }
            hudPrestigeNoticeButton.transform.localScale = Vector3.one * (1f + p * 0.035f + pop);
            if (hudPrestigeNoticeButton.image != null) hudPrestigeNoticeButton.image.color = Color.Lerp(GaltonTheme.Violet, GaltonTheme.Gold, reduced ? 0.25f : p * 0.50f);
        }
        if (prestigeCardTimer >= 0f && prestigeUpgradeButtons != null)
        {
            prestigeCardTimer += dt; bool done = true;
            for (int i = 0; i < prestigeUpgradeButtons.Length; i++) if (prestigeUpgradeButtons[i] != null) { float p = Mathf.Clamp01((prestigeCardTimer - i * 0.04f) / 0.18f); if (p < 1f) done = false; prestigeUpgradeButtons[i].transform.localScale = Vector3.one * (reduced ? 1f : Mathf.Lerp(0.86f, 1f, 1f - (1f - p) * (1f - p))); }
            if (done || reduced) prestigeCardTimer = -1f;
        }
        TickPunch(ref prestigeSurgeTimer, prestigeSummaryText?.rectTransform, 0.28f, 0.10f, dt, reduced);
        TickPunch(ref moneyPunchTimer, game?.MoneyText?.rectTransform, 0.18f, 0.12f, dt, reduced);
    }

    private static void TickPunch(ref float timer, RectTransform rt, float dur, float amp, float dt, bool reduced)
    { if (timer < 0f || rt == null) return; float p = Mathf.Clamp01((timer += dt) / dur); rt.localScale = Vector3.one * (reduced || p >= 1f ? 1f : 1f + Mathf.Sin(p * Mathf.PI) * amp); if (p >= 1f || reduced) timer = -1f; }

    private void OnSaveGameClicked() { if (saveSystem != null && saveSystem.SaveNow(false)) { saveFlashTimer = 1.5f; if (saveGameLabel != null) saveGameLabel.text = "Saved!"; UpdateSaveStatusUI(); UpdatePlayButtonLabel(); } }

    private void OnResetSaveClicked()
    {
        if (resetConfirmTimer <= 0f) { resetConfirmTimer = 4f; if (resetSaveLabel != null) resetSaveLabel.text = "Confirm?"; return; }
        resetConfirmTimer = -1f; if (resetSaveLabel != null) resetSaveLabel.text = "Reset Save";
        saveSystem?.DeleteSaveAndReset(); played = false; RefreshAllAfterLoad(); CloseSettings();
    }

    private void RefreshAllAfterLoad() { workshop?.Refresh(); progression?.BoardChanged(); if (game != null) lastMoneyObserved = game.Money; notifiedCanPrestige = game != null && game.CanPrestige; lastNotifiedPendingShards = -1; Refresh(); RefreshPrestige(); UpdatePlayButtonLabel(); UpdateSaveStatusUI(); }
    private void UpdateSaveStatusUI() { if (saveStatusText != null) saveStatusText.text = "Autosave ON · " + (saveSystem != null ? saveSystem.LastSavedLabel : "Not saved yet"); }
    private void UpdatePlayButtonLabel() { if (playLabel != null) playLabel.text = played ? "RESUME" : (SaveSystem.HasSaveFile ? "Continue" : "Play"); }

    private void OnDestroy()
    {
        if (saveSystem != null) saveSystem.SaveStateChanged -= UpdateSaveStatusUI;
        prestigeButton?.onClick.RemoveListener(OpenPrestigeFromSettings);
        hudPrestigeNoticeButton?.onClick.RemoveListener(OpenPrestigeFromHud);
        if (initialized) { if (optionsUI != null) optionsUI.BackRequested -= CloseOptions; if (spawner != null) spawner.BatchCompleted -= BatchCompleted; if (game != null) { game.ProgressChanged -= Refresh; game.MoneyChanged -= OnMoneyChanged; } }
        if (Instance == this) Instance = null; Time.timeScale = 1;
    }
}
