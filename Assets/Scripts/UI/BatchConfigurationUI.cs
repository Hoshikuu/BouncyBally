using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Configura hasta 4 tandas manuales (con división A/B), su tipo de bola y efecto asignado.</summary>
public class BatchConfigurationUI : MonoBehaviour
{
    [Serializable] private sealed class BatchSlot { public Button button; public TMP_Text label; public Image identity; }
    [Serializable] private sealed class BallChoice { public BallDefinition ball; public Button button; public TMP_Text label; public Image identity; }
    [Serializable] private sealed class EffectChoice { public BatchEffectDefinition effect; public Button button; public TMP_Text label; public Image identity; }

    [SerializeField] private GameManager game;
    [SerializeField] private BallSpawner spawner;
    [SerializeField] private GameObject root, effectPickerRoot;
    [SerializeField] private Button openButton, closeButton, effectPickerCloseButton, effectNoneButton, gamblerToggleButton;
    [SerializeField] private BatchSlot[] slots, secondarySlots, effectSlots;
    [SerializeField] private BallChoice[] choices;
    [SerializeField] private EffectChoice[] effectChoices;
    [SerializeField] private TMP_Text hint, effectPickerTitle, gamblerToggleLabel;

    private float[] slotFullMaxX, slotSplitMaxX;
    private int selected, selectedSubSlot, pickerBatch = -1, lastBatch = -1, lastReadyMask = -1;
    private BallBatchPhase lastPhase = (BallBatchPhase)(-1);
    private BallDefinition hoveredBall;
    private bool initialized, hoveringGamblerToggle;

    public bool IsOpen => root != null && root.activeSelf;

    public bool Initialize()
    {
        if (initialized) return true;
        slotFullMaxX = new float[slots.Length]; slotSplitMaxX = new float[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            int idx = i; slots[i].button.onClick.AddListener(() => { selected = idx; selectedSubSlot = 0; Refresh(); });
            if (slots[i].button.transform is RectTransform rt) { slotFullMaxX[i] = rt.anchorMax.x; slotSplitMaxX[i] = rt.anchorMin.x + (rt.anchorMax.x - rt.anchorMin.x - 0.008f) * 0.5f; }
            if (secondarySlots != null && i < secondarySlots.Length && secondarySlots[i]?.button != null) { secondarySlots[i].button.onClick.AddListener(() => { selected = idx; selectedSubSlot = 1; Refresh(); }); secondarySlots[i].button.gameObject.SetActive(false); }
        }
        foreach (BallChoice c in choices)
        {
            if (c.button == null) continue;
            BallDefinition b = c.ball;
            if (b == null || b.RandomOnly) { c.button.gameObject.SetActive(false); continue; }
            c.button.onClick.AddListener(() => { spawner.AssignBall(selected, b, selectedSubSlot); Refresh(); });
            if (c.button.GetComponent<UIButtonMotion>() is UIButtonMotion m) m.HoverChanged += en => UpdateHover(b, en);
        }
        if (effectSlots != null) for (int i = 0; i < effectSlots.Length; i++) { int idx = i; effectSlots[i]?.button?.onClick.AddListener(() => OpenEffectPicker(idx)); }
        if (effectChoices != null) foreach (EffectChoice c in effectChoices) if (c?.button != null) { BatchEffectDefinition ef = c.effect; c.button.onClick.AddListener(() => PickEffect(ef)); }
        effectNoneButton?.onClick.AddListener(() => PickEffect(null)); effectPickerCloseButton?.onClick.AddListener(CloseEffectPicker);
        if (effectPickerRoot != null) effectPickerRoot.SetActive(false);

        openButton.onClick.AddListener(() => { GamePresentation.Instance.OpenBatchConfiguration(root); Refresh(); });
        closeButton.onClick.AddListener(Close);
        gamblerToggleButton?.onClick.AddListener(() => { spawner.ToggleGamblerBall(); Refresh(); });
        if (gamblerToggleButton?.GetComponent<UIButtonMotion>() is UIButtonMotion gm)
            gm.HoverChanged += en => { if (hoveringGamblerToggle != en) { hoveringGamblerToggle = en; if (initialized && spawner != null) UpdateHint(IsReady(selected), spawner.GetBatchCooldown(selected)); } };
        game.ProgressChanged += Refresh; spawner.ConfigurationChanged += Refresh;
        initialized = true; root.SetActive(false); Refresh(); return true;
    }

