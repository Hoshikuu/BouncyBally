using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>Reproductor de música desde carpeta externa (.mp3, .ogg, .wav) con aleatorio e historial.</summary>
public class MusicFolderPlayer : MonoBehaviour
{
    public const string MusicVolumePrefKey = "BB_MusicVolume";
    private const string MusicFolderKey = "BB_MusicFolder", MusicShuffleKey = "BB_MusicShuffle";
    [SerializeField] private AudioSource musicSource;

    private readonly List<string> tracks = new List<string>();
    private readonly List<int> playHistory = new List<int>();
    private float musicVolume = 0.55f;
    private string musicFolder = string.Empty;
    private bool shuffle, isLoading;
    private int currentTrackIndex = -1, loadToken, consecutiveFailures;
    private AudioClip currentClip;

    public bool IsPaused { get; private set; }
    public int TrackCount => tracks.Count;
    public int CurrentTrackIndex => currentTrackIndex;
    public string CurrentTrackName { get; private set; } = string.Empty;
    public string StatusText { get; private set; } = string.Empty;
    public string MusicFolder => musicFolder;
    public event Action StateChanged;

    public float MusicVolume { get => musicVolume; set { musicVolume = SaveFloat(MusicVolumePrefKey, Mathf.Clamp01(value)); if (musicSource != null) musicSource.volume = musicVolume; StateChanged?.Invoke(); } }
    public bool Shuffle { get => shuffle; set { if (shuffle != value) { shuffle = value; PlayerPrefs.SetInt(MusicShuffleKey, shuffle ? 1 : 0); PlayerPrefs.Save(); StateChanged?.Invoke(); } } }

