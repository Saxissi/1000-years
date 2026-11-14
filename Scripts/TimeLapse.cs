using System.IO;
using UnityEngine;

/// <summary>
/// The time-lapse (master prompt §14): see the town as it stood in any year, from the same camera.
///
/// Every building's record says when it was built and when it was rebuilt or refronted, and the site ledger says what
/// stood on each site before; from those ZoneSystem.ShowYear rebuilds the town of that year: later buildings vanish,
/// rebuilt ones go back to their older style, and lost buildings come back. Roads take the surface of the age (their
/// dates are not recorded, so every road is shown). The game is paused while history is shown.
///
/// Play runs the years forward; Compare flips between the chosen year and today; Record saves every step of a play
/// into a film: a Motion-JPEG .avi in the Pictures folder (12 frames a second, a frame every 4 years), which plays in
/// Windows' Films and TV, VLC and any video editor.
/// </summary>
public class TimeLapse : MonoBehaviour
{
    public static TimeLapse Instance;
    public static bool Active;
    public int year = 1066;
    public bool playing, recording;
    public float yearsPerSecond = 25f;
    public int compareYear = -1;          // the year to flip back to with Compare
    int frame; AviWriter film; bool grabbing;
    float stepAcc; int savedSpeed = 1;
    public string message = ""; public float messageUntil;

    void Awake() { Instance = this; }

    /// <summary>The year on screen: the time-lapse year while history is shown, else the game year.</summary>
    public static int ShownYear { get { return Active && Instance != null ? Instance.year : Eras.On ? Eras.Year : 2026; } }
    public static int ShownEra { get { return Active && Instance != null ? Eras.EraOf(Instance.year) : Eras.On ? Eras.Current : Eras.Modern; } }

    public int First { get { return 1066; } }
    public int Last { get { return Eras.On ? Eras.Year : 2026; } }

    public void Open()
    {
        if (Active || ZoneSystem.Instance == null) return;
        Active = true;
        savedSpeed = GameState.speed; GameState.speed = 0;
        year = Mathf.Clamp(year, First, Last);
        if (year >= Last) year = Mathf.Max(First, Last - 200);
        Show(year);
    }

    public void Close()
    {
        if (!Active) return;
        if (recording) Stop();
        playing = false; recording = false;
        ZoneSystem.Instance.EndHistory();
        if (RoadTool.Instance != null) { RoadTool.Instance.ShowYear(0); RoadTool.Instance.ReskinForEra(); }
        Active = false;
        GameState.speed = savedSpeed;
    }

    public void Show(int y)
    {
        year = Mathf.Clamp(y, First, Last);
        ZoneSystem.Instance.ShowYear(year);
        if (RoadTool.Instance != null) { RoadTool.Instance.ShowYear(year); RoadTool.Instance.ReskinForEra(Eras.EraOf(year)); }
    }

    public void Compare()
    {
        if (year < Last) { compareYear = year; Show(Last); }
        else if (compareYear > 0) Show(compareYear);
    }

    public void Play(bool record)
    {
        if (playing) { Stop(); return; }
        if (year >= Last) Show(First);
        playing = true; recording = record; frame = 0; stepAcc = 0f;
        if (record)
        {
            try
            {
                Directory.CreateDirectory(Chronicle.PostcardFolder);
                string path = Path.Combine(Chronicle.PostcardFolder, "timelapse_" + Town.Name + "_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".avi");
                film = new AviWriter(path, Screen.width, Screen.height, 12);
            }
            catch (System.Exception e) { Debug.LogWarning("Time-lapse film: " + e.Message); recording = false; film = null; }
        }
    }

    void Update()
    {
        if (!Active) return;
        if (GameState.speed != 0) GameState.speed = 0;      // history is not lived in
        if (!playing) return;
        if (recording)
        {
            // a fixed step per picture, and only once the year is fully built, so the film runs evenly
            if (ZoneSystem.Instance.HistoryPending > 0 || grabbing) return;
            StartCoroutine(Grab());
            return;
        }
        stepAcc += Time.unscaledDeltaTime * yearsPerSecond;
        if (stepAcc >= 1f && ZoneSystem.Instance.HistoryPending < 40)
        {
            int step = Mathf.FloorToInt(stepAcc); stepAcc -= step;
            if (year >= Last) { Stop(); return; }
            Show(year + step);
        }
    }

    /// <summary>One frame of the film: the finished picture of this year, then on to the next.</summary>
    System.Collections.IEnumerator Grab()
    {
        grabbing = true;
        yield return new WaitForEndOfFrame();
        if (recording && film != null)
        {
            var shot = ScreenCapture.CaptureScreenshotAsTexture();
            // every frame the same size (the window could have been resized while recording)
            if (shot.width == film.Width && shot.height == film.Height)
                film.AddFrame(shot.EncodeToJPG(88));
            Destroy(shot);
            frame++;
            if (year >= Last) Stop();
            else Show(year + 4);
        }
        grabbing = false;
    }

    void Stop()
    {
        playing = false;
        if (recording)
        {
            recording = false;
            if (film != null)
            {
                try { film.Close(); } catch (System.Exception e) { Debug.LogWarning("Time-lapse film: " + e.Message); }
                message = "Film saved: " + Path.GetFileName(film.Path) + " (" + film.Frames + " frames, " + (film.Frames / 12f).ToString("0.0") + " seconds) in your Pictures folder";
                film = null;
            }
            messageUntil = Time.unscaledTime + 8f;
            Debug.Log("[timelapse] " + message);
        }
    }

    void Start()
    {
        // development shortcut: timelapse.txt "year" opens history at that year; "play" plays it; "record" records it
        if (!DevSettings.Has("timelapse.txt")) return;
        StartCoroutine(Dev(DevSettings.Text("timelapse.txt").Trim()));
    }

    System.Collections.IEnumerator Dev(string what)
    {
        yield return new WaitForSecondsRealtime(DevSettings.Has("load.txt") ? 14f : 8f);
        Open();
        var parts = what.Split(' ');
        foreach (var p in parts)
        {
            if (int.TryParse(p, out int y)) Show(y);
            else if (p == "play") Play(false);
            else if (p == "record") Play(true);
            else if (p == "compare") Compare();
        }
    }
}
