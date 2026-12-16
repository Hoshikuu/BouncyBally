using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Gestor de VFX: chispas, ondas expansivas, luces 2D, textos flotantes, post-procesado y sacudida.</summary>
public class GaltonEffects : MonoBehaviour
{
    public static bool ReducedMotion { get; set; }

    [Header("Pin impacts")]
    [Min(0)] [SerializeField] private int pinSparks = 3;
    [Min(0.05f)] [SerializeField] private float textDuration = 0.65f;
    [Min(0f)] [SerializeField] private float textRise = 0.38f;
    [SerializeField] private TMP_FontAsset floatingFont;
    [Header("Slot payouts")]
    [Min(0)] [SerializeField] private int slotSparks = 9;
    [Min(0f)] [SerializeField] private float slotFlashIntensity = 0.95f;
    [Min(0.01f)] [SerializeField] private float slotFlashDuration = 0.34f;
    [Header("Scene labels & particles")]
    [SerializeField] private TextMeshPro[] floatingLabels;
    [SerializeField] private ParticleSystem sparksSystem;
    [Range(0f, 0.2f)] [SerializeField] private float maxShakeDistance = 0.045f;

    private const int FrameParticleLimit = 280, PinParticleLimit = 150, FlashLimit = 10, RingLimit = 12, LabelLimit = 32;
    private int ParticleLimit => BouncyBallySettings.Current != null ? BouncyBallySettings.Current.particleBudget : 900;

    private struct LabelState { public TextMeshPro Label; public Vector3 Start; public Color Color; public float Age, Duration, Scale, Drift; public bool Active, Payout; }
    private struct FlashState { public Light2D Light; public float Age, Duration, Peak; public bool Active, Priority; }
    private struct RingState { public SpriteRenderer Renderer; public Color Color; public float Age, Duration, StartScale, EndScale; public bool Active; }

    private LabelState[] labels;
    private readonly FlashState[] flashes = new FlashState[FlashLimit];
    private readonly RingState[] rings = new RingState[RingLimit];
    private int budgetFrame = -1, emittedFrame, pinsFrame;
    private float nextPinText, nextCallout, nextFlight, nextPinFlash, trauma, postPulse;
    private Camera shakeCam, renderedCam;
    private Vector3 camRestPos;
    private Quaternion camRestRot;
    private bool camShaken, volumeCached, volumeBoosted;
    private Bloom bloom; private ChromaticAberration chromatic; private LensDistortion distortion; private Vignette vignette;
    private float baseBloom, baseChromatic, baseDistortion, baseVignette;

    private void Awake()
    {
        TMP_FontAsset font = floatingFont != null ? floatingFont : GaltonTheme.Font;
        labels = new LabelState[Mathf.Min(floatingLabels != null ? floatingLabels.Length : 0, LabelLimit)];
        for (int i = 0, used = 0; floatingLabels != null && i < floatingLabels.Length && used < labels.Length; i++)
        {
            if (floatingLabels[i] == null) continue;
            floatingLabels[i].gameObject.SetActive(false); if (font != null) floatingLabels[i].font = font; labels[used++].Label = floatingLabels[i];
        }
        for (int i = 0; i < FlashLimit; i++) { var l = MakeChild("Payout flash").AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.falloffIntensity = 0.65f; l.gameObject.SetActive(false); flashes[i].Light = l; }
        for (int i = 0; i < RingLimit; i++) { var sr = MakeChild("Shockwave ring").AddComponent<SpriteRenderer>(); sr.sprite = GaltonTheme.Glow; sr.sortingOrder = 75; sr.gameObject.SetActive(false); rings[i].Renderer = sr; }
        if (sparksSystem != null) { sparksSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = sparksSystem.main; m.maxParticles = ParticleLimit; sparksSystem.Play(); }
        CachePostVolume();
    }

    private GameObject MakeChild(string n) { var go = new GameObject(n); go.transform.SetParent(transform, false); return go; }

    private void CachePostVolume()
    {
        if (volumeCached || FindFirstObjectByType<Volume>() is not Volume vol || vol.profile == null) return;
        if (vol.profile.TryGet(out bloom)) baseBloom = bloom.intensity.value;
        if (vol.profile.TryGet(out chromatic)) baseChromatic = chromatic.intensity.value;
        if (vol.profile.TryGet(out distortion)) baseDistortion = distortion.intensity.value;
        if (vol.profile.TryGet(out vignette)) baseVignette = vignette.intensity.value;
        volumeCached = true;
    }

