using UnityEngine;

public enum CollectionRewardEffect
{
    Modifier = 0, BallValue = 1, RewardFactor = 2, PinBonus = 3, SlotBonus = 4,
    UnlockBall = 5, LuckBonus = 6, CooldownBoost = 7, BallSpeed = 8, BonusPlans = 9
}

/// <summary>Premio único compartido entre cápsulas Gacha; su ID evita duplicados al abrir cajas.</summary>
[CreateAssetMenu(menuName = "Bouncy Bally/Reward")]
public class RewardDefinition : ScriptableObject
{
    public string id, title = "New Reward";
    [TextArea] public string description;
    public CollectionRewardEffect effect;
    public PinModifierDefinition modifier;
    public BallDefinition ball;
    [Min(.01f)] public double amount = 1;
    [Min(.01f)] public float weight = 1;
}
