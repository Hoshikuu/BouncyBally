using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

// Conservar los valores numéricos del enum para no romper los assets .asset existentes.
public enum SkillEffect
{
    BallValue = 0, BallCount = 1, BallSpeed = 2, PinBonus = 3, SlotBonus = 4, UnlockBall = 5, BoardRows = 6, SlotMultiplier = 7,
    Cooldown = 8, RewardMultiplier = 9, AutoLaunch = 10, Custom = 11, PinTweaker = 12, Workshop = 13, Luck = 14, SplitBatch = 15, UnlockBatch = 18,
    AutoBatchValue = 19, AutoBatchCount = 20, AutoBatchSpeed = 21, AutoBatchCooldown = 22, AutoBatchMultiplier = 23,
    UnlockBatchEffect = 24, UpgradeBatchEffectChance = 25, UpgradeBatchEffectPower = 26
}

/// <summary>Configura un nodo del árbol de habilidades: coste, requisitos, alcance y efecto por nivel.</summary>
[CreateAssetMenu(menuName = "Bouncy Bally/Skill")]
public class SkillDefinition : ScriptableObject
{
    [SerializeField] private Sprite icon;
    [SerializeField] private string title = "New Upgrade";
    [TextArea(2, 4)] [SerializeField] private string description = "Describe the upgrade.";
    [SerializeField] private SkillEffect effect;
    [SerializeField] private List<BallDefinition> targetBalls = new List<BallDefinition>();
    [SerializeField] private BallDefinition unlockBall;
    [SerializeField] private SkillAction customAction;
    [SerializeField] private BatchEffectDefinition targetEffect, unlockEffect;
    [Min(0.01f)] [SerializeField] private float amountPerLevel = 1f;
    [Min(1f)] [SerializeField] private float firstCost = 12f, costGrowth = 2f;
    [Range(1, 8)] [SerializeField] private int maxLevel = 2;
    [SerializeField] private Vector2 position = new Vector2(0.2f, 0.8f);
    [SerializeField] private SkillDefinition prerequisite;
    [Min(1)] [SerializeField] private int prerequisiteLevel = 1;

    public Sprite Icon => icon;
    public string Title => title;
    public string Description => description;
    public SkillEffect Effect => effect;
    public IReadOnlyList<BallDefinition> TargetBalls => targetBalls;
    public BallDefinition UnlockBall => unlockBall;
    public SkillAction CustomAction => customAction;
    public BatchEffectDefinition TargetEffect => targetEffect;
    public BatchEffectDefinition UnlockEffect => unlockEffect;
    public float AmountPerLevel => amountPerLevel;
    public Vector2 Position => position;
    public SkillDefinition Prerequisite => prerequisite;
    public int PrerequisiteLevel => prerequisiteLevel;
    public BallDefinition SectionBall => targetBalls.Count == 1 ? targetBalls[0] : null;
    public bool IsBoardSkill => effect == SkillEffect.BoardRows || effect == SkillEffect.SlotMultiplier;
    public bool IsAutoBatchSkill => effect >= SkillEffect.AutoBatchValue && effect <= SkillEffect.AutoBatchMultiplier;
    public bool IsBatchEffectSkill => effect >= SkillEffect.UnlockBatchEffect && effect <= SkillEffect.UpgradeBatchEffectPower;
    public BatchEffectDefinition RelatedEffect => effect == SkillEffect.UnlockBatchEffect ? unlockEffect : IsBatchEffectSkill ? targetEffect : null;
    public int MaxLevel => effect is SkillEffect.UnlockBall or SkillEffect.AutoLaunch or SkillEffect.PinTweaker or SkillEffect.Workshop or SkillEffect.UnlockBatch or SkillEffect.UnlockBatchEffect ? 1 : maxLevel;
    public double CostAt(int level) => Math.Ceiling(firstCost * Math.Pow(Math.Round(costGrowth, 6), level));

