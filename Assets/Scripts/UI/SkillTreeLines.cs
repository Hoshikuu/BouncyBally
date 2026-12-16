using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Dibuja las conexiones Bézier, flechas y pulsos animados entre nodos del árbol de habilidades.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class SkillTreeLines : MaskableGraphic
{
    [Min(1f)] [SerializeField] private float thickness = 4.5f;
    private SkillNodeUI[] nodes; private SkillTreeController tree;
    private readonly Dictionary<SkillDefinition, SkillNodeUI> lookup = new Dictionary<SkillDefinition, SkillNodeUI>();
    private bool hasAnimatedFlow, lastReducedMotion; private float currentZoom = 1f;

    public void SetZoom(float zoom) { if (Mathf.Abs(currentZoom - zoom) > 0.002f) { currentZoom = zoom; if (tree == null || tree.IsOpen) SetVerticesDirty(); } }
    public void SetNodes(SkillNodeUI[] views, SkillTreeController ctrl = null) { nodes = views; tree = ctrl; lookup.Clear(); if (nodes != null) foreach (var n in nodes) if (n?.Skill != null && !lookup.ContainsKey(n.Skill)) lookup.Add(n.Skill, n); SetVerticesDirty(); }

    private void LateUpdate()
    {
        if (tree == null || !tree.IsOpen) return; bool reduced = GaltonEffects.ReducedMotion;
        if (reduced != lastReducedMotion) { lastReducedMotion = reduced; SetVerticesDirty(); } else if (!reduced && hasAnimatedFlow) SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear(); hasAnimatedFlow = false; if (nodes == null) return;
        bool animate = !GaltonEffects.ReducedMotion; lastReducedMotion = !animate;
        float time = Time.unscaledTime, effThick = thickness / Mathf.Clamp(currentZoom, 0.34f, 1f), chevronAlpha = currentZoom < 0.50f ? Mathf.InverseLerp(0.36f, 0.50f, currentZoom) : 1f;
        int segments = currentZoom < 0.45f ? 10 : 18;

        for (int idx = 0; idx < nodes.Length; idx++)
        {
            SkillNodeUI node = nodes[idx]; if (node == null || !node.gameObject.activeSelf || node.Skill?.Prerequisite == null) continue;
            if (!lookup.TryGetValue(node.Skill.Prerequisite, out SkillNodeUI req) || req == null || !req.gameObject.activeSelf) continue;
            Vector2 a = rectTransform.InverseTransformPoint(req.Rect.position), b = rectTransform.InverseTransformPoint(node.Rect.position), d = b - a;
            if (d.sqrMagnitude < 0.01f) continue;

            bool activeFlow = tree != null && (tree.IsComplete(node.Skill) || tree.CanBuy(node.Skill)); if (activeFlow) hasAnimatedFlow = true;
            Color core = tree == null ? GaltonTheme.Line : tree.IsComplete(node.Skill) ? GaltonTheme.Gold : tree.CanBuy(node.Skill) ? GaltonTheme.EmeraldGlow : GaltonTheme.Danger;
            Vector2 dir = Mathf.Abs(d.x) >= 6f ? new Vector2(Mathf.Sign(d.x) * Mathf.Max(Mathf.Abs(d.x) * 0.52f, Mathf.Min(160f, Mathf.Abs(d.y) * 0.35f)), 0f) : new Vector2(0f, d.y * 0.52f);
            Vector2 c1 = a + dir, c2 = b - dir;

            DrawRibbon(mesh, a, c1, c2, b, segments, effThick * 2.5f, new Color(core.r, core.g, core.b, core.a * (activeFlow ? 0.28f : 0.16f)));
            DrawRibbon(mesh, a, c1, c2, b, segments, effThick, core);
            if (animate && activeFlow) DrawPulse(mesh, a, c1, c2, b, Mathf.Repeat(time * (tree != null && tree.CanBuy(node.Skill) ? 0.65f : 0.34f) + idx * 0.17f, 1f), effThick * 2f, Color.Lerp(core, GaltonTheme.Ink, 0.72f));
            if (chevronAlpha > 0.01f)
            {
                Vector2 pos = Bezier(a, c1, c2, b, 0.72f), tan = (Bezier(a, c1, c2, b, 0.76f) - Bezier(a, c1, c2, b, 0.68f)).normalized;
                if (tan.sqrMagnitude > 0.001f) { Vector2 perp = new Vector2(-tan.y, tan.x) * (effThick * 1.875f), back = pos - tan * (effThick * 2.5f); Color tc = new Color(core.r, core.g, core.b, core.a * chevronAlpha); int s = mesh.currentVertCount; Vert(mesh, pos, tc); Vert(mesh, back + perp, tc); Vert(mesh, back - perp, tc); mesh.AddTriangle(s, s + 1, s + 2); }
            }
        }
    }

    private static Vector2 Bezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t) { float u = 1f - t; return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3; }

    private static void DrawPulse(VertexHelper m, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t, float r, Color tint)
    {
        Vector2 q0 = Bezier(p0, p1, p2, p3, Mathf.Max(0f, t - 0.055f)), q1 = Bezier(p0, p1, p2, p3, t), q2 = Bezier(p0, p1, p2, p3, Mathf.Min(1f, t + 0.035f)), tan = q2 - q0;
        if (tan.sqrMagnitude < 0.0001f) return; Vector2 n = new Vector2(-tan.y, tan.x).normalized; Color tail = new Color(tint.r, tint.g, tint.b, 0f);
        int s = m.currentVertCount; Vert(m, q0 - n * (r * 0.35f), tail); Vert(m, q0 + n * (r * 0.35f), tail); Vert(m, q1 + n * r, tint); Vert(m, q1 - n * r, tint); Vert(m, q2, tail);
        m.AddTriangle(s, s + 1, s + 2); m.AddTriangle(s, s + 2, s + 3); m.AddTriangle(s + 3, s + 2, s + 4);
    }

    private static void DrawRibbon(VertexHelper m, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, int segs, float width, Color tint)
    {
        float half = width * 0.5f; Vector2 prev = p0, prevN = Vector2.zero;
        for (int i = 0; i <= segs; i++)
        {
            Vector2 pt = Bezier(p0, p1, p2, p3, i / (float)segs), next = i < segs ? Bezier(p0, p1, p2, p3, (i + 1) / (float)segs) : pt;
            Vector2 tan = i == 0 ? next - pt : i == segs ? pt - prev : next - prev, n = tan.sqrMagnitude > 0.0001f ? new Vector2(-tan.y, tan.x).normalized * half : prevN;
            prevN = n; prev = pt; int v = m.currentVertCount; Vert(m, pt - n, tint); Vert(m, pt + n, tint);
            if (i > 0) { m.AddTriangle(v - 2, v - 1, v + 1); m.AddTriangle(v - 2, v + 1, v); }
        }
    }

    private static void Vert(VertexHelper m, Vector2 pos, Color tint) { UIVertex v = UIVertex.simpleVert; v.position = pos; v.color = tint; m.AddVert(v); }
}
