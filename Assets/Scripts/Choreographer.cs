using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

public class Choreographer : MonoBehaviour
{
    private enum ChoreographerState
    {
        Setting,
        Waiting,
        Demonstrating,
        Listening
    }

    private enum PatternMode
    {
        Random,
        Pool,
        Ordered
    }

    private static readonly Dictionary<PatternName, int[]> PatternPools = new Dictionary<PatternName, int[]>
    {
        { PatternName.RandomEasy, new[] { 1, 2, 3, 4, 5, 6 } },
        { PatternName.RandomHalfbeat, new[] { 7, 8, 9 } },
    };

    public static event Action<int> OnBeatDemo;
    public static event Action OnSwitchToDemoState;
    public static event Action OnSwitchToListenState;
    public static event Action OnEndListenPhase;
    public static event Action<int, Note, int> OnNoteSpawned;
    public static event Action<bool> OnBlankPattern;
    public static event Action OnCounterPrompt;

    private static readonly Regex _patternSetRegex = new Regex(@"\d+");

    [SerializeField] private int _counterPromptBeats = 3;
    public int BeatsBeforeSetting = 4;
    [SerializeField] private GameObject _notePrefab;
    [SerializeField] private PresetPatternList _patternList;

    private List<Pattern> _allPresetPatterns;
    private List<Pattern> _activePresetPatterns;
    private List<Note> _currentPattern;
    private List<PatternName> _orderedPatterns;
    private bool _specificPatterns;
    private int _orderedPatternIndex;
    private bool _onBlanks;

    private PatternMode _mode = PatternMode.Random;
    private List<int> _poolIndexes = new List<int>();
    private bool _blankOverride;
    private int BarLength => _halfBeats ? _beatsInBar * 2 : _beatsInBar;

    private int _currentPatternBeat = 0;
    private int _currentPatternLength = 8;
    private int _beatsInBar = 8;

