using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Tarjeta de tanda en el HUD: barra de carga, datos de bolas/efecto y botones de lanzamiento o auto.</summary>
public class BallBatchCard : MonoBehaviour
{
    [SerializeField, Range(0, 4)] private int batchIndex;
    [SerializeField] private BallSpawner spawner;
    [SerializeField] private GamePresentation presentation;
    [SerializeField] private Image fill, identity;
    [SerializeField] private Button launch, auto;
    [SerializeField] private TMP_Text label, autoLabel, title, details, symbolText;

    private bool initialized, hasLastPhase; private BallBatchPhase lastPhase; private float readyPopTimer, refreshTimer;
    public int BatchIndex => batchIndex;
    public bool IsAutoBatch => batchIndex == BallSpawner.AutoBatchIndex;
    public RectTransform Rect => transform as RectTransform;
    public void SetVisible(bool value) => gameObject.SetActive(value);
    private void OnEnable() => refreshTimer = 0f;
    private void ForceRefresh() => refreshTimer = 0f;

    public bool Initialize()
    {
        if (initialized) return true;
        launch?.onClick.AddListener(() => { if (IsAutoBatch) spawner.ToggleAutoBatch(); else presentation.RequestLaunch(batchIndex); });
        auto?.onClick.AddListener(() => { if (IsAutoBatch) spawner.ToggleAutoBatch(); });
        if (GameManager.Instance is GameManager gm) gm.ProgressChanged += ForceRefresh;
        if (spawner != null) spawner.ConfigurationChanged += ForceRefresh;
        initialized = true; ForceRefresh(); return true;
    }

    private void Update()
    {
        GameManager game = GameManager.Instance; if (!initialized || game == null || spawner == null) return;
        BallDefinition ball = spawner.GetBall(batchIndex); BallBatchState state = spawner.GetState(batchIndex);
        if (ball == null || state == null) return;

        if ((refreshTimer -= Time.unscaledDeltaTime) <= 0f || !hasLastPhase || lastPhase != state.Phase)
        {
            refreshTimer = state.Phase == BallBatchPhase.Ready && !spawner.IsEffectActive(batchIndex) ? 0.25f : 0.08f;
            DrawCard(game, ball, state);
            if (symbolText != null && identity != null) symbolText.color = GaltonTheme.TextColorFor(identity.color, 0.85f);
            if (fill != null) { Color c = Color.Lerp(identity != null ? identity.color : GaltonTheme.Accent, GaltonTheme.Accent, 0.35f); c.a = 0.24f; fill.color = c; }
        }
        if (!hasLastPhase) { hasLastPhase = true; lastPhase = state.Phase; }
        else { if (!IsAutoBatch && lastPhase != BallBatchPhase.Ready && state.Phase == BallBatchPhase.Ready) readyPopTimer = 0.26f; lastPhase = state.Phase; }
        if (readyPopTimer > 0f)
        {
            if (GaltonEffects.ReducedMotion) { readyPopTimer = 0f; transform.localScale = Vector3.one; }
            else { readyPopTimer = Mathf.Max(0f, readyPopTimer - Time.unscaledDeltaTime); float t = 1f - readyPopTimer / 0.26f; transform.localScale = Vector3.one * (readyPopTimer <= 0f ? 1f : 1f + Mathf.Sin(t * Mathf.PI) * (1f - t * 0.4f) * 0.14f); }
        }
        if (fill != null) fill.fillAmount = Mathf.Clamp01(state.Progress);
    }

    private void DrawCard(GameManager game, BallDefinition ball, BallBatchState state)
    {
        bool autoCard = IsAutoBatch, on = spawner.AutoBatchEnabled; if (auto != null) auto.gameObject.SetActive(autoCard);
        if (autoCard)
        {
            title.text = "AUTO BATCH | " + ball.Title; identity.color = Color.Lerp(ball.DisplayColor, GaltonTheme.Accent, 0.35f);
            details.text = $"{game.GetAutoBatchCount()} balls | ${GaltonNumbers.Format(game.GetAutoBatchValue())} | {game.GetAutoBatchCooldown():0.0}s CD | x{GaltonNumbers.Format(game.GetAutoBatchRewardFactor())}";
            if (autoLabel != null) { autoLabel.text = on ? "AUTO ON" : "AUTO OFF"; autoLabel.color = on ? GaltonTheme.Gold : GaltonTheme.Muted; }
            launch.interactable = true; label.text = !on ? "PAUSED" : state.Phase == BallBatchPhase.Ready ? "AUTO" : state.Phase == BallBatchPhase.Dropping ? state.Remaining + " LEFT" : state.RemainingCooldown.ToString("0.0") + "s";
            label.color = !on ? GaltonTheme.Muted : state.Phase == BallBatchPhase.Ready ? GaltonTheme.Gold : state.Phase == BallBatchPhase.Dropping ? GaltonTheme.Accent : GaltonTheme.Ink; return;
        }
        bool split = spawner.IsBatchSplit(batchIndex); BallDefinition ballB = split ? spawner.GetSecondaryBall(batchIndex) : null;
        title.text = $"BATCH {batchIndex + 1} | {ball.Title}{(split ? " + " + (ballB != null ? ballB.Title : ball.Title) : "")}";
        identity.color = split && ballB != null ? Color.Lerp(ball.DisplayColor, ballB.DisplayColor, 0.5f) : ball.DisplayColor;
        details.text = split ? $"{spawner.GetBatchBallCount(batchIndex)} balls | ${GaltonNumbers.Format(game.GetBallValue(ball))}+${GaltonNumbers.Format(game.GetBallValue(ballB ?? ball))} | {spawner.GetBatchCooldown(batchIndex):0.0}s CD"
            : $"{game.GetBallCount(ball)} balls | ${GaltonNumbers.Format(game.GetBallValue(ball))} | {game.GetCooldown(ball):0.0}s CD";
        if (spawner.GetBatchEffect(batchIndex) is BatchEffectDefinition ef)
        {
            string hex = ColorUtility.ToHtmlStringRGB(GaltonTheme.ReadableTint(ef.color, 0.28f));
            title.text += $"  <color=#{hex}>[{ef.symbol}]</color>";
            details.text += $" | <color=#{hex}>{ef.title}{(spawner.IsEffectActive(batchIndex) ? $" ACTIVE {spawner.GetEffectTimeLeft(batchIndex):0.0}s" : $" {spawner.GetEffectChance(batchIndex) * 100f:0.#}%")}</color>";
        }
        launch.interactable = spawner.CanLaunch(batchIndex);
        label.text = state.Phase == BallBatchPhase.Ready ? $"LAUNCH [{batchIndex + 1}]" : state.Phase == BallBatchPhase.Dropping ? state.Remaining + " LEFT" : state.RemainingCooldown.ToString("0.0") + "s";
        label.color = state.Phase == BallBatchPhase.Ready ? GaltonTheme.Gold : state.Phase == BallBatchPhase.Dropping ? GaltonTheme.Accent : GaltonTheme.Muted;
    }

    private void OnDestroy() { if (GameManager.Instance != null) GameManager.Instance.ProgressChanged -= ForceRefresh; if (spawner != null) spawner.ConfigurationChanged -= ForceRefresh; }
}
