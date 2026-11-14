using UnityEngine;

/// <summary>
/// Background music: calm tracks by Kevin MacLeod (incompetech.com, CC BY 4.0), shuffled one after another.
/// The credit is shown in the Options panel and in the game's CREDITS file.
/// </summary>
public class Music : MonoBehaviour
{
    public static Music Instance;
    public static string NowPlaying = "";

    AudioSource src;
    AudioClip[] clips;
    int idx = -1;

    void Awake() { Instance = this; }

    void Start()
    {
        clips = Resources.LoadAll<AudioClip>("Music");
        if (clips == null || clips.Length == 0) return;

        // shuffle once so every game starts with a different track
        for (int i = clips.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            var t = clips[i]; clips[i] = clips[j]; clips[j] = t;
        }
        src = gameObject.AddComponent<AudioSource>();
        src.spatialBlend = 0f; src.loop = false; src.playOnAwake = false; src.volume = 0f;
        Next(false);
    }

    void Update()
    {
        if (src == null) return;
        // fade in at the start and follow the volume slider
        src.volume = Mathf.MoveTowards(src.volume, GameState.musicVolume, Time.unscaledDeltaTime * 0.4f);
        if (!src.isPlaying) Next(true);
    }

    public void Next(bool announce)
    {
        if (src == null || clips == null || clips.Length == 0) return;
        idx = (idx + 1) % clips.Length;
        src.clip = clips[idx];
        src.Play();
        NowPlaying = clips[idx].name;
        if (announce && !GameState.menuOpen) GameState.Toast("Now playing: " + NowPlaying + " (Kevin MacLeod)");
    }
}
