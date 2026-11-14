using UnityEngine;

/// <summary>
/// Construction: a new building grows up out of the ground over a few seconds, with a cloud of dust at its base.
/// Taller buildings take longer. buildfx.txt (seconds) forces a long build for testing.
/// </summary>
public class Rise : MonoBehaviour
{
    public float duration = 3f;
    float t;
    Vector3 target;

    static float testSeconds = -2f;
    public static float TestSeconds
    {
        get
        {
            if (testSeconds < -1f)
            {
                testSeconds = -1f;
                if (DevSettings.TryFloat("buildfx.txt", out float s)) testSeconds = s;
            }
            return testSeconds;
        }
    }

    void Start()
    {
        target = transform.localScale;
        if (TestSeconds > 0f) duration = TestSeconds;
        transform.localScale = new Vector3(target.x, target.y * 0.03f, target.z);
        Fx.AddDust(transform.position, 4.5f, duration);
    }

    void Update()
    {
        t += Time.deltaTime / Mathf.Max(0.2f, duration);
        float k = Mathf.Clamp01(t);
        float e = 1f - (1f - k) * (1f - k);                     // fast at first, settles at the top
        transform.localScale = new Vector3(target.x, Mathf.Max(0.03f, e) * target.y, target.z);
        if (k >= 1f) { transform.localScale = target; Destroy(this); }
    }
}
