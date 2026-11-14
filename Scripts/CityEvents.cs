using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Random city events: fires (a fire station nearby puts them out; otherwise the building burns down)
/// and power cuts. For testing, put a file called test.txt next to the project with
/// "fire" or "blackout" in it and the event starts shortly after the game does.
/// </summary>
public class CityEvents : MonoBehaviour
{
    class Fire
    {
        public Vector2Int cell;
        public Vector3 pos;
        public float timeLeft;
        public bool covered;
        public GameObject fx;
    }

    readonly List<Fire> fires = new List<Fire>();
    bool testFire;
    float nextFire = 80f, nextBlackout = 220f, blackoutLeft;

    void Start()
    {
        if (DevSettings.TestHas("fire")) { nextFire = 12f; testFire = true; }
        if (DevSettings.TestHas("blackout")) nextBlackout = 12f;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        // ---- fires ----
        if (GameState.disasters && (GameState.population > 200 || GameState.demo))
        {
            nextFire -= dt;
            if (nextFire <= 0f) { nextFire = Random.Range(70f, 140f) * (Eras.On && Eras.Current < Eras.Georgian ? 0.6f : 1f); StartFire(); }
        }
        for (int i = fires.Count - 1; i >= 0; i--)
        {
            var f = fires[i];
            f.timeLeft -= dt;
            if (f.timeLeft > 0f) continue;
            if (f.fx != null) Destroy(f.fx);
            string what = ZoneSystem.Instance != null ? ZoneSystem.Instance.Describe(f.pos) : null;
            what = what == null ? "a building" : (what.StartsWith("Offices") || what.StartsWith("Apartments") ? "the " : "a ") + what.ToLowerInvariant();
            if (f.covered)
            {
                GameState.Toast("The fire brigade put out the fire");
                Chronicle.Add(Chronicle.Kind.Fire, "Fire broke out in " + what + ", but the fire brigade put it out in time.");
            }
            else
            {
                Chronicle.Add(Chronicle.Kind.Fire, "Fire destroyed " + what + ". No fire station was close enough to help.");
                ZoneSystem.Instance.Burn(f.cell, "burned down");
                GameState.burned++;
                GameState.Log("A building burned down");
                GameState.Toast("A building burned down! Build fire stations");
            }
            fires.RemoveAt(i);
        }

        // ---- power cuts ----
        if (GameState.blackout)
        {
            blackoutLeft -= dt;
            if (blackoutLeft <= 0f) { GameState.blackout = false; GameState.Toast("Power is back on"); }
        }
        else if (GameState.disasters && HasPlant())
        {
            nextBlackout -= dt;
            if (nextBlackout <= 0f)
            {
                nextBlackout = Random.Range(180f, 320f);
                GameState.blackout = true;
                blackoutLeft = 25f;
                GameState.Disaster("Power cut! The grid is down", null);
                Chronicle.Add(Chronicle.Kind.Power, "A power cut left " + Town.Name + " in the dark for a while.");
            }
        }
    }

    static bool HasPlant()
    {
        foreach (var s in GameState.services) if (s.kind == Tool.Power) return true;
        return false;
    }

    void StartFire()
    {
        Vector2Int cell; Vector3 pos;
        if (ZoneSystem.Instance == null) return;
        bool found = testFire && Camera.main != null && Camera.main.GetComponent<RtsCamera>() != null
            ? ZoneSystem.Instance.TryNearestBuilt(Camera.main.GetComponent<RtsCamera>().focus, out cell, out pos)
            : ZoneSystem.Instance.TryRandomBuilt(out cell, out pos);
        if (!found) return;
        foreach (var other in fires) if (other.cell == cell) return;
        var f = new Fire { cell = cell, pos = pos, covered = GameState.Covered(Tool.Fire, pos) };
        f.timeLeft = testFire ? 40f : f.covered ? 9f : 30f;
        f.fx = Fx.AddFire(pos + Vector3.up * 1.5f);
        fires.Add(f);
        GameState.Disaster(f.covered ? "Fire! The fire brigade is on its way" : "Fire! No fire station covers this area", pos);
    }
}
