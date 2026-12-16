using UnityEngine;

public enum BatchEffectType { Dupliball = 0, BouncyRage = 1, Overclock = 2 }

/// <summary>Configura un efecto especial de tanda que puede activarse cuando una bola golpea un pin.</summary>
[CreateAssetMenu(menuName = "Bouncy Bally/Batch Effect")]
public class BatchEffectDefinition : ScriptableObject
{
    [Header("Identity")]
    public string id = "effect_new", title = "New Effect", symbol = "FX";
    [TextArea(2, 4)] public string description;
    public Sprite icon;
    public Color color = Color.white;
    public BatchEffectType effectType;
    public bool startsUnlocked;

    [Header("Trigger Chance (per pin hit)")]
    [Range(0f, 1f)] public float baseChance = 0.01f;
    [Tooltip("Probabilidad extra por segundo mientras está asignado y en reposo; se reinicia al activarse.")]
    [Min(0f)] public float pityGainPerSecond;
    [Range(0f, 1f)] public float maxEffectiveChance = 0.35f;

    [Header("Timed Effects")]
    [Min(0f)] public float duration = 6f;

    [Header("Bouncy Rage")]
    [Min(0)] public int extraBounces = 1;
    [Min(1f)] public float extraBounceTriggerBoost = 1.5f;

    [Header("Dupliball")]
    [Range(0f, 1f)] public float duplicateGainFactor = 0.5f;
    [Range(0.05f, 1f)] public float duplicateAlpha = 0.55f;

    [Header("Overclock")]
    [Min(1f)] public float overclockSpeedMultiplier = 1.6f, overclockRechargeMultiplier = 2f;

    public bool IsTimed => effectType != BatchEffectType.Dupliball;
}
