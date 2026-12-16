using UnityEngine;

// Conservar los valores numéricos explícitos (10..15) para no romper assets .asset existentes.
public enum PinModifierEffect
{
    AddBonus, LuckyBonus, Echo, Streak, Alternating, Chain, GoldenTouch, Splitter, Accelerator, Capacitor,
    Magnet = 10, Nova = 11, Gravity = 12, Mirror = 13, Vortex = 14, Jackpot = 15
}

/// <summary>Módulo equipable de pin con regla especial, símbolo y color identificativo.</summary>
[CreateAssetMenu(menuName = "Bouncy Bally/Pin Modifier")]
public class PinModifierDefinition : ScriptableObject
{
    public string id, title = "New Pin", symbol = "+";
    [TextArea] public string description;
    public Sprite icon;
    public Color color = Color.cyan;
    public PinModifierEffect effect;
    [Min(0)] public double amount = 1;
    [Range(0, 1)] public float chance = 0.2f;
    [Min(1)] public int hitThreshold = 3;
    [Range(0, 1)] public float biasSynergy = 0.25f;
}
