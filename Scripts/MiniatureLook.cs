using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Makes the city look like a handmade miniature: depth of field that keeps the area you look at sharp and
/// softly blurs the near and far edges (like a tilt-shift photo). F2 switches it on and off.
/// </summary>
public class MiniatureLook : MonoBehaviour
{
    public static bool On = false;     // off by default: the realistic map reads better without the toy-model blur
    RtsCamera rc;

    void Update()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.f2Key.wasPressedThisFrame && !GameState.menuOpen)
        {
            On = !On;
            GameState.Toast(On ? "Miniature look on (F2)" : "Miniature look off (F2)");
        }

        var dof = Visuals.Dof;
        if (dof == null) return;
        if (rc == null && Camera.main != null) rc = Camera.main.GetComponent<RtsCamera>();
        // photo mode gets a gentle, camera-like depth of field even when the miniature look is off
        bool photo = GameState.photoMode && !On && rc != null;
        dof.active = On || photo;
        if (photo)
        {
            dof.focusDistance.Override(Mathf.Max(5f, Vector3.Distance(Camera.main.transform.position, rc.focus)));
            dof.aperture.Override(5.6f);
            dof.focalLength.Override(120f);
            return;
        }
        if (!On) return;
        if (rc == null) return;

        // keep the middle of the screen in focus; soften the blur when zoomed far out or very close
        float d = Vector3.Distance(Camera.main.transform.position, rc.focus);
        dof.focusDistance.Override(Mathf.Max(5f, d));
        float closeness = Mathf.InverseLerp(30f, 260f, rc.distance);          // 0 = close, 1 = far
        dof.aperture.Override(Mathf.Lerp(2.6f, 1.1f, closeness));              // smaller number = more blur
        dof.focalLength.Override(300f);                                        // long lens = shallow focus = miniature look
    }
}
