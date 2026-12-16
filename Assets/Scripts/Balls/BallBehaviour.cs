using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BallSpecialKind { None = 0, Basket = 1, Beach = 2, Ghost = 3, Golden = 4, Steel = 5, Trick = 6, Gambler = 7, Sticky = 8, Marble = 9, Chemical = 10, Constructor = 11 }

/// <summary>Comportamiento configurable por bola (física, bonificadores, habilidades especiales y partículas).</summary>
[CreateAssetMenu(menuName = "BouncyBally/Ball Behaviour")]
public class BallBehaviour : ScriptableObject
{
    private static readonly List<BallBase> chemCandidates = new List<BallBase>(64);
    public BallSpecialKind specialKind = BallSpecialKind.None;
    public float speedFactor = 1f, sizeFactor = 1f, bounceFactor = 1f;
    public double flatPinBonus = 0d, pinBonusFactor = 1d, rewardFactor = 1d;
    public bool randomOnly = false;
    [Range(0f, 1f)] public float appearanceChance = 0f;
    [Header("Parámetros especiales")]
    public bool firstBounceRight = true;
    [Min(1)] public int contacts = 3, chemicalEveryContacts = 3, plansPerLanding = 1;
    [Range(0f, 1f)] public float repeatContactChance = 0.3f;
    [Range(0f, 0.9f)] public float speedVariation = 0.6f;
    [Min(1f)] public double raceWinnerFactor = 2d;
    [Min(0)] public double chemicalBonus = 0.5d;

    public bool CanMultiDuplicate => specialKind == BallSpecialKind.Ghost;
    public bool HasHeavyLanding => specialKind == BallSpecialKind.Steel || speedFactor <= 0.35f;
    public bool HasCustomSpark => specialKind is not (BallSpecialKind.None or BallSpecialKind.Beach or BallSpecialKind.Steel);
    public string TraitTag => specialKind switch
    {
        BallSpecialKind.Basket => "BOUNCE", BallSpecialKind.Beach => "FLOAT", BallSpecialKind.Ghost => "GHOST", BallSpecialKind.Golden => "GOLD",
        BallSpecialKind.Steel => "HEAVY", BallSpecialKind.Trick => "TRICK", BallSpecialKind.Gambler => "SPIN", BallSpecialKind.Sticky => "STICKY",
        BallSpecialKind.Marble => "RACE", BallSpecialKind.Chemical => "CHEM", BallSpecialKind.Constructor => "PLAN", _ => string.Empty
    };

    public void OnSetup(BallBase ball) { if (specialKind == BallSpecialKind.Marble && ball != null) ball.SpeedMultiplier = Mathf.Max(0.25f, 1f + UnityEngine.Random.Range(-speedVariation, speedVariation)); }
    public bool OverrideDirection(int row, bool defaultRight) => specialKind == BallSpecialKind.Trick && row == 0 ? firstBounceRight : defaultRight;
    public double ModifyPinBonus(double amt) => amt * pinBonusFactor + flatPinBonus;
    public double ModifyReward(double r) => r * rewardFactor;
    public int RollContacts(BallBase b) => specialKind != BallSpecialKind.Sticky ? 1 : ((GameManager.Instance != null ? GameManager.Instance.BoostChance(repeatContactChance, b?.Definition) : repeatContactChance) is float ch && (ch >= 1f || UnityEngine.Random.value < ch)) ? contacts : 1;
    public void PlayLandingEffect(GaltonEffects fx, Vector3 pos, Color color, double reward) { if (specialKind == BallSpecialKind.Constructor) fx?.SpawnSpecialCallout(pos + Vector3.up * 0.62f, $"+{plansPerLanding} PLAN!", GaltonTheme.Gold); }

    public void OnPinContact(BallBase ball, Pin pin, int count)
    {
        if (specialKind != BallSpecialKind.Chemical || ball == null || chemicalEveryContacts <= 0 || count % chemicalEveryContacts != 0) return;
        chemCandidates.Clear(); foreach (BallBase other in BallBase.ActiveBalls) if (other != null && other != ball && other.isActiveAndEnabled && other.gameObject.scene == ball.gameObject.scene) chemCandidates.Add(other);
        BallBase target = chemCandidates.Count == 0 ? ball : chemCandidates[UnityEngine.Random.Range(0, chemCandidates.Count)];
        target.AddPinBonus(chemicalBonus);
        (pin != null ? (pin.Board != null ? pin.Board.Effects : pin.GetComponentInParent<GaltonEffects>()) : null)?.PlayChemicalReaction(pin != null ? pin.transform.position : ball.transform.position, target.transform.position, chemicalBonus);
    }

    public IEnumerator ResolveLanding(BallBase ball, BallController controller, Action<double> done)
    {
        if (specialKind == BallSpecialKind.Gambler && GamblingPanel.Instance != null) yield return GamblingPanel.Instance.Spin(ball, done);
        else { if (specialKind == BallSpecialKind.Constructor) BallPlans.Add(plansPerLanding); done?.Invoke(specialKind == BallSpecialKind.Marble && controller != null && controller.IsFirstArrival ? raceWinnerFactor : 1d); }
    }

    public void PlayPinHitEffect(GaltonEffects fx, Vector3 pos, Color color)
    {
        if (fx == null || specialKind == BallSpecialKind.None) return;
        if (specialKind == BallSpecialKind.Gambler) { fx.EmitBehaviorBurst(pos, GaltonTheme.Danger, 4, 1.5f, 2.2f, 0.06f, 0.095f); fx.EmitBehaviorBurst(pos, GaltonTheme.Gold, 3, 1.2f, 1.8f, 0.05f, 0.085f); return; }
        (Color col, int cnt, float minS, float maxS, float minZ, float maxZ) = specialKind switch
        {
            BallSpecialKind.Basket => (new Color(1f, 0.55f, 0.1f), 6, 1.8f, 3.0f, 0.06f, 0.10f), BallSpecialKind.Beach => (new Color(0.75f, 0.95f, 1f), 5, 1.2f, 2.2f, 0.05f, 0.09f),
            BallSpecialKind.Ghost => (new Color(0.75f, 0.94f, 1f), 5, 1.1f, 1.9f, 0.05f, 0.085f), BallSpecialKind.Golden => (GaltonTheme.Gold, 7, 1.8f, 2.8f, 0.065f, 0.11f),
            BallSpecialKind.Steel => (new Color(0.86f, 0.88f, 0.90f), 6, 1.7f, 2.7f, 0.06f, 0.105f), BallSpecialKind.Trick => (new Color(0.85f, 0.35f, 1f), 6, 1.5f, 2.4f, 0.06f, 0.095f),
            BallSpecialKind.Sticky => (GaltonTheme.EmeraldGlow, 6, 1.2f, 2.0f, 0.06f, 0.095f), BallSpecialKind.Marble => (new Color(0.45f, 0.9f, 1f), 5, 1.5f, 2.3f, 0.055f, 0.09f),
            BallSpecialKind.Chemical => (GaltonTheme.EmeraldGlow, 6, 1.4f, 2.4f, 0.06f, 0.10f), _ => (GaltonTheme.Gold, 5, 1.5f, 2.3f, 0.06f, 0.095f)
        };
        fx.EmitBehaviorBurst(pos, col, cnt, minS, maxS, minZ, maxZ);
    }
}
