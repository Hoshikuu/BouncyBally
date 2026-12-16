using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Gestor de efectos de sonido con persistencia y síntesis procedural de respaldo si no hay clip asignado.</summary>
public class SoundManager : MonoBehaviour
{
    public const string SfxVolumePrefKey = "BB_SfxVolume";
    private const int SampleRate = 44100;
    private static readonly float[] Pentatonic = { 392f, 440f, 493.88f, 587.33f, 659.25f, 783.99f };
    public static SoundManager Instance { get; private set; }

    [SerializeField] private AudioSource sfxSource;
    [Header("Optional Clip Overrides")]
    [SerializeField] private AudioClip pinHitClip, slotLandClip, bigWinSlotClip, batchLaunchClip;
    [SerializeField] private AudioClip buttonClickClip, skillBuyClip, pinUpgradeClip, capsuleOpenClip, capsuleRevealClip;
    [SerializeField] private AudioClip rouletteTickClip, rouletteWinClip, rouletteBustClip, dupliballClip, bouncyRageClip, overclockClip, prestigeClip;

    private float sfxVolume = 0.8f, lastPinTime = -10f, lastSlotTime = -10f, lastTickTime = -10f;
    private readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();

    public float SfxVolume { get => sfxVolume; set { sfxVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(SfxVolumePrefKey, sfxVolume); PlayerPrefs.Save(); if (sfxSource != null) sfxSource.volume = sfxVolume; } }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; } Instance = this;
        if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefKey, 0.8f));
        if (sfxSource != null) sfxSource.volume = sfxVolume;
    }

    public static void PlayPinHit(int row, bool hasMod, bool heavy)
    {
        if (Instance == null || Time.unscaledTime - Instance.lastPinTime < 0.035f) return;
        Instance.lastPinTime = Time.unscaledTime;
        if (Instance.pinHitClip != null) { Instance.PlayClip(Instance.pinHitClip, heavy ? 0.85f : 0.6f); return; }
        int idx = ((row % Pentatonic.Length) + Pentatonic.Length) % Pentatonic.Length; float f = Pentatonic[idx], dur = heavy ? 0.105f : hasMod ? 0.095f : 0.075f;
        Instance.PlaySynth(null, (heavy ? "PinH_" : hasMod ? "PinM_" : "Pin_") + idx, dur, heavy ? 0.72f : hasMod ? 0.65f : 0.58f, heavy ? 0.8f : hasMod ? 0.68f : 0.55f, t =>
            heavy ? (Mathf.Sin(2f * Mathf.PI * f * 0.5f * Mathf.Lerp(1.15f, 0.92f, Mathf.Clamp01(t / 0.05f)) * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * f * t) * 0.45f) * Env(t, 0.002f, 34f, dur)
            : (Mathf.Sin(2f * Mathf.PI * f * t) + (hasMod ? 0.28f : 0.22f) * Mathf.Sin(4f * Mathf.PI * f * t) + (hasMod ? 0.22f * Mathf.Sin(6f * Mathf.PI * f * t) : 0f)) * Env(t, 0.002f, hasMod ? 38f : 46f, dur));
    }

    public static void PlaySlotLand(double mult, bool bigWin)
    {
        if (Instance == null || Time.unscaledTime - Instance.lastSlotTime < 0.045f) return; Instance.lastSlotTime = Time.unscaledTime;
        if (bigWin || mult >= 5d) Instance.PlayChord(Instance.bigWinSlotClip, "SlotBig", 0.42f, 0.78f, 0.85f, 0.07f, 13f, 0.22f, 523.25f, 659.25f, 783.99f, 1046.5f);
        else Instance.PlayChord(Instance.slotLandClip, "Slot", 0.21f, 0.68f, 0.68f, 0.06f, 20f, 0.2f, 587.33f, 880f);
    }

    public static void PlayBatchLaunch(bool auto) => Instance?.PlaySweep(Instance.batchLaunchClip, auto ? "BatchAuto" : "BatchManual", auto ? 0.075f : 0.095f, auto ? 0.48f : 0.72f, auto ? 0.48f : 0.8f, auto ? 210f : 190f, auto ? 440f : 560f, auto ? 42f : 34f, auto ? 0f : 0.25f);
    public static void PlayButtonClick() => Instance?.PlaySweep(Instance.buttonClickClip, "Click", 0.025f, 0.55f, 0.65f, 920f, 440f, 155f);
    public static void PlaySkillBuy() => Instance?.PlayChord(Instance.skillBuyClip, "SkillBuy", 0.22f, 0.72f, 0.85f, 0.07f, 18f, 0.2f, 659.25f, 987.77f);
    public static void PlayPinUpgrade() => Instance?.PlaySweep(Instance.pinUpgradeClip, "PinUpg", 0.19f, 0.72f, 0.8f, 880f, 880f, 22f, 0.45f);
    public static void PlayCapsuleOpen() => Instance?.PlaySweep(Instance.capsuleOpenClip, "CapOpen", 0.45f, 0.7f, 0.85f, 240f, 840f, 4f, 0.3f);
    public static void PlayCapsuleReveal() => Instance?.PlayChord(Instance.capsuleRevealClip, "CapRev", 0.48f, 0.78f, 0.9f, 0.06f, 11f, 0.25f, 523.25f, 659.25f, 783.99f, 1046.5f);
    public static void PlayPrestige() => Instance?.PlayChord(Instance.prestigeClip, "Prestige", 0.68f, 0.82f, 0.95f, 0.09f, 7f, 0.28f, 523.25f, 659.25f, 783.99f, 1046.5f);

    public static void PlayRouletteTick() { if (Instance != null && Time.unscaledTime - Instance.lastTickTime >= 0.015f) { Instance.lastTickTime = Time.unscaledTime; Instance.PlaySweep(Instance.rouletteTickClip, "RTick", 0.02f, 0.55f, 0.6f, 1250f, 520f, 190f); } }
    public static void PlayRouletteResult(int factor) { if (Instance == null) return; if (factor <= 0) Instance.PlayChord(Instance.rouletteBustClip, "RBust", 0.34f, 0.72f, 0.82f, 0.10f, 15f, 0.16f, 329.63f, 246.94f, 196f); else if (factor >= 5) Instance.PlayChord(Instance.rouletteWinClip, "RWin", 0.54f, 0.82f, 0.92f, 0.07f, 12f, 0.25f, 523.25f, 659.25f, 783.99f, 1046.5f, 1318.51f); else Instance.PlayChord(Instance.rouletteWinClip, "RSafe", 0.22f, 0.68f, 0.75f, 0.07f, 18f, 0.19f, 523.25f, 659.25f); }
    public static void PlayEffectTrigger(int type) { if (Instance == null) return; if (type == 0) Instance.PlayChord(Instance.dupliballClip, "FxDup", 0.25f, 0.74f, 0.85f, 0.055f, 15f, 0.28f, 659.25f, 987.77f); else if (type == 1) Instance.PlaySweep(Instance.bouncyRageClip, "FxRage", 0.30f, 0.76f, 0.88f, 220f, 587.33f, 11f, 0.45f); else Instance.PlayChord(Instance.overclockClip, "FxOC", 0.28f, 0.76f, 0.88f, 0.045f, 20f, 0.24f, 523.25f, 783.99f, 1174.66f, 1567.98f); }

    private void PlayChord(AudioClip ov, string key, float dur, float peak, float gain, float step, float dec, float harm, params float[] freqs) =>
        PlaySynth(ov, key, dur, peak, gain, t => { float sum = 0f; for (int i = 0; i < freqs.Length; i++) { float lt = t - i * step; if (lt >= 0f) sum += (Mathf.Sin(2f * Mathf.PI * freqs[i] * lt) + harm * Mathf.Sin(4f * Mathf.PI * freqs[i] * lt)) * Env(lt, 0.0025f, dec, dur - i * step); } return sum; });

    private void PlaySweep(AudioClip ov, string key, float dur, float peak, float gain, float f0, float f1, float dec, float harm = 0f) =>
        PlaySynth(ov, key, dur, peak, gain, t => { float f = Mathf.Lerp(f0, f1, Mathf.Sqrt(Mathf.Clamp01(t / dur))); return (Mathf.Sin(2f * Mathf.PI * f * t) + (harm > 0f ? harm * Mathf.Sin(3f * Mathf.PI * f * t) : 0f)) * Env(t, 0.002f, dec, dur); });

    private void PlaySynth(AudioClip ov, string key, float dur, float peak, float gain, Func<float, float> fn)
    {
        if (ov != null) { PlayClip(ov, gain); return; }
        if (!clipCache.TryGetValue(key, out AudioClip clip) || clip == null)
        {
            int n = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate)); float[] smp = new float[n]; float maxAbs = 0f;
            for (int i = 0; i < n; i++) { smp[i] = fn(i / (float)SampleRate); maxAbs = Mathf.Max(maxAbs, Mathf.Abs(smp[i])); }
            if (maxAbs > 0.0001f) { float s = Mathf.Clamp(peak, 0.05f, 0.9f) / maxAbs; for (int i = 0; i < n; i++) smp[i] *= s; }
            clip = AudioClip.Create(key, n, 1, SampleRate, false); clip.SetData(smp, 0); clipCache[key] = clip;
        }
        PlayClip(clip, gain);
    }

    private void PlayClip(AudioClip clip, float gain) { if (clip != null && sfxSource != null && sfxVolume > 0.001f) { sfxSource.volume = sfxVolume; sfxSource.PlayOneShot(clip, Mathf.Clamp01(gain)); } }
    private static float Env(float t, float att, float dec, float dur) => t < 0f || t > dur ? 0f : (att > 0f ? Mathf.Clamp01(t / att) : 1f) * Mathf.Exp(-dec * t) * (dur - t < 0.004f ? Mathf.Clamp01((dur - t) / 0.004f) : 1f);
    private void OnDestroy() { foreach (AudioClip c in clipCache.Values) if (c != null) Destroy(c); clipCache.Clear(); if (Instance == this) Instance = null; }
}
