using UnityEngine;

/// <summary>
/// Development only (showroom.txt): lays out one of every building family on open ground north of the town, a row per
/// era (Norman, medieval, Tudor, Georgian), with the fronts facing the camera: cottage, house, large house, shop,
/// inn, workshop, then a refronted house and a worn-out house. For checking each family at the real game camera.
/// showroom.txt may name the eras to show ("0 1 2 3", the default) and an optional camera distance ("d 120").
/// </summary>
public class DevShowroom : MonoBehaviour
{
    static readonly (Tool zone, int level, int seed, int core, int condition, string label)[] Columns =
    {
        (Tool.Residential, 1, 11, -1, 100, "cottage"),
        (Tool.Residential, 2, 23, -1, 100, "house"),
        (Tool.Residential, 3, 37, -1, 100, "large house"),
        (Tool.Residential, 3, 41, -1, 100, "large house 2"),
        (Tool.Commercial, 2, 8 * 13 + 5, -1, 100, "shop"),
        (Tool.Commercial, 2, 8 * 17 + 1, -1, 100, "inn"),
        (Tool.Industrial, 2, 52, -1, 100, "workshop"),
        (Tool.Residential, 2, 61, 1, 100, "refronted"),
        (Tool.Residential, 2, 73, -1, 15, "worn"),
    };

    System.Collections.IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(4f);
        var words = (DevSettings.Text("showroom.txt") ?? "").Split(new[] { ' ', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
        var eras = new System.Collections.Generic.List<int>();
        float dist = 0f;
        for (int i = 0; i < words.Length; i++)
        {
            if (words[i] == "d" && i + 1 < words.Length) { float.TryParse(words[++i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dist); continue; }
            if (int.TryParse(words[i], out int e)) eras.Add(Mathf.Clamp(e, 0, 6));
            // "y1935": a row of buildings put up in that year (its era, and the sub-period within it)
            if (words[i].Length == 5 && words[i][0] == 'y' && int.TryParse(words[i].Substring(1), out int yr)) { eras.Add(100000 + yr); }
        }
        if (eras.Count == 0) eras.AddRange(new[] { 0, 1, 2, 3 });

        bool civic = System.Array.IndexOf(words, "civic") >= 0;
        if (civic)
        {
            float cz = 215f; int crow = 0;
            foreach (int era in eras)
            {
                var kinds = System.Array.IndexOf(words, "services") >= 0
                    ? new[] { Tool.School, Tool.Police, Tool.Fire, Tool.Water, Tool.Library, Tool.Pump, Tool.Power, Tool.Sewage, Tool.Health, Tool.HighSchool }
                    : System.Array.IndexOf(words, "river") >= 0 ? new[] { Tool.Wharf, Tool.Embankment, Tool.Castle, Tool.Museum }
                    : new[] { Tool.Cathedral, Tool.MarketHall, Tool.TownHall, Tool.Manor };
                for (int c = 0; c < kinds.Length; c++)
                {
                    Vector3 p = new Vector3(-40f + c * (kinds.Length > 3 ? 22f : 34f), 0f, cz + crow * 36f);
                    p.y = Terra.Height(p.x, p.z);
                    if (TreeSystem.Instance != null) TreeSystem.Instance.Clear(p, 20f);
                    BuildingFactory.ServiceEra = era;
                    var go = BuildingFactory.CreateService(kinds[c]);
                    BuildingFactory.ServiceEra = -1;
                    BuildingFactory.Bake(go);
                    go.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 180f, 0f));
                    go.name = "Showroom civic " + era + " " + kinds[c];
                }
                crow++;
            }
            if (TreeSystem.Instance != null)
                for (float x = -70f; x <= 60f; x += 10f) for (float z = cz - 80f; z < cz; z += 10f) TreeSystem.Instance.Clear(new Vector3(x, 0f, z), 8f);
            var cam = Camera.main != null ? Camera.main.GetComponent<RtsCamera>() : null;
            if (cam != null && !DevSettings.Has("cam.txt")) { cam.focus = new Vector3(-6f, 0f, cz + 18f * (crow - 1)); cam.distance = dist > 0f ? dist : 60f + crow * 20f; cam.pitch = 24f; cam.yaw = 0f; }
            Debug.Log("[showroom] civic: " + crow + " rows");
            yield break;
        }

        const float x0 = -40f, z0 = 205f, dx = 11f, dz = 16f;
        int row = 0;
        foreach (int entry in eras)
        {
            int era = entry >= 100000 ? Eras.EraOf(entry - 100000) : entry;
            int year = entry >= 100000 ? entry - 100000 : 0;
            for (int c = 0; c < Columns.Length; c++)
            {
                var col = Columns[c];
                if (col.core >= 0 && era < 3) continue;          // refronting is shown on the Georgian row
                Vector3 p = new Vector3(x0 + c * dx, 0f, z0 + row * dz);
                p.y = Terra.Height(p.x, p.z);
                if (TreeSystem.Instance != null) TreeSystem.Instance.Clear(p, 8f);
                BuildingFactory.CurrentEra = era;
                BuildingFactory.CurrentDistrict = 0;
                BuildingFactory.CurrentAligned = false;
                BuildingFactory.CurrentCore = col.core;
                BuildingFactory.CurrentCondition = col.condition;
                BuildingFactory.CurrentYear = year;
                var go = BuildingFactory.Create(col.zone, col.level, col.seed);
                BuildingFactory.CurrentYear = 0;
                BuildingFactory.CurrentCore = -1; BuildingFactory.CurrentCondition = 100;
                BuildingFactory.Bake(go);
                go.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 180f, 0f));     // fronts face south, towards the camera
                go.name = "Showroom " + era + " " + col.label;
            }
            row++;
        }
        // clear the trees between the rows and the camera
        if (TreeSystem.Instance != null)
            for (float x = x0 - 15f; x <= x0 + dx * Columns.Length + 15f; x += 10f)
                for (float z = z0 - 70f; z < z0; z += 10f) TreeSystem.Instance.Clear(new Vector3(x, 0f, z), 8f);
        var rc = Camera.main != null ? Camera.main.GetComponent<RtsCamera>() : null;
        if (rc != null && !DevSettings.Has("cam.txt"))
        {
            rc.focus = new Vector3(x0 + dx * (Columns.Length - 1) * 0.5f, 0f, z0 + dz * (row - 1) * 0.5f);
            rc.distance = dist > 0f ? dist : 30f + row * 12f;
            rc.pitch = 24f; rc.yaw = 0f;
        }
        Debug.Log("[showroom] " + row + " rows of " + Columns.Length + " buildings");
    }
}
