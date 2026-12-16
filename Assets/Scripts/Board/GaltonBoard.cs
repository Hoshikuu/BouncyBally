using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Genera la pirámide de pines, ajusta el encuadre a cámara, gestiona mejoras y multiplica ranuras.</summary>
[DefaultExecutionOrder(-100)]
public class GaltonBoard : MonoBehaviour
{
    public const int MaxRows = 8;
    [Range(1, MaxRows)] [SerializeField] private int rows = 3;
    [Min(0.1f)] [SerializeField] private float horizontalSpacing = 1f, verticalSpacing = 0.85f;
    [SerializeField] private float topY = 3f;
    [SerializeField] private bool centerOnCamera = true;
    [SerializeField] private Pin pinPrefab;
    [SerializeField] private SlotView[] slotViews;
    [SerializeField] private int[] multipliers = { 2, 1, 1, 2 };
    [SerializeField] private GaltonColors colorPalette;

    private readonly List<Pin[]> pins = new List<Pin[]>();
    private int initialRows, requestedRows, slotUpgradeLevel;
    private float spacingX, spacingY, layoutTop, lastAspect, lastCameraSize;
    private Vector3 layoutCenter;
    private GaltonEffects cachedEffects;
    private Camera cachedMainCamera;

    public int Rows => rows;
    public int RequestedRows => requestedRows;
    public GaltonColors Colors => colorPalette;
    public GaltonEffects Effects => cachedEffects != null ? cachedEffects : (cachedEffects = GetComponent<GaltonEffects>());
    private Camera MainCamera => cachedMainCamera != null && cachedMainCamera.isActiveAndEnabled ? cachedMainCamera : (cachedMainCamera = Camera.main);
    public bool CanExpand => requestedRows < MaxRows;
    public event Action Changed;

    private void Awake() { rows = Mathf.Clamp(BouncyBallySettings.Current != null ? BouncyBallySettings.Current.startingRows : rows, 1, MaxRows); initialRows = requestedRows = rows; }
    private void Start() => RebuildBoard(rows, 0, false);
    public void RequestExpansion() { if (CanExpand) { requestedRows++; Changed?.Invoke(); } }
    internal void NotifyPinUpgrade() => Changed?.Invoke();
    public void UpgradeSlots() { slotUpgradeLevel++; RefreshSlots(); Changed?.Invoke(); }
    public void ResetRun(int extraRows = 0) => RebuildBoard(Mathf.Clamp(initialRows + extraRows, 1, MaxRows), 0, true);

    public void ApplyPendingExpansion()
    {
        Camera cam = MainCamera;
        if (rows == requestedRows && (cam == null || (cam.aspect == lastAspect && cam.orthographicSize == lastCameraSize))) return;
        rows = requestedRows; UpdateLayout(); AddMissingRows();
        for (int r = 0; r < pins.Count; r++) for (int c = 0; c < pins[r].Length; c++) pins[r][c].transform.position = GetPinPosition(r, c);
        RefreshSlots(); Changed?.Invoke();
    }

    private void RebuildBoard(int targetRows, int targetSlotLevel, bool clearExisting)
    {
        if (clearExisting) { foreach (var row in pins) foreach (var pin in row) if (pin != null) { pin.gameObject.SetActive(false); Destroy(pin.gameObject); } pins.Clear(); }
        rows = requestedRows = targetRows; slotUpgradeLevel = targetSlotLevel;
        UpdateLayout(); AddMissingRows(); RefreshSlots(); if (clearExisting) Changed?.Invoke();
    }

    private void AddMissingRows()
    {
        while (pins.Count < rows)
        {
            int r = pins.Count; Pin[] layer = new Pin[r + 1];
            for (int c = 0; c < layer.Length; c++) { Pin p = Instantiate(pinPrefab, GetPinPosition(r, c), Quaternion.identity, transform); p.BindBoard(this); p.SetColorPalette(colorPalette); layer[c] = p; }
            pins.Add(layer);
        }
    }

