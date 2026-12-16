using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Mueve cada bola en arcos parabólicos de pin en pin hasta su ranura final y entrega la recompensa.</summary>
[RequireComponent(typeof(BallBase))]
public class BallController : MonoBehaviour
{
    [Min(0.01f)] [SerializeField] private float segmentDuration = 0.3f;
    [Min(0f)] [SerializeField] private float bounceHeight = 0.55f;

    internal static readonly List<BallController> ActiveControllers = new List<BallController>(64);
    private static readonly WaitForSeconds EndDelay = new WaitForSeconds(0.15f);

    private GaltonBoard board; private BallSpawner spawner; private BallDefinition type;
    private BallBase ball; private BallVisualEffects visuals; private SpriteRenderer ballRenderer; private GaltonEffects effects;
    private double rewardFactor; private float speed, flightSparkTimer;
    private int batchId, batchSlot, startRow, startColumn;
    private bool finished, forceFirstDir, forcedRight;

    public bool IsFirstArrival => spawner != null && spawner.IsFirstArrival(batchId);
    public int CloneDepth { get; private set; }
    public BallDefinition Type => type;
    public BallBase Stats => ball;
    public float BaseSpeed { get; private set; }
    public double PinBonus { get; private set; }
    public double SlotBonus { get; private set; }
    public double PayoutFactor { get; private set; }

    private void Awake() { ball = GetComponent<BallBase>(); visuals = GetComponent<BallVisualEffects>(); ballRenderer = GetComponent<SpriteRenderer>(); }
    private void OnEnable() { if (!ActiveControllers.Contains(this)) ActiveControllers.Add(this); }
    private void OnDisable() => ActiveControllers.Remove(this);
    private void OnDestroy() { ActiveControllers.Remove(this); Finish(); }

    public void Setup(GaltonBoard targetBoard, BallSpawner owner, double value, float movementSpeed, double extraPinBonus, double extraSlotBonus, BallDefinition definition, double payout,
        int id = 0, int slot = 0, int row = 0, int column = 0, bool forceFirst = false, bool forcedRightDir = false, int depth = 0)
    {
        board = targetBoard; spawner = owner; type = definition; batchId = id; batchSlot = slot;
        startRow = Mathf.Max(0, row); startColumn = Mathf.Clamp(column, 0, startRow); forceFirstDir = forceFirst; forcedRight = forcedRightDir;
        CloneDepth = Mathf.Max(0, depth); BaseSpeed = movementSpeed; speed = Mathf.Max(0.01f, movementSpeed);
        PinBonus = extraPinBonus; SlotBonus = extraSlotBonus; PayoutFactor = payout;

        BouncyBallySettings cfg = BouncyBallySettings.Current;
        if (cfg != null) { segmentDuration = cfg.segmentDuration; transform.localScale = Vector3.one * cfg.ballScale; }
        rewardFactor = PayoutFactor * (cfg != null ? cfg.payoutMultiplier : 1f); effects = board != null ? board.Effects : null;
        ball.SetIdentityColor(definition != null ? definition.DisplayColor : Color.white);
        ball.Configure(definition != null ? definition.CustomBehavior : null); ball.Setup(value, board.Colors);
        if (ball.Behavior != null) { speed *= ball.Behavior.speedFactor; transform.localScale *= ball.Behavior.sizeFactor; bounceHeight *= ball.Behavior.bounceFactor; ball.CaptureRestingScale(); }
        StartCoroutine(Traverse());
    }

