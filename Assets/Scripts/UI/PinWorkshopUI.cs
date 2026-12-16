using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>Panel del Taller de Pines: selección, ajuste direccional, mejoras por lote, módulos y mejora con Planos.</summary>
public class PinWorkshopUI : MonoBehaviour
{
    public enum UpgradeMode { SmartFive, SinglePin, WholeRow, MaxBoard }

    [SerializeField] private GameManager game;
    [SerializeField] private GamePresentation presentation;
    [SerializeField] private PinModuleInventory inventory;
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text detail, leftText, rightText, upgradeText, emptyText, modeLabel, plansText, upgradeModuleText;
    [SerializeField] private Button left, right, upgrade, closeButton, removeButton, cancelButton, modeButton, upgradeModuleButton;
    [FormerlySerializedAs("capsulesButton")] [SerializeField] private Button gachaButton;
    [SerializeField] private UIListRow moduleRowPrefab;
    [SerializeField] private Transform moduleListContent;
    [SerializeField] private UIHoldRepeater upgradeHoldRepeater;

    private readonly List<(PinModifierDefinition mod, UIListRow view)> moduleRows = new List<(PinModifierDefinition, UIListRow)>();
    private Pin selected; private PinModifierDefinition armed; private bool placing, initialized; private UpgradeMode mode = UpgradeMode.SmartFive;
    public bool IsOpen => root != null && root.activeSelf;
    private bool GateWorkshop => initialized && game != null && inventory != null && game.WorkshopUnlocked;

    public bool Initialize()
    {
        if (initialized) return true;
        if (game == null || game.Board == null || presentation == null || inventory == null || root == null) return false;

        if (moduleRowPrefab != null && moduleListContent != null && game.Settings?.modifiers != null)
            foreach (PinModifierDefinition mod in game.Settings.modifiers) if (mod != null)
            {
                UIListRow view = Instantiate(moduleRowPrefab, moduleListContent); view.name = string.IsNullOrWhiteSpace(mod.title) ? mod.name : mod.title;
                view.button?.onClick.AddListener(() => { if (GateWorkshop && IsOpen && inventory.Available(mod) > 0) { armed = mod; placing = true; RefreshDetail(); } });
                view.gameObject.SetActive(false); moduleRows.Add((mod, view));
            }

        left?.onClick.AddListener(() => Tune(-1)); right?.onClick.AddListener(() => Tune(1));
        upgrade?.onClick.AddListener(ExecuteUpgrade); closeButton?.onClick.AddListener(Close);
        gachaButton?.onClick.AddListener(() => { if (GateWorkshop && IsOpen) presentation.OpenGacha(); });
        removeButton?.onClick.AddListener(() => { if (GateWorkshop && IsOpen) { armed = null; placing = true; RefreshDetail(); } });
        cancelButton?.onClick.AddListener(CancelPlacement);
        modeButton?.onClick.AddListener(() => { mode = (UpgradeMode)(((int)mode + 1) % 4); RefreshDetail(); });
        upgradeModuleButton?.onClick.AddListener(UpgradeSelectedModule);

        if (upgradeHoldRepeater != null) upgradeHoldRepeater.onRepeat = ExecuteUpgrade;
        game.MoneyChanged += Refresh; game.ProgressChanged += Refresh; game.Board.Changed += Refresh; inventory.Changed += Refresh; BallPlans.Changed += Refresh;
        initialized = true; Close(); Refresh(); return true;
    }

    public void Open() { if (Initialize() && GateWorkshop) { root.SetActive(true); root.transform.SetAsLastSibling(); Refresh(); } }
    public void Close() { if (selected != null) { selected.SetSelected(false); selected.OnPointerExit(null); } selected = null; CancelPlacement(); if (root != null) root.SetActive(false); }
    public void CancelPlacement() { placing = false; armed = null; if (initialized) RefreshDetail(); }

    public bool Select(Pin pin)
    {
        if (!GateWorkshop || !IsOpen || pin == null) return false; bool placed = placing;
        if (selected != null) selected.SetSelected(false); selected = pin; selected.SetSelected(true);
        if (placed) { PinModifierDefinition mod = armed; CancelPlacement(); if (inventory.Equip(pin, mod)) SoundManager.PlayPinUpgrade(); }
        Refresh(); return placed;
    }

