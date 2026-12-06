using System.Collections.Generic;
using UnityEngine;

// Audio: original SFX + music loop generated offline by tools/build_audio.py (numpy synthesis) into Resources/sfx.
public static class Sfx
{
    static AudioSource[] pool; static AudioSource music; static int next; static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static readonly Dictionary<string, float> last = new Dictionary<string, float>();
    public static bool On { get => PlayerPrefs.GetInt("tt_sound", 1) == 1; set { PlayerPrefs.SetInt("tt_sound", value ? 1 : 0); PlayerPrefs.Save(); Apply(); } }
    public static void Init(GameObject host)
    {
        if (pool != null) return;
        pool = new AudioSource[10]; for (int i = 0; i < pool.Length; i++) { pool[i] = host.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
        music = host.AddComponent<AudioSource>(); music.loop = true; music.playOnAwake = false; music.volume = .32f;
        foreach (var c in Resources.LoadAll<AudioClip>("sfx")) clips[c.name] = c;
        if (clips.TryGetValue("music", out var m)) music.clip = m;
        Apply();
    }
    static void Apply() { if (music == null) return; if (On && music.clip != null) { if (!music.isPlaying) music.Play(); } else music.Stop(); }
    public static void MusicVol(float v) { if (music != null) music.volume = .32f * v; }
    public static void Play(string n, float vol = 1, float pitch = 1, float minGap = .04f)
    {
        if (pool == null || !On || !clips.TryGetValue(n, out var c)) return;
        float now = Time.unscaledTime; if (last.TryGetValue(n, out var t) && now - t < minGap) return; last[n] = now;
        var s = pool[next = (next + 1) % pool.Length]; s.pitch = pitch; s.PlayOneShot(c, vol);
    }
}