    private IEnumerator Traverse()
    {
        int col = 0, alt = 0, chain = 0; bool? lastRight = null; bool dup = forceFirstDir && startRow < board.Rows;
        if (dup) { col = startColumn; transform.position = PinContact(startRow, col); } else yield return MoveTo(PinContact(0, 0), false);

        for (int row = dup ? startRow : 0; row < board.Rows; row++)
        {
            Pin pin = board.GetPin(row, col);
            if (dup && row == startRow) { lastRight = forcedRight; if (forcedRight) col++; yield return MoveTo(row == board.Rows - 1 ? board.GetSlotPosition(col) : PinContact(row + 1, col), true); continue; }
            bool right = ball.Direction(row, Random.value < pin.GetEffectiveRightChance(row, col));
            if (lastRight.HasValue && lastRight.Value != right) alt++;
            lastRight = right; chain = pin.Modifier != null ? chain + 1 : 0;

            double bonus = pin.MultiplierBonus + PinBonus + (type.Rule == BallDefinition.BallRule.Alternating ? alt * type.RuleAmount : 0d);
            if (pin.Modifier != null)
            {
                if (pin.Modifier.effect == PinModifierEffect.Accelerator) speed = Mathf.Min(16f, speed * (1f + 0.22f * (float)(GameManager.Instance?.Inventory != null ? GameManager.Instance.Inventory.GetModulePowerFactor(pin.Modifier) : 1d)));
                else if (pin.Modifier.effect == PinModifierEffect.Gravity) speed = Mathf.Max(0.45f, speed * 0.84f);
            }
            int baseContacts = ball.RollContacts(), contacts = baseContacts + spawner.GetRageBounces(batchSlot) - 1; float rageBoost = spawner.GetRageTriggerBoost(batchSlot);
            for (int c = 0; c < contacts; c++)
            {
                float cm = c >= baseContacts ? rageBoost : 1f;
                double applied = ball.AddPinBonus(pin.ResolveContactBonus(bonus, batchId, alt, chain, cm, row, type));
                SoundManager.PlayPinHit(row, pin.Modifier != null, c > 0);
                if (type.Rule == BallDefinition.BallRule.Pulse && pin.Modifier != null) { GameManager.Instance.TriggerPulse(type); effects?.PlayPulseWave(pin.transform.position, type.DisplayColor); }
                pin.PlayImpact(); effects?.PlayPin(pin.transform.position, pin.CurrentColor, applied, type, c); visuals?.PlayBounce(); ball.Contact(pin);
                if (spawner != null && pin.Modifier != null && pin.Modifier.effect == PinModifierEffect.Mirror && !ball.HasDuplicated && pin.RollModifierChance(cm, type)) spawner.TrySpawnMirrorDuplicate(this, batchSlot, batchId, row, col, right);
                spawner?.NotifyPinHit(this, batchSlot, batchId, row, col, right, cm);
                if (c + 1 < contacts) yield return MoveTo(transform.position, true);
            }
            if (right) col++;
            yield return MoveTo(row == board.Rows - 1 ? board.GetSlotPosition(col) : PinContact(row + 1, col), true);
        }

        double slotMult = board.GetMultiplier(col), factor = 1d;
        double reward = ball.ComputeReward(slotMult + SlotBonus) * rewardFactor * GameManager.Instance.PulseFactor(type);
        yield return ball.Resolve(this, result => factor = result); reward *= factor;
        GameManager.Instance.AddMoney(reward); spawner.RecordResult(batchId, col, reward);
        SoundManager.PlaySlotLand(slotMult, col == 0 || col == board.Rows);
        effects?.PlaySlot(board.GetSlotPosition(col), board.Colors != null ? board.Colors.ForSlot(slotMult) : Color.white, reward, type);
        yield return EndDelay; Finish(); Destroy(gameObject);
    }

    internal void CancelForReset() { finished = true; StopAllCoroutines(); Destroy(gameObject); }
    private void Finish() { if (!finished && spawner != null && type != null) { finished = true; spawner.BallFinished(batchId); } }
    private Vector3 PinContact(int row, int col) { Pin pin = board.GetPin(row, col); return new Vector3(pin.CachedRenderer.bounds.center.x, pin.CachedRenderer.bounds.max.y + ballRenderer.bounds.extents.y, pin.transform.position.z); }

    private IEnumerator MoveTo(Vector3 target, bool bounce)
    {
        Vector3 start = transform.position, control = (start + target) * 0.5f + Vector3.up * bounceHeight;
        float oc = spawner != null ? spawner.GetSpeedMultiplier(batchSlot) : 1f, bm = ball != null ? Mathf.Max(0.01f, ball.SpeedMultiplier) : 1f;
        float baseDur = Mathf.Max(0.01f, segmentDuration) / Mathf.Max(0.01f, speed * oc * bm), dur = bounce ? baseDur : baseDur * Mathf.Clamp(Mathf.Sqrt(Vector3.Distance(start, target)) * 0.36f, 0.25f, 0.58f);
        bool hasSpark = effects != null && type != null && (type.RandomOnly || (type.CustomBehavior != null && (type.CustomBehavior.HasCustomSpark || type.CustomBehavior.sizeFactor <= 0.75f || type.CustomBehavior.bounceFactor >= 1.4f)));
        for (float elapsed = 0f; elapsed < dur;)
        {
            elapsed += Time.deltaTime; float t = Mathf.Clamp01(elapsed / dur);
            transform.position = bounce ? Vector3.Lerp(Vector3.Lerp(start, control, t), Vector3.Lerp(control, target, t), t) : Vector3.LerpUnclamped(start, target, 0.12f * t + 0.88f * t * t);
            if (hasSpark && (flightSparkTimer += Time.deltaTime) >= 0.045f) { flightSparkTimer = 0f; effects.EmitFlightTrailSpark(transform.position, type.DisplayColor); }
            yield return null;
        }
        transform.position = target;
    }
}