    private void Awake()
    {
        if (musicSource == null) musicSource = GetComponent<AudioSource>();
        if (musicSource != null) { musicSource.playOnAwake = false; musicSource.loop = false; }
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePrefKey, 0.55f));
        shuffle = PlayerPrefs.GetInt(MusicShuffleKey, 0) != 0;
        string saved = PlayerPrefs.GetString(MusicFolderKey, string.Empty);
        musicFolder = string.IsNullOrWhiteSpace(saved) ? DefaultFolder() : saved.Trim();
        if (musicSource != null) musicSource.volume = musicVolume;
    }

    private void Start() => ReloadFolder();
    private void Update() { if (musicSource != null && !IsPaused && !isLoading && tracks.Count > 0 && currentClip != null && !musicSource.isPlaying) SkipTrack(1); }
    public void SetFolder(string path) { musicFolder = string.IsNullOrWhiteSpace(path) ? DefaultFolder() : path.Trim(); PlayerPrefs.SetString(MusicFolderKey, musicFolder); PlayerPrefs.Save(); ReloadFolder(); }
    public void NextTrack() => SkipTrack(1);
    public void PreviousTrack() => SkipTrack(-1);
    public void ToggleShuffle() => Shuffle = !Shuffle;
    public void OpenFolderInExplorer() { if (EnsureFolder(out _) && Directory.Exists(musicFolder)) Application.OpenURL(new Uri(musicFolder).AbsoluteUri); }

    public void ReloadFolder()
    {
        loadToken++; isLoading = false; consecutiveFailures = 0; currentTrackIndex = -1; CurrentTrackName = string.Empty;
        tracks.Clear(); playHistory.Clear(); StopAndDestroyClip();
        if (!EnsureFolder(out string err)) { StatusText = err; StateChanged?.Invoke(); return; }
        try { foreach (string f in Directory.GetFiles(musicFolder, "*.*", SearchOption.AllDirectories)) if (GetAudioType(f) != AudioType.UNKNOWN) tracks.Add(f); tracks.Sort(StringComparer.OrdinalIgnoreCase); }
        catch (Exception ex) { tracks.Clear(); StatusText = "Failed to scan folder: " + ex.Message; StateChanged?.Invoke(); return; }
        if (tracks.Count == 0) { StatusText = "No music files found — drop .mp3, .wav, or .ogg into folder"; StateChanged?.Invoke(); return; }
        StartLoading(shuffle ? UnityEngine.Random.Range(0, tracks.Count) : 0, false);
    }

    public void TogglePlayPause()
    {
        if (tracks.Count == 0) { ReloadFolder(); return; }
        IsPaused = !IsPaused;
        if (IsPaused) { if (musicSource != null && musicSource.isPlaying) musicSource.Pause(); StatusText = string.IsNullOrEmpty(CurrentTrackName) ? "Paused" : "Paused: " + CurrentTrackName; StateChanged?.Invoke(); }
        else if (musicSource != null && currentClip != null) { if (musicSource.time > 0f && musicSource.time < currentClip.length - 0.05f) musicSource.UnPause(); else musicSource.Play(); StatusText = CurrentTrackName; StateChanged?.Invoke(); }
        else if (!isLoading) StartLoading(Mathf.Clamp(currentTrackIndex, 0, tracks.Count - 1), false);
    }

    private void SkipTrack(int dir)
    {
        if (tracks.Count == 0) return; IsPaused = false; consecutiveFailures = 0;
        if (tracks.Count == 1 && currentClip != null && musicSource != null) { musicSource.Stop(); musicSource.time = 0f; musicSource.Play(); StatusText = CurrentTrackName; StateChanged?.Invoke(); return; }
        int next;
        if (dir < 0 && playHistory.Count > 0) { next = playHistory[playHistory.Count - 1]; playHistory.RemoveAt(playHistory.Count - 1); if (next < 0 || next >= tracks.Count) next = (currentTrackIndex - 1 + tracks.Count) % tracks.Count; }
        else if (dir < 0) next = currentTrackIndex < 0 ? 0 : (currentTrackIndex - 1 + tracks.Count) % tracks.Count;
        else if (shuffle && tracks.Count > 1) { int r = UnityEngine.Random.Range(0, tracks.Count - 1); next = r >= currentTrackIndex && currentTrackIndex >= 0 ? r + 1 : r; }
        else next = currentTrackIndex < 0 ? 0 : (currentTrackIndex + 1) % tracks.Count;
        StartLoading(next, dir > 0);
    }

    private bool EnsureFolder(out string err)
    {
        err = string.Empty; if (string.IsNullOrWhiteSpace(musicFolder)) musicFolder = DefaultFolder();
        if (string.Equals(musicFolder, DefaultFolder(), StringComparison.OrdinalIgnoreCase) && !Directory.Exists(musicFolder))
            try { Directory.CreateDirectory(musicFolder); } catch (Exception ex) { err = "Could not create Music folder: " + ex.Message; return false; }
        if (!Directory.Exists(musicFolder)) { err = "Folder not found: " + musicFolder; return false; }
        return true;
    }

    private void StartLoading(int index, bool recordHistory)
    {
        if (index < 0 || index >= tracks.Count) return;
        if (recordHistory && currentTrackIndex >= 0 && currentTrackIndex != index) { playHistory.Add(currentTrackIndex); if (playHistory.Count > 64) playHistory.RemoveAt(0); }
        StartCoroutine(LoadRoutine(index, ++loadToken));
    }

    private IEnumerator LoadRoutine(int index, int token)
    {
        string path = tracks[index]; AudioType audioType = GetAudioType(path); if (audioType == AudioType.UNKNOWN) yield break;
        isLoading = true; currentTrackIndex = index; CurrentTrackName = Path.GetFileNameWithoutExtension(path);
        StatusText = "Loading: " + CurrentTrackName; StateChanged?.Invoke();
        using var req = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, audioType);
        yield return req.SendWebRequest(); if (token != loadToken) yield break;
        AudioClip clip = req.result == UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(req) : null;
        if (clip == null) { isLoading = false; consecutiveFailures++; StatusText = (req.result != UnityWebRequest.Result.Success ? "Failed to load: " : "Invalid audio clip: ") + CurrentTrackName; StateChanged?.Invoke(); if (req.result != UnityWebRequest.Result.Success && consecutiveFailures < tracks.Count && !IsPaused) StartLoading((index + 1) % tracks.Count, false); yield break; }
        consecutiveFailures = 0; StopAndDestroyClip(); currentClip = clip; currentClip.name = CurrentTrackName;
        if (musicSource != null) { musicSource.clip = currentClip; musicSource.volume = musicVolume; musicSource.loop = false; if (!IsPaused) musicSource.Play(); }
        isLoading = false; StatusText = IsPaused ? "Paused: " + CurrentTrackName : CurrentTrackName; StateChanged?.Invoke();
    }

    private void StopAndDestroyClip() { if (musicSource != null) { musicSource.Stop(); musicSource.clip = null; } if (currentClip != null) { Destroy(currentClip); currentClip = null; } }
    private static float SaveFloat(string k, float v) { PlayerPrefs.SetFloat(k, v); PlayerPrefs.Save(); return v; }
    private static AudioType GetAudioType(string p) => Path.GetExtension(p).ToLowerInvariant() switch { ".mp3" => AudioType.MPEG, ".ogg" => AudioType.OGGVORBIS, ".wav" => AudioType.WAV, _ => AudioType.UNKNOWN };
#if UNITY_EDITOR
    private static string DefaultFolder() => Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? Application.dataPath, "Music");
#else
    private static string DefaultFolder() => Path.Combine(Application.persistentDataPath, "Music");
#endif
    private void OnDestroy() { loadToken++; StopAndDestroyClip(); }
}
