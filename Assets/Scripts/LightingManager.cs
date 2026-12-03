using UnityEngine;
using UnityEngine.Rendering.Universal;

public class LightingManager : MonoBehaviour
{
    public Light2D GlobalLight;
    public GameObject EnemyLight;
    public GameObject PlayerLight;

    [SerializeField] private float BattleDimness = 0.8f;
    [SerializeField] private int BeatsToDim = 8;
    [SerializeField] private int BeatsToBeDimBeforeStart = 8;
    private float _effectiveDimness;

    private int _startBattleBeat = 999;

    [SerializeField] private bool _debugMessages = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        GlobalLight.intensity = 1f;
        _effectiveDimness = BattleDimness;

        Choreographer.OnSwitchToDemoState += EnemyLighting;
        Choreographer.OnSwitchToListenState += PlayerLighting;
        GameManager.ResetGameState += ResetState;
        EnemyEncounter.OnEnemyHealthEmpty += ResetState;
        PlayerStatus.OnPlayerHealthEmpty += ResetState;
        Judge.OnCounterStarted += StartCounterAttack;
        Judge.OnCounterEnded += EndCounterAttack;
    }

    // Update is called once per frame
    void Update()
    {
        double currentBeat = GameManager.Instance.Metronome.GetCurrentBeat();
        int dimStart = _startBattleBeat - (BeatsToDim + BeatsToBeDimBeforeStart);
        int dimEnd = _startBattleBeat - BeatsToBeDimBeforeStart;

        //Debug.Log($"Current beat: {currentBeat} (Waiting to dim at beat {dimStart})");
        if (currentBeat < dimStart || !GameManager.Instance.Metronome.GameplayActive) 
        {
            GlobalLight.intensity = 1f;
        }
        else if (currentBeat > dimStart && currentBeat < dimEnd)
        {
            float progress = Mathf.InverseLerp(dimStart, dimEnd, (float)currentBeat);

            GlobalLight.intensity = Mathf.Lerp(1f, _effectiveDimness, progress);

            //Debug.Log($"Dimming lights to {GlobalLight.intensity}");
        }
        else if (currentBeat > dimEnd)
        {
            GlobalLight.intensity = _effectiveDimness;
        }
    }

    public void SetStartBattleBeat(int beat) 
    {
        _startBattleBeat = beat;
        if (_debugMessages) Debug.Log($"Set start battle beat to: {beat} (In LightingManager)");
    }

    private void EnemyLighting() 
    {
        if (_debugMessages) Debug.Log("Swapping to enemy light");

        PlayerLight.SetActive(false);
        EnemyLight.SetActive(true);
    }

    private void PlayerLighting()
    {
        if (_debugMessages) Debug.Log("Swapping to player light");
        if (GameManager.Instance.Judge.CounterActive) return;

        PlayerLight.SetActive(true);
        EnemyLight.SetActive(false);
    }

    private void DisableSpotlights() 
    {
        if (_debugMessages) Debug.Log("Resetting lights");

        PlayerLight.SetActive(false);
        EnemyLight.SetActive(false);
    }

    private void StartCounterAttack() 
    {
        DisableSpotlights();

        _effectiveDimness = BattleDimness / 2;

        Judge.OnCounterWindowOpen += EnemyLighting;
        Judge.OnCounterWindowClosed += DisableSpotlights;
    }

    private void EndCounterAttack() 
    {
        _effectiveDimness = BattleDimness;

        Judge.OnCounterWindowOpen -= EnemyLighting;
        Judge.OnCounterWindowClosed -= DisableSpotlights;
    }

    private void ResetState()
    {
        DisableSpotlights();
        _effectiveDimness = BattleDimness;
        GlobalLight.intensity = 1f;

        Judge.OnCounterWindowOpen -= EnemyLighting;
        Judge.OnCounterWindowClosed -= DisableSpotlights;
    }
}
