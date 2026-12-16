using UnityEngine;
using UnityEngine.UI;

/// <summary>Gráfico vectorial procedural de la ruleta de 10 sectores para la Gambler Ball.</summary>
public class RouletteWheel : MaskableGraphic
{
    public static readonly int[] Multipliers = { 0, 1, 5, 0, 1, 10, 1, 0, 5, 1 };
    public static Color SectorColor(int mult) => mult switch { 0 => new Color(0.34f, 0.10f, 0.14f), 1 => new Color(0.17f, 0.15f, 0.14f), 5 => new Color(0.95f, 0.55f, 0.16f), _ => new Color(0.94f, 0.75f, 0.23f) };

    protected override void OnPopulateMesh(VertexHelper m)
    {
        m.Clear(); Rect r = rectTransform.rect; Vector2 c = r.center;
        float rad = Mathf.Min(r.width, r.height) * 0.5f, rIn = rad * 0.22f, rSec = rad * 0.94f, rBez = rad * 1.01f;
        AddRing(m, c, rBez, rad * 1.05f, GaltonTheme.Accent, 72); AddRing(m, c, rSec, rBez, GaltonTheme.Background, 72);

        for (int s = 0; s < 10; s++)
        {
            Color bCol = SectorColor(Multipliers[s]), cIn = Color.Lerp(bCol, GaltonTheme.Background, 0.24f), cOut = Color.Lerp(bCol, Color.white, 0.08f);
            for (int step = 0; step < 12; step++)
            {
                float a = (s * 36 - 18 + step * 3) * Mathf.Deg2Rad, b = a + 3 * Mathf.Deg2Rad;
                QuadRing(m, c, new Vector2(Mathf.Sin(a), Mathf.Cos(a)), new Vector2(Mathf.Sin(b), Mathf.Cos(b)), rIn, rSec, cIn, cOut);
            }
        }
        Color spoke = Color.Lerp(GaltonTheme.Ink, GaltonTheme.Gold, 0.35f);
        for (int s = 0; s < 10; s++)
        {
            float a = (s * 36 - 18) * Mathf.Deg2Rad; Vector2 d = new Vector2(Mathf.Sin(a), Mathf.Cos(a)), p = new Vector2(d.y, -d.x) * 1.6f;
            int v = m.currentVertCount; m.AddVert(c + d * rIn - p, spoke, Vector2.zero); m.AddVert(c + d * rSec - p, spoke, Vector2.zero); m.AddVert(c + d * rSec + p, spoke, Vector2.zero); m.AddVert(c + d * rIn + p, spoke, Vector2.zero);
            m.AddTriangle(v, v + 1, v + 2); m.AddTriangle(v, v + 2, v + 3);
        }
        AddRing(m, c, rIn * 0.76f, rIn, GaltonTheme.Gold, 36); AddRing(m, c, 0f, rIn * 0.76f, GaltonTheme.Surface, 36);
    }

    private static void AddRing(VertexHelper m, Vector2 c, float rIn, float rOut, Color col, int steps)
    { for (int i = 0; i < steps; i++) { float a = i * Mathf.PI * 2f / steps, b = (i + 1) * Mathf.PI * 2f / steps; QuadRing(m, c, new Vector2(Mathf.Sin(a), Mathf.Cos(a)), new Vector2(Mathf.Sin(b), Mathf.Cos(b)), rIn, rOut, col, col); } }

    private static void QuadRing(VertexHelper m, Vector2 c, Vector2 dA, Vector2 dB, float rIn, float rOut, Color cIn, Color cOut)
    { int v = m.currentVertCount; m.AddVert(c + dA * rIn, cIn, Vector2.zero); m.AddVert(c + dA * rOut, cOut, Vector2.zero); m.AddVert(c + dB * rOut, cOut, Vector2.zero); m.AddVert(c + dB * rIn, cIn, Vector2.zero); m.AddTriangle(v, v + 1, v + 2); m.AddTriangle(v, v + 2, v + 3); }
}