    private void ExecuteUpgrade()
    {
        if (!GateWorkshop || !IsOpen || game.Board == null) return;
        switch (mode)
        {
            case UpgradeMode.SinglePin: if (selected != null) selected.TryUpgrade(); else game.Board.TryUpgradeSmart(1); break;
            case UpgradeMode.SmartFive: int bought = 0; if (selected != null && selected.CanUpgrade) for (int i = 0; i < 5 && selected.CanUpgrade; i++) if (selected.TryUpgrade()) bought++; if (bought == 0) game.Board.TryUpgradeSmart(5); break;
            case UpgradeMode.WholeRow: int row = selected != null ? game.Board.GetPinRow(selected) : game.Board.GetCheapestUpgradableRow(); if (row >= 0) game.Board.TryUpgradeRow(row); break;
            case UpgradeMode.MaxBoard: game.Board.TryUpgradeMaxAffordable(); break;
        }
        Refresh();
    }

    private PinModifierDefinition ResolveUpgradeModuleTarget()
    {
        if (inventory == null) return null; if (selected?.Modifier != null && inventory.Owns(selected.Modifier)) return selected.Modifier;
        PinModifierDefinition best = null; int bestCost = int.MaxValue;
        foreach (PinModifierDefinition mod in inventory.OwnedModules) if (mod != null && inventory.GetUpgradePlanCost(mod) is int c && c < bestCost) { bestCost = c; best = mod; }
        return best;
    }

    private void UpgradeSelectedModule() { if (GateWorkshop && IsOpen && ResolveUpgradeModuleTarget() is PinModifierDefinition t && inventory.TryUpgradeModule(t)) { SoundManager.PlaySkillBuy(); Refresh(); } }
    private void Tune(int dir) { if (GateWorkshop && IsOpen && selected != null) { selected.TryTune(dir); Refresh(); } }

    public void Refresh()
    {
        if (!initialized || root == null) return;
        bool unlocked = GateWorkshop; if (!unlocked) Close();
        RefreshInventory(unlocked); RefreshDetail();
        removeButton.interactable = unlocked; cancelButton.interactable = unlocked && placing;
        gachaButton.gameObject.SetActive(game.Settings.gachas != null && game.Settings.gachas.Length > 0);
        gachaButton.interactable = unlocked && presentation != null;
    }

    private void RefreshInventory(bool unlocked)
    {
        bool any = false;
        foreach (var (mod, view) in moduleRows)
        {
            bool owned = inventory != null && mod != null && inventory.Owns(mod); view.gameObject.SetActive(owned); if (!owned) continue; any = true;
            bool avail = inventory.Available(mod) > 0; view.button.interactable = unlocked && avail; int lv = inventory.GetModuleUpgradeLevel(mod);
            if (view.icon != null) view.icon.color = avail ? mod.color : Color.Lerp(mod.color, GaltonTheme.SurfaceDeep, 0.55f);
            if (view.titleText != null) { view.titleText.text = $"{mod.symbol}  {mod.title}{(lv > 0 ? " +Lv " + lv : "")}{(avail ? "" : " - EQUIPPED")}"; view.titleText.color = avail ? GaltonTheme.Ink : GaltonTheme.Muted; }
        }
        emptyText.gameObject.SetActive(!any);
    }

