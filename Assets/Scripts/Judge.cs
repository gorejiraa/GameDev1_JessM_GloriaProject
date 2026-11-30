using System;
using System.Collections.Generic;
using System.Drawing;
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

        PlayerController.OnPlayerAction += ReceiveInput;
        Metronome.OnJudgeWindowOpened += OnWindowOpened;
        Metronome.OnJudgeWindowClosed += OnWindowClosed;
        GameManager.ResetGameState += ResetState;
    }

    public void SetListenPhase(List<Note> pattern, int firstBeat)
    {
        _phase = new List<Note>(pattern);
        _phaseFirstBeat = firstBeat;
    }

    private void OnWindowOpened(int beat)
    {
        _targetBeat = beat;
        int i = beat - _phaseFirstBeat;

        int inputNote = 0;

        if (i >= 0 && i < _phase.Count)
        {
            inputNote = (int)_phase[i];
        }

        SetNextInput(inputNote);
    }

    private void OnWindowClosed()
    {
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

    public double GetCalibrationProximity(double inputTime, int visualOffset) 
    {
        double expectedInputTime = GameManager.Instance.Metronome.BeatTimeMs(_targetBeat) + visualOffset;
        double songInputTime = GameManager.Instance.Music.RealtimeToSongMs(inputTime);
        return songInputTime - expectedInputTime;
    }

    public void ReceiveInput(int input, double inputTime)
    {
        if (!_inputReceived) 
        {
            if (_debugMessages) Debug.Log($"Judge received player input: {(Note)input}");

            double expectedInputTime = GameManager.Instance.Metronome.BeatTimeMs(_targetBeat) + GameManager.Instance.InputOffset;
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

        OnValidateInput?.Invoke(valid);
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
    }
}
