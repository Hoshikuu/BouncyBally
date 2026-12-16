using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Métricas de la partida y retos únicos que conceden núcleos (Tickets) al reclamarlos.</summary>
public class ProgressionSystem : MonoBehaviour
{
    private GameManager game;
    private PinModuleInventory inventory;
    private BouncyBallySettings config;
    private readonly HashSet<string> claimed = new HashSet<string>(StringComparer.Ordinal), usedModules = new HashSet<string>(StringComparer.Ordinal);
    private double earned, bestBatch;
    private long completedBatches, manualBatches, arrivals, edgeArrivals;
    private bool changing;

    public int Tickets { get; private set; }
    public event Action Changed;
    private bool Ready => game != null && inventory != null && config != null;

    public void Initialize(GameManager gm, PinModuleInventory inv, BouncyBallySettings cfg) { if (!changing) { game = gm; inventory = inv; config = cfg; } }
    internal bool IsInitializedFor(GameManager o, PinModuleInventory s, BouncyBallySettings cfg) => Ready && game == o && inventory == s && config == cfg;
    public void NotifyModuleUse(PinModifierDefinition m) { if (!changing && Ready && ProgressionCatalog.Unique(m, config.modifiers, i => i.id) && usedModules.Add(m.id)) RaiseChanged(); }
    public void NotifyEarned(double amt) { if (!changing && Ready && ProgressionCatalog.Finite(amt) && amt > 0d) { earned = amt > double.MaxValue - earned ? double.MaxValue : earned + amt; RaiseChanged(); } }

    public void NotifyBatch(double reward, int count, int edgeCount, bool manual)
    {
        if (changing || !Ready || !ProgressionCatalog.Finite(reward) || reward < 0d || count <= 0 || edgeCount < 0 || edgeCount > count) return;
        bestBatch = Math.Max(bestBatch, reward); completedBatches = Math.Min(long.MaxValue, completedBatches + 1);
        if (manual) manualBatches = Math.Min(long.MaxValue, manualBatches + 1);
        arrivals = arrivals > long.MaxValue - count ? long.MaxValue : arrivals + count;
        edgeArrivals = edgeArrivals > long.MaxValue - edgeCount ? long.MaxValue : edgeArrivals + edgeCount;
        RaiseChanged();
    }

    public double Value(ChallengeDefinition c) => !ValidChallenge(c) ? 0d : c.metric switch
    {
        ChallengeMetric.Earned => earned, ChallengeMetric.BatchValue => bestBatch, ChallengeMetric.ManualBatches => manualBatches,
        ChallengeMetric.EdgeRatio => arrivals > 0 ? (double)edgeArrivals / arrivals : 0d,
        ChallengeMetric.CompletedBatches => completedBatches, ChallengeMetric.DistinctModules => usedModules.Count,
        ChallengeMetric.UnlockedBalls => config.balls?.Count(b => b != null && game.IsBallUnlocked(b)) ?? 0,
        ChallengeMetric.SkillLevels => game.Tree != null && config.skills != null ? config.skills.Where(s => s != null).Sum(s => game.Tree.GetLevel(s)) : 0,
        ChallengeMetric.UnlockedBatches => game.UnlockedBatches, ChallengeMetric.BoardRows => game.Board != null ? game.Board.Rows : 0,
        ChallengeMetric.PrestigeCount => game.PrestigeCount, ChallengeMetric.EdgeLandings => edgeArrivals,
        ChallengeMetric.TotalPinLevels => game.Board != null ? Enumerable.Range(0, game.Board.Rows).Sum(r => game.Board.GetRow(r).Sum(p => p != null ? p.Level : 0)) : 0,
        ChallengeMetric.UnlockedBatchEffects => config.batchEffects?.Count(e => e != null && game.IsBatchEffectUnlocked(e)) ?? 0,
        ChallengeMetric.SplitBatches => game.SplitBatches, _ => 0d
    };

