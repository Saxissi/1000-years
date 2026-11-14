using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Move (after the Move It! mod): click a building or something you planted, then drag it; R turns it. A house can
/// only shift a few metres within its own plot, as the plot and the street stay where they are.
/// Place building (after Plop the Growables): put up a chosen kind and size of building on a plot by a road, at once.
/// </summary>
public class MoveTool : MonoBehaviour
{
    public static MoveTool Instance;
    void Awake() { Instance = this; }

    // ---------- move ----------
    bool hasPlot; Vector2Int cell; float ox, oz, rot, baseYaw;
    PlantTool.Plant plant;
    bool dragging; Vector3 grab, lastGround;
    LineRenderer box;

    // ---------- place ----------
    static readonly Tool[] PlaceZones = { Tool.Residential, Tool.Commercial, Tool.Industrial };
    static readonly string[] PlaceNames = { "Houses", "Shops", "Works" };
    int placeZone, placeLevel = 1;
    bool lastPlaced; Vector2Int lastCell;
    public static string PlaceStatus = "";

    public static float PlaceCost(int level) { return 300f * level * level; }

    void Start()
    {
        var g = new GameObject("MoveOutline");
        box = g.AddComponent<LineRenderer>();
        box.positionCount = 5; box.loop = false; box.widthMultiplier = 0.2f; box.useWorldSpace = true;
        box.material = new Material(Shader.Find("Sprites/Default"));
        box.startColor = box.endColor = new Color(1f, 0.85f, 0.35f, 0.95f);
        box.enabled = false;
    }

    void Update()
    {
        var t = GameState.tool;
        if (t != Tool.Move) { hasPlot = false; plant = null; dragging = false; box.enabled = false; }
        if (t != Tool.Place) lastPlaced = false;
        if ((t != Tool.Move && t != Tool.Place) || GameState.photoMode || GameState.menuOpen) return;
        var kb = Keyboard.current; var mouse = Mouse.current; var cam = Camera.main;
        if (kb == null || mouse == null || cam == null) return;
        Vector2 mp = mouse.position.ReadValue();
        bool overUI = GameState.PointerOverUI(mp);
        bool hit = Physics.Raycast(cam.ScreenPointToRay(mp), out RaycastHit h, 3000f);
        Vector3 p = hit ? h.point : Vector3.zero;
        if (t == Tool.Move) UpdateMove(kb, mouse, hit && !overUI, p);
        else UpdatePlace(kb, mouse, hit && !overUI, p);
    }

    void UpdateMove(Keyboard kb, Mouse mouse, bool valid, Vector3 p)
    {
        var zs = ZoneSystem.Instance;
        if (valid && mouse.leftButton.wasPressedThisFrame)
        {
            // pick: a planted tree or hedge right under the pointer first, then a building
            var q = PlantTool.Nearest(p, 2.5f);
            if (q != null) { plant = q; hasPlot = false; }
            else if (zs != null && zs.BuiltAt(p, out Vector2Int c, out _))
            {
                plant = null; hasPlot = true; cell = c;
                zs.GetNudge(c, out ox, out oz, out rot, out baseYaw);
            }
            else { plant = null; hasPlot = false; }
            dragging = plant != null || hasPlot;
            grab = lastGround = p;
        }
        if (mouse.leftButton.wasReleasedThisFrame) dragging = false;
        if (kb.escapeKey.wasPressedThisFrame) { hasPlot = false; plant = null; }

        if (dragging && valid && mouse.leftButton.isPressed)
        {
            Vector3 d = p - lastGround; d.y = 0f;
            if (d.sqrMagnitude > 0.0001f)
            {
                if (hasPlot)
                {
                    // the drag in the building's own frame (sideways, forward)
                    Vector3 local = Quaternion.Euler(0f, -baseYaw, 0f) * d;
                    ox += local.x; oz += local.z;
                    float rx = Mathf.Clamp(ox, -ZoneSystem.MoveRange, ZoneSystem.MoveRange), rz = Mathf.Clamp(oz, -ZoneSystem.MoveRange, ZoneSystem.MoveRange);
                    if (rx != ox || rz != oz) GameState.Toast("A building can move only " + ZoneSystem.MoveRange.ToString("0.#") + " m on its plot");
                    ox = rx; oz = rz;
                    zs.Nudge(cell, ox, oz, rot);
                }
                else if (plant != null) PlantTool.Shift(plant, d);
                lastGround = p;
            }
        }
        if (kb.rKey.wasPressedThisFrame && hasPlot)
        {
            rot += kb.shiftKey.isPressed ? -15f : 15f;
            zs.Nudge(cell, ox, oz, rot);
        }
        if (kb.backspaceKey.wasPressedThisFrame && hasPlot) { ox = oz = rot = 0f; zs.Nudge(cell, 0f, 0f, 0f); GameState.Toast("Put back where it was built"); }

        // outline what is selected
        box.enabled = false;
        if (hasPlot && zs.BuiltAt(CellCentre(cell), out _, out GameObject b) && b != null) Outline(b);
        else if (plant != null && plant.go != null) Outline(plant.go);
    }

