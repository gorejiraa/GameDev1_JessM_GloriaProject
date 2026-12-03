using System;
using System.Collections;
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
    public GameObject OffsetCalculationPanel;
    public GameObject OffsetDialogueBox;
    public GameObject PhaseOnePanel;
    public GameObject PhaseTwoPanel;
    public TextMeshProUGUI OffsetDialogueText;
    public TextMeshProUGUI VisualOffsetText;
    public List<Image> VisualizerImages;
    public GameObject TargetCircle;

    [SerializeField] private GameObject _uiNotePrefab;

    [SerializeField] private int _inputsNeeded = 10;
    [SerializeField] private int _noteSpawnFrequency = 2;
    private List<double> _proximityReads = new List<double>();

    [SerializeField] private bool _debugMessages = false;
    private int _phase = 0;
    private int _visImageIndex = 0;
    private int _tempVisualOffset = 0;
    private int _noteSpawnIndex = 0;

    private void OnEnable()
    {
        

        Debug.Log("offset calculator enabled");
    }

    private void OnDisable()
    {
        Metronome.OnJudgeBeatPassed -= FlashImage;
        Metronome.OnBeatWindowOpened -= SpawnNote;

        OffsetDialogueBox.SetActive(false);
    }

    public void OnBeatPress(InputAction.CallbackContext context)
    {
        if (!GameManager.Instance.Calibrating) return;

        double songMs = GameManager.Instance.Music.RealtimeToSongMs(context.time);
        double proximity = GameManager.Instance.Metronome.GetProximityToNearestBeat(songMs - _tempVisualOffset);

        if (context.started && _proximityReads.Count < _inputsNeeded && _phase == 2)
        {
            _proximityReads.Add(proximity);

            if (_proximityReads.Count >= _inputsNeeded)
            {
                CompletePhaseTwo();
            }
        }
        else if (context.started && _phase == 3) 
        {
            GameManager.Instance.Judge.TestInputTime(context.time);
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

    private void FlashImage()
    {
        var img = VisualizerImages[_visImageIndex];
        img.color = Color.cyan;
        StartCoroutine(Unflash(img));
        _visImageIndex = (_visImageIndex + 1) % VisualizerImages.Count;
    }

    private IEnumerator Unflash(Image img) 
    { 
        yield return new WaitForSeconds(0.1f); 
        img.color = Color.white; 
    }

    public void ShiftJudge(int i) 
    {
        GameManager.Instance.Metronome.ShiftJudgeDelta(i);
        _tempVisualOffset += i;
        UpdateVisualOffsetText(_tempVisualOffset);
    }

    public void PhaseThreeShift(int i) 
    {
        GameManager.Instance.Metronome.ShiftJudgeDelta(i);
        GameManager.Instance.InputOffset += i;

        GameManager.Instance.UIManager.ToggleDisplayOffsetCalculation(true);
    }

    public void UpdateVisualOffsetText(int i) 
    {
        VisualOffsetText.text = $"{(i > 0 ? "+" : "")}{i}";
    }

    public void CompletePhaseOne() 
    {
        _phase = 2;
        PhaseOnePanel.SetActive(false);
        PhaseTwoPanel.SetActive(true);
        OffsetDialogueText.SetText("Now, press spacebar in timing with the flash 10 times to find your input latency!");
        CompletePhaseTwo();
    }

    private void CompletePhaseTwo() 
    {
        Metronome.OnJudgeBeatPassed -= FlashImage;
        Metronome.OnBeatWindowOpened += SpawnNote;

        _phase = 3;
        Complete?.Invoke(GetOffsetAverageInt(), _tempVisualOffset);
        GameManager.Instance.Metronome.ShiftJudgeDelta(GetOffsetAverageInt());
        foreach (Image i in VisualizerImages) i.gameObject.SetActive(false);
        TargetCircle.SetActive(true);
        OffsetDialogueText.SetText("Now to find your input latency, tap the spacebar when the circles meet and adjust the offset manually until you're able to get Perfect consistently! If you can't get it to feel right, feel free to try the last step again.");
    }

    private void SpawnNote() 
    {
        _noteSpawnIndex++;
        if (_noteSpawnIndex % _noteSpawnFrequency != 0) return;

        float noteHitTime = (float)GameManager.Instance.Metronome.BeatTimeMs(GameManager.Instance.Metronome.GetActiveBeat() + 4)
                    + GameManager.Instance.VisualOffset;
        GameObject newNote = Instantiate(_uiNotePrefab, OffsetCalculationPanel.transform);
        newNote.GetComponent<UINoteController>().Initialize(TargetCircle.transform, noteHitTime);
    }

    public void Reset()
    {
        Metronome.OnBeatWindowOpened -= SpawnNote;
        Metronome.OnJudgeBeatPassed += FlashImage;

        foreach (Image i in VisualizerImages) i.gameObject.SetActive(true);
        _proximityReads.Clear();
        _visImageIndex = 0;
        _tempVisualOffset = 0;
        _phase = 1;
        OffsetDialogueBox.SetActive(true);
        OffsetDialogueText.SetText("Use the arrows to adjust the timing of the flashes so they line up with the metronome!");
        PhaseOnePanel.SetActive(true);
        PhaseTwoPanel.SetActive(false);
        TargetCircle.SetActive(false);
        UpdateVisualOffsetText(_tempVisualOffset);
    }
}
