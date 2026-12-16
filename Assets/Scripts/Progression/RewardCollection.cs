using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Sistema de cápsulas gacha sin repetición ponderado por suerte del jugador.</summary>
public class RewardCollection : MonoBehaviour
{
    private GameManager game;
    private PinModuleInventory inventory;
    private ProgressionSystem progress;
    private BouncyBallySettings config;
    private readonly HashSet<string> claimed = new HashSet<string>(StringComparer.Ordinal);
    private readonly List<string> claimedOrder = new List<string>();
    private bool opening;

    public event Action Changed;
    private bool Ready => game != null && inventory != null && progress != null && config != null && progress.IsInitializedFor(game, inventory, config);

    public void Initialize(GameManager gm, PinModuleInventory inv, ProgressionSystem prog, BouncyBallySettings cfg) { if (!opening) { game = gm; inventory = inv; progress = prog; config = cfg; } }
    public int Remaining(GachaDefinition g) => Pool(g).Count;
    public bool CanAffordWithTickets(GachaDefinition g) => ValidGacha(g) && g.ticketCost > 0 && progress.Tickets >= g.ticketCost;
    public bool CanOpen(GachaDefinition g) => CanPay(g) && Pool(g).Count > 0;
    public void FillRemainingTitles(GachaDefinition g, List<string> titles) { if (titles == null) return; titles.Clear(); foreach (var r in Pool(g)) if (!string.IsNullOrEmpty(r?.title)) titles.Add(r.title); }
    public void ExportSaveState(GameSaveData d) { if (d != null) d.claimedRewards = new List<string>(claimedOrder); }
    public void ResetAll() { claimed.Clear(); claimedOrder.Clear(); ProgressionCatalog.InvokeSafe(Changed); }

    public float Chance(GachaDefinition gacha, RewardDefinition reward)
    {
        List<RewardDefinition> pool = Pool(gacha); if (pool.Count == 0) return 0f;
        double maxW = MaxWeight(pool), total = 0d, targetW = 0d;
        foreach (RewardDefinition item in pool) { double w = EffectiveWeight(item, maxW); total += w; if (item == reward) targetW = w; }
        return total > 0d ? (float)(targetW / total) : 0f;
    }

    public bool TryOpen(GachaDefinition gacha, out RewardDefinition reward)
    {
        reward = null; if (opening) return false; opening = true;
        try
        {
            if (!CanPay(gacha)) return false;
            List<RewardDefinition> pool = Pool(gacha); if (pool.Count == 0) return false;
            for (int i = pool.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); }
            double maxW = MaxWeight(pool), total = 0d, cumulative = 0d;
            foreach (var item in pool) total += EffectiveWeight(item, maxW);
            double roll = UnityEngine.Random.value * total;
            RewardDefinition selected = pool[pool.Count - 1];
            foreach (var item in pool) if ((cumulative += EffectiveWeight(item, maxW)) > roll) { selected = item; break; }
            claimed.Add(selected.id); claimedOrder.Add(selected.id);
            if (!progress.TrySpendTickets(gacha.ticketCost)) { claimed.Remove(selected.id); claimedOrder.Remove(selected.id); return false; }
            game.ApplyCollectionReward(selected); reward = selected; ProgressionCatalog.InvokeSafe(Changed); return true;
        }
        finally { opening = false; }
    }

    private static double MaxWeight(List<RewardDefinition> pool) { double m = 0d; foreach (var r in pool) m = Math.Max(m, r.weight); return m; }
    private double EffectiveWeight(RewardDefinition item, double maxW) { float luck = game != null ? game.GetLuck() : 0f; return luck <= 0f || maxW <= 0d || item.weight >= maxW ? item.weight : item.weight * (1d + luck * (1d - item.weight / maxW)); }
    private bool CanPay(GachaDefinition g) => ValidGacha(g) && game.WorkshopUnlocked && ProgressionCatalog.HasSkill(game, config, g.requiredSkill) && CanAffordWithTickets(g);
    private bool ValidGacha(GachaDefinition g) => Ready && ProgressionCatalog.Unique(g, config.gachas, i => i.id);

    private List<RewardDefinition> Pool(GachaDefinition gacha)
    {
        var pool = new List<RewardDefinition>(); if (!ValidGacha(gacha) || gacha.rewards == null) return pool;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in gacha.rewards) if (ValidReward(item) && !claimed.Contains(item.id) && seen.Add(item.id) && game.CanGrantCollectionReward(item)) pool.Add(item);
        return pool;
    }

    private bool ValidReward(RewardDefinition r)
    {
        if (r == null || string.IsNullOrWhiteSpace(r.id) || !ProgressionCatalog.Finite(r.weight) || r.weight <= 0f || !ProgressionCatalog.Finite(r.amount) || r.amount <= 0d) return false;
        foreach (GachaDefinition g in config.gachas) if (g?.rewards != null) foreach (RewardDefinition o in g.rewards) if (o != null && o != r && string.Equals(o.id, r.id, StringComparison.Ordinal)) return false;
        if (r.effect == CollectionRewardEffect.Modifier) return ProgressionCatalog.Unique(r.modifier, config.modifiers, i => i.id);
        if (r.effect == CollectionRewardEffect.UnlockBall) return ProgressionCatalog.Contains(r.ball, config.balls);
        return r.effect >= CollectionRewardEffect.BallValue && r.effect <= CollectionRewardEffect.BonusPlans && (ReferenceEquals(r.ball, null) || ProgressionCatalog.Contains(r.ball, config.balls));
    }

    public void ImportSaveState(GameSaveData data)
    {
        if (data == null) return; claimed.Clear(); claimedOrder.Clear();
        if (data.claimedRewards != null) foreach (string id in data.claimedRewards) if (!string.IsNullOrWhiteSpace(id) && claimed.Add(id)) claimedOrder.Add(id);
        ProgressionCatalog.InvokeSafe(Changed);
    }
}