    public void Close() { hoveredBall = null; hoveringGamblerToggle = false; CloseEffectPicker(); if (root != null) root.SetActive(false); }
    private bool IsReady(int i) => spawner.IsBatchUnlocked(i) && spawner.GetState(i)?.Phase == BallBatchPhase.Ready;
    private void CloseEffectPicker() { pickerBatch = -1; if (effectPickerRoot != null) effectPickerRoot.SetActive(false); }
    private void PickEffect(BatchEffectDefinition effect) { if (pickerBatch >= 0 && spawner.AssignBatchEffect(pickerBatch, effect)) CloseEffectPicker(); Refresh(); }
    private void OpenEffectPicker(int index) { if (effectPickerRoot == null || !IsReady(index) || spawner.GetAvailableEffects().Count == 0) return; selected = pickerBatch = index; selectedSubSlot = 0; effectPickerRoot.SetActive(true); effectPickerRoot.transform.SetAsLastSibling(); Refresh(); }
    private void UpdateHover(BallDefinition ball, bool entered) { if (entered != (hoveredBall == ball)) { hoveredBall = entered ? ball : null; if (initialized && spawner != null) UpdateHint(IsReady(selected), spawner.GetBatchCooldown(selected)); } }

    private void Refresh()
    {
        if (!initialized) return;
        int unlocked = 0; foreach (BallDefinition b in spawner.Balls) if (b != null && !b.RandomOnly && game.IsBallUnlocked(b)) unlocked++;
        bool hasGambler = spawner.HasGamblerBallUnlocked();
        List<BatchEffectDefinition> effects = spawner.GetAvailableEffects(); openButton.gameObject.SetActive(unlocked >= 2 || effects.Count >= 1 || hasGambler);
        if (gamblerToggleButton != null)
        {
            gamblerToggleButton.gameObject.SetActive(hasGambler);
            if (hasGambler)
            {
                bool on = spawner.GamblerBallEnabled;
                GaltonTheme.StyleButton(gamblerToggleButton, gamblerToggleLabel,
                    on ? "GAMBLER BALL: ON" : "GAMBLER BALL: OFF",
                    on ? GaltonTheme.Emerald : GaltonTheme.Locked,
                    on ? GaltonTheme.Ink : GaltonTheme.LockedText, true);
            }
        }
        if (!spawner.IsBatchSplit(selected)) selectedSubSlot = 0;

        for (int i = 0; i < slots.Length; i++)
        {
            bool avail = spawner.IsBatchUnlocked(i), split = spawner.IsBatchSplit(i) && secondarySlots != null && i < secondarySlots.Length && secondarySlots[i]?.button != null;
            if (slots[i].button.transform is RectTransform rt) rt.anchorMax = new Vector2(split ? slotSplitMaxX[i] : slotFullMaxX[i], rt.anchorMax.y);
            DrawSlot(slots[i], avail, spawner.GetBall(i, 0), split ? $"BATCH {i + 1}A" : $"BATCH {i + 1}", i == selected && (!split || selectedSubSlot == 0));
            if (split) { secondarySlots[i].button.gameObject.SetActive(true); DrawSlot(secondarySlots[i], avail, spawner.GetBall(i, 1), $"BATCH {i + 1}B", i == selected && selectedSubSlot == 1); }
            else if (secondarySlots != null && i < secondarySlots.Length && secondarySlots[i]?.button != null) secondarySlots[i].button.gameObject.SetActive(false);
        }

        RefreshEffects(effects); BallBatchState state = spawner.GetState(selected);
        lastBatch = selected; lastPhase = state != null ? state.Phase : (BallBatchPhase)(-1); lastReadyMask = ComputeReadyMask();
        bool ready = state != null && state.Phase == BallBatchPhase.Ready; UpdateHint(ready, spawner.GetBatchCooldown(selected));
        BallDefinition currentBall = spawner.GetBall(selected, selectedSubSlot);
        foreach (BallChoice c in choices)
        {
            if (c.button == null) continue;
            if (c.ball == null || c.ball.RandomOnly) { c.button.gameObject.SetActive(false); continue; }
            c.button.gameObject.SetActive(true);
            bool avail = game.IsBallUnlocked(c.ball), sel = avail && currentBall == c.ball;
            GaltonTheme.StyleButton(c.button, c.label, BuildBallSummary(c.ball, true, avail, sel), !avail ? GaltonTheme.Locked : sel ? GaltonTheme.SoftAccent : GaltonTheme.CardSurface, avail ? GaltonTheme.Ink : GaltonTheme.LockedText, avail && ready);
            if (c.identity != null) c.identity.color = avail ? c.ball.DisplayColor : GaltonTheme.Muted;
        }
    }