    private void OnEnable() { RenderPipelineManager.beginCameraRendering += BeginCameraRendering; RenderPipelineManager.endCameraRendering += EndCameraRendering; }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeginCameraRendering; RenderPipelineManager.endCameraRendering -= EndCameraRendering;
        RestoreCamera(); ApplyVolume(0f); trauma = postPulse = 0f; if (sparksSystem != null) sparksSystem.Clear();
        if (labels != null) for (int i = 0; i < labels.Length; i++) { labels[i].Active = false; labels[i].Label?.gameObject.SetActive(false); }
        for (int i = 0; i < flashes.Length; i++) { flashes[i].Active = false; flashes[i].Light?.gameObject.SetActive(false); }
        for (int i = 0; i < rings.Length; i++) { rings[i].Active = false; rings[i].Renderer?.gameObject.SetActive(false); }
    }

    private void OnDestroy() { RestoreCamera(); ApplyVolume(0f); }
    public void TriggerPostPulse(float strength = 0.7f) { if (isActiveAndEnabled && !ReducedMotion) { CachePostVolume(); postPulse = Mathf.Max(postPulse, Mathf.Clamp01(strength)); } }

    public void PlayPin(Vector3 pos, Color color, double bonus, BallDefinition ball = null, int contactIndex = 0)
    {
        if (!isActiveAndEnabled) return;
        float intensity = BouncyBallySettings.Current != null ? BouncyBallySettings.Current.effectIntensity : 1.7f;
        Color spark = ball != null ? Color.Lerp(color, ball.DisplayColor, 0.55f) : color;
        EmitRadial(pos, Hdr(spark, 1.45f), Mathf.Clamp(Mathf.RoundToInt(pinSparks * 2.2f * intensity), 0, 14), 0.85f, 1.95f, 0.04f, 0.11f, 0.15f, 0.32f, false, false, true);

        if (ball?.CustomBehavior != null)
        {
            ball.CustomBehavior.PlayPinHitEffect(this, pos, ball.DisplayColor);
            if (contactIndex > 0 && !string.IsNullOrEmpty(ball.CustomBehavior.TraitTag)) TryCallout(ball.CustomBehavior.TraitTag + " x" + (contactIndex + 1), pos + Vector3.up * 0.38f, ball.DisplayColor, 1.65f);
            if (ball.CustomBehavior.HasHeavyLanding) { AddShake(0.068f); TriggerPostPulse(0.18f); }
        }
        else if (ball != null && ball.Rule == BallDefinition.BallRule.Alternating) EmitRadial(pos, Hdr(ball.DisplayColor, 1.45f), 4, 0.9f, 2f, 0.045f, 0.11f, 0.15f, 0.32f, false, false, true);

        if (Time.unscaledTime >= nextPinFlash && !ReducedMotion) { PlayFlash(pos, spark, bonus >= 25d ? 0.62f : 0.34f, false, 0.14f); nextPinFlash = Time.unscaledTime + 0.035f; }
        if (Time.unscaledTime >= nextPinText) { SpawnText("+" + GaltonNumbers.Format(bonus), pos + Vector3.up * 0.25f, spark, 1.75f, false); nextPinText = Time.unscaledTime + 0.04f; }
    }

    public void PlayPulseWave(Vector3 pos, Color color)
    {
        if (!isActiveAndEnabled) return;
        EmitRing(pos, Hdr(Color.Lerp(color, Color.white, 0.35f), 1.65f), 14, 1.95f, false);
        SpawnShockwave(pos, Hdr(color, 1.7f), 0.18f, 1.25f, 0.28f); PlayFlash(pos, color, 1.1f, false, 0.24f);
        TriggerPostPulse(0.25f); TryCallout("PULSE!", pos + Vector3.up * 0.42f, color, 1.85f);
    }

    public void PlayChemicalReaction(Vector3 fromPin, Vector3 toBall, double bonus)
    {
        if (!isActiveAndEnabled) return;
        Color chem = GaltonTheme.EmeraldGlow;
        EmitRing(fromPin, Hdr(chem, 1.6f), 10, 1.35f, false); SpawnShockwave(toBall, Hdr(chem, 1.7f), 0.14f, 0.95f, 0.24f);
        EmitRadial(toBall, Hdr(chem, 1.6f), 8, 1f, 2.25f, 0.05f, 0.13f, 0.15f, 0.32f, false, false, true);
        PlayFlash(toBall, chem, 0.8f, false, 0.2f); TryCallout("CHEM +" + GaltonNumbers.Format(bonus), toBall + Vector3.up * 0.35f, chem, 1.8f);
    }

    public void EmitFlightTrailSpark(Vector3 pos, Color color)
    {
        if (!isActiveAndEnabled || Time.unscaledTime < nextFlight || TakeParticles(1, false) <= 0) return;
        nextFlight = Time.unscaledTime + 0.022f;
        EmitOne(pos + (Vector3)(Random.insideUnitCircle * 0.04f), Random.insideUnitCircle * 0.38f + Vector2.up * 0.22f, Hdr(Color.Lerp(color, Color.white, 0.3f), 1.35f), 0.058f, 0.24f);
    }

    public void PlayCelebration(Vector3 pos, Color color, float intensityScale = 0.85f, float postPulseStrength = 0.55f)
    {
        if (!isActiveAndEnabled) return;
        float s = Mathf.Clamp(intensityScale, 0.25f, 1.35f), intensity = BouncyBallySettings.Current != null ? BouncyBallySettings.Current.effectIntensity : 1.7f;
        EmitCelebration(pos, color, Mathf.Clamp(Mathf.RoundToInt(28f * s), 12, 56), 2.8f + s * 1.8f, Mathf.RoundToInt(18f * s), 1.8f + s * 0.9f, 1.45f + s * 1.1f, Mathf.RoundToInt(12f * s), 3.2f + s * 1.8f, 1.5f + s, 0.32f * s * intensity);
        if (postPulseStrength > 0f) TriggerPostPulse(postPulseStrength);
    }

    public void PlaySlot(Vector3 pos, Color color, double reward, BallDefinition ball = null)
    {
        if (!isActiveAndEnabled) return;
        float intensity = BouncyBallySettings.Current != null ? BouncyBallySettings.Current.effectIntensity : 1.7f;
        float tier = reward > 0d ? Mathf.Clamp01((float)System.Math.Log10(System.Math.Max(0d, System.Math.Min(reward, 1e8d)) + 1d) / 5f) : 0.35f;
        Color accent = ball != null ? Color.Lerp(color, ball.DisplayColor, 0.35f) : color;
        if (slotSparks > 0)
            EmitCelebration(pos, accent, Mathf.Clamp(Mathf.RoundToInt(slotSparks * 3 * intensity), 0, 60) + Mathf.RoundToInt(tier * 16f), 2.95f + tier * 2.1f, 18 + Mathf.RoundToInt(tier * 10f), 1.75f + tier * 1.1f, 1.35f + tier * 1.25f, tier >= 0.32f ? 8 + Mathf.RoundToInt(tier * 10f) : 0, 3.4f + tier * 2.4f, 1.55f + tier * 1.15f, (0.40f + tier * 0.35f) * intensity);

        bool jackpot = false;
        if (ball?.CustomBehavior is BallBehaviour custom)
        {
            custom.PlayLandingEffect(this, pos, accent, reward);
            if (custom.rewardFactor >= 5d || (ball.Title != null && ball.Title.Contains("Golden")))
            {
                jackpot = true; EmitRing(pos, Hdr(GaltonTheme.Gold, 2f), 24, 2.75f, true);
                SpawnShockwave(pos, Hdr(GaltonTheme.Gold, 2.1f), 0.28f, 2.65f, 0.42f);
                SpawnText("JACKPOT!", pos + Vector3.up * 0.68f, GaltonTheme.Gold, 2.95f, true); TriggerPostPulse(0.85f);
            }
            else if (custom.sizeFactor >= 1.15f) EmitRadial(pos, accent, 14, 1.6f, 3.2f, 0.085f, 0.085f, 0.58f, 0.58f, true, true, false);
        }
        if (!jackpot && tier >= 0.40f) TriggerPostPulse(Mathf.Lerp(0.32f, 0.78f, (tier - 0.40f) / 0.60f));
        if (reward > 0d) SpawnText("+$" + GaltonNumbers.Format(reward), pos + Vector3.up * 0.32f, color, 3.25f + tier * 1.1f, true);
    }

    public void EmitBehaviorBurst(Vector3 pos, Color color, int count, float minSpd, float maxSpd, float minSz, float maxSz) { if (isActiveAndEnabled) EmitRadial(pos, Hdr(color, 1.55f), count, minSpd, maxSpd, minSz, maxSz, 0.18f, 0.36f, false, false, false); }
    public void SpawnSpecialCallout(Vector3 pos, string text, Color color) { if (isActiveAndEnabled && !string.IsNullOrEmpty(text)) TryCallout(text, pos, color, 2f); }

    private void EmitCelebration(Vector3 pos, Color color, int burstCount, float burstSpeed, int ringCount, float ringSpeed, float shockScale, int pillarCount, float pillarSpeed, float flashStr, float shake)
    {
        EmitRadial(pos, Hdr(color, 1.75f), burstCount, burstSpeed * 0.45f, burstSpeed, 0.063f, 0.167f, 0.32f, 0.64f, true, false, true);
        EmitRing(pos, Hdr(Color.Lerp(color, Color.white, 0.45f), 1.8f), ringCount, ringSpeed, true);
        SpawnShockwave(pos, Hdr(color, 1.8f), 0.22f, shockScale, 0.35f);
        int pCount = TakeParticles(pillarCount, true);
        for (int i = 0; i < pCount; i++) EmitOne(pos + new Vector3(Random.Range(-0.12f, 0.12f), 0f, 0f), new Vector3(Random.Range(-0.32f, 0.32f), Random.Range(pillarSpeed * 0.55f, pillarSpeed), 0f), Hdr(Color.Lerp(color, GaltonTheme.Gold, 0.35f), i % 2 == 0 ? 1.85f : 1.65f), Random.Range(0.08f, 0.13f), Random.Range(0.32f, 0.56f));
        if (slotFlashIntensity > 0f) PlayFlash(pos, color, flashStr, true, slotFlashDuration); AddShake(shake);
    }

    private void TryCallout(string text, Vector3 pos, Color color, float size) { if (Time.unscaledTime >= nextCallout) { nextCallout = Time.unscaledTime + 0.08f; SpawnText(text, pos, color, size, false); } }

    private int TakeParticles(int req, bool payout)
    {
        if (sparksSystem == null) return 0;
        if (budgetFrame != Time.frameCount) { budgetFrame = Time.frameCount; emittedFrame = pinsFrame = 0; }
        int avail = Mathf.Min(FrameParticleLimit - emittedFrame, ParticleLimit - sparksSystem.particleCount);
        if (!payout) avail = Mathf.Min(avail, PinParticleLimit - pinsFrame);
        int count = Mathf.Clamp(req, 0, Mathf.Max(0, avail)); emittedFrame += count; if (!payout) pinsFrame += count; return count;
    }

    private void EmitOne(Vector3 pos, Vector3 vel, Color col, float sz, float life) => sparksSystem.Emit(new ParticleSystem.EmitParams { position = pos, velocity = vel, startColor = col, startSize = sz, startLifetime = life }, 1);

    private void EmitRadial(Vector3 pos, Color col, int req, float minSpd, float maxSpd, float minSz, float maxSz, float minLife, float maxLife, bool payout, bool confetti, bool warm)
    {
        int count = TakeParticles(req, payout); Color warmCol = new Color(1.32f, 1.26f, 1.15f, col.a);
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized; if (payout) dir = new Vector2(dir.x, Mathf.Abs(dir.y) + 0.38f).normalized;
            Color c = confetti ? Hdr(Color.HSVToRGB((i / (float)Mathf.Max(1, count) + Random.value * 0.15f) % 1f, 0.85f, 1f), 1.35f) : (i % 3 == 0 ? Color.Lerp(col, warm ? warmCol : Color.white, 0.45f) : col);
            EmitOne(pos, dir * Random.Range(minSpd, maxSpd), c, Random.Range(minSz, maxSz), Random.Range(minLife, maxLife));
        }
    }

    private void EmitRing(Vector3 pos, Color col, int req, float spd, bool payout)
    {
        int count = TakeParticles(req, payout);
        for (int i = 0; i < count; i++) { float a = i * Mathf.PI * 2f / count; Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); EmitOne(pos + d * 0.08f, d * spd, col, 0.068f, payout ? 0.34f : 0.22f); }
    }

    private static Color Hdr(Color c, float boost) { float g = ReducedMotion ? 1f : boost; return new Color(c.r * g, c.g * g, c.b * g, c.a); }

    private void SpawnShockwave(Vector3 pos, Color col, float startScale, float endScale, float dur)
    {
        if (ReducedMotion) return; int sel = 0;
        for (int i = 0; i < rings.Length; i++) { if (!rings[i].Active) { sel = i; break; } if (rings[i].Age > rings[sel].Age) sel = i; }
        SpriteRenderer sr = rings[sel].Renderer; if (sr == null) return;
        rings[sel] = new RingState { Renderer = sr, Color = col, Duration = Mathf.Max(0.08f, dur), StartScale = startScale, EndScale = endScale, Active = true };
        sr.transform.position = pos; sr.transform.localScale = Vector3.one * startScale; sr.color = col; sr.gameObject.SetActive(true);
    }

    private void SpawnText(string value, Vector3 pos, Color color, float size, bool payout)
    {
        int sel = -1; float oldest = -1f;
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i].Label == null) continue; if (!labels[i].Active) { sel = i; break; }
            if (payout && (sel < 0 || (!labels[i].Payout && labels[sel].Payout) || (labels[i].Payout == labels[sel].Payout && labels[i].Age > oldest))) { sel = i; oldest = labels[i].Age; }
        }
        if (sel < 0) return;
        TextMeshPro lbl = labels[sel].Label;
        labels[sel] = new LabelState { Label = lbl, Start = pos, Color = Color.Lerp(color, GaltonTheme.Ink, payout ? 0.52f : 0.28f), Duration = Mathf.Clamp(textDuration * (payout ? 1.45f : 1f), 0.1f, 1.55f), Scale = 0.112f * size, Drift = Random.Range(-0.14f, 0.14f), Active = true, Payout = payout };
        lbl.text = value; lbl.transform.position = pos; lbl.transform.localScale = Vector3.one * labels[sel].Scale; lbl.color = labels[sel].Color; lbl.gameObject.SetActive(true);
    }

    private void PlayFlash(Vector3 pos, Color color, float strength, bool priority, float duration)
    {
        int sel = 0;
        for (int i = 0; i < flashes.Length; i++) { if (!flashes[i].Active || (priority && !flashes[i].Priority)) { sel = i; break; } if (flashes[i].Priority == priority && flashes[i].Age > flashes[sel].Age) sel = i; }
        float peak = Mathf.Min(2.4f, slotFlashIntensity * strength);
        flashes[sel] = new FlashState { Light = flashes[sel].Light, Peak = peak, Duration = Mathf.Clamp(duration, 0.04f, 0.6f), Priority = priority, Active = true };
        Light2D l = flashes[sel].Light; l.transform.position = pos; l.color = Color.Lerp(color, Color.white, 0.25f); l.pointLightOuterRadius = 1.1f + strength * 0.52f;
        l.intensity = ReducedMotion ? Mathf.Min(0.45f, peak * 0.35f) : peak; l.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (labels == null) return; RestoreCamera();
        float dt = Time.unscaledDeltaTime; trauma = ReducedMotion ? 0f : Mathf.MoveTowards(trauma, 0f, dt * 3.8f);
        UpdateVolumeBoost(dt);

        for (int i = 0; i < labels.Length; i++)
        {
            if (!labels[i].Active || labels[i].Label == null) continue;
            var s = labels[i]; s.Age += dt; float t = Mathf.Clamp01(s.Age / s.Duration), ease = 1f - (1f - t) * (1f - t);
            s.Label.transform.position = s.Start + (ReducedMotion ? Vector3.zero : new Vector3(s.Drift * ease, Mathf.Clamp(textRise, 0f, 1.15f) * ease, 0f));
            s.Label.transform.localScale = Vector3.one * (s.Scale * (ReducedMotion ? 1f : 1f + (s.Payout ? 0.34f : 0.22f) * Mathf.Sin(Mathf.Min(1f, t * 4.5f) * Mathf.PI)));
            Color c = s.Color; c.a = 1f - Mathf.Clamp01((t - 0.55f) / 0.45f); s.Label.color = c;
            if (t >= 1f) { s.Active = false; s.Label.gameObject.SetActive(false); }
            labels[i] = s;
        }
        for (int i = 0; i < flashes.Length; i++)
        {
            if (!flashes[i].Active) continue; flashes[i].Age += dt;
            float t = Mathf.Clamp01(flashes[i].Age / flashes[i].Duration), peak = ReducedMotion ? Mathf.Min(0.45f, flashes[i].Peak * 0.35f) : flashes[i].Peak;
            flashes[i].Light.intensity = peak * (1f - t) * (1f - t); if (t >= 1f) { flashes[i].Active = false; flashes[i].Light.gameObject.SetActive(false); }
        }
        for (int i = 0; i < rings.Length; i++)
        {
            if (!rings[i].Active || rings[i].Renderer == null) continue;
            var r = rings[i]; r.Age += dt; float t = Mathf.Clamp01(r.Age / r.Duration);
            r.Renderer.transform.localScale = Vector3.one * Mathf.Lerp(r.StartScale, r.EndScale, 1f - Mathf.Pow(1f - t, 3f));
            Color c = r.Color; c.a = Mathf.Pow(1f - t, 1.8f) * 0.72f; r.Renderer.color = c;
            if (t >= 1f) { r.Active = false; r.Renderer.gameObject.SetActive(false); }
            rings[i] = r;
        }
    }

    private void UpdateVolumeBoost(float dt)
    {
        if (ReducedMotion || postPulse <= 0f) { postPulse = 0f; if (volumeBoosted) ApplyVolume(0f); return; }
        CachePostVolume(); if (!volumeCached) return;
        postPulse = Mathf.MoveTowards(postPulse, 0f, dt * 3.4f); float c = postPulse * postPulse; ApplyVolume(c <= 0.0001f ? 0f : c);
    }

    private void ApplyVolume(float c)
    {
        if (!volumeCached) return; volumeBoosted = c > 0f;
        if (bloom != null) bloom.intensity.Override(baseBloom + 0.52f * c);
        if (chromatic != null) chromatic.intensity.Override(baseChromatic + 0.24f * c);
        if (distortion != null) distortion.intensity.Override(baseDistortion - 0.06f * c);
        if (vignette != null) vignette.intensity.Override(baseVignette + 0.07f * c);
    }

    private void AddShake(float amount) { if (!ReducedMotion) trauma = Mathf.Max(trauma, Mathf.Min(0.68f, amount * 0.65f)); }

    private void BeginCameraRendering(ScriptableRenderContext ctx, Camera cam)
    {
        if (ReducedMotion || trauma <= 0f || camShaken) return;
        if (shakeCam == null || !shakeCam.isActiveAndEnabled) shakeCam = Camera.main;
        if (cam != shakeCam || cam == null) return;
        camRestPos = cam.transform.localPosition; camRestRot = cam.transform.localRotation; renderedCam = cam;
        float clock = Time.unscaledTime * 21f, sq = trauma * trauma, dist = Mathf.Clamp(BouncyBallySettings.Current != null ? BouncyBallySettings.Current.shakeDistance : maxShakeDistance, 0f, 0.05f) * sq;
        cam.transform.localPosition = camRestPos + Vector3.ClampMagnitude(new Vector3(Mathf.Sin(clock), Mathf.Sin(clock * 1.37f + 0.8f), 0f), 1f) * dist;
        cam.transform.localRotation = camRestRot * Quaternion.Euler(0f, 0f, Mathf.Sin(clock * 1.13f + 0.4f) * (0.38f * sq));
        camShaken = true;
    }

    private void EndCameraRendering(ScriptableRenderContext ctx, Camera cam) { if (cam == renderedCam) RestoreCamera(); }
    private void RestoreCamera() { if (camShaken && renderedCam != null) { renderedCam.transform.localPosition = camRestPos; renderedCam.transform.localRotation = camRestRot; } camShaken = false; renderedCam = null; }
}