    public string Details(int level, bool complete, GaltonBoard board)
    {
        string target = SectionBall != null ? SectionBall.Title : (targetBalls != null && targetBalls.Count > 0 ? string.Join(", ", targetBalls.Where(b => b != null).Select(b => b.Title)) : string.Empty);
        string scope = IsAutoBatchSkill ? "Auto Batch" : RelatedEffect != null ? RelatedEffect.title : !string.IsNullOrEmpty(target) ? target + (targetBalls.Count == 1 ? " only" : "") : "Global";
        var sb = new StringBuilder().AppendLine($"Level {level}/{MaxLevel} | {scope}");
        sb.AppendLine(effect switch
        {
            SkillEffect.RewardMultiplier => $"Reward x{GaltonNumbers.Format(amountPerLevel)} per level",
            SkillEffect.Cooldown => $"{(SectionBall != null ? SectionBall.Title + " cooldown -" : "All ball cooldowns -")}{amountPerLevel * 100f:0.#}% per level (cap 85%)",
            SkillEffect.AutoLaunch => "Unlocks the Auto Batch: a 5th batch that launches Basic Balls by itself",
            SkillEffect.BoardRows => "+1 row and slot, applied when all batches finish", SkillEffect.SlotMultiplier => "All slots x2",
            SkillEffect.UnlockBall => "Unlocks " + (unlockBall != null ? unlockBall.Title : "a ball"),
            SkillEffect.PinTweaker => "Unlocks paid Left / Right controls on each pin (30-70% limits)",
            SkillEffect.Workshop => "Unlocks Pin Workshop & Lootbox Capsules",
            SkillEffect.Luck => $"+{amountPerLevel * 100f:0.#}% {(string.IsNullOrEmpty(target) ? "Global Luck to all" : "Luck for " + target)} (trigger & reward odds) per level",
            SkillEffect.SplitBatch => $"Splits Batch {Mathf.Clamp(level + 1, 1, 4)} into 2 ball slots (combines drops & sums cooldowns)",
            SkillEffect.UnlockBatch => "Unlocks Batch " + Mathf.RoundToInt(amountPerLevel),
            SkillEffect.AutoBatchValue => $"Auto Batch ball value +${GaltonNumbers.Format(amountPerLevel)} per level",
            SkillEffect.AutoBatchCount => $"Auto Batch +{Mathf.Max(1, Mathf.RoundToInt(amountPerLevel))} ball(s) per level",
            SkillEffect.AutoBatchSpeed => $"Auto Batch ball speed +{GaltonNumbers.Format(amountPerLevel)} per level",
            SkillEffect.AutoBatchCooldown => $"Auto Batch cooldown -{amountPerLevel * 100f:0.#}% per level (cap 80%, min 1s)",
            SkillEffect.AutoBatchMultiplier => $"Auto Batch rewards x{GaltonNumbers.Format(amountPerLevel)} per level",
            SkillEffect.UnlockBatchEffect => $"Unlocks the {(unlockEffect != null ? unlockEffect.title : "batch")} effect. Assign it to a batch in the Batch setup.{(!string.IsNullOrWhiteSpace(unlockEffect?.description) ? "\n" + unlockEffect.description : "")}",
            SkillEffect.UpgradeBatchEffectChance => $"{(targetEffect != null ? targetEffect.title : "Effect")} trigger chance +{amountPerLevel * 100f:0.#}% per level{(!string.IsNullOrWhiteSpace(targetEffect?.description) ? "\n" + targetEffect.description : "")}",
            SkillEffect.UpgradeBatchEffectPower => $"{(targetEffect != null ? targetEffect.title : "Effect")} power +1 per level ({(targetEffect?.effectType switch { BatchEffectType.Dupliball => "duplicates gain +15% more multiplier", BatchEffectType.BouncyRage => "+1 extra bounce per pin during Rage", BatchEffectType.Overclock => "+20% ball speed & +35% recharge speed", _ => "stronger effect" })})",
            SkillEffect.Custom => "Custom effect", _ => "Per level: +" + GaltonNumbers.Format(amountPerLevel)
        });
        if (board != null && IsBoardSkill) sb.AppendLine($"Board: {board.Rows}/8 rows");
        if (!complete) sb.AppendLine("Cost: $" + GaltonNumbers.Format(GameManager.Instance != null ? GameManager.Instance.GetSkillCost(this, level) : CostAt(level)));
        if (prerequisite != null) sb.AppendLine($"Requires {prerequisite.Title} (Lv {prerequisiteLevel})");
        return sb.ToString().TrimEnd();
    }

    public string DisplaySymbol() => effect switch
    {
        SkillEffect.UnlockBall => !string.IsNullOrEmpty(unlockBall?.Symbol) ? unlockBall.Symbol : "NEW",
        SkillEffect.UnlockBatchEffect => !string.IsNullOrEmpty(RelatedEffect?.symbol) ? RelatedEffect.symbol : "FX",
        SkillEffect.UpgradeBatchEffectChance => (RelatedEffect != null ? RelatedEffect.symbol : "FX") + "%",
        SkillEffect.UpgradeBatchEffectPower => (RelatedEffect != null ? RelatedEffect.symbol : "FX") + "+",
        SkillEffect.AutoLaunch => "AUTO", SkillEffect.AutoBatchValue => "A$", SkillEffect.AutoBatchCount => "A#",
        SkillEffect.AutoBatchSpeed => "A>", SkillEffect.AutoBatchCooldown => "ACD", SkillEffect.AutoBatchMultiplier => "Ax",
        SkillEffect.BallValue => "$", SkillEffect.BallCount => "#", SkillEffect.BallSpeed => ">>",
        SkillEffect.PinBonus => "P+", SkillEffect.SlotBonus => "S+", SkillEffect.BoardRows => "ROW", SkillEffect.SlotMultiplier => "x2",
        SkillEffect.Cooldown => "CD", SkillEffect.RewardMultiplier => "x", SkillEffect.PinTweaker => "<>", SkillEffect.Workshop => "WS",
        SkillEffect.Luck => "LCK", SkillEffect.SplitBatch => "1|2", SkillEffect.UnlockBatch => "B" + Mathf.RoundToInt(amountPerLevel), _ => "?"
    };
}