    static Vector3 CellCentre(Vector2Int c) { return new Vector3((c.x + 0.5f) * 8f, 0f, (c.y + 0.5f) * 8f); }

    void Outline(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        Bounds bb = rs[0].bounds;
        foreach (var r in rs) if (!(r is ParticleSystemRenderer)) bb.Encapsulate(r.bounds);
        float y = bb.min.y + 0.3f;
        box.enabled = true;
        box.SetPosition(0, new Vector3(bb.min.x, y, bb.min.z)); box.SetPosition(1, new Vector3(bb.max.x, y, bb.min.z));
        box.SetPosition(2, new Vector3(bb.max.x, y, bb.max.z)); box.SetPosition(3, new Vector3(bb.min.x, y, bb.max.z));
        box.SetPosition(4, new Vector3(bb.min.x, y, bb.min.z));
    }

    void UpdatePlace(Keyboard kb, Mouse mouse, bool valid, Vector3 p)
    {
        var zs = ZoneSystem.Instance;
        if (zs == null) return;
        Tool z = PlaceZones[placeZone];
        PlaceStatus = valid ? zs.PlaceProblem(p, z) : "";
        if (valid && mouse.leftButton.wasPressedThisFrame)
        {
            if (PlaceStatus.Length > 0) { GameState.Toast("Can't place here: " + PlaceStatus); return; }
            float cost = PlaceCost(placeLevel);
            if (GameState.money < cost) { GameState.Toast("Not enough money"); return; }
            if (zs.Place(p, z, placeLevel, out Vector2Int c)) { GameState.money -= cost; lastPlaced = true; lastCell = c; }
        }
    }

    void OnGUI()
    {
        if (GameState.tool != Tool.Place || GameState.photoMode || GameState.menuOpen) return;
        float s = GameUI.UiScale;
        var m = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        float vw = Screen.width / s;
        var r = new Rect(vw - 340, 140, 330, 150);
        GUI.Box(r, "");
        GameUI.Block(r);
        GUI.Label(new Rect(r.x + 12, r.y + 6, 300, 20), "<b>Place building</b>  (" + Money.Format(PlaceCost(placeLevel)) + ")", new GUIStyle(GUI.skin.label) { richText = true });
        for (int i = 0; i < PlaceZones.Length; i++)
            if (GUI.Toggle(new Rect(r.x + 12 + i * 104, r.y + 32, 98, 28), placeZone == i, PlaceNames[i], GUI.skin.button)) placeZone = i;
        string[] sizes = { "Small", "Medium", "Large" };
        for (int l = 1; l <= 3; l++)
            if (GUI.Toggle(new Rect(r.x + 12 + (l - 1) * 104, r.y + 66, 98, 28), placeLevel == l, sizes[l - 1], GUI.skin.button)) placeLevel = l;
        GUI.enabled = lastPlaced;
        if (GUI.Button(new Rect(r.x + 12, r.y + 104, 306, 32), "Another design for the last one")) ZoneSystem.Instance.Redesign(lastCell);
        GUI.enabled = true;
        GUI.matrix = m;
    }
}
