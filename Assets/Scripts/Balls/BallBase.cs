using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Estadísticas en vuelo de una bola: valor base, multiplicador acumulado y animación de aparición.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class BallBase : MonoBehaviour
{
    [SerializeField] private double baseValue = 1d, multiplierBonus;
    private GaltonColors colors; private SpriteRenderer ballRenderer; private Color identityColor = Color.white;
    private double gainFactor = 1d; private float alpha = 1f, spawnAnimTimer, spawnAnimDuration; private bool spawnAnimIsDup; private int contactCounter; private Vector3 restingScale = Vector3.one;

    internal static readonly List<BallBase> ActiveBalls = new List<BallBase>(64);
    public SpriteRenderer CachedRenderer => ballRenderer != null ? ballRenderer : (ballRenderer = GetComponent<SpriteRenderer>());
    public BallBehaviour Behavior { get; private set; }
    public float SpeedMultiplier { get; set; } = 1f;
    public double BaseValue => baseValue;
    public double MultiplierBonus => multiplierBonus;
    public double VisualValue { get; private set; }
    public bool HasTouchedPin { get; private set; }
    public bool HasDuplicated { get; private set; }
    public BallDefinition Definition { get; private set; }
    public BallDefinition Appearance { get; private set; }
    public event Action<Color, Color, double> VisualChanged;

    public void MarkPinTouched() => HasTouchedPin = true;
    public void MarkDuplicated() => HasDuplicated = true;
    public void SetDefinitions(BallDefinition def, BallDefinition app) { Definition = def; Appearance = app != null ? app : def; }
    public void SetIdentityColor(Color c) => identityColor = c;
    public void Configure(BallBehaviour b) => Behavior = b;
    public void CaptureRestingScale() => restingScale = transform.localScale;
    private void OnEnable() { if (!ActiveBalls.Contains(this)) ActiveBalls.Add(this); }
    private void OnDisable() => ActiveBalls.Remove(this);

    public void Setup(double value, GaltonColors palette)
    {
        baseValue = GaltonNumbers.NonNegative(value); multiplierBonus = 0d; gainFactor = 1d; alpha = 1f; SpeedMultiplier = 1f;
        contactCounter = 0; HasTouchedPin = HasDuplicated = false; colors = palette; ballRenderer = CachedRenderer;
        restingScale = transform.localScale; spawnAnimIsDup = false; spawnAnimDuration = 0.16f; spawnAnimTimer = 0f;
        UpdateVisualValue(baseValue); Behavior?.OnSetup(this);
    }

    public void SetupDuplicate(double inheritedBonus, float dupGain, float dupAlpha)
    {
        multiplierBonus = GaltonNumbers.NonNegative(inheritedBonus); gainFactor = Mathf.Clamp01(dupGain); alpha = Mathf.Clamp(dupAlpha, 0.05f, 1f);
        spawnAnimIsDup = true; spawnAnimDuration = 0.18f; spawnAnimTimer = 0f; UpdateVisualValue(baseValue * (1d + multiplierBonus));
    }

    private void Update()
    {
        if (spawnAnimDuration <= 0f || spawnAnimTimer >= spawnAnimDuration) return;
        if (GaltonEffects.ReducedMotion) { spawnAnimTimer = spawnAnimDuration; transform.localScale = restingScale; return; }
        spawnAnimTimer = Mathf.Min(spawnAnimDuration, spawnAnimTimer + Time.deltaTime);
        float t = spawnAnimTimer / spawnAnimDuration;
        if (spawnAnimIsDup) transform.localScale = restingScale * (1f + Mathf.Sin(t * Mathf.PI) * (1f - t * 0.35f) * 0.26f);
        else { float ease = 1f - t, wave = Mathf.Cos(t * Mathf.PI * 1.5f) * ease * ease; transform.localScale = new Vector3(restingScale.x * (1f - 0.18f * wave), restingScale.y * (1f + 0.22f * wave), restingScale.z); }
        if (spawnAnimTimer >= spawnAnimDuration) transform.localScale = restingScale;
    }

    public int RollContacts() => Behavior != null ? Behavior.RollContacts(this) : 1;
    public bool Direction(int row, bool right) => Behavior != null ? Behavior.OverrideDirection(row, right) : right;
    public void Contact(Pin pin) => Behavior?.OnPinContact(this, pin, ++contactCounter);
    public IEnumerator Resolve(BallController controller, Action<double> done) { if (Behavior != null) yield return Behavior.ResolveLanding(this, controller, done); else done?.Invoke(1d); }
    public double AddPinBonus(double amt) { double ap = GaltonNumbers.NonNegative(Behavior != null ? Behavior.ModifyPinBonus(amt) : amt) * gainFactor; multiplierBonus += ap; UpdateVisualValue(baseValue * (1d + multiplierBonus)); return ap; }
    public double ComputeReward(double slotMult) { double r = baseValue * (1d + multiplierBonus) * Math.Max(1d, slotMult); if (Behavior != null) r = Behavior.ModifyReward(r); UpdateVisualValue(r); return r; }

    public void UpdateVisualValue(double value)
    {
        VisualValue = GaltonNumbers.NonNegative(value);
        Color ballCol = Color.Lerp(identityColor, colors != null ? colors.ForBall(VisualValue) : Color.white, 0.25f);
        Color trailCol = Color.Lerp(identityColor, colors != null ? colors.ForTrail(VisualValue) : Color.white, 0.3f);
        ballCol.a *= alpha; trailCol.a *= alpha; if (ballRenderer != null) ballRenderer.color = ballCol;
        VisualChanged?.Invoke(ballCol, trailCol, VisualValue);
    }
}
