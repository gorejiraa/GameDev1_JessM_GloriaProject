using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class OffsetCalculator : MonoBehaviour
{
    public static event Action<int, int> Complete;

    public Track CalculationTrack;
    public GameObject OffsetDialogueBox;
    public GameObject PhaseOnePanel;
    public GameObject PhaseTwoPanel;
    public TextMeshProUGUI OffsetDialogueText;
    public TextMeshProUGUI VisualOffsetText;
    public List<Image> VisualizerImages;

    [SerializeField] private int _inputsNeeded = 10;
    private List<double> _proximityReads = new List<double>();

    [SerializeField] private bool _debugMessages = false;
    private int _phase = 0;
    private int _visImageIndex = 0;
    private int _tempVisualOffset = 0;

    private void Start()
    {
        Metronome.OnJudgeWindowOpened += FlashImageEnable;
        Metronome.OnJudgeWindowClosed += FlashImageDisable;
    }

    private void OnEnable()
    {
        Debug.Log("offset calculator enabled");
        _visImageIndex = 0;
        _tempVisualOffset = 0;
        _phase = 1;
        OffsetDialogueBox.SetActive(true);
        PhaseOnePanel.SetActive(true);
        PhaseTwoPanel.SetActive(false);
        UpdateVisualOffsetText();
    }

    private void OnDisable()
    {
        OffsetDialogueBox.SetActive(false);
    }

    public void OnBeatPress(InputAction.CallbackContext context)
    {
        if (!context.started || _proximityReads.Count >= _inputsNeeded || _phase != 2) return;

        double proximity = GameManager.Instance.Judge.GetCalibrationProximity(context.time, _tempVisualOffset);

        _proximityReads.Add(proximity);

        if (_proximityReads.Count >= _inputsNeeded) 
        {
            Complete?.Invoke(GetOffsetAverageInt(), _tempVisualOffset);
            OffsetDialogueText.SetText("This is your input offset! If it doesn't seem correct, try recalibrating again!");
        }
    }

    public string GetOffsetAverageString()
    {
        int averageInputOffset = GetOffsetAverageInt();

        string read;

        if (averageInputOffset > 0) read = $"+{averageInputOffset}";
        else read = $"{averageInputOffset}";

        return read;
    }

    public int GetOffsetAverageInt() 
    {
        int average = 0;

        if (_proximityReads == null || _proximityReads.Count == 0) return average;

        if (_debugMessages) Debug.Log($"Proximity reads: ({string.Join(", ", _proximityReads)})");
        if (_debugMessages) Debug.Log($"Average before trimming: ({string.Join(", ", (int)Math.Round(_proximityReads.Average()))})");

        var sorted = _proximityReads.OrderBy(x => x).ToList();

        sorted.RemoveRange(8, 2);
        sorted.RemoveRange(0, 2);

        if (_debugMessages) Debug.Log($"Proximity reads after trimming ends: ({string.Join(", ", sorted)})");

        average = (int)Math.Round(sorted.Average());

        if (_debugMessages) Debug.Log($"Average after trimming: ({average})");

        return average;
    }

    private void FlashImageEnable(int beat) 
    {
        VisualizerImages[_visImageIndex].color = Color.yellow;
    }

    private void FlashImageDisable() 
    {
        VisualizerImages[_visImageIndex].color = Color.white;

        _visImageIndex += 1;
        if (_visImageIndex >= VisualizerImages.Count)
        {
            _visImageIndex = 0;
        }
    }

    public void ShiftJudge(int i) 
    {
        GameManager.Instance.Metronome.ShiftJudgeDelta(i);
        _tempVisualOffset += i;
        UpdateVisualOffsetText();
    }

    public void UpdateVisualOffsetText() 
    {
        VisualOffsetText.text = $"{(_tempVisualOffset > 0 ? "+" : "")}{_tempVisualOffset}";
    }

    public void CompletePhaseOne() 
    {
        _phase = 2;
        PhaseOnePanel.SetActive(false);
        PhaseTwoPanel.SetActive(true);
    }

    public void Reset()
    {
        _proximityReads.Clear();
    }
}
