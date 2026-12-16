using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>Gestiona las ventanas de Objetivos (Goals), Estadísticas de caída (Landings) y Cápsulas Gacha.</summary>
public class ProgressionUI : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private GamePresentation presentation;
    [SerializeField] private BallSpawner spawner;
    [SerializeField] private GameObject goals, stats;
    [FormerlySerializedAs("capsules")] [SerializeField] private GameObject gacha;
    [SerializeField] private TMP_Text tickets, prize, statistics;
    [SerializeField] private DistributionChart chart;
    [SerializeField] private ScrollRect gachaScroll;
    [SerializeField] private Button[] closeButtons;
    [Header("Dynamic List Prefabs")]
    [SerializeField] private UIListRow goalRowPrefab, boxRowPrefab;
    [SerializeField] private Transform goalListContent, boxListContent;
    [Header("Capsule Reveal Overlay")]
    [SerializeField] private GameObject revealOverlay;
    [SerializeField] private RectTransform revealCardRect, revealGlowRect;
    [SerializeField] private Image revealCardImage, revealGlowImage, revealEmblemImage;
    [SerializeField] private TMP_Text revealTitle, revealDesc, revealHint;
    [SerializeField] private Button revealDismissButton;

    private readonly List<(ChallengeDefinition goal, UIListRow view)> goalRows = new List<(ChallengeDefinition, UIListRow)>();
    private readonly List<(GachaDefinition box, UIListRow view)> boxRows = new List<(GachaDefinition, UIListRow)>();
    private readonly List<string> teaserTitles = new List<string>(), oddsBuffer = new List<string>(8);
    private bool initialized, animatingOpen, dismissReveal;

    public bool IsOpen => (goals != null && goals.activeSelf) || (gacha != null && gacha.activeSelf) || (stats != null && stats.activeSelf);

    public bool Initialize()
    {
        if (initialized) return true;
        revealDismissButton?.onClick.AddListener(() => dismissReveal = true);

        if (goalRowPrefab != null && goalListContent != null && game.Settings.challenges != null)
            foreach (ChallengeDefinition c in game.Settings.challenges) if (c != null)
            {
                UIListRow v = Instantiate(goalRowPrefab, goalListContent); v.name = string.IsNullOrWhiteSpace(c.title) ? c.name : c.title;
                v.button?.onClick.AddListener(() => { if (game.Progression.Claim(c)) { SoundManager.PlaySkillBuy(); if (gameObject.activeInHierarchy) StartCoroutine(AnimateGoalClaim(v.button)); } Refresh(); });
                goalRows.Add((c, v));
            }
        if (boxRowPrefab != null && boxListContent != null && game.Settings.gachas != null)
            foreach (GachaDefinition g in game.Settings.gachas) if (g != null)
            {
                UIListRow v = Instantiate(boxRowPrefab, boxListContent); v.name = string.IsNullOrWhiteSpace(g.title) ? g.name : g.title;
                v.button?.onClick.AddListener(() => { if (!animatingOpen && game.Collection.TryOpen(g, out RewardDefinition reward)) StartCoroutine(AnimateCapsuleOpening(g, reward)); Refresh(); });
                boxRows.Add((g, v));
            }

        foreach (Button b in closeButtons) b?.onClick.AddListener(() => { if (initialized && presentation != null && !animatingOpen) presentation.CloseDataWindow(); });
        game.Progression.Changed += Refresh; game.Collection.Changed += Refresh; game.ProgressChanged += Refresh; game.MoneyChanged += Refresh;
        spawner.BallLanded += RecordLanding; game.Board.Changed += BoardChanged; game.Board.Changed += Refresh;
        initialized = true; BoardChanged(); CloseAll(); return true;
    }

    public void OpenGoals() { if (initialized && presentation != null && goals != null) { presentation.ShowDataWindow(goals); Refresh(); } }
    public void OpenStats() { if (initialized && presentation != null && stats != null) { presentation.ShowDataWindow(stats); Refresh(); } }
    public void RecordLanding(int column) { if (initialized && chart != null) chart.AddResult(column); }
    public void BoardChanged() { if (initialized && chart != null && game?.Board != null) chart.SetBoard(game.Board); }

    public void OpenGacha()
    {
        if (!initialized || game == null || !game.WorkshopUnlocked || presentation == null || gacha == null || gachaScroll == null) return;
        presentation.ShowDataWindow(gacha); Refresh(); gachaScroll.StopMovement(); Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(gachaScroll.content);
        gachaScroll.verticalNormalizedPosition = 1f; gachaScroll.content.anchoredPosition = Vector2.zero; gachaScroll.viewport.GetComponent<RectMask2D>()?.PerformClipping();
    }

    public void CloseAll() { animatingOpen = false; if (revealOverlay != null) revealOverlay.SetActive(false); if (goals != null) goals.SetActive(false); if (gacha != null) gacha.SetActive(false); if (stats != null) stats.SetActive(false); }

    private void Refresh()
    {
        if (!initialized || game == null || spawner == null || !IsOpen) return;
        foreach (var (goal, view) in goalRows)
        {
            if (goal == null || view?.button == null) continue;
            bool claimed = game.Progression.IsClaimed(goal), canClaim = game.Progression.CanClaim(goal), hasSkill = ProgressionCatalog.HasSkill(game, game.Settings, goal.requiredSkill);
            double val = claimed ? goal.target : game.Progression.Value(goal);
            string pre = goal.metric is ChallengeMetric.Earned or ChallengeMetric.BatchValue ? "$" : "";
            string prog = goal.metric == ChallengeMetric.EdgeRatio ? $"{val * 100d:0}% / {goal.target * 100d:0}%" : $"{pre}{GaltonNumbers.Format(val)} / {pre}{GaltonNumbers.Format(goal.target)}";
            string desc = string.IsNullOrWhiteSpace(goal.description) ? "" : " - " + goal.description, req = !claimed && !hasSkill && goal.requiredSkill != null ? $" [Requires {goal.requiredSkill.Title}]" : "";
            view.titleText.text = $"{goal.title}{desc}{req}\n{prog} | +{goal.tickets} {(goal.tickets == 1 ? "Core" : "Cores")}";
            GaltonTheme.StyleButton(view.button, view.buttonLabel, claimed ? "CLAIMED" : canClaim ? "CLAIM" : !hasSkill ? "LOCKED" : "IN PROGRESS",
                claimed ? GaltonTheme.Gold : canClaim ? GaltonTheme.Emerald : !hasSkill ? GaltonTheme.Locked : GaltonTheme.CardSurface,
                claimed ? GaltonTheme.Background : canClaim ? GaltonTheme.Ink : !hasSkill ? GaltonTheme.LockedText : GaltonTheme.Muted, canClaim);
        }

        if (tickets != null) tickets.text = $"{game.Progression.Tickets} {(game.Progression.Tickets == 1 ? "CORE" : "CORES")} | EARN IN GOALS";

        foreach (var (box, view) in boxRows)
        {
            if (box == null || view?.button == null) continue;
            int rem = game.Collection.Remaining(box); string cw = box.ticketCost == 1 ? "CORE" : "CORES";
            bool hasSkill = ProgressionCatalog.HasSkill(game, game.Settings, box.requiredSkill), maxed = rem == 0, locked = !maxed && !hasSkill, interact = !animatingOpen && game.Collection.CanOpen(box);
            view.titleText.text = $"{box.title} | {box.ticketCost} {(box.ticketCost == 1 ? "Core" : "Cores")} | {rem} left{(!hasSkill && box.requiredSkill != null ? " | Requires " + box.requiredSkill.Title : "")}";
            GaltonTheme.StyleButton(view.button, view.buttonLabel, maxed ? "EMPTY" : !hasSkill ? "LOCKED" : game.Collection.CanAffordWithTickets(box) ? $"OPEN ({box.ticketCost} {cw})" : $"NEED {box.ticketCost} {cw}",
                maxed ? GaltonTheme.Gold : interact ? GaltonTheme.Emerald : locked ? GaltonTheme.Locked : GaltonTheme.CardSurface,
                maxed ? GaltonTheme.Background : interact ? GaltonTheme.Ink : locked ? GaltonTheme.LockedText : GaltonTheme.Muted, interact);
            oddsBuffer.Clear(); if (box.rewards != null) foreach (RewardDefinition r in box.rewards) if (r != null && game.Collection.Chance(box, r) is float ch && ch > 0) oddsBuffer.Add($"{r.title} {ch * 100f:0.#}%");
            view.secondaryText.text = oddsBuffer.Count > 0 ? string.Join("   |   ", oddsBuffer) : "All rewards collected!";
        }
        if (statistics != null) statistics.text = $"${GaltonNumbers.Format(game.IncomePerMinute)}/min   |   Last Batch ${GaltonNumbers.Format(game.LastBatch)}";
    }

    private static IEnumerator LerpUnscaled(float dur, Action<float> step) { for (float t = 0f; t < dur; t += Time.unscaledDeltaTime) { step(Mathf.Clamp01(t / dur)); yield return null; } }

    private IEnumerator AnimateCapsuleOpening(GachaDefinition box, RewardDefinition reward)
    {
        SoundManager.PlayCapsuleOpen();
        if (revealOverlay == null) { SoundManager.PlayCapsuleReveal(); if (prize != null) prize.text = "UNLOCKED: " + reward.title; yield break; }
        animatingOpen = true; dismissReveal = false; bool reduced = GaltonEffects.ReducedMotion;
        revealOverlay.SetActive(true); revealOverlay.transform.SetAsLastSibling();
        Color boxColor = box != null ? box.color : GaltonTheme.Accent;
        revealCardImage.color = Color.Lerp(GaltonTheme.CardSurface, boxColor, 0.25f); revealEmblemImage.color = boxColor;
        revealGlowImage.color = new Color(boxColor.r, boxColor.g, boxColor.b, 0.5f); revealGlowRect.localRotation = Quaternion.identity; revealHint.text = "";
        GaltonEffects fx = game?.Board?.Effects;

        if (!reduced)
        {
            game?.Collection?.FillRemainingTitles(box, teaserTitles);
            if (reward != null && !string.IsNullOrEmpty(reward.title) && !teaserTitles.Contains(reward.title)) teaserTitles.Add(reward.title);
            for (int i = teaserTitles.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (teaserTitles[i], teaserTitles[j]) = (teaserTitles[j], teaserTitles[i]); }
            string[] phases = { "CHARGING CORE...", "CRACKING SEAL...", "DECODING PRIZE..." };
            yield return LerpUnscaled(0.78f, p =>
            {
                float ease = p * p; revealCardRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(p * 54f) * 12f * ease);
                revealCardRect.localScale = Vector3.one * (1f + 0.24f * ease); revealGlowRect.localScale = Vector3.one * (0.85f + 0.75f * ease); revealGlowRect.localRotation = Quaternion.Euler(0f, 0f, p * 90f);
                revealGlowImage.color = Color.Lerp(new Color(boxColor.r, boxColor.g, boxColor.b, 0.45f), new Color(GaltonTheme.Gold.r, GaltonTheme.Gold.g, GaltonTheme.Gold.b, 0.9f), ease);
                revealTitle.text = teaserTitles.Count > 0 ? teaserTitles[Mathf.FloorToInt(p * 12f) % teaserTitles.Count].ToUpperInvariant() : "CAPSULE";
                revealTitle.color = Color.Lerp(GaltonTheme.Ink, GaltonTheme.Gold, ease * 0.5f); revealDesc.text = phases[Mathf.Min(2, Mathf.FloorToInt(p * 3f))]; revealDesc.color = GaltonTheme.Muted;
            });
            revealCardRect.localRotation = Quaternion.identity; fx?.TriggerPostPulse(0.75f);
            yield return LerpUnscaled(0.24f, p => { revealCardImage.color = Color.Lerp(GaltonTheme.Ink, Color.Lerp(GaltonTheme.CardSurface, GaltonTheme.Gold, 0.24f), p); revealGlowRect.localScale = Vector3.one * Mathf.Lerp(1.3f, 3.2f, p); revealGlowImage.color = new Color(GaltonTheme.Gold.r, GaltonTheme.Gold.g, GaltonTheme.Gold.b, Mathf.Lerp(0.95f, 0.42f, p)); revealCardRect.localScale = Vector3.one * Mathf.Lerp(1.28f, 0.92f, p); });
        }
        else
        {
            revealCardRect.localRotation = Quaternion.identity; revealCardRect.localScale = Vector3.one;
            revealTitle.text = box != null ? box.title.ToUpperInvariant() : "CAPSULE"; revealTitle.color = GaltonTheme.Ink; revealDesc.text = "OPENING CAPSULE..."; revealDesc.color = GaltonTheme.Muted;
            yield return LerpUnscaled(0.24f, p => { revealGlowRect.localScale = Vector3.one * Mathf.Lerp(1f, 1.9f, p); revealGlowImage.color = Color.Lerp(new Color(boxColor.r, boxColor.g, boxColor.b, 0.3f), new Color(GaltonTheme.Gold.r, GaltonTheme.Gold.g, GaltonTheme.Gold.b, 0.55f), p); });
            revealCardImage.color = Color.Lerp(GaltonTheme.CardSurface, GaltonTheme.Gold, 0.22f);
        }

        SoundManager.PlayCapsuleReveal(); revealEmblemImage.color = GaltonTheme.Gold; revealTitle.text = reward.title; revealTitle.color = GaltonTheme.Gold;
        revealDesc.text = string.IsNullOrWhiteSpace(reward.description) ? DescribeRewardEffect(reward) : reward.description; revealDesc.color = GaltonTheme.Ink;
        revealHint.text = "CLICK TO CONTINUE"; revealHint.color = GaltonTheme.Accent;
        if (prize != null) prize.text = $"LATEST UNLOCK: {reward.title} - {revealDesc.text}";
        fx?.PlayCelebration(game.Board.GetSpawnPosition(), boxColor, 0.85f, 0.75f);
        if (!reduced) yield return LerpUnscaled(0.30f, p => revealCardRect.localScale = Vector3.one * (1f + Mathf.Sin(p * Mathf.PI) * 0.18f));
        revealCardRect.localScale = Vector3.one;
        for (float w = 0f; !dismissReveal && w < 2.2f; w += Time.unscaledDeltaTime) { if (!reduced) revealGlowRect.localScale = Vector3.one * (2.2f * (1f + Mathf.Sin(w * 4.5f) * 0.06f)); yield return null; }
        revealOverlay.SetActive(false); revealTitle.color = GaltonTheme.Ink; revealGlowRect.localRotation = Quaternion.identity; animatingOpen = false; Refresh();
    }

    private IEnumerator AnimateGoalClaim(Button btn)
    {
        if (btn == null) yield break; RectTransform rect = btn.transform as RectTransform; Graphic target = btn.targetGraphic;
        yield return LerpUnscaled(0.22f, p => { if (!GaltonEffects.ReducedMotion && rect != null) rect.localScale = Vector3.one * (1f + Mathf.Sin(p * Mathf.PI) * 0.18f); if (target != null) target.color = Color.Lerp(GaltonTheme.Ink, GaltonTheme.Gold, p); });
        if (rect != null) rect.localScale = Vector3.one; if (target != null) target.color = GaltonTheme.Gold;
    }

    private static string DescribeRewardEffect(RewardDefinition r) => r.effect switch
    {
        CollectionRewardEffect.Modifier => r.modifier != null ? "Pin Module: " + r.modifier.description : "New Pin Module unlocked!",
        CollectionRewardEffect.BallValue => "Permanent +" + GaltonNumbers.Format(r.amount) + " Base Ball Value",
        CollectionRewardEffect.RewardFactor => "Permanent x" + GaltonNumbers.Format(r.amount) + " Global Payout Multiplier",
        CollectionRewardEffect.PinBonus => "Permanent +" + GaltonNumbers.Format(r.amount) + " Pin Hit Bonus",
        CollectionRewardEffect.SlotBonus => "Permanent +" + GaltonNumbers.Format(r.amount) + " Slot Multiplier Bonus",
        CollectionRewardEffect.UnlockBall => r.ball != null ? $"Unlocked {r.ball.Title}!" : "New Ball unlocked!",
        CollectionRewardEffect.LuckBonus => $"+{r.amount * 100d:0.#}% Global Luck", CollectionRewardEffect.CooldownBoost => $"-{r.amount * 100d:0.#}% Batch Cooldown",
        CollectionRewardEffect.BallSpeed => $"+{r.amount:0.##} Global Ball Speed", CollectionRewardEffect.BonusPlans => $"+{Math.Max(1, (int)Math.Round(r.amount))} Constructor Plans", _ => "Reward granted!"
    };

    private void OnDestroy()
    {
        if (!initialized) return; initialized = false;
        if (game?.Progression != null) game.Progression.Changed -= Refresh; if (game?.Collection != null) game.Collection.Changed -= Refresh;
        if (game != null) { game.ProgressChanged -= Refresh; game.MoneyChanged -= Refresh; if (game.Board != null) { game.Board.Changed -= BoardChanged; game.Board.Changed -= Refresh; } }
        if (spawner != null) spawner.BallLanded -= RecordLanding;
    }
}
