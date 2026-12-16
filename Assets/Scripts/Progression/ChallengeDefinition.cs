using UnityEngine;

// Conservar los valores numéricos (0..14) para no romper assets de Goals existentes.
public enum ChallengeMetric
{
    Earned = 0, BatchValue = 1, ManualBatches = 2, EdgeRatio = 3, CompletedBatches = 4, DistinctModules = 5,
    UnlockedBalls = 6, SkillLevels = 7, UnlockedBatches = 8, BoardRows = 9, PrestigeCount = 10,
    EdgeLandings = 11, TotalPinLevels = 12, UnlockedBatchEffects = 13, SplitBatches = 14
}

/// <summary>Reto u objetivo de una sola reclamación; otorga núcleos (Tickets) para abrir cápsulas.</summary>
[CreateAssetMenu(menuName = "Bouncy Bally/Goal")]
public class ChallengeDefinition : ScriptableObject
{
    public string id, title = "New Goal";
    [TextArea] public string description;
    public ChallengeMetric metric;
    [Min(.01f)] public double target = 1;
    [Min(0)] public int minimumSamples;
    [Min(1)] public int tickets = 1;
    public SkillDefinition requiredSkill;
}
