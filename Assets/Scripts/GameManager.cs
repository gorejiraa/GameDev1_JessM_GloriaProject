using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static event Action<bool> ToggleMusic;
    public static event Action ResetGameState;
    public static event Action EndBattle;
    
    public static GameManager Instance { get; private set; }

    public MusicController Music;
    public Metronome Metronome;
    public Choreographer Choreographer;
    public Judge Judge;
    public LightingManager LightingManager;
    public UIManager UIManager;
    public IndicatorManager IndicatorManager;
    public DialogueManager DialogueManager;
    public TutorialManager TutorialManager;
    public SongSelectMenu SongSelectMenu;
    public AudioManager AudioManager;
    public Animator CameraAnimator;

    public CounterAttack Counter;
    public PlayerStatus PlayerStatus;
    public EnemyEncounter Enemy;

    public OffsetCalculator OffsetCalculator;
    public int InputOffset = 0;
    public int VisualOffset = 0;
    public int EffectiveOffset => InputOffset + VisualOffset;
    public int TimingWindow = 160;
    public bool Calibrating = false;
    private bool _firstTimePlaying = true;

    private Track _currentTrack;

    [SerializeField] private AudioClip _winSoundEffect;
    private AudioSource _audioSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        EnemyEncounter.OnEnemyHealthEmpty += WinGame;
        PlayerStatus.OnPlayerHealthEmpty += LoseGame;
        OffsetCalculator.Complete += OnCompleteOffsetCalculation;
        Judge.OnCounterStarted += ShakeCamera;

        LoadSettings();

        UIManager.ToggleMainMenu(true);
        UIManager.ToggleSettings(false);
        OffsetCalculator.gameObject.SetActive(false);
        TutorialManager.gameObject.SetActive(false);
        SongSelectMenu.gameObject.SetActive(false);
        DialogueManager.gameObject.SetActive(true);

        LoadVolumeSettings();

        UIManager.ToggleFirstTimePopup(_firstTimePlaying);
        PlayerPrefs.SetInt("FirstTimePlaying", 1);

        _audioSource = GetComponent<AudioSource>();
    }

    public void StartTrack(Track track) 
    {
        _currentTrack = track;

        SetTrackDetails(track);
        Music.PlaySong(track.Song);

        Metronome.ToggleGameplay(true);

        if (track.Tutorial) 
        {
            EnableGameplayUI(false);
            TutorialManager.gameObject.SetActive(true);
        }
        else 
        {
            EnableGameplayUI(true);
        }
    }

    public void EnableGameplayUI(bool healthbars) 
    {
        UIManager.ToggleGameplayUI(healthbars);
        UIManager.ToggleMainMenu(false);
        SongSelectMenu.gameObject.SetActive(false);
        IndicatorManager.ToggleIndicators(true);
    }

    public void StartTutorial() 
    {
        SetTrackDetails(TutorialManager.TutorialTrack);
        StartTrack(TutorialManager.TutorialTrack);
        EnableGameplayUI(false);
    }

    public void SetTrackDetails(Track track) 
    {
        Music.AudioSource.clip = track.Song;
        Metronome.ResetValues(track, EffectiveOffset, TimingWindow);
        Choreographer.ResetValues(track);
        LightingManager.SetStartBattleBeat(track.GameplayStartBeat);
        DialogueManager.AddAllTimedDialogue(track.Dialogue);
        PlayerStatus.Health.SetMaxHealth(track.PlayerHealth);
        Enemy.Health.SetMaxHealth(track.EnemyHealth);
        Counter.ResetValues();
    }

    public void BeginOffsetCalculation() 
    {
        OffsetCalculator.gameObject.SetActive(true);
        OffsetCalculator.Reset();
        InputOffset = 0;
        VisualOffset = 0;
        Calibrating = true;

        UIManager.ToggleOffsetCalculationPanel(true);
        UIManager.ToggleFirstTimePopup(false);
        UIManager.ToggleDisplayOffsetCalculation(false);
        UIManager.ToggleSettings(false);
        UIManager.ToggleProximityText(false);

        Track track = OffsetCalculator.CalculationTrack;

        SetTrackDetails(track);
        StartTrack(track);
    }

    public void OnCompleteOffsetCalculation(int inputOffset, int visualOffset) 
    {
        InputOffset = inputOffset;
        VisualOffset = visualOffset;
        UIManager.ToggleDisplayOffsetCalculation(true);
        UIManager.ToggleProximityText(true);
    }

    public void ExitOffsetCalculation() 
    {
        SaveOffset();
        UIManager.ToggleOffsetCalculationPanel(false);
        OffsetCalculator.gameObject.SetActive(false);
        Music.AudioSource?.Stop();
        Metronome.ToggleGameplay(false);
        Calibrating = false;
        ReturnToMenu();
    }

    public void LoseGame() 
    {
        EndBattle?.Invoke();

        ToggleMusic?.Invoke(false);
        Metronome.ToggleGameplay(false);
        Choreographer.ResetValues();
        Enemy.ResetSprite();

        UIManager.ShowLossPanel();
    }

    public void WinGame() 
    {
        EndBattle?.Invoke();

        _audioSource.clip = _winSoundEffect;
        _audioSource.Play();
        Music.WinEffect();
        Metronome.ToggleGameplay(false);
        Choreographer.ResetValues();
        Enemy.ResetSprite();

        UIManager.ShowWinPanel();
    }

    public void PauseGameplay() 
    {
        ToggleMusic?.Invoke(false);
        Metronome.ToggleGameplay(false);
    }

    public void ResumeGameplay() 
    {
        ToggleMusic?.Invoke(true);
        Metronome.ToggleGameplay(true);
    }

    public void EscapeMidSong() 
    {
        if (Metronome.GameplayActive) 
        {
            LoseGame();
        }
        if (Calibrating)
        {
            ExitOffsetCalculation();
        }
        else 
        {
            ReturnToMenu();
        }
    }

    public void RestartGame() 
    {
        ResetGameState?.Invoke();

        StartTrack(_currentTrack);
    }

    public void ReturnToMenu() 
    {
        ResetGameState?.Invoke();
        IndicatorManager.ToggleIndicators(false);
        Music.PlayMenuMusic();
        Enemy.ResetSprite();
        if (_audioSource.isPlaying) _audioSource.Stop();
    }

    public void SongSelectButton() 
    {
        ToggleSongSelect(true);
    }

    public void ToggleSongSelect(bool toggle) 
    {
        SongSelectMenu.gameObject.SetActive(toggle);
        UIManager.ToggleMainMenu(!toggle);
    }

    public void ToggleSettings(bool toggle) 
    {
        UIManager.ToggleSettings(toggle);
        UIManager.ToggleMainMenu(!toggle);
    }

    private void ShakeCamera() 
    {
        CameraAnimator.SetTrigger("Shake");
    }

    public void QuitGame() 
    {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
                Application.Quit();
        #endif
    }

    public void SaveOffset()
    {
        PlayerPrefs.SetInt("InputOffset", InputOffset);
        PlayerPrefs.SetInt("VisualOffset", VisualOffset);

        PlayerPrefs.Save();
    }

    public void LoadSettings()
    {
        InputOffset = PlayerPrefs.GetInt("InputOffset", 0);
        VisualOffset = PlayerPrefs.GetInt("VisualOffset", 0);
        _firstTimePlaying = PlayerPrefs.GetInt("FirstTimePlaying", 0) == 0;
    }

    public void SaveVolume(float volume, string setting) 
    {
        PlayerPrefs.SetFloat(setting, volume);
    }

    public void LoadVolumeSettings() 
    {
        AudioManager.LoadVolumeSettings(
            PlayerPrefs.GetFloat("MasterVolume", 0.5f),
            PlayerPrefs.GetFloat("MusicVolume", 0.8f),
            PlayerPrefs.GetFloat("SFXVolume", 0.8f),
            PlayerPrefs.GetFloat("DialogueVolume", 1f),
            PlayerPrefs.GetFloat("UIVolume", 0.8f)
        );
    }
}
