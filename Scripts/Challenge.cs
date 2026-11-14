using UnityEngine;

/// <summary>
/// The 20-minute challenge: build the best city you can before the clock runs out.
/// The score rewards a big, happy, well-run city and punishes fires and floods.
/// </summary>
public class Challenge : MonoBehaviour
{
    /// <summary>20 minutes; challenge.txt (seconds) shortens it for testing.</summary>
    public static float Length
    {
        get
        {
            if (DevSettings.TryFloat("challenge.txt", out float sec)) return sec;
            return 1200f;
        }
    }

    void Start()
    {
        GameState.challengeLeft = Length;
        GameState.challengeDone = false;
    }

    void Update()
    {
        if (GameState.mode != 1 || GameState.menuOpen || GameState.challengeDone) return;
        GameState.challengeLeft -= Time.deltaTime;
        if (GameState.challengeLeft <= 0f)
        {
            GameState.challengeLeft = 0f;
            GameState.challengeDone = true;
            GameState.finalScore = GameState.Score();
            Time.timeScale = 0f;
        }
    }
}
