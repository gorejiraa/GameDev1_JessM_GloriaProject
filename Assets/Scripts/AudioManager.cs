using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public enum VolumeType 
{
    Master,
    Music,
    SFX,
    Dialogue,
    UI
}

public class AudioManager : MonoBehaviour
{
    [SerializeField] private List<AudioSource> _musicSources;
    [SerializeField] private List<AudioSource> _sfxSources;
    [SerializeField] private List<AudioSource> _dialogueSources;
    [SerializeField] private List<AudioSource> _uiSources;

    private float _masterVolume;
    private float _musicVolume;
    private float _sfxVolume;
    private float _dialogueVolume;
    private float _uiVolume;

    [SerializeField] private Slider _masterSlider;
    [SerializeField] private Slider _musicSlider;
    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private Slider _dialogueSlider;
    [SerializeField] private Slider _uiSlider;

    public void ApplyMasterVolume() 
    {
        ApplyVolumeSetting(VolumeType.Music);
        ApplyVolumeSetting(VolumeType.SFX);
        ApplyVolumeSetting(VolumeType.Dialogue);
        ApplyVolumeSetting(VolumeType.UI);
    }

    private void ApplyVolumeSetting(VolumeType type) 
    {
        List<AudioSource> sources;
        float volume;

        switch (type) 
        {
            case VolumeType.Music:
                sources = _musicSources;
                volume = _musicVolume;
                break;
            case VolumeType.SFX:
                sources = _sfxSources;
                volume = _sfxVolume;
                break;
            case VolumeType.Dialogue:
                sources = _dialogueSources;
                volume = _dialogueVolume;
                break;
            case VolumeType.UI:
                sources = _uiSources;
                volume = _uiVolume;
                break;
            default:
                sources = _musicSources;
                volume = _musicVolume;
                break;
        }

        foreach (AudioSource source in sources)
        {
            source.volume = volume * _masterVolume;
        }
    }

    public void MasterSliderChange(float volume)
    {
        _masterVolume = volume;
        ApplyMasterVolume();
        SaveVolumeSetting(volume, VolumeType.Master);
    }

    public void MusicSliderChange(float volume) 
    {
        _musicVolume = volume;
        ApplyVolumeSetting(VolumeType.Music);
        SaveVolumeSetting(volume, VolumeType.Music);
    }

    public void SFXSliderChange(float volume)
    {
        _sfxVolume = volume;
        ApplyVolumeSetting(VolumeType.SFX);
        SaveVolumeSetting(volume, VolumeType.SFX);
    }

    public void DialogueSliderChange(float volume)
    {
        _dialogueVolume = volume;
        ApplyVolumeSetting(VolumeType.Dialogue);
        SaveVolumeSetting(volume, VolumeType.Dialogue);
    }

    public void UISliderChange(float volume)
    {
        _uiVolume = volume;
        ApplyVolumeSetting(VolumeType.UI);
        SaveVolumeSetting(volume, VolumeType.UI);
    }

    private void SaveVolumeSetting(float volume, VolumeType type) 
    {
        string setting = type.ToString() + "Volume";
        GameManager.Instance.SaveVolume(volume, setting);
    }

    public float GetMusicVolume() 
    {
        return _musicVolume * _masterVolume;
    }

    public void LoadVolumeSettings(float master, float music, float sfx, float dialogue, float ui) 
    {
        _masterVolume = master;
        _musicVolume = music;
        _sfxVolume = sfx;
        _dialogueVolume = dialogue;
        _uiVolume = ui;

        ApplyMasterVolume();

        _masterSlider.value = master;
        _musicSlider.value = music;
        _sfxSlider.value = sfx;
        _dialogueSlider.value = dialogue;
        _uiSlider.value = ui;
    }
}
