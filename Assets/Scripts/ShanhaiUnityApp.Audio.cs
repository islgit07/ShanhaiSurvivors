using System.Collections.Generic;
using Shanhai;
using UnityEngine;

public sealed partial class ShanhaiUnityApp
{
    private AudioSource _musicSource;
    private AudioSource _sfxSource;
    private readonly Dictionary<string, AudioClip> _audioClips = new Dictionary<string, AudioClip>();

    private void BuildAudio()
    {
        var root = new GameObject("ShanhaiAudio");
        _musicSource = root.AddComponent<AudioSource>();
        _musicSource.loop = true;
        _musicSource.playOnAwake = false;
        _musicSource.volume = .32f;
        _sfxSource = root.AddComponent<AudioSource>();
        _sfxSource.playOnAwake = false;
        _sfxSource.volume = .65f;
        ApplyAudioVolumes();
        PlayMusic("hearth");
    }

    private void ApplyAudioVolumes()
    {
        if (_musicSource != null) _musicSource.volume = .38f * UnitySettings.Master * UnitySettings.Music;
        if (_sfxSource != null) _sfxSource.volume = .75f * UnitySettings.Master * UnitySettings.Effects;
    }

    private AudioClip LoadAudio(string id)
    {
        if (_audioClips.TryGetValue(id, out AudioClip clip)) return clip;
        clip = Resources.Load<AudioClip>($"Audio/{id}");
        _audioClips[id] = clip;
        return clip;
    }

    private void PlayMusic(string id)
    {
        if (_musicSource == null) return;
        AudioClip clip = LoadAudio(id);
        if (clip == null || _musicSource.clip == clip) return;
        _musicSource.clip = clip;
        _musicSource.Play();
    }

    private void PlaySfx(string id, float volume = 1f)
    {
        if (_sfxSource == null) return;
        AudioClip clip = LoadAudio(id);
        if (clip != null) _sfxSource.PlayOneShot(clip, volume);
    }
}
