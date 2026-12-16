using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>Halo luminoso, luz 2D limitada (máx. 24) y estela cónica para cada bola.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class BallVisualEffects : MonoBehaviour
{
    [Header("Glow & Trail")]
    [Min(0f)] [SerializeField] private float lightIntensity = 0.25f;
    [Min(0.05f)] [SerializeField] private float lightRadius = 1.9f, trailDuration = 0.14f;
    [Min(1f)] [SerializeField] private float haloScale = 1.2f;
    [Range(0f, 1f)] [SerializeField] private float haloOpacity = 0.35f;
    [Min(0.01f)] [SerializeField] private float trailWidth = 0.12f;

    private const int MaxActiveLights = 24;
    private const float BounceDuration = 0.18f;
    private static int activeLights;
    private static AnimationCurve sharedWidthCurve;
    private static Material sharedUnlitMat;
    private static readonly GradientAlphaKey[] Alphas = { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.50f, 0.38f), new GradientAlphaKey(0f, 1f) };

    private bool ownsLight, motionWasReduced;
    private BallBase stats; private Light2D glowLight; private SpriteRenderer body, halo; private TrailRenderer trail;
    private readonly Gradient fade = new Gradient(); private readonly GradientColorKey[] keys = new GradientColorKey[3];
    private Color currentColor = Color.white;
    private float currentIntensity, valueProgress, baseTrailWidth, bounceLeft;

    private void Awake()
    {
        stats = GetComponent<BallBase>(); body = GetComponent<SpriteRenderer>(); body.sprite = GaltonTheme.Disc; currentColor = body.color;
        if (sharedUnlitMat == null && Shader.Find("Sprites/Default") is Shader s) sharedUnlitMat = new Material(s);
        Material unlit = body.sharedMaterial != null && body.sharedMaterial.shader?.name == "Sprites/Default" ? body.sharedMaterial : (sharedUnlitMat != null ? sharedUnlitMat : body.sharedMaterial);

        var glowGo = new GameObject("Ball outline"); glowGo.transform.SetParent(transform, false);
        halo = glowGo.AddComponent<SpriteRenderer>(); halo.sprite = GaltonTheme.Glow; halo.sharedMaterial = unlit; halo.sortingLayerID = body.sortingLayerID; halo.sortingOrder = body.sortingOrder - 1;

        trail = gameObject.AddComponent<TrailRenderer>(); trail.time = Mathf.Clamp(trailDuration, 0.05f, 0.25f);
        trail.minVertexDistance = 0.06f; trail.numCornerVertices = trail.numCapVertices = 2; trail.alignment = LineAlignment.View;
        trail.widthCurve = sharedWidthCurve ??= new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.42f, 0.55f), new Keyframe(1f, 0f));
        trail.sortingLayerID = body.sortingLayerID; trail.sortingOrder = body.sortingOrder - 1; trail.sharedMaterial = unlit;

        if (stats != null) stats.VisualChanged += UpdateVisuals;
        UpdateVisuals(currentColor, currentColor, stats != null ? stats.VisualValue : 0d);
    }

    private void OnEnable() { TryAcquireLight(); if (trail != null) { trail.Clear(); trail.emitting = true; } }
    private void OnDisable() { bounceLeft = 0f; ReleaseLight(); if (trail != null) { trail.emitting = false; trail.Clear(); } if (halo != null) ApplyPulse(0f); }
    private void OnDestroy() { ReleaseLight(); if (stats != null) stats.VisualChanged -= UpdateVisuals; }

    private void TryAcquireLight()
    {
        if (ownsLight || activeLights >= MaxActiveLights || !isActiveAndEnabled) return;
        if (glowLight == null) { glowLight = gameObject.AddComponent<Light2D>(); glowLight.lightType = Light2D.LightType.Point; glowLight.falloffIntensity = 0.58f; }
        ownsLight = true; activeLights++;
        glowLight.pointLightOuterRadius = Mathf.Clamp(lightRadius, 0.05f, 2.4f); glowLight.color = currentColor; glowLight.intensity = currentIntensity; glowLight.enabled = true;
    }

    private void ReleaseLight() { if (!ownsLight) return; ownsLight = false; activeLights = Mathf.Max(0, activeLights - 1); if (glowLight != null) glowLight.enabled = false; }

    private void UpdateVisuals(Color ballColor, Color trailColor, double visualValue)
    {
        currentColor = ballColor; valueProgress = Mathf.Clamp01((float)System.Math.Log10(System.Math.Max(0d, System.Math.Min(visualValue, 10000d)) + 1d) / 2f);
        currentIntensity = Mathf.Clamp(lightIntensity * (1.15f + valueProgress * 1.25f), 0f, 1.15f);
        baseTrailWidth = Mathf.Clamp(trailWidth * (1f + valueProgress * 0.85f), 0.01f, 0.28f);
        if (trail != null) trail.time = Mathf.Clamp(trailDuration * (1f + valueProgress * 0.35f), 0.05f, 0.25f);
        if (glowLight != null) glowLight.color = ballColor;

        Color tip = Color.Lerp(trailColor, Color.white, 0.6f) * (GaltonEffects.ReducedMotion ? 1f : 1.35f + valueProgress * 0.25f); tip.a = 1f;
        keys[0] = new GradientColorKey(tip, 0f); keys[1] = new GradientColorKey(trailColor, 0.35f); keys[2] = new GradientColorKey(Color.Lerp(trailColor, GaltonTheme.Accent, 0.32f), 1f);
        fade.SetKeys(keys, Alphas); trail.colorGradient = fade;
        ApplyPulse(GaltonEffects.ReducedMotion ? 0f : BouncePulse());
    }

    public void PlayBounce() { if (isActiveAndEnabled) { TryAcquireLight(); bounceLeft = GaltonEffects.ReducedMotion ? 0f : BounceDuration; ApplyPulse(GaltonEffects.ReducedMotion ? 0f : 1f); } }

    private void Update()
    {
        bool reduced = GaltonEffects.ReducedMotion;
        if (bounceLeft <= 0f && motionWasReduced == reduced) return;
        motionWasReduced = reduced; bounceLeft = reduced ? 0f : Mathf.Max(0f, bounceLeft - Time.unscaledDeltaTime);
        ApplyPulse(BouncePulse());
    }

    private float BouncePulse() { float t = bounceLeft / BounceDuration; return t * t; }

    private void ApplyPulse(float pulse)
    {
        if (ownsLight && glowLight != null) glowLight.intensity = Mathf.Min(2f, currentIntensity * (1f + pulse * 1.95f));
        Color haloColor = Color.Lerp(currentColor, Color.white, 0.25f + pulse * 0.52f) * (GaltonEffects.ReducedMotion ? 1f : 1f + pulse * 0.42f);
        haloColor.a = Mathf.Clamp01(haloOpacity * (1.20f + valueProgress * 0.45f + pulse * 0.62f));
        halo.color = haloColor; halo.transform.localScale = Vector3.one * (Mathf.Clamp(haloScale * 1.45f, 1.1f, 2.4f) * (1f + pulse * 0.32f));
        trail.widthMultiplier = baseTrailWidth * (1f + pulse * 0.35f);
        if (body != null) body.color = Color.Lerp(currentColor, Color.white, pulse * 0.42f);
    }
}
