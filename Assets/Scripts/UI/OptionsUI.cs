using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Ventana de opciones: movimiento reducido, volumen de SFX/Música y carpeta de música externa.</summary>
public class OptionsUI : MonoBehaviour
{
    private const string ReducedMotionKey = "BB_ReducedMotion";
    [SerializeField] private GameObject root;
    [SerializeField] private Button backButton, motionButton, testSfxButton, applyFolderButton, browseFolderButton, openFolderButton, reloadMusicButton, prevTrackButton, playPauseButton, nextTrackButton, shuffleButton;
    [SerializeField] private TMP_Text motionLabel, sfxVolumeLabel, musicVolumeLabel, nowPlayingLabel, playPauseLabel, shuffleLabel;
    [SerializeField] private Slider sfxSlider, musicSlider;
    [SerializeField] private TMP_InputField folderInput;
    [SerializeField] private SoundManager soundManager;
    [SerializeField] private MusicFolderPlayer musicPlayer;

    private bool initialized, subscribed;
    public bool IsOpen => root != null && root.activeSelf;
    public event Action BackRequested;
    private void Awake() => GaltonEffects.ReducedMotion = PlayerPrefs.GetInt(ReducedMotionKey, 0) != 0;

    public void Initialize()
    {
        if (initialized) return; if (soundManager == null) soundManager = SoundManager.Instance;
        backButton?.onClick.AddListener(() => { if (BackRequested != null) BackRequested.Invoke(); else if (GamePresentation.Instance != null) GamePresentation.Instance.CloseOptions(); else Close(); });
        motionButton?.onClick.AddListener(() => { GaltonEffects.ReducedMotion = !GaltonEffects.ReducedMotion; PlayerPrefs.SetInt(ReducedMotionKey, GaltonEffects.ReducedMotion ? 1 : 0); PlayerPrefs.Save(); RefreshMotionLabel(); });
        testSfxButton?.onClick.AddListener(() => SoundManager.PlaySkillBuy());
        applyFolderButton?.onClick.AddListener(() => { if (musicPlayer != null) { musicPlayer.SetFolder(folderInput != null ? folderInput.text : ""); SyncFolderInput(); RefreshMusicState(); } });
        browseFolderButton?.onClick.AddListener(BrowseFolder); openFolderButton?.onClick.AddListener(() => musicPlayer?.OpenFolderInExplorer());
        reloadMusicButton?.onClick.AddListener(() => { if (musicPlayer != null) { musicPlayer.ReloadFolder(); SyncFolderInput(); RefreshMusicState(); } });
        prevTrackButton?.onClick.AddListener(() => musicPlayer?.PreviousTrack()); playPauseButton?.onClick.AddListener(() => musicPlayer?.TogglePlayPause());
        nextTrackButton?.onClick.AddListener(() => musicPlayer?.NextTrack()); shuffleButton?.onClick.AddListener(() => musicPlayer?.ToggleShuffle());

        InitSlider(sfxSlider, soundManager != null ? soundManager.SfxVolume : PlayerPrefs.GetFloat(SoundManager.SfxVolumePrefKey, 0.8f), v => { if (soundManager == null) soundManager = SoundManager.Instance; if (soundManager != null) soundManager.SfxVolume = v; else { PlayerPrefs.SetFloat(SoundManager.SfxVolumePrefKey, Mathf.Clamp01(v)); PlayerPrefs.Save(); } RefreshVolumeLabels(); });
        InitSlider(musicSlider, musicPlayer != null ? musicPlayer.MusicVolume : PlayerPrefs.GetFloat(MusicFolderPlayer.MusicVolumePrefKey, 0.55f), v => { if (musicPlayer != null) musicPlayer.MusicVolume = v; else { PlayerPrefs.SetFloat(MusicFolderPlayer.MusicVolumePrefKey, Mathf.Clamp01(v)); PlayerPrefs.Save(); } RefreshVolumeLabels(); });
        if (musicPlayer != null) { musicPlayer.StateChanged += RefreshMusicState; subscribed = true; }
        initialized = true; Close(); RefreshMotionLabel(); RefreshVolumeLabels(); RefreshMusicState();
    }

    private static void InitSlider(Slider s, float val, UnityEngine.Events.UnityAction<float> fn) { if (s != null) { s.minValue = 0f; s.maxValue = 1f; s.SetValueWithoutNotify(val); s.onValueChanged.AddListener(fn); } }
    public void Open() { if (!initialized) Initialize(); if (root != null) { root.SetActive(true); root.transform.SetAsLastSibling(); } SyncFolderInput(); RefreshMotionLabel(); RefreshVolumeLabels(); RefreshMusicState(); }
    public void Close() { if (root != null) root.SetActive(false); }
    private void SyncFolderInput() { if (folderInput != null && musicPlayer != null) folderInput.text = musicPlayer.MusicFolder; }
    private void RefreshMotionLabel() { if (motionLabel != null) motionLabel.text = "MOTION: " + (GaltonEffects.ReducedMotion ? "LOW" : "HIGH"); }

    private void BrowseFolder()
    {
#if UNITY_EDITOR
        string sel = UnityEditor.EditorUtility.OpenFolderPanel("Select Music Folder", !string.IsNullOrWhiteSpace(folderInput?.text) ? folderInput.text : (musicPlayer?.MusicFolder ?? ""), "");
        if (!string.IsNullOrEmpty(sel)) { if (folderInput != null) folderInput.text = sel; musicPlayer?.SetFolder(sel); RefreshMusicState(); }
#else
        musicPlayer?.OpenFolderInExplorer();
#endif
    }

    private void RefreshVolumeLabels()
    {
        if (sfxVolumeLabel != null) sfxVolumeLabel.text = Mathf.RoundToInt((sfxSlider != null ? sfxSlider.value : soundManager != null ? soundManager.SfxVolume : 0.8f) * 100f) + "%";
        if (musicVolumeLabel != null) musicVolumeLabel.text = Mathf.RoundToInt((musicSlider != null ? musicSlider.value : musicPlayer != null ? musicPlayer.MusicVolume : 0.55f) * 100f) + "%";
    }

    private void RefreshMusicState()
    {
        bool hasTracks = musicPlayer != null && musicPlayer.TrackCount > 0;
        if (nowPlayingLabel != null) nowPlayingLabel.text = musicPlayer == null ? "No music player in scene" : hasTracks && musicPlayer.CurrentTrackIndex >= 0 ? $"{(musicPlayer.IsPaused ? "PAUSED: " : "")}{musicPlayer.CurrentTrackName} ({musicPlayer.CurrentTrackIndex + 1}/{musicPlayer.TrackCount})" : musicPlayer.StatusText;
        if (playPauseLabel != null) playPauseLabel.text = musicPlayer != null && !musicPlayer.IsPaused ? "PAUSE" : "PLAY";
        if (shuffleLabel != null) shuffleLabel.text = "SHUFFLE: " + (musicPlayer != null && musicPlayer.Shuffle ? "ON" : "OFF");
        if (prevTrackButton != null) prevTrackButton.interactable = hasTracks; if (nextTrackButton != null) nextTrackButton.interactable = hasTracks; if (playPauseButton != null) playPauseButton.interactable = hasTracks;
    }

    private void OnDestroy() { if (subscribed && musicPlayer != null) musicPlayer.StateChanged -= RefreshMusicState; subscribed = false; }
}