    private void UpdateLayout()
    {
        spacingX = horizontalSpacing; spacingY = verticalSpacing; layoutTop = topY; layoutCenter = transform.position;
        Camera cam = MainCamera; if (!centerOnCamera || cam == null || !cam.orthographic) return;
        lastAspect = cam.aspect; lastCameraSize = cam.orthographicSize;
        float vh = cam.orthographicSize * 2f, vw = vh * cam.aspect; var cfg = BouncyBallySettings.Current;
        float fit = Mathf.Min(1.35f, vw * (cfg != null ? cfg.boardWidth : 0.78f) / (rows * horizontalSpacing + 4.4f), vh * (cfg != null ? cfg.boardHeight : 0.84f) / (rows * verticalSpacing + 1.6f));
        spacingX *= fit; spacingY *= fit; layoutCenter = new Vector3(cam.transform.position.x, cam.transform.position.y, transform.position.z);
        layoutTop = (rows * spacingY - 0.7f) * 0.5f;
    }

    public void ExportSaveState(GameSaveData d)
    {
        if (d == null) return; d.boardRows = rows; d.slotUpgradeLevel = slotUpgradeLevel; d.pins = new List<PinSaveData>();
        for (int r = 0; r < pins.Count; r++) for (int c = 0; c < pins[r].Length; c++)
            if (pins[r][c] is Pin p) d.pins.Add(new PinSaveData { row = r, col = c, level = p.Level, tuningStep = p.TuningStep, tuningPurchases = p.TuningPurchases, modifierId = p.Modifier != null ? p.Modifier.id : string.Empty });
    }

    public void ImportSaveState(GameSaveData d, PinModuleInventory inv, BouncyBallySettings cfg)
    {
        if (d == null) return; inv?.ReleaseAll();
        RebuildBoard(Mathf.Clamp(d.boardRows, Math.Max(1, initialRows), MaxRows), Math.Max(0, d.slotUpgradeLevel), true);
        if (d.pins != null) foreach (PinSaveData p in d.pins)
        {
            if (p == null || p.row < 0 || p.row >= pins.Count || p.col < 0 || p.col >= pins[p.row].Length) continue;
            Pin pin = pins[p.row][p.col]; pin.RestoreState(p.level, p.tuningStep, p.tuningPurchases);
            if (!string.IsNullOrEmpty(p.modifierId) && inv != null && PinModuleInventory.FindDefinition(cfg, p.modifierId) is PinModifierDefinition mod) inv.RestoreEquip(pin, mod);
        }
        Changed?.Invoke();
    }

    public void EndBatch(int id) { foreach (var row in pins) foreach (var pin in row) pin.ForgetBatch(id); }
    public Pin GetPin(int row, int col) => pins[row][col];
    public IReadOnlyList<Pin> GetRow(int row) => pins[row];
    public int GetPinRow(Pin target) { if (target != null) for (int r = 0; r < pins.Count; r++) if (Array.IndexOf(pins[r], target) >= 0) return r; return -1; }

    public Pin GetCheapestUpgradablePin()
    {
        Pin best = null; double bestCost = double.PositiveInfinity;
        foreach (var row in pins) foreach (var p in row)
            if (p != null && p.BonusPerLevel > 0d && !double.IsNaN(p.UpgradeCost) && !double.IsInfinity(p.UpgradeCost) &&
                (best == null || p.UpgradeCost < bestCost || (Math.Abs(p.UpgradeCost - bestCost) < 0.01d && p.Level < best.Level))) { best = p; bestCost = p.UpgradeCost; }
        return best;
    }

    public int GetCheapestUpgradableRow()
    {
        int best = -1; double bestCost = double.PositiveInfinity;
        for (int r = 0; r < pins.Count; r++) { double c = GetRowCost(r); if (!double.IsNaN(c) && !double.IsInfinity(c) && (best < 0 || c < bestCost)) { best = r; bestCost = c; } }
        return best;
    }

