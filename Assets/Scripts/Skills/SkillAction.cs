using UnityEngine;

/// <summary>Extensión opcional para habilidades personalizadas; el árbol valida y cobra antes de Apply.</summary>
public abstract class SkillAction : ScriptableObject
{
    public virtual bool CanApply(GameManager game, SkillDefinition skill) => game != null;
    public abstract void Apply(GameManager game, SkillDefinition skill);
}
