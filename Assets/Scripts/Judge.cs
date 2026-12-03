using System;
using System.Collections.Generic;
using UnityEngine;

public enum Judgement
{
    Miss,
    OK,
    Great,
    Perfect
}

public class Judge : MonoBehaviour
{
    public static event Action<Judgement> OnDodgeSuccess;
    public static event Action OnCounterStarted;
    public static event Action<Judgement> OnCounterHit;
    public static event Action OnCounterWindowOpen;
    public static event Action OnCounterWindowClosed;
    public static event Action OnCounterMiss;
    public static event Action OnCounterEnded;

    public static event Action OnInputReceived;
    public static event Action<bool> OnValidateInput;
    public static event Action<Judgement, double> OnJudgementRating;
    public static event Action<bool> OnSequenceEnd;

    [Header("Judgements")]
    [SerializeField] private int _perfectRange;
    [SerializeField] private int _greatRange;

    private List<Note> _phase = new List<Note>();
    private int _phaseFirstBeat;

    private double _lastInputProximity;
    private int _targetBeat;
    private bool _inputReceived = false;
    private bool _ranValidation = false;
    private bool _successfulSequence = true;

    private bool _windowOpen;
    private bool _counterAvailable;
    [SerializeField] private bool _counterWindowOpen;
    private bool _counterPressed;
    private bool _counterActive;
    private bool _counterBeatLive;
    private bool _counterBeatHit;
    private int _halfBeatCounter;

    [Header("Audio")]
    [SerializeField] private AudioClip _hitSuccessSound;
    [SerializeField] private AudioClip _hitFailureSound;
    private AudioSource _audioSource;

    [Header("Debugging")]
    [SerializeField] private int _nextCorrectInput = 0;
    [SerializeField] private int _lastReceivedInput = 0;
    [SerializeField] private bool _debugMessages = false;

    public void Start()
    {
        _audioSource = GetComponent<AudioSource>();

        PlayerController.OnCounterPress += ReceiveCounterPress;
        PlayerController.OnPlayerAction += ReceiveInput;
        Metronome.OnJudgeWindowOpened += OnWindowOpened;
        Metronome.OnJudgeWindowClosed += OnWindowClosed;
        GameManager.ResetGameState += ResetState;
    }

    public void SetListenPhase(List<Note> pattern, int firstBeat)
    {
        _phase = new List<Note>(pattern);
        _phaseFirstBeat = firstBeat;
        _counterPressed = false;
    }

    public void TryOpenCounterWindow()
    {
        if (_counterAvailable) _counterWindowOpen = true;
    }

    private void OnWindowOpened(int beat)
    {
        _counterAvailable = GameManager.Instance.Counter.IsFull;
        _windowOpen = true;
        _counterPressed = false;
        _targetBeat = beat;
        if (_counterAvailable && beat == _phaseFirstBeat - 1 && beat <= _phaseFirstBeat) _counterWindowOpen = true;

        int i = beat - _phaseFirstBeat;

        Note note = (i >= 0 && i < _phase.Count) ? _phase[i] : Note.Blank;

        if (_counterActive && beat >= _phaseFirstBeat)
        {
            if (GameManager.Instance.Metronome.HalfBeatsEnabled) 
            {
                _halfBeatCounter++;

                if (_halfBeatCounter % 2 != 1) return;
            }

            OnCounterWindowOpen?.Invoke();
            SetNextInput(0);
            _counterBeatLive = true;
            _counterBeatHit = false;
            return;
        }

        SetNextInput((int)note);
    }

    private void OnWindowClosed()
    {
        _windowOpen = false;

        if (_counterWindowOpen && _targetBeat == _phaseFirstBeat + 1)
        {
            _counterWindowOpen = false;
            _counterAvailable = false;
        }

        if (_counterActive)
        {
            //if (GameManager.Instance.Metronome.HalfBeatsEnabled && _halfBeatCounter % 2 != 1) return;

            if (_counterBeatLive && !_counterBeatHit) OnCounterMiss?.Invoke();
            _counterBeatLive = false;
            OnCounterWindowClosed?.Invoke();

            if (_targetBeat - _phaseFirstBeat == _phase.Count - 1)
            {
                _counterActive = false;
                _halfBeatCounter = 0;
                OnCounterEnded?.Invoke();
            }
            return;
        }

        ValidateLastInput();
        if (_phase.Count > 0 && _targetBeat - _phaseFirstBeat == _phase.Count - 1)
        {
            OnSequenceEnd?.Invoke(_successfulSequence);
            _successfulSequence = true;
        }
    }