    private void RefreshDetail()
    {
        if (!initialized) return; bool unlocked = GateWorkshop, has = selected != null; GaltonBoard board = game?.Board;
        if (placing) detail.text = armed != null ? armed.description : "CLICK A PIN TO REMOVE ITS MODULE";
        else if (has) { int lv = selected.Modifier != null && inventory != null ? inventory.GetModuleUpgradeLevel(selected.Modifier) : 0; detail.text = $"Lv {selected.Level} | L {selected.LeftChance * 100f:0}%  R {selected.RightChance * 100f:0}%\nBonus +{GaltonNumbers.Format(selected.MultiplierBonus)}{(selected.Modifier != null ? $" | {selected.Modifier.title}{(lv > 0 ? " +Lv " + lv : "")}" : "")}\n<size=14>Shift+Click: Row | Ctrl+Click: Max All</size>"; }
        else { Pin cheap = board?.GetCheapestUpgradablePin(); detail.text = $"BULK UPGRADE READY\n{(cheap != null ? $"Next lowest pin: Lv {cheap.Level} (${GaltonNumbers.Format(cheap.UpgradeCost)})\n" : "")}<size=14>Click or Hold UPGRADE | Shift+Click pin: Row</size>"; }

        if (modeLabel != null) modeLabel.text = mode == UpgradeMode.SinglePin ? "x1 PIN" : mode == UpgradeMode.SmartFive ? "UPGRADE x5" : mode == UpgradeMode.WholeRow ? "ROW" : "MAX ALL";
        bool canAct = false; string actLabel = "UPGRADE";
        if (unlocked && board != null)
        {
            Pin cheapest = board.GetCheapestUpgradablePin();
            switch (mode)
            {
                case UpgradeMode.SinglePin: Pin t = has ? selected : cheapest; canAct = t != null && t.CanUpgrade; actLabel = t != null ? "UPGRADE $" + GaltonNumbers.Format(t.UpgradeCost) : "UPGRADE"; break;
                case UpgradeMode.SmartFive: Pin s = has && selected.CanUpgrade ? selected : cheapest; canAct = s != null && s.CanUpgrade; actLabel = s != null ? $"UPGRADE x5 (${GaltonNumbers.Format(s.UpgradeCost)}+)" : "UPGRADE x5"; break;
                case UpgradeMode.WholeRow: int row = has ? board.GetPinRow(selected) : board.GetCheapestUpgradableRow(); canAct = row >= 0 && board.CanUpgradeRow(row); actLabel = row >= 0 ? $"ROW {row + 1} ${GaltonNumbers.Format(board.GetRowCost(row))}" : "ROW"; break;
                case UpgradeMode.MaxBoard: canAct = cheapest != null && cheapest.CanUpgrade; actLabel = canAct ? $"MAX ALL (${GaltonNumbers.Format(cheapest.UpgradeCost)}+)" : "MAX ALL"; break;
            }
        }
        GaltonTheme.StyleButton(upgrade, upgradeText, actLabel, canAct ? GaltonTheme.Emerald : GaltonTheme.CardSurface, canAct ? GaltonTheme.Ink : GaltonTheme.Muted, canAct);
        bool tuneUnlocked = unlocked && game.PinTweakerUnlocked;
        ApplyTuneButton(left, leftText, "LEFT", -1, tuneUnlocked, has); ApplyTuneButton(right, rightText, "RIGHT", 1, tuneUnlocked, has);
        cancelButton.interactable = unlocked && placing;
        if (plansText != null) plansText.text = "PLANS: " + BallPlans.Count;
        if (upgradeModuleButton != null && upgradeModuleText != null)
        {
            PinModifierDefinition mod = inventory != null ? ResolveUpgradeModuleTarget() : null; bool canMod = unlocked && mod != null && inventory.CanUpgradeModule(mod);
            int cost = mod != null ? inventory.GetUpgradePlanCost(mod) : 0, lv = mod != null ? inventory.GetModuleUpgradeLevel(mod) : 0;
            GaltonTheme.StyleButton(upgradeModuleButton, upgradeModuleText, mod != null ? $"UPGRADE {mod.symbol} +Lv{lv + 1} ({cost} {(cost == 1 ? "PLAN" : "PLANS")})" : "NO MODULES OWNED",
                canMod ? GaltonTheme.Emerald : GaltonTheme.CardSurface, canMod ? GaltonTheme.Ink : GaltonTheme.Muted, canMod);
        }
    }

    private void ApplyTuneButton(Button btn, TMP_Text lbl, string dirName, int dir, bool tuneUnlocked, bool has)
    {
        bool can = tuneUnlocked && has && selected.CanTune(dir); double cost = tuneUnlocked && has ? selected.TuningCost(dir) : 0d; bool isMax = tuneUnlocked && has && double.IsInfinity(cost);
        GaltonTheme.StyleButton(btn, lbl, $"{dirName}\n{(!tuneUnlocked ? "LOCKED" : has ? (isMax ? "MAX" : "$" + GaltonNumbers.Format(cost)) : "")}",
            isMax ? GaltonTheme.Gold : !tuneUnlocked ? GaltonTheme.Locked : GaltonTheme.CardSurface, isMax ? GaltonTheme.Background : !tuneUnlocked ? GaltonTheme.LockedText : can ? GaltonTheme.Ink : GaltonTheme.Muted, can);
    }

    private void OnDestroy() { if (!initialized) return; initialized = false; if (inventory != null) inventory.Changed -= Refresh; BallPlans.Changed -= Refresh; if (game != null) { game.MoneyChanged -= Refresh; game.ProgressChanged -= Refresh; if (game.Board != null) game.Board.Changed -= Refresh; } Close(); }
}
