using System;
using UnityEngine;

public class Metronome : MonoBehaviour
{
    public static event Action OnBeatWindowOpened;
    public static event Action OnBeatPassed;
    public static event Action OnBeatWindowClosed;
    public static event Action<int> OnJudgeWindowOpened;
    public static event Action OnJudgeBeatPassed;
    public static event Action OnJudgeWindowClosed;
    public static event Action<int> OnBeatWindowOpenedWithBeat;
    public static event Action<double> OnBeatDurationSet;

    private MusicController _music;

    [Header("Current Track Info")]
    public double BPM;
    public int BeatsInBar;
    public double TimingWindowMargin = 80;
    public bool HalfBeatsEnabled = false;

    private readonly WindowClock _audio = new WindowClock();
    private readonly WindowClock _judge = new WindowClock();

    private double _trackOffsetMs;
    private int _beatLoopOffset;
    private int _loopRegionStartBeat;
    private int _loopRegionEndBeat;

    [Header("Debug Info")]
    [SerializeField] private bool _debugMessages = false;
    [SerializeField] private int _activeBeat;
    [SerializeField] private double _beatDurationMs;
    [SerializeField] private double _bufferTimeMs = 50;

    public bool GameplayActive { get; private set; } = false;

    public void Start()
    {
        _music = GameManager.Instance.Music;

        _audio.Opened += beat => 
        { 
            OnBeatWindowOpened?.Invoke(); 
            OnBeatWindowOpenedWithBeat?.Invoke(beat);
            _activeBeat = _audio.ActiveBeat;
            LoopCheck(beat);
        };
        _audio.Passed += () => OnBeatPassed?.Invoke();
        _audio.Closed += () => OnBeatWindowClosed?.Invoke();
        _judge.Opened += beat => OnJudgeWindowOpened?.Invoke(beat);
        _judge.Passed += () => OnJudgeBeatPassed?.Invoke();
        _judge.Closed += () => OnJudgeWindowClosed?.Invoke();
    }

    public void Update()
    {
        if (!GameplayActive) return;

        double now = _music.SongTimeInMilliseconds();
        _audio.Tick(now);
        _judge.Tick(now);
    }

    public void ResetValues(Track track, int inputOffset, int timingWindow)
    {
        BPM = track.BPM;
        BeatsInBar = track.BeatsInBar;
        _trackOffsetMs = track.Offset;
        
        HalfBeatsEnabled = track.HalfBeatsEnabled;
        TimingWindowMargin = timingWindow;

        _beatLoopOffset = 0;
        _loopRegionEndBeat = track.LoopRegionEndBeat;
        _loopRegionStartBeat = track.LoopRegionStartBeat;

        _beatDurationMs = (60 / BPM) * 1000;
        if (HalfBeatsEnabled) _beatDurationMs /= 2;
        OnBeatDurationSet?.Invoke(_beatDurationMs / 1000);

        if (_beatDurationMs / 2 <= TimingWindowMargin) TimingWindowMargin = _beatDurationMs * 0.5f;

        _audio.Reset(track.Offset, _beatDurationMs, TimingWindowMargin);
        _judge.Reset(track.Offset + inputOffset, _beatDurationMs, TimingWindowMargin);
    }

    public double GetCurrentBeat()
    {
        double currentSongTime = _music.SongTimeInMilliseconds();

        return currentSongTime / _beatDurationMs;
    }

    public int GetActiveBeat() 
    {
        return _audio.ActiveBeat;
    }

    public int GetProximityToNearestBeat()
    {
        return GetProximityToNearestBeat(_music.SongTimeInMilliseconds());
    }

    public int GetProximityToNearestBeat(double songTimeMs)
    {
        if (_beatDurationMs <= 0) return 0;
        int beat = (int)Math.Round((songTimeMs - _trackOffsetMs) / _beatDurationMs) + 1;
        return (int)Math.Round(songTimeMs - BeatTimeMs(beat));
    }

    public void ToggleGameplay(bool toggle) 
    {
        GameplayActive = toggle;
    }

    public double BeatTimeMs(int beat)
    {
        return _beatDurationMs * (beat - 1) + _trackOffsetMs;
    }

    private void LoopCheck(int beat) 
    {
        if (_loopRegionEndBeat == 0 || _loopRegionStartBeat == 0) return;

        if (beat >= _loopRegionEndBeat + _beatLoopOffset) 
        {
            if (_debugMessages) Debug.Log($"Beat: {beat} vs Loop Time: {_loopRegionEndBeat + _beatLoopOffset} (LoopEnd {_loopRegionEndBeat} + LoopOffset {_beatLoopOffset}");

            _beatLoopOffset += _loopRegionEndBeat - _loopRegionStartBeat;

            SetSongTimeAtBeat(_loopRegionStartBeat);
        }
    }

    public void SetSongTimeAtBeat(int beat) 
    {
        _music.AudioSource.time = (float)BeatTimeMs(beat + 1) / 1000;
    }

    public double NextBeatPositionDspTime()
    {
        return GameManager.Instance.Music.SongTimeToDspTime((_audio.NextBeat) / 1000);
    }

    public void ShiftJudgeDelta(double delta) 
    {
        _judge.Shift(delta);
    }

    private class WindowClock
    {
        public event Action<int> Opened;     
        public event Action Passed;          
        public event Action Closed;

        public int ActiveBeat = -1;
        public double NextBeat;

        private int _lastBeat;
        private double _dur;
        private double _margin;
        private bool _passed;

        public void Reset(double firstBeatMs, double dur, double margin)
        {
            _lastBeat = 0; 
            ActiveBeat = -1; 
            _passed = false;
            NextBeat = firstBeatMs; 
            _dur = dur; 
            _margin = margin;
        }

        public void Tick(double now)
        {
            if (ActiveBeat == -1 && now >= NextBeat - _margin)
            {
                ActiveBeat = _lastBeat + 1;
                _passed = false;
                Opened?.Invoke(ActiveBeat);
            }
            if (now >= NextBeat && !_passed) 
            {
                _passed = true; 
                Passed?.Invoke(); 
            }
            if (now >= NextBeat + _margin)
            {
                _lastBeat++; 
                NextBeat += _dur; 
                ActiveBeat = -1;
                Closed?.Invoke();
            }
        }

        public void Shift(double delta) 
        {
            NextBeat += delta;
        }
    }
}

