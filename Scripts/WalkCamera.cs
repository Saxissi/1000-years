using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Walk the streets (after the First Person Camera mod): V puts you on the ground at the middle of the view.
/// WASD walks, Shift runs, right-drag looks around, the mouse wheel looks up and down; V or Esc goes back up.
/// You can't walk through buildings. Works in any era and in the time-lapse.
/// </summary>
public class WalkCamera : MonoBehaviour
{
    public static bool Active;
    RtsCamera rc;
    Camera cam;
    Vector3 pos;
    float yaw, pitch, bob, oldNear, speedNow;
    const float Eye = 1.65f;

    float devAt = -1f;
    void Start() { if (DevSettings.Has("walk.txt")) devAt = 35f; }

    void Update()
    {
        if (devAt > 0f && Time.realtimeSinceStartup > devAt) { devAt = -1f; Enter(); float.TryParse(DevSettings.Text("walk.txt").Trim(), out float yo); yaw += yo; }
        var kb = Keyboard.current; var mouse = Mouse.current;
        if (kb == null || mouse == null) return;
        if (!Active)
        {
            if (kb.vKey.wasPressedThisFrame && !GameState.menuOpen) Enter();
            return;
        }
        if (kb.vKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || GameState.menuOpen) { Exit(); return; }

        float dt = Time.unscaledDeltaTime;
        if (mouse.rightButton.isPressed)
        {
            Vector2 d = mouse.delta.ReadValue();
            yaw += d.x * 0.15f;
            pitch = Mathf.Clamp(pitch - d.y * 0.15f, -60f, 75f);
        }
        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f) pitch = Mathf.Clamp(pitch - Mathf.Sign(scroll) * 4f, -60f, 75f);
        if (kb.qKey.isPressed) yaw -= 70f * dt;
        if (kb.eKey.isPressed) yaw += 70f * dt;

        Vector2 mv = Vector2.zero;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) mv.y += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) mv.y -= 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mv.x -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mv.x += 1f;
        float target = mv.sqrMagnitude > 0f ? (kb.shiftKey.isPressed ? 5f : 1.5f) : 0f;
        speedNow = Mathf.MoveTowards(speedNow, target, dt * 8f);
        if (mv.sqrMagnitude > 0f)
        {
            Vector3 step = Quaternion.Euler(0f, yaw, 0f) * new Vector3(mv.x, 0f, mv.y).normalized * (speedNow * dt);
            // slide along walls: try the whole step, then each direction on its own
            if (Free(pos + step)) pos += step;
            else if (Free(pos + new Vector3(step.x, 0f, 0f))) pos.x += step.x;
            else if (Free(pos + new Vector3(0f, 0f, step.z))) pos.z += step.z;
            bob += speedNow * dt * 4.2f;
        }
        pos.x = Mathf.Clamp(pos.x, -Terra.BuildLimit, Terra.BuildLimit);
        pos.z = Mathf.Clamp(pos.z, -Terra.BuildLimit, Terra.BuildLimit);
    }

    void LateUpdate()
    {
        if (!Active || cam == null) return;
        float ground = Mathf.Max(Terra.Height(pos.x, pos.z) + (GameState.DistToRoad(pos) < 4.2f ? 0.3f : 0f), Terra.WaterLevel + 0.2f);
        pos.y = Mathf.Lerp(pos.y, ground, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
        float b = Mathf.Sin(bob) * 0.035f * Mathf.Clamp01(speedNow / 1.5f);
        cam.transform.SetPositionAndRotation(pos + Vector3.up * (Eye + b), Quaternion.Euler(pitch, yaw, 0f));
    }

    /// <summary>Not inside a building (its footprint, a little shrunk so doorways can be reached).</summary>
    static bool Free(Vector3 p)
    {
        var zs = ZoneSystem.Instance;
        if (zs != null && zs.BuiltAt(p, out _, out GameObject b) && b != null && Inside(b, p)) return false;
        foreach (var s in GameState.services)
            if (s.go != null && (s.pos - p).sqrMagnitude < 40f * 40f && Inside(s.go, p)) return false;
        return true;
    }

    static bool Inside(GameObject g, Vector3 p)
    {
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>())
        {
            if (r.name != "Near" && r.name != "Far" && !r.name.StartsWith("Env_") && !r.name.StartsWith("building")) continue;
            var bb = r.bounds;
            if (p.x > bb.min.x + 0.3f && p.x < bb.max.x - 0.3f && p.z > bb.min.z + 0.3f && p.z < bb.max.z - 0.3f && bb.size.y > 1.5f) return true;
        }
        return false;
    }

    void Enter()
    {
        cam = Camera.main;
        if (cam == null) return;
        rc = cam.GetComponent<RtsCamera>();
        Vector3 f = rc != null ? rc.focus : cam.transform.position;
        pos = new Vector3(f.x, Terra.Height(f.x, f.z), f.z);
        // start on the street nearest the middle of the view, not inside a house
        Vector3 road = GameState.NearestRoadPoint(pos);
        if ((road - pos).sqrMagnitude < 60f * 60f && !Free(pos)) pos = new Vector3(road.x, Terra.Height(road.x, road.z), road.z);
        yaw = rc != null ? rc.yaw : cam.transform.eulerAngles.y;
        pitch = 2f;
        if (rc != null) rc.enabled = false;
        oldNear = cam.nearClipPlane;
        cam.nearClipPlane = 0.1f;
        GameState.tool = Tool.None;
        Active = true;
        GameState.Toast("Walking: WASD to walk, Shift to run, right-drag to look. V or Esc to go back up.");
    }

    void Exit()
    {
        Active = false;
        if (cam == null) return;
        cam.nearClipPlane = oldNear;
        if (rc != null)
        {
            rc.focus = pos; rc.yaw = yaw;
            rc.distance = Mathf.Max(rc.distance, 45f);
            rc.enabled = true;
        }
    }

    void OnGUI()
    {
        if (!Active || GameState.photoMode) return;
        var st = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = Color.white } };
        var r = new Rect(Screen.width * 0.5f - 420f, Screen.height - 130f, 840f, 30f);
        GUI.color = new Color(0f, 0f, 0f, 0.45f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
        GUI.Label(r, "Walking  ·  WASD walk  ·  Shift run  ·  right-drag look  ·  P hides the interface  ·  V or Esc: back up", st);
    }
}
