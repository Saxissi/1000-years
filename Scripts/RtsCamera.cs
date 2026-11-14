using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// City-builder camera.
/// WASD / arrows = move, Q / E = rotate, mouse wheel = zoom,
/// right-drag = pan, middle-drag = rotate and tilt, Shift = faster.
/// </summary>
public class RtsCamera : MonoBehaviour
{
    public Vector3 focus = Vector3.zero;
    public float yaw = 35f;
    public float pitch = 42f;
    public float distance = 260f;
    public float minDistance = 8f;
    public float maxDistance = 900f;
    public float mapHalfSize = Terra.BuildLimit;

    void Start() { Apply(); }

    void Update()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        float dt = Time.unscaledDeltaTime;
        Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);

        // keyboard move
        Vector2 move = Vector2.zero;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
        float speed = distance * 0.9f * (kb.leftShiftKey.isPressed ? 2.5f : 1f);
        focus += yawRot * new Vector3(move.x, 0f, move.y) * (speed * dt);

        // keyboard rotate
        if (kb.qKey.isPressed) yaw -= 90f * dt;
        if (kb.eKey.isPressed) yaw += 90f * dt;

        // mouse pan (right button)
        Vector2 delta = mouse.delta.ReadValue();
        if (mouse.rightButton.isPressed)
            focus -= yawRot * new Vector3(delta.x, 0f, delta.y) * (distance * 0.0016f);

        // mouse rotate / tilt (middle button)
        if (mouse.middleButton.isPressed)
        {
            yaw += delta.x * 0.2f;
            pitch = Mathf.Clamp(pitch - delta.y * 0.2f, 15f, 85f);
        }

        // zoom
        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
            distance = Mathf.Clamp(distance * (1f - Mathf.Sign(scroll) * 0.1f), minDistance, maxDistance);

        focus.x = Mathf.Clamp(focus.x, -mapHalfSize, mapHalfSize);
        focus.z = Mathf.Clamp(focus.z, -mapHalfSize, mapHalfSize);
        focus.y = Mathf.Lerp(focus.y, Mathf.Max(Terra.Height(focus.x, focus.z), Terra.WaterLevel), 1f - Mathf.Exp(-6f * dt));
        Apply();
    }

    void Apply()
    {
        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        transform.rotation = rot;
        Vector3 pos = focus - rot * Vector3.forward * distance;
        float ground = Mathf.Max(Terra.Height(pos.x, pos.z), Terra.WaterLevel) + 3f;
        if (pos.y < ground) pos.y = ground;   // never go under the hills
        transform.position = pos;
    }
}
