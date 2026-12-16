using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Contador de Planos de Constructor ganados por Constructor Balls y gastados en módulos.</summary>
public static class BallPlans
{
    public static event Action Changed;
    public static int Count { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnLoad() { Count = 0; Changed = null; }
    public static void Reset() { Count = 0; Changed?.Invoke(); }
    public static void SetCount(int value) { Count = Math.Max(0, value); Changed?.Invoke(); }
    public static void Add(int amount) { if (amount > 0) { Count = (int)Math.Min(int.MaxValue, (long)Count + amount); Changed?.Invoke(); } }
    public static bool TrySpend(int amount) { if (amount <= 0 || Count < amount) return false; Count -= amount; Changed?.Invoke(); return true; }
}

/// <summary>Inventario de módulos únicos de pin, asignación por pin y mejoras con Planos.</summary>
public class PinModuleInventory : MonoBehaviour
{
    private readonly List<PinModifierDefinition> owned = new List<PinModifierDefinition>();
    private readonly Dictionary<Pin, PinModifierDefinition> equipped = new Dictionary<Pin, PinModifierDefinition>();
    private readonly Dictionary<string, int> moduleLevels = new Dictionary<string, int>(StringComparer.Ordinal);

    public IReadOnlyList<PinModifierDefinition> OwnedModules => owned;
    public int EquippedCount => equipped.Count;
    public event Action Changed;

    public bool Owns(PinModifierDefinition mod) => mod != null && !string.IsNullOrWhiteSpace(mod.id) && ContainsId(mod.id);
    private bool ContainsId(string id) => owned.Exists(x => x != null && string.Equals(x.id, id, StringComparison.Ordinal));
    public int GetModuleUpgradeLevel(PinModifierDefinition mod) => mod != null && !string.IsNullOrWhiteSpace(mod.id) && moduleLevels.TryGetValue(mod.id, out int lv) ? lv : 0;
    public int GetUpgradePlanCost(PinModifierDefinition mod) => mod == null || string.IsNullOrWhiteSpace(mod.id) ? int.MaxValue : 1 + GetModuleUpgradeLevel(mod);
    public double GetModulePowerFactor(PinModifierDefinition mod) => 1d + GetModuleUpgradeLevel(mod) * 0.25d;
    public float GetModuleChanceBonus(PinModifierDefinition mod) => GetModuleUpgradeLevel(mod) * 0.03f;
    public bool CanUpgradeModule(PinModifierDefinition mod) => Owns(mod) && GameManager.Instance != null && GameManager.Instance.WorkshopUnlocked && BallPlans.Count >= GetUpgradePlanCost(mod);

    public bool TryUpgradeModule(PinModifierDefinition mod)
    {
        if (!CanUpgradeModule(mod) || !BallPlans.TrySpend(GetUpgradePlanCost(mod))) return false;
        moduleLevels[mod.id] = GetModuleUpgradeLevel(mod) + 1; Changed?.Invoke(); return true;
    }

    public bool Grant(PinModifierDefinition mod) { if (mod == null || string.IsNullOrWhiteSpace(mod.id) || ContainsId(mod.id)) return false; owned.Add(mod); Changed?.Invoke(); return true; }
    public int Available(PinModifierDefinition mod) { if (mod == null || !owned.Contains(mod)) return 0; foreach (var p in equipped) if (p.Value == mod) return 0; return 1; }

    public bool Equip(Pin pin, PinModifierDefinition mod)
    {
        if (GameManager.Instance == null || !GameManager.Instance.WorkshopUnlocked || pin == null || pin.Modifier == mod || (mod != null && Available(mod) == 0)) return false;
        equipped.Remove(pin); if (mod != null) equipped[pin] = mod;
        pin.SetModifier(mod); Changed?.Invoke(); return true;
    }

    public void ReleaseAll() { foreach (var p in equipped) if (p.Key != null) p.Key.SetModifier(null); equipped.Clear(); Changed?.Invoke(); }
    public void ResetAll() { ReleaseAll(); owned.Clear(); moduleLevels.Clear(); Changed?.Invoke(); }

    public void RestoreEquip(Pin pin, PinModifierDefinition mod)
    {
        if (pin == null || mod == null || !Owns(mod)) return;
        Pin prev = null; foreach (var p in equipped) if (p.Value == mod) { prev = p.Key; break; }
        if (prev != null && prev != pin) { equipped.Remove(prev); prev.SetModifier(null); }
        equipped[pin] = mod; pin.SetModifier(mod); Changed?.Invoke();
    }

    public void ExportSaveState(GameSaveData data)
    {
        if (data == null) return;
        data.ownedModifiers = new List<string>(); data.moduleLevels = new List<IntEntrySaveData>();
        foreach (var m in owned) if (m != null && !string.IsNullOrWhiteSpace(m.id)) data.ownedModifiers.Add(m.id);
        foreach (var p in moduleLevels) if (!string.IsNullOrWhiteSpace(p.Key) && p.Value > 0) data.moduleLevels.Add(new IntEntrySaveData { key = p.Key, value = p.Value });
    }

    public void ImportSaveState(GameSaveData data, BouncyBallySettings settings)
    {
        if (data == null) return; ReleaseAll(); owned.Clear(); moduleLevels.Clear();
        if (data.ownedModifiers != null) foreach (string id in data.ownedModifiers) if (!string.IsNullOrWhiteSpace(id) && !ContainsId(id) && FindDefinition(settings, id) is PinModifierDefinition mod) owned.Add(mod);
        if (data.moduleLevels != null) foreach (var e in data.moduleLevels) if (e != null && !string.IsNullOrWhiteSpace(e.key) && e.value > 0) moduleLevels[e.key] = e.value;
        Changed?.Invoke();
    }

    internal static PinModifierDefinition FindDefinition(BouncyBallySettings settings, string id)
    {
        if (settings?.modifiers == null || string.IsNullOrWhiteSpace(id)) return null;
        foreach (var m in settings.modifiers) if (m != null && string.Equals(m.id, id, StringComparison.Ordinal)) return m;
        return null;
    }
}