    [Header("Debugging")]
    [SerializeField] private bool _debugMessages = false;
    [SerializeField] private ChoreographerState _state = ChoreographerState.Waiting;
    [SerializeField] private int _nextDemoBeat;
    [SerializeField] private int _nextListenBeat;
    [SerializeField] private int _activeBeat;
    [SerializeField] private bool _disableBlanks = false;
    [SerializeField] private bool _lastSequenceNoteIsGo = false;
    [SerializeField] private bool _halfBeats = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        ResetValues();
        _allPresetPatterns = _patternList.Patterns.ToList();
    }

    public void ResetValues()
    {
        _state = ChoreographerState.Waiting;
        _currentPattern = new List<Note>();
        _beatsInBar = GameManager.Instance.Metronome.BeatsInBar;
        _currentPatternLength = _beatsInBar;
        _activeBeat = 0;
        _nextDemoBeat = GameManager.Instance.Metronome.BeatsInBar + 1;
        _nextListenBeat = _nextDemoBeat;
        _currentPatternBeat = 0;
    }

    public void ResetValues(Track track)
    {
        _state = ChoreographerState.Waiting;
        _currentPattern = new List<Note>();

        _currentPatternBeat = 0;
        _activeBeat = 0;
        _orderedPatternIndex = 0;
        _blankOverride = false;

        _beatsInBar = track.BeatsInBar;
        _currentPatternLength = _beatsInBar;
        _halfBeats = track.HalfBeatsEnabled;
        _orderedPatterns = track.OrderedPatterns;
        _specificPatterns = track.OrderedPatterns.Count > 0 ? true : false;
        

        _mode = (track.OrderedPatterns != null && track.OrderedPatterns.Count > 0) ? PatternMode.Ordered
              : (track.RandomPatterns || _allPresetPatterns.Count == 0) ? PatternMode.Random
              : PatternMode.Pool;
        _poolIndexes = DefaultPool();
        _activePresetPatterns = _allPresetPatterns.ToList();

        _nextDemoBeat = _halfBeats ? (track.GameplayStartBeat * 2) + 1 : track.GameplayStartBeat + 1;
        _nextListenBeat = _nextDemoBeat;
    }

    // Update is called once per frame
    void Update()
    {
        if (GameManager.Instance.Metronome.GetActiveBeat() != -1) _activeBeat = GameManager.Instance.Metronome.GetActiveBeat();

        if (_state == ChoreographerState.Waiting)
        {
            if (_activeBeat >= _nextDemoBeat - BeatsBeforeSetting) _state = ChoreographerState.Setting;
        }
        else if (_state == ChoreographerState.Setting)
        {
            SetNextPattern();
            _nextListenBeat += _currentPatternLength;
            _state = ChoreographerState.Demonstrating;
            OnSwitchToDemoState?.Invoke();
        }
        else if (_state == ChoreographerState.Demonstrating)
        {
            if (_activeBeat == _nextDemoBeat)
            {
                // Demo the beat using pattern[CurrentPatternBeat]
                OnBeatDemo.Invoke((int)_currentPattern[_currentPatternBeat]);
                float noteHitTime = (float)GameManager.Instance.Metronome.BeatTimeMs(_activeBeat + _currentPatternLength)
                    + GameManager.Instance.VisualOffset;
                
                if(!GameManager.Instance.Judge.CounterActive) SpawnNote(noteHitTime, (Note)_currentPattern[_currentPatternBeat]);

                if (_debugMessages) Debug.Log($"Demo: {_currentPattern[_currentPatternBeat]} (Bar {_currentPatternBeat + 1}/{_currentPatternLength})");

                _nextDemoBeat++;

                if (_currentPatternBeat == (_currentPatternLength - 1) - _counterPromptBeats && GameManager.Instance.Counter.IsFull)
                {
                    OnCounterPrompt?.Invoke();
                    float promptHitTime = (float)GameManager.Instance.Metronome.BeatTimeMs(_activeBeat + _counterPromptBeats)
                    + GameManager.Instance.VisualOffset;
                    SpawnNote(promptHitTime, Note.Blank, true);
                }

                if (_currentPatternBeat >= _currentPatternLength - 2) GameManager.Instance.Judge.TryOpenCounterWindow();

                _currentPatternBeat++;
            }
            if (_nextDemoBeat == _nextListenBeat)
            {
                _nextDemoBeat += _currentPatternLength;
                _currentPatternBeat = 0;
                _state = ChoreographerState.Listening;
                GameManager.Instance.Judge.SetListenPhase(_currentPattern, _nextListenBeat);
                OnSwitchToListenState?.Invoke();
            }
        }
        else if (_state == ChoreographerState.Listening)
        {
            if (_activeBeat == _nextListenBeat)
            {
                OnBeatDemo.Invoke(-1);

                // Tell judge to listen for pattern[CurrentBeatPattern]
                if (_debugMessages) Debug.Log($"Listening for: {_currentPattern[_currentPatternBeat]} (Bar {_currentPatternBeat + 1}/{_currentPatternLength})");

                _nextListenBeat++;

                _currentPatternBeat++;
            }
            if (_nextListenBeat == _nextDemoBeat)
            {
                _currentPatternBeat = 0;
                _state = ChoreographerState.Setting;
                OnEndListenPhase?.Invoke();
            }
        }
    }

    public void SpawnNote(float hitTime, Note note, bool counterPrompt = false)
    {
        if ((note == Note.Blank || note == Note.Finish) && !counterPrompt) return;

        // Pass the prefab reference, position, and rotation
        OnNoteSpawned.Invoke(_activeBeat + _currentPatternLength, note, _currentPatternBeat);
        GameObject newNote = Instantiate(_notePrefab);
        newNote.GetComponent<NoteController>().Initialize(hitTime, note, counterPrompt);
    }

    public void SetNextPattern()
    {
        List<Note> notes;
        if (_blankOverride) notes = FromPreset(0);
        else
        {
            switch (_mode)
            {
                case PatternMode.Random: notes = GenerateRandom(); break;
                case PatternMode.Pool: notes = FromPreset(PickFrom(_poolIndexes)); break;
                default: notes = FromPreset(NextOrderedIndex()); break;
            }
        }
        _currentPattern = notes;
        _currentPatternLength = notes.Count;
    }

    private int NextOrderedIndex()
    {
        PatternName entry = _orderedPatterns[_orderedPatternIndex];
        if (_orderedPatternIndex < _orderedPatterns.Count - 1) _orderedPatternIndex++;
        return PatternPools.TryGetValue(entry, out int[] pool) ? PickFrom(pool) : (int)entry;
    }

    private static int PickFrom(IList<int> pool) => pool[UnityEngine.Random.Range(0, pool.Count)];

    private List<Note> FromPreset(int index)
    {
        if (index < 0 || index >= _allPresetPatterns.Count) { Debug.LogError($"Pattern {index} doesn't exist"); index = 0; }
        Pattern p = _allPresetPatterns[index];
        var notes = new List<Note>(p.Notes);

        if (_halfBeats && !p.HalfBeats)
        {
            notes = notes.SelectMany(n => new[] { n, Note.Blank }).ToList();
        }

        if (notes.Count > BarLength) notes.RemoveRange(BarLength, notes.Count - BarLength);
        return notes;
    }

    private List<Note> GenerateRandom()
    {
        int min = _disableBlanks ? 1 : 0;
        var notes = new List<Note>();
        for (int i = 0; i < BarLength; i++) notes.Add((Note)UnityEngine.Random.Range(min, 5));
        if (_lastSequenceNoteIsGo) notes[notes.Count - 1] = Note.Finish;
        return notes;
    }

    public void ToggleBlankPatterns(bool toggle)
    {
        _blankOverride = toggle;
        OnBlankPattern?.Invoke(toggle);
    }

    public void SetActivePatterns(string patternIndexes)
    {
        _poolIndexes = _patternSetRegex.Matches(patternIndexes).Cast<Match>()
            .Select(m => int.Parse(m.Value))
            .Where(i => i >= 0 && i < _allPresetPatterns.Count).ToList();
        if (_poolIndexes.Count == 0) _poolIndexes = DefaultPool();
        _mode = PatternMode.Pool;
    }

    private List<int> DefaultPool()
    {
        return new List<int> { 1, 2, 3, 4, 5, 6 };
    }
}
