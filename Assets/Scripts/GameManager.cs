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

    public PlayerStatus PlayerStatus;
    public EnemyEncounter Enemy;

    public OffsetCalculator OffsetCalculator;
    public int InputOffset = 0;
    public int VisualOffset = 0;
    public int TimingWindow = 160;
    private bool _calibrating = false;
    private bool _firstTimePlaying = true;

    private Track _currentTrack;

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

        LoadSettings();

        UIManager.ToggleMainMenu(true);
        OffsetCalculator.gameObject.SetActive(false);
        TutorialManager.gameObject.SetActive(false);
        SongSelectMenu.gameObject.SetActive(false);
        DialogueManager.gameObject.SetActive(true);
        Music.PlayMenuMusic();

        UIManager.ToggleFirstTimePopup(_firstTimePlaying);
        PlayerPrefs.SetInt("FirstTimePlaying", 1);
    }

    public void StartTrack(Track track) 
    {
        _currentTrack = track;

        SetTrackDetails(track);
        Music.PlaySong(track.Song);

        StartGameplay();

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

    public void StartGameplay() 
    {
        Metronome.ToggleGameplay(true);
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
        Track tutorialTrack = Instantiate(Resources.Load<Track>("Tracks/Tutorial"));

        SetTrackDetails(tutorialTrack);

        StartGameplay();
        EnableGameplayUI(false);
    }

    public void SetTrackDetails(Track track) 
    {
        Music.AudioSource.clip = track.Song;
        Metronome.ResetValues(track, InputOffset, TimingWindow);
        Choreographer.ResetValues(track);
        LightingManager.SetStartBattleBeat(track.GameplayStartBeat);
        DialogueManager.AddAllTimedDialogue(track.Dialogue);
        PlayerStatus.Health.SetMaxHealth(track.PlayerHealth);
        Enemy.Health.SetMaxHealth(track.EnemyHealth);
    }

    public void BeginOffsetCalculation() 
    {
        OffsetCalculator.gameObject.SetActive(true);
        OffsetCalculator.Reset();
        InputOffset = 0;
        _calibrating = true;

        Track track = OffsetCalculator.CalculationTrack;

        SetTrackDetails(track);
        UIManager.ToggleFirstTimePopup(false);
        UIManager.ToggleOffsetCalculationPanel(true);
        UIManager.ToggleDisplayOffsetCalculation(false);
        StartTrack(track);
    }

    public void OnCompleteOffsetCalculation(int inputOffset, int visualOffset) 
    {
        InputOffset = inputOffset;
        VisualOffset = visualOffset;
        OffsetCalculator.gameObject.SetActive(false);
        UIManager.ToggleDisplayOffsetCalculation(true);
        _calibrating = false;
    }

    public void ExitOffsetCalculation() 
    {
        SaveOffset();
        UIManager.ToggleOffsetCalculationPanel(false);
        Music.AudioSource?.Stop();
        Metronome.ToggleGameplay(false);
        _calibrating = false;
        ReturnToMenu();
    }

    public void LoseGame() 
    {
        EndBattle?.Invoke();

        ToggleMusic?.Invoke(false);
        Metronome.ToggleGameplay(false);
        Choreographer.ResetValues();

        UIManager.ShowLossPanel();
    }

    public void WinGame() 
    {
        EndBattle?.Invoke();

        ToggleMusic?.Invoke(false);
        Metronome.ToggleGameplay(false);
        Choreographer.ResetValues();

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
        if (_calibrating) 
        {
            UIManager.ToggleOffsetCalculationPanel(false);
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
        InputOffset = PlayerPrefs.GetInt("VisualOffset", 0);
        _firstTimePlaying = PlayerPrefs.GetInt("FirstTimePlaying", 0) == 0;
    }
}
