using System;
using UnityEngine;

/// <summary>Paleta de colores ScriptableObject para pines por nivel, bolas por valor y ranuras por multiplicador.</summary>
public class GaltonColors : ScriptableObject
{
    [Header("Pines por nivel")]
    [Min(1)] [SerializeField] private int pinLevelAtWhite = 30;
    [SerializeField] private Gradient pinColors = MakeGradient((new Color(0.28f, 0.58f, 0.40f), 0f), (new Color(0.24f, 0.61f, 0.66f), 1f / 3f), (new Color(0.91f, 0.57f, 0.31f), 2f / 3f), (new Color(0.76f, 0.39f, 0.43f), 1f));
    [Header("Ciclos de bola y estela")]
    [Min(1f)] [SerializeField] private float ballCycleValue = 1000000f;
    [SerializeField] private Gradient ballColors = MakeGradient((Color.white, 0f), (Color.red, 0.5f), (Color.blue, 2f / 3f), (Color.green, 5f / 6f), (Color.black, 1f));
    [Min(1)] [SerializeField] private int trailStepsToEnd = 4;
    [SerializeField] private Gradient trailColors = MakeGradient((Color.white, 0f), (Color.red, 0.25f), (Color.blue, 0.5f), (Color.green, 0.75f), (Color.black, 1f));

    private static readonly Color[] SlotTiers = {
        new Color(0.42f, 0.50f, 0.62f), new Color(0.10f, 0.64f, 0.68f), new Color(0.16f, 0.78f, 0.45f), new Color(0.56f, 0.88f, 0.18f),
        new Color(0.98f, 0.78f, 0.16f), new Color(1.00f, 0.46f, 0.12f), new Color(0.94f, 0.20f, 0.24f), new Color(0.96f, 0.22f, 0.66f),
        new Color(0.62f, 0.28f, 0.96f), new Color(0.32f, 0.36f, 1.00f), new Color(0.18f, 0.82f, 1.00f), new Color(0.30f, 1.00f, 0.72f),
        new Color(1.00f, 0.60f, 0.48f), new Color(1.00f, 0.44f, 0.44f), new Color(0.88f, 0.48f, 1.00f), new Color(0.42f, 0.96f, 0.94f)
    };

    public Color ForPin(int level) => VisiblePinColor(pinColors.Evaluate(Mathf.Clamp01(level / (float)Mathf.Max(1, pinLevelAtWhite))));
    public Color ForBall(double value) => ballColors.Evaluate((float)(Math.Log10(GaltonNumbers.NonNegative(value) % Math.Max(1d, ballCycleValue) + 1d) / Math.Log10(Math.Max(1d, ballCycleValue) + 1d)));
    public Color ForTrail(double value) => trailColors.Evaluate((float)Math.Min(1d, Math.Floor(GaltonNumbers.NonNegative(value) / Math.Max(1d, ballCycleValue)) / Math.Max(1, trailStepsToEnd)));
    public Color ForSlot(double multiplier) => FallbackColor(multiplier);
    private static Color TierColor(int tier) => tier <= 0 ? SlotTiers[0] : tier < SlotTiers.Length ? SlotTiers[tier] : Color.HSVToRGB(Mathf.Repeat(0.52f + (tier - 15) * 0.381966f, 1f), 0.82f, 0.98f);
    public static Color VisiblePinColor(Color c) { Color.RGBToHSV(c, out float h, out float s, out float v); return Color.Lerp(Color.HSVToRGB(h, Mathf.Max(0.42f, s), Mathf.Max(0.88f, v)), Color.white, 0.16f); }

    public static Color FallbackColor(double multiplier)
    {
        double tier = Math.Log(Math.Max(1d, multiplier), 2d);
        if (double.IsNaN(tier) || double.IsInfinity(tier) || tier <= 0d) return SlotTiers[0];
        int low = (int)Math.Floor(tier); float frac = (float)(tier - low);
        return frac <= 0.0001f ? TierColor(low) : Color.Lerp(TierColor(low), TierColor(low + 1), frac);
    }

    private static Gradient MakeGradient(params (Color c, float t)[] stops)
    {
        var g = new Gradient(); var keys = new GradientColorKey[stops.Length];
        for (int i = 0; i < stops.Length; i++) keys[i] = new GradientColorKey(stops[i].c, stops[i].t);
        g.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }); return g;
    }
}
