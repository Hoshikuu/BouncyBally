using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Gráfico de barras (histograma) con las últimas 128 bolas caídas en cada ranura.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class DistributionChart : MaskableGraphic
{
    [SerializeField] private TMP_Text[] slotLabels;
    [SerializeField] private TMP_Text summary;
    private readonly Queue<int> recent = new Queue<int>();
    private readonly int[] counts = new int[GaltonBoard.MaxRows + 1];
    private int slots = 7; private GaltonBoard board;

    public void SetBoard(GaltonBoard value) { board = value; if (board != null) SetSlots(board.Rows + 1); RefreshLabels(); SetVerticesDirty(); }
    public void SetSlots(int value) { int next = Mathf.Clamp(value, 2, counts.Length); if (slots != next) { slots = next; recent.Clear(); System.Array.Clear(counts, 0, counts.Length); } RefreshLabels(); SetVerticesDirty(); }
    public void AddResult(int column) { if (column < 0 || column >= slots) return; recent.Enqueue(column); counts[column]++; if (recent.Count > 128) counts[recent.Dequeue()]--; RefreshLabels(); SetVerticesDirty(); }

    private void RefreshLabels()
    {
        if (summary != null) summary.text = $"LANDINGS BY SLOT | {recent.Count}/128 recent balls\nBar height = landings | Labels = multiplier, count and %";
        if (slotLabels == null) return;
        for (int i = 0; i < slotLabels.Length; i++)
        {
            TMP_Text lbl = slotLabels[i]; if (lbl == null) continue; lbl.gameObject.SetActive(i < slots); if (i >= slots) continue;
            lbl.rectTransform.anchorMin = new Vector2(i / (float)slots, 0f); lbl.rectTransform.anchorMax = new Vector2((i + 1f) / slots, 0f);
            lbl.text = $"x{GaltonNumbers.Format(board != null ? board.GetMultiplier(i) : 1)}\n{counts[i]} | {(recent.Count > 0 ? 100f * counts[i] / recent.Count : 0f):0.#}%";
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); Rect r = rectTransform.rect; int max = 1; for (int i = 0; i < slots; i++) max = Mathf.Max(max, counts[i]);
        float width = r.width / slots; Quad(vh, r.xMin, r.yMin, r.width, 2f, GaltonTheme.Line, GaltonTheme.Line);
        for (int i = 0; i < slots; i++)
        {
            float h = Mathf.Max(5f, r.height * counts[i] / max), x = r.xMin + i * width + 5f, w = Mathf.Max(4f, width - 10f);
            Color tint = board?.Colors != null ? board.Colors.ForSlot(board.GetMultiplier(i)) : GaltonTheme.Accent;
            Quad(vh, x, r.yMin, w, h, Color.Lerp(GaltonTheme.Surface, tint, 0.42f), tint);
            if (counts[i] > 0) { Color cap = Color.Lerp(tint, Color.white, 0.45f); Quad(vh, x, r.yMin + h - 3f, w, 3f, cap, cap); }
        }
    }

    private static void Quad(VertexHelper vh, float x, float y, float w, float h, Color bot, Color top)
    { int f = vh.currentVertCount; vh.AddVert(new Vector3(x, y), bot, Vector2.zero); vh.AddVert(new Vector3(x, y + h), top, Vector2.zero); vh.AddVert(new Vector3(x + w, y + h), top, Vector2.zero); vh.AddVert(new Vector3(x + w, y), bot, Vector2.zero); vh.AddTriangle(f, f + 1, f + 2); vh.AddTriangle(f, f + 2, f + 3); }
}
