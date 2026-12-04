using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MusicController : MonoBehaviour
{
    public static event Action StartingSongLoad;
    public static event Action SongLoaded;

    public AudioSource AudioSource;
    [SerializeField] private float _pitchReduction = 1f;
    [SerializeField] private float _songFadeoutTime = 4f; 
    [SerializeField] private double _leadInSeconds = 0.25;
    [SerializeField] private AudioClip _titleScreenMusic;
    private bool _playingMusic = true;
    private bool _fade = false;
    [SerializeField] private bool _debugging = false;

    private readonly HashSet<AudioClip> _loadedAudio = new HashSet<AudioClip>();
    private Coroutine _previewRoutine;
    private Coroutine _playRoutine;

    private double _songStartDsp;
    private double _lastDsp;
    private double _lastDspRealtime;

    public void Start()
    {
        AudioSource = GetComponent<AudioSource>();
        AudioSource.clip = _titleScreenMusic;
        GameManager.ToggleMusic += ToggleMusic;
        PlayMenuMusic();
    }

    private void Update()
    {
        if (_debugging)
        {
            Debug.Log($"audio {AudioSource.time:F3}s  vs clock {SongTimeInSeconds():F3}s");
            return;
        }

        if (_fade)
        {
            AudioSource.volume = Mathf.Max(0f, AudioSource.volume - (Time.deltaTime / _songFadeoutTime) * GameManager.Instance.AudioManager.GetMusicVolume());
        }
        else if (_playingMusic)
        {
            AudioSource.pitch = Mathf.Min(1f, AudioSource.pitch + Time.deltaTime * _pitchReduction);
        }
        else
        {
            AudioSource.pitch = Mathf.Max(0f, AudioSource.pitch - Time.deltaTime * _pitchReduction);
        }
    }

    private IEnumerator PlayRoutine(AudioClip clip)
    {
        if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        while (clip.loadState == AudioDataLoadState.Loading) yield return null;
        if (clip.loadState != AudioDataLoadState.Loaded) yield break;

        Debug.Log("Song loaded");

        _loadedAudio.Add(clip);
        AudioSource.clip = clip;
        AudioSource.pitch = 1f;
        AudioSource.time = 0;
        _playingMusic = true;
        _playRoutine = null;

        if (AudioSource.clip.loadState != AudioDataLoadState.Loaded)
        {
            Debug.LogWarning("Song not fully loaded: the start will be late and the clock will be off.");
        }

        _songStartDsp = AudioSettings.dspTime + _leadInSeconds;
        AudioSource.PlayScheduled(_songStartDsp);
    }

    public void PlaySong(AudioClip clip) 
    {
        Debug.Log("Attempting to play song: " + clip.name);

        if (clip == null) return;
        if (_playRoutine != null) StopCoroutine(_playRoutine);
        AudioSource.Stop();
        _playRoutine = StartCoroutine(PlayRoutine(clip));
    }

    public void PreviewSong(AudioClip clip, float startTime, float delay = 0.4f)
    {
        if (_previewRoutine != null) StopCoroutine(_previewRoutine);
        AudioSource.Stop();
        StartingSongLoad?.Invoke();

        _previewRoutine = StartCoroutine(PreviewRoutine(clip, startTime, delay));
    }

    private IEnumerator PreviewRoutine(AudioClip clip, float startTime, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);

        if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        while (clip.loadState == AudioDataLoadState.Loading) yield return null;
        if (clip.loadState != AudioDataLoadState.Loaded) yield break;

        SongLoaded?.Invoke();
        _loadedAudio.Add(clip);
        AudioSource.clip = clip;
        AudioSource.pitch = 1f;
        AudioSource.time = Mathf.Min(startTime, clip.length - 1f);
        AudioSource.Play();
        _previewRoutine = null;
    }

    public void UnloadSongsExcept(AudioClip keep)
    {
        if (AudioSource.clip != keep && _loadedAudio.Contains(AudioSource.clip))
        {
            AudioSource.Stop();
        }

        foreach (AudioClip clip in _loadedAudio) 
        {
            if (clip != keep) clip.UnloadAudioData();
        }
            
        _loadedAudio.RemoveWhere(c => c != keep);
    }

    public float SongTimeInMilliseconds() 
    {
        if (!AudioSource.isPlaying) return 0f;

        // Current hardware time minus the start hardware time equals elapsed seconds
        double elapsedSeconds = AudioSettings.dspTime - _songStartDsp;

        // Convert to milliseconds
        return (float)(elapsedSeconds * 1000.0);
    }

    public double SongTimeToDspTime(double songTime) 
    {
        return _songStartDsp + songTime;
    }

    public double SongTimeInSeconds()
    {
        return AudioSettings.dspTime - _songStartDsp;
    }

    private void ToggleMusic(bool toggle) 
    {
        _playingMusic = toggle;
        if (toggle)
        {
            _fade = false;
            ResetVolume();
        }
    }

    public void WinEffect() 
    {
        _fade = true;
    }

    public void PlayMenuMusic() 
    {
        _fade = false;
        ResetVolume();
        PlaySong(_titleScreenMusic);
    }

    private void ResetVolume() 
    {
        GameManager.Instance.AudioManager.ApplyMasterVolume();
    }

    public double RealtimeToSongMs(double realtime)
    {
        double dsp = AudioSettings.dspTime;
        if (dsp != _lastDsp) { _lastDsp = dsp; _lastDspRealtime = Time.realtimeSinceStartupAsDouble; }
        double dspAtThatTime = _lastDsp + (realtime - _lastDspRealtime);
        return (dspAtThatTime - _songStartDsp) * 1000.0;
    }
}
