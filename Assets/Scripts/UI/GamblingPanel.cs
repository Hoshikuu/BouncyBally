using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Modal de ruleta activado por la Gambler Ball al aterrizar, con giro ponderado por Suerte.</summary>
public class GamblingPanel : MonoBehaviour
{
    public static GamblingPanel Instance { get; private set; }
    [SerializeField] private GameObject root;
    [SerializeField] private RectTransform wheel;
    [SerializeField] private TMP_Text resultLabel;
    [SerializeField] private Button spinButton;
    [SerializeField] private float spinDuration = 2.2f, resultDuration = 0.85f;

    private readonly float[] sectorWeights = new float[10];
    private BallBase owner; private bool waitingForClick, spinning, skipRequested;

    private void Awake() { Instance = this; spinButton.onClick.AddListener(BeginSpin); root.SetActive(false); }
    private void Update() { if (owner == null && root.activeSelf) { waitingForClick = spinning = skipRequested = false; spinButton.interactable = false; root.SetActive(false); } }

    public IEnumerator Spin(BallBase ball, Action<double> done)
    {
        while (owner != null) yield return null; owner = ball; root.SetActive(true); root.transform.SetAsLastSibling();
        if (SkillTreeController.Instance?.Window is GameObject stw && root.transform.parent == stw.transform.parent) root.transform.SetSiblingIndex(stw.transform.GetSiblingIndex());
        wheel.localRotation = Quaternion.identity; wheel.localScale = Vector3.one;
        spinning = skipRequested = false; waitingForClick = spinButton.interactable = true;
        resultLabel.text = "CLICK THE WHEEL TO SPIN"; resultLabel.color = GaltonTheme.Gold;
        while (waitingForClick) yield return null;

        resultLabel.text = "SPINNING... (CLICK TO SKIP)"; resultLabel.color = GaltonTheme.Ink;
        int sector = RollWeightedSector(), lastCrossing = 0; float target = 1440f + sector * 36f;
        spinning = spinButton.interactable = true; skipRequested = false;

        for (float t = 0f; t < spinDuration && !skipRequested; t += Time.unscaledDeltaTime)
        {
            float angle = target * (1f - Mathf.Pow(1f - Mathf.Clamp01(t / spinDuration), 3f)); wheel.localRotation = Quaternion.Euler(0f, 0f, angle);
            int cr = Mathf.FloorToInt(angle / 36f); if (cr != lastCrossing) { lastCrossing = cr; SoundManager.PlayRouletteTick(); }
            yield return null;
        }
        wheel.localRotation = Quaternion.Euler(0f, 0f, target); spinning = skipRequested = spinButton.interactable = false;

        int factor = RouletteWheel.Multipliers[sector];
        resultLabel.color = factor == 0 ? GaltonTheme.Danger : factor == 1 ? GaltonTheme.Ink : factor == 5 ? GaltonTheme.Accent : GaltonTheme.Gold;
        resultLabel.text = factor == 0 ? "BUST | x0" : factor == 1 ? "SAFE | x1" : factor == 5 ? "BIG WIN | x5!" : "JACKPOT | x10!!";
        SoundManager.PlayRouletteResult(factor);
        if (factor >= 5 && GameManager.Instance?.Board != null) GameManager.Instance.Board.Effects?.PlayCelebration(GameManager.Instance.Board.GetSpawnPosition(), resultLabel.color, factor >= 10 ? 0.95f : 0.65f, factor >= 10 ? 0.85f : 0.40f);
        if (!GaltonEffects.ReducedMotion && factor >= 5) { for (float p = 0f; p < 0.25f; p += Time.unscaledDeltaTime) { wheel.localScale = Vector3.Lerp(Vector3.one * 1.08f, Vector3.one, p / 0.25f); yield return null; } wheel.localScale = Vector3.one; }
        yield return new WaitForSecondsRealtime(resultDuration); root.SetActive(false); owner = null; done(factor);
    }

    private int RollWeightedSector()
    {
        float luck = GameManager.Instance != null ? GameManager.Instance.GetLuck(owner?.Definition) : 0f;
        if (luck <= 0f) return UnityEngine.Random.Range(0, RouletteWheel.Multipliers.Length);
        float total = 0f; for (int i = 0; i < RouletteWheel.Multipliers.Length; i++) { int m = RouletteWheel.Multipliers[i]; total += sectorWeights[i] = m >= 5 ? 1f + luck * (m >= 10 ? 1.5f : 1f) : 1f; }
        float roll = UnityEngine.Random.value * total; for (int i = 0; i < sectorWeights.Length; i++) if ((roll -= sectorWeights[i]) <= 0f) return i;
        return sectorWeights.Length - 1;
    }

    private void BeginSpin() { if (!SkillTreeController.IsAnyOpen && owner != null) { if (waitingForClick) waitingForClick = false; else if (spinning) skipRequested = true; } }
    private void OnDestroy() { if (spinButton != null) spinButton.onClick.RemoveListener(BeginSpin); if (Instance == this) Instance = null; }
}