    public int TryUpgradeSmart(int max = 1)
    {
        if (GameManager.Instance == null || !GameManager.Instance.WorkshopUnlocked || max <= 0) return 0;
        int bought = 0;
        for (int i = 0; i < max; i++) { Pin p = GetCheapestUpgradablePin(); if (p == null || !p.CanUpgrade || !GameManager.Instance.TrySpendMoney(p.UpgradeCost)) break; p.IncreaseLevel(); p.PlayImpact(); bought++; }
        if (bought > 0) Changed?.Invoke(); return bought;
    }

    public int TryUpgradeMaxAffordable(int safetyCap = 200) => TryUpgradeSmart(safetyCap);
    public double GetRowCost(int row) { if (row < 0 || row >= pins.Count) return double.PositiveInfinity; double t = 0d; foreach (Pin p in pins[row]) t += p.UpgradeCost; return t; }
    public bool CanUpgradeRow(int row) => TryValidateRowCost(row, out _);

    private bool TryValidateRowCost(int row, out double cost)
    {
        cost = double.PositiveInfinity; if (row < 0 || row >= pins.Count || GameManager.Instance == null || !GameManager.Instance.WorkshopUnlocked) return false;
        foreach (Pin p in pins[row]) if (p.BonusPerLevel <= 0d) return false;
        cost = GetRowCost(row); return !double.IsInfinity(cost) && !double.IsNaN(cost) && GameManager.Instance.Money >= cost;
    }

    public bool TryUpgradeRow(int row) { if (!TryValidateRowCost(row, out double cost) || !GameManager.Instance.TrySpendMoney(cost)) return false; foreach (Pin p in pins[row]) { p.IncreaseLevel(); p.PlayImpact(); } Changed?.Invoke(); return true; }

    private void RefreshSlots()
    {
        var cfg = BouncyBallySettings.Current;
        for (int col = 0; col < slotViews.Length; col++)
        {
            bool vis = col <= rows; slotViews[col].gameObject.SetActive(vis); if (!vis) continue;
            slotViews[col].transform.position = GetSlotPosition(col);
            slotViews[col].Setup(GetMultiplier(col), colorPalette, spacingX * (cfg != null ? cfg.slotWidthRatio : 0.96f), cfg != null ? cfg.slotHeight : 0.48f);
        }
    }

    public void NotifySlotLand(int col) { if (slotViews != null && col >= 0 && col < slotViews.Length && slotViews[col] != null && slotViews[col].gameObject.activeSelf) slotViews[col].PlayLand(col == 0 || col == rows); }
    public Vector3 GetPinPosition(int row, int col) => layoutCenter + new Vector3((col - row * 0.5f) * spacingX, layoutTop - row * spacingY, 0f);
    public Vector3 GetSlotPosition(int col) => layoutCenter + new Vector3((col - rows * 0.5f) * spacingX, layoutTop - rows * spacingY, 0f);
    public Vector3 GetSpawnPosition(float margin = 1f) { Vector3 top = GetPinPosition(0, 0); Camera cam = MainCamera; if (cam == null) return top + Vector3.up * (10f + margin); Vector3 vp = cam.WorldToViewportPoint(top); vp.y = 1f; return cam.ViewportToWorldPoint(vp) + cam.transform.up * margin; }

    public double GetMultiplier(int column)
    {
        if (column < 0 || column > rows) return 1d;
        int dist = Math.Min(column, rows - column); double baseMult;
        if (multipliers == null || multipliers.Length == 0) baseMult = Math.Pow(2d, dist);
        else if (rows == initialRows && column < multipliers.Length) baseMult = Math.Max(1, multipliers[column]);
        else { double outer = Math.Max(1, multipliers[0]), growth = Math.Pow(2d, Math.Max(0, rows - initialRows)), step = Math.Pow(2d, dist); baseMult = multipliers[0] >= multipliers[multipliers.Length / 2] ? Math.Max(1d, outer * growth / step) : outer * growth * step; }
        return baseMult * Math.Pow(2d, slotUpgradeLevel);
    }
}