    public void SetNextInput(int input) 
    {
        if (input != 0 && _debugMessages) Debug.Log($"Judge waiting for input: {(Note)input}");

        _ranValidation = false;
        _inputReceived = false;
        _lastReceivedInput = 0;
        _nextCorrectInput = input;
    }

    public void TestInputTime(double inputTime) 
    {
        _nextCorrectInput = 1;

        ReceiveInput(1, inputTime);

        _nextCorrectInput = 0;
    }

    private void ReceiveCounterPress(double inputTime)
    {
        if (!_counterWindowOpen || _counterPressed) return;
        _counterPressed = true;
        _counterActive = true;
        _counterAvailable = false;
        _successfulSequence = true;
        OnCounterStarted?.Invoke();
    }

    private void HandleCounterInput(double inputTime)
    {
        if (!_counterBeatLive || _counterBeatHit) return;
        double prox = GameManager.Instance.Music.RealtimeToSongMs(inputTime)
                      - (GameManager.Instance.Metronome.BeatTimeMs(_targetBeat) + GameManager.Instance.EffectiveOffset);
        if (Math.Abs(prox) > GameManager.Instance.Metronome.TimingWindowMargin) return;

        _counterBeatHit = true;
        Judgement j = GetJudgementFromProximity(prox);
        OnCounterHit?.Invoke(j);
        OnJudgementRating?.Invoke(j, prox);
        _audioSource.PlayOneShot(_hitSuccessSound);
    }

    public void ReceiveInput(int input, double inputTime)
    {
        if (_counterActive) { HandleCounterInput(inputTime); return; }

        if (!_inputReceived) 
        {
            if (_debugMessages) Debug.Log($"Judge received player input: {(Note)input}");

            double expectedInputTime = GameManager.Instance.Metronome.BeatTimeMs(_targetBeat) + GameManager.Instance.EffectiveOffset;
            double songInputTime = GameManager.Instance.Music.RealtimeToSongMs(inputTime);
            double inputProximity = songInputTime - expectedInputTime;

            _lastReceivedInput = input;
            _lastInputProximity = inputProximity;
            _inputReceived = true;
            OnInputReceived?.Invoke();

            ValidateLastInput();
        }
    }

    private void ValidateLastInput() 
    {
        if (_ranValidation || _nextCorrectInput == 0 || _nextCorrectInput == 7) return;

        _ranValidation = true;

        bool valid = false;

        if (_lastReceivedInput == _nextCorrectInput && Math.Abs(_lastInputProximity) <= GameManager.Instance.Metronome.TimingWindowMargin) valid = true;
        else _successfulSequence = false;

        Judgement judgement = valid ? GetJudgementFromProximity(_lastInputProximity) : Judgement.Miss;

        if (valid && !GameManager.Instance.Calibrating) OnDodgeSuccess?.Invoke(judgement);

        if (!GameManager.Instance.Calibrating) OnValidateInput?.Invoke(valid);
        OnJudgementRating?.Invoke(judgement, _lastInputProximity);

        if (valid) _audioSource.PlayOneShot(_hitSuccessSound);
        else _audioSource.PlayOneShot(_hitFailureSound);

        if (_nextCorrectInput != 0 && _debugMessages) Debug.Log($"Player succeeded note: {valid} (Expected {_nextCorrectInput}, Received {_lastReceivedInput})");
    }

    private Judgement GetJudgementFromProximity(double proximity) 
    {
        if (Math.Abs(proximity) < _perfectRange)
        {
            return Judgement.Perfect;
        }
        else if (Math.Abs(proximity) < _greatRange)
        {
            return Judgement.Great;
        }
        else
        {
            return Judgement.OK;
        }
    }

    private void ResetState() 
    {
        _successfulSequence = true;
        _lastReceivedInput = 0;
        _nextCorrectInput = 0;
        _inputReceived = false;
        _ranValidation = false;
        _phase = new List<Note>();

        _windowOpen = false;
        _counterAvailable = false;
        _counterWindowOpen = false;
        _counterPressed = false;
        _counterActive = false;
        _counterBeatLive = false;
        _counterBeatHit = false;
        _halfBeatCounter = 0;
    }
}
