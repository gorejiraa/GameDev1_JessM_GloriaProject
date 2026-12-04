using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SongSelectMenu : MonoBehaviour
{
    public List<Track> Songs;

    public Button StartButton;
    public TextMeshProUGUI TitleText;
    public TextMeshProUGUI SubtitleText;
    public TextMeshProUGUI DifficultyText;

    private int _trackIndex = 0;

    [SerializeField] private Color _easyColor = Color.green;
    [SerializeField] private Color _mediumColor = Color.orange;
    [SerializeField] private Color _hardColor = Color.red;
    [SerializeField] private Color _impossibleColor = Color.darkRed;

    private void Start()
    {
        MusicController.StartingSongLoad += DisableStartButton;
        MusicController.SongLoaded += EnableStartButton;
    }

    private void OnEnable()
    {
        _trackIndex = 0;
        DisplaySongDetails();
    }

    public void OnUpButton()
    {
        _trackIndex--;

        if (_trackIndex < 0) _trackIndex = Songs.Count-1;

        DisplaySongDetails();
    }

    public void OnDownButton()
    {
        _trackIndex++;

        if (_trackIndex >= Songs.Count) _trackIndex = 0;

        DisplaySongDetails();
    }

    public void OnStart() 
    {
        if (Songs[_trackIndex].Song.loadState != AudioDataLoadState.Loaded) return;

        GameManager.Instance.Music.UnloadSongsExcept(Songs[_trackIndex].Song);
        GameManager.Instance.StartTrack(Songs[_trackIndex]);
    }

    public void OnBack() 
    {
        GameManager.Instance.ToggleSongSelect(false);

        GameManager.Instance.Music.UnloadSongsExcept(null);
    }

    public void DisplaySongDetails() 
    {
        TitleText.text = Songs[_trackIndex].Name;
        SubtitleText.text = Songs[_trackIndex].Subtitle;
        DifficultyText.text = $"{Songs[_trackIndex].Difficulty.ToString()}\n{Songs[_trackIndex].BPM.ToString()} BPM";

        GameManager.Instance.Music.PreviewSong(Songs[_trackIndex].Song, 30f);

        switch (Songs[_trackIndex].Difficulty) 
        {
            case SongDifficulty.Easy:
                DifficultyText.color = _easyColor;
                break;
            case SongDifficulty.Medium:
                DifficultyText.color = _mediumColor;
                break;
            case SongDifficulty.Hard:
                DifficultyText.color = _hardColor;
                break;
            case SongDifficulty.Impossible:
                DifficultyText.color = _impossibleColor;
                break;
        }
    }

    private void DisableStartButton() 
    {
        StartButton.interactable = false;
    }

    private void EnableStartButton() 
    {
        StartButton.interactable = true;
    }
}
