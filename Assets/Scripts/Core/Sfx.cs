using System.Collections.Generic;
using UnityEngine;

// Проигрывание коротких звуков из папки Resources/Audio по имени файла: Sfx.Play("win").
public static class Sfx
{
    static AudioSource source;
    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    public static void Play(string name, float volume = 1f)
    {
        if (source == null)
        {
            var go = new GameObject("Sfx");
            Object.DontDestroyOnLoad(go);
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }
        if (!cache.TryGetValue(name, out var clip) || clip == null)
        {
            clip = Resources.Load<AudioClip>("Audio/" + name);
            cache[name] = clip;
        }
        if (clip != null) source.PlayOneShot(clip, volume);
    }
}
