using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Paleta visual del juego, utilidades de contraste y ayuda para estilizar botones.</summary>
public static class GaltonTheme
{
    public static readonly Color Background = new Color(0.0549f, 0.0510f, 0.0471f), Surface = new Color(0.0902f, 0.0784f, 0.0706f);
    public static readonly Color SurfaceDeep = new Color(0.0667f, 0.0588f, 0.0510f), CardSurface = new Color(0.1412f, 0.1216f, 0.1059f);
    public static readonly Color Locked = new Color(0.4196f, 0.1020f, 0.1255f), LockedText = new Color(1.0000f, 0.5608f, 0.5804f);
    public static readonly Color Ink = new Color(0.9608f, 0.9373f, 0.9020f), Muted = new Color(0.7216f, 0.6784f, 0.6275f);
    public static readonly Color Accent = new Color(0.9490f, 0.5490f, 0.1569f), SoftAccent = new Color(0.4314f, 0.2078f, 0.0706f);
    public static readonly Color Gold = new Color(0.9412f, 0.7490f, 0.2275f), Emerald = new Color(0.0824f, 0.4314f, 0.2941f);
    public static readonly Color EmeraldGlow = new Color(0.1333f, 0.7882f, 0.5176f), Danger = new Color(0.9098f, 0.3294f, 0.3451f);
    public static readonly Color UnaffordableText = new Color(1.0000f, 0.4392f, 0.4588f), SkillLocked = new Color(0.1804f, 0.0902f, 0.1020f);
    public static readonly Color SkillLockedText = new Color(0.6588f, 0.3922f, 0.4078f), Violet = new Color(0.4588f, 0.1961f, 0.3608f), Line = new Color(0.3686f, 0.3255f, 0.2863f);

    private static TMP_FontAsset font;
    public static TMP_FontAsset Font => font != null ? font : (font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF") ?? TMP_Settings.defaultFontAsset);
    public static Sprite Disc => BouncyBallySettings.Current != null ? BouncyBallySettings.Current.discSprite : null;
    public static Sprite Glow => BouncyBallySettings.Current != null ? BouncyBallySettings.Current.glowSprite : null;

    public static void StyleButton(Button btn, TMP_Text lbl, string text, Color bg, Color fg, bool interactable)
    {
        if (btn != null) { btn.interactable = interactable; Graphic g = btn.image != null ? btn.image : btn.targetGraphic; if (g != null) g.color = bg; }
        if (lbl != null) { lbl.text = text; lbl.color = fg; }
    }

    public static Color TextColorFor(Color bg, float mult = 0.87f) => Luminance(bg * mult) > 0.175f ? Background : Ink;
    public static Color ReadableTint(Color tint, float minLum = 0.28f) => Luminance(tint) is float l && l < minLum ? Color.Lerp(tint, Ink, Mathf.Max(0.35f, Mathf.Clamp01((minLum - l) / Mathf.Max(0.01f, 0.85f - l)))) : tint;
    public static Color BranchColor(SkillDefinition s) => BranchColor(s, EmeraldGlow);

    public static Color BranchColor(SkillDefinition s, Color fb)
    {
        if (s == null) return fb; if (s.RelatedEffect != null) return s.RelatedEffect.color;
        if (s.IsAutoBatchSkill || s.Effect == SkillEffect.AutoLaunch) return Accent;
        if (s.Effect == SkillEffect.UnlockBall && s.UnlockBall != null) return s.UnlockBall.DisplayColor;
        if (s.SectionBall != null) return s.SectionBall.DisplayColor;
        return s.IsBoardSkill || s.Effect == SkillEffect.Workshop || s.Effect == SkillEffect.PinTweaker ? Gold : fb;
    }

    private static float Luminance(Color c) { Color l = c.linear; return 0.2126f * l.r + 0.7152f * l.g + 0.0722f * l.b; }
}
