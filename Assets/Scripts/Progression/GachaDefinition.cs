using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

/// <summary>Catálogo cerrado de cápsula Gacha: coste en núcleos, requisito y bolsa de premios ponderada.</summary>
[CreateAssetMenu(menuName = "Bouncy Bally/Gacha")]
[MovedFrom(true, sourceNamespace: "", sourceAssembly: "Assembly-CSharp", sourceClassName: "CapsuleDefinition")]
public class GachaDefinition : ScriptableObject
{
    public string id, title = "New Capsule";
    public Color color = Color.cyan;
    [Min(1)] public int ticketCost = 1;
    public SkillDefinition requiredSkill;
    public RewardDefinition[] rewards;
}