    public bool IsClaimed(ChallengeDefinition c) => ValidChallenge(c) && claimed.Contains(c.id);
    public bool Claim(ChallengeDefinition c) { if (changing || !CanClaim(c)) return false; claimed.Add(c.id); Tickets += c.tickets; RaiseChanged(); return true; }
    public bool TrySpendTickets(int amt) { if (changing || !Ready || amt <= 0 || Tickets < amt) return false; Tickets -= amt; RaiseChanged(); return true; }
    public void AddBonusTickets(int amt) { if (!changing && Ready && amt > 0) { Tickets = Tickets > int.MaxValue - amt ? int.MaxValue : Tickets + amt; RaiseChanged(); } }
    public void ResetRunMetrics() { if (changing) return; earned = bestBatch = 0d; completedBatches = manualBatches = arrivals = edgeArrivals = 0; usedModules.Clear(); RaiseChanged(); }
    public void ResetAll() { if (!changing) { Tickets = 0; claimed.Clear(); ResetRunMetrics(); } }

    public bool CanClaim(ChallengeDefinition c) => ValidChallenge(c) && !claimed.Contains(c.id) && ProgressionCatalog.HasSkill(game, config, c.requiredSkill) &&
        ProgressionCatalog.Finite(c.target) && c.target > 0d && c.minimumSamples >= 0 && c.tickets > 0 && Tickets <= int.MaxValue - c.tickets &&
        (c.metric != ChallengeMetric.EdgeRatio || (c.target <= 1d && arrivals > 0 && arrivals >= c.minimumSamples)) && Value(c) >= c.target;

    public void ExportSaveState(GameSaveData d)
    {
        if (d == null) return; d.tickets = Tickets; d.claimedGoals = new List<string>(claimed); d.usedModules = new List<string>(usedModules);
        d.progEarned = earned; d.progBestBatch = bestBatch; d.progCompletedBatches = (int)Math.Min(int.MaxValue, Math.Max(0L, completedBatches));
        d.progManualBatches = (int)Math.Min(int.MaxValue, Math.Max(0L, manualBatches)); d.progArrivals = (int)Math.Min(int.MaxValue, Math.Max(0L, arrivals));
        d.progEdgeArrivals = (int)Math.Min(int.MaxValue, Math.Max(0L, edgeArrivals));
    }

    public void ImportSaveState(GameSaveData d)
    {
        if (d == null || changing) return; Tickets = Math.Max(0, d.tickets);
        ImportIds(d.claimedGoals, claimed); ImportIds(d.usedModules, usedModules);
        earned = ProgressionCatalog.Finite(d.progEarned) && d.progEarned > 0d ? d.progEarned : 0d; bestBatch = ProgressionCatalog.Finite(d.progBestBatch) && d.progBestBatch > 0d ? d.progBestBatch : 0d;
        completedBatches = Math.Max(0, d.progCompletedBatches); manualBatches = Math.Max(0, d.progManualBatches); arrivals = Math.Max(0, d.progArrivals); edgeArrivals = Math.Max(0, d.progEdgeArrivals);
        RaiseChanged();
    }

    private static void ImportIds(List<string> src, HashSet<string> dst) { dst.Clear(); if (src != null) foreach (string id in src) if (!string.IsNullOrWhiteSpace(id)) dst.Add(id); }
    private bool ValidChallenge(ChallengeDefinition c) => Ready && ProgressionCatalog.Unique(c, config.challenges, i => i.id) && c.metric >= ChallengeMetric.Earned && c.metric <= ChallengeMetric.SplitBatches;
    private void RaiseChanged() { changing = true; try { ProgressionCatalog.InvokeSafe(Changed); } finally { changing = false; } }
}

internal static class ProgressionCatalog
{
    internal static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    internal static bool Contains<T>(T item, T[] catalog) where T : UnityEngine.Object => item != null && catalog != null && Array.IndexOf(catalog, item) >= 0;
    internal static bool HasSkill(GameManager g, BouncyBallySettings cfg, SkillDefinition s) => ReferenceEquals(s, null) || (g != null && cfg != null && s != null && Contains(s, cfg.skills) && g.Tree != null && g.Tree.GetLevel(s) > 0);
    internal static void InvokeSafe(Action evt) { if (evt != null) foreach (Action l in evt.GetInvocationList()) { try { l(); } catch (Exception e) { Debug.LogException(e); } } }

    internal static bool Unique<T>(T item, T[] catalog, Func<T, string> id) where T : UnityEngine.Object
    {
        if (item == null || catalog == null || string.IsNullOrWhiteSpace(id(item))) return false;
        int matches = 0; bool member = false;
        foreach (T e in catalog) if (e != null && string.Equals(id(e), id(item), StringComparison.Ordinal)) { matches++; if (e == item) member = true; }
        return member && matches == 1;
    }
}