    private void DrawSlot(BatchSlot slot, bool avail, BallDefinition ball, string header, bool sel)
    {
        GaltonTheme.StyleButton(slot.button, slot.label, $"{header}\n{(avail ? (ball != null ? $"{ball.Title}\n{game.GetCooldown(ball):0.0}s" : "Basic Ball") : "LOCKED")}{(sel ? " *" : "")}",
            !avail ? GaltonTheme.Locked : sel ? GaltonTheme.SoftAccent : GaltonTheme.CardSurface, avail ? GaltonTheme.Ink : GaltonTheme.LockedText, avail);
        if (slot.identity != null) slot.identity.color = avail && ball != null ? ball.DisplayColor : GaltonTheme.Muted;
    }

    private void RefreshEffects(List<BatchEffectDefinition> available)
    {
        if (effectSlots != null) for (int i = 0; i < effectSlots.Length; i++)
        {
            BatchSlot s = effectSlots[i]; if (s?.button == null) continue;
            bool show = spawner.IsBatchUnlocked(i) && available.Count > 0; s.button.gameObject.SetActive(show); if (!show) continue;
            BatchEffectDefinition ef = spawner.GetBatchEffect(i);
            GaltonTheme.StyleButton(s.button, s.label, ef != null ? ef.symbol : "FX", ef != null ? Color.Lerp(GaltonTheme.CardSurface, ef.color, 0.35f) : GaltonTheme.CardSurface, GaltonTheme.Ink, IsReady(i));
            if (s.identity != null) s.identity.color = ef != null ? ef.color : GaltonTheme.Muted;
        }
        if (effectPickerRoot == null || !effectPickerRoot.activeSelf) return;
        if (pickerBatch < 0 || !IsReady(pickerBatch) || available.Count == 0) { CloseEffectPicker(); return; }

        BatchEffectDefinition current = spawner.GetBatchEffect(pickerBatch);
        if (effectPickerTitle != null) effectPickerTitle.text = $"BATCH {pickerBatch + 1} EFFECT\n<size=70%>{(current != null ? current.title : "None")}</size>";
        if (effectNoneButton?.image != null) effectNoneButton.image.color = current == null ? GaltonTheme.SoftAccent : GaltonTheme.CardSurface;
        foreach (EffectChoice c in effectChoices ?? Array.Empty<EffectChoice>())
        {
            if (c?.button == null || c.effect == null) continue;
            bool unlocked = available.Contains(c.effect), isCur = current == c.effect;
            float ch = isCur ? spawner.GetEffectChance(pickerBatch) : Mathf.Min(c.effect.maxEffectiveChance, game.BoostChance(c.effect.baseChance + game.GetEffectChanceBonus(c.effect)));
            string status = !unlocked ? "<color=#FF6B6B>LOCKED</color>" : isCur ? "<color=#FFD65A>EQUIPPED</color>" : "<color=#5CE68C>READY</color>";
            GaltonTheme.StyleButton(c.button, c.label, $"<b>{c.effect.title}</b>  {(unlocked ? $"{ch * 100f:0.#}%/pin  " : "")}{status}\n<size=82%>{(unlocked ? BuildEffectExplanation(c.effect) : "Unlock in the Skill Tree to assign.")}</size>",
                !unlocked ? GaltonTheme.Locked : isCur ? GaltonTheme.SoftAccent : GaltonTheme.CardSurface, unlocked ? GaltonTheme.Ink : GaltonTheme.LockedText, unlocked);
            if (c.identity != null) c.identity.color = unlocked ? c.effect.color : GaltonTheme.Muted;
        }
    }

    private string BuildEffectExplanation(BatchEffectDefinition ef)
    {
        if (ef == null) return string.Empty; int pwr = game != null ? game.GetEffectPowerLevel(ef) : 0;
        return ef.effectType switch
        {
            BatchEffectType.BouncyRage => $"+{Mathf.Clamp(ef.extraBounces + pwr, 1, 8)} extra bounce(s)/pin for {ef.duration:0.#}s (x{Mathf.Max(1f, ef.extraBounceTriggerBoost):0.#} trigger odds); chance builds over time.",
            BatchEffectType.Overclock => $"x{Mathf.Max(1f, ef.overclockSpeedMultiplier + pwr * 0.2f):0.#} ball speed, x{Mathf.Max(1f, ef.overclockRechargeMultiplier + pwr * 0.35f):0.#} recharge & auto-launch for {ef.duration:0.#}s (refreshes on proc); chance builds over time.",
            BatchEffectType.Dupliball => $"Clones onto the opposite path on pin hit ({Mathf.RoundToInt(Mathf.Min(1f, ef.duplicateGainFactor + pwr * 0.15f) * 100f)}% multiplier gain, can chain-duplicate).",
            _ => !string.IsNullOrWhiteSpace(ef.description) ? ef.description : ef.title
        };
    }

    private void UpdateHint(bool ready, float batchCd)
    {
        if (hint == null) return;
        if (hoveringGamblerToggle)
        {
            hint.text = spawner.GamblerBallEnabled
                ? "<b>Gambler Ball: ON</b> — Surprise Gambler Balls can spawn and trigger the Roulette Wheel. Click to disable (0% chance)."
                : "<b>Gambler Ball: OFF</b> — Gambler Ball spawn chance is 0% (no Roulette Wheel interruptions). Click to re-enable.";
            return;
        }
        if (hoveredBall != null) { hint.text = $"<b>{hoveredBall.Title}</b>{(game != null && !game.IsBallUnlocked(hoveredBall) ? " <color=#FF6B6B>(LOCKED)</color>" : "")} — {(!string.IsNullOrWhiteSpace(hoveredBall.Description) ? hoveredBall.Description : "Standard ball.")}\n{BuildBallSummary(hoveredBall, false, true, false)}"; return; }
        BallDefinition eq = spawner.GetBall(selected, selectedSubSlot);
        string tag = "Batch " + (selected + 1) + (spawner.IsBatchSplit(selected) ? (selectedSubSlot == 0 ? "A" : "B") : "");
        string header = $"<b>{tag}</b> ({(ready ? $"CD {batchCd:0.0}s" : "Cooling down")}) — <b>{eq?.Title ?? "Basic Ball"}</b>: {(!string.IsNullOrWhiteSpace(eq?.Description) ? eq.Description : "Balanced starter ball with standard pin and slot rewards.")}";
        BatchEffectDefinition fx = spawner.GetBatchEffect(selected);
        hint.text = fx != null ? $"{header}\n<b>{fx.title}</b> ({spawner.GetEffectChance(selected) * 100f:0.#}%/pin): {BuildEffectExplanation(fx)}" : header;
    }

    private string BuildBallSummary(BallDefinition b, bool asCard, bool available, bool isSelected)
    {
        BallBehaviour beh = b.CustomBehavior;
        double mult = game.GetRewardFactor(b) * (beh != null ? beh.rewardFactor : 1d);
        double pinFactor = beh != null ? beh.pinBonusFactor : 1d;
        double pinBonus = game.GetPinBonus(b) * pinFactor + (beh != null ? beh.flatPinBonus : 0d);
        string trait = beh != null && !string.IsNullOrEmpty(beh.TraitTag) ? beh.TraitTag : b.Rule == BallDefinition.BallRule.Alternating ? "Alternating" : b.Rule == BallDefinition.BallRule.Pulse ? "Pulse" : "";
        string pinPart = pinBonus > 0.01d
            ? "  |  Pin: +" + GaltonNumbers.Format(pinBonus) + (Math.Abs(pinFactor - 1d) > 0.005d ? $" (x{GaltonNumbers.Format(pinFactor)})" : "")
            : (Math.Abs(pinFactor - 1d) > 0.005d ? "  |  Pin: x" + GaltonNumbers.Format(pinFactor) : "");
        string extra = (Math.Abs(mult - 1d) > 0.005d ? "  |  Mult: x" + GaltonNumbers.Format(mult) : "") + pinPart + (!string.IsNullOrEmpty(trait) ? "  |  " + trait : "");
        if (!asCard) return $"Val: ${GaltonNumbers.Format(game.GetBallValue(b))}  |  Qty: {game.GetBallCount(b)}  |  Spd: {game.GetBallSpeed(b) * (beh != null ? beh.speedFactor : 1f):0.0}x  |  CD: {game.GetCooldown(b):0.0}s{extra}";
        return $"<b>{b.Title}</b>  {(!available ? "<color=#FF6B6B>LOCKED</color>" : isSelected ? "<color=#FFD65A>SELECTED</color>" : "<color=#5CE68C>READY</color>")}\nQty: {game.GetBallCount(b)}  |  Val: ${GaltonNumbers.Format(game.GetBallValue(b))}  |  CD: {game.GetCooldown(b):0.0}s\nSpd: {game.GetBallSpeed(b) * (beh != null ? beh.speedFactor : 1f):0.0}x{extra}";
    }

    private int ComputeReadyMask() { int m = 0; if (spawner != null && slots != null) for (int i = 0; i < slots.Length; i++) if (IsReady(i)) m |= 1 << i; return m; }
    private void Update() { if (IsOpen && spawner != null && (selected != lastBatch || (spawner.GetState(selected)?.Phase ?? (BallBatchPhase)(-1)) != lastPhase || ComputeReadyMask() != lastReadyMask)) Refresh(); }
    private void OnDestroy() { if (initialized) { if (game != null) game.ProgressChanged -= Refresh; if (spawner != null) spawner.ConfigurationChanged -= Refresh; } }
}
