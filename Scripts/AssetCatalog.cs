using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A list of every pack model the game can use, stored in Resources so it is packed into a built game.
/// The Editor looks models up by name in the project; a built game uses this list instead.
/// Rebuilt by the menu City Builder / Build Windows Game.
/// </summary>
public class AssetCatalog : ScriptableObject
{
    public string[] names;
    public GameObject[] prefabs;
    public string[] clipModels;      // model name each walk clip belongs to
    public AnimationClip[] walkClips;

    Dictionary<string, GameObject> map;

    public System.Collections.Generic.List<string> NamesWithPrefix(string prefix)
    {
        var l = new System.Collections.Generic.List<string>();
        if (names != null) foreach (var n in names) if (n.StartsWith(prefix)) l.Add(n);
        return l;
    }

    public AnimationClip FindClip(string model)
    {
        if (clipModels == null || walkClips == null) return null;
        for (int i = 0; i < clipModels.Length && i < walkClips.Length; i++) if (clipModels[i] == model) return walkClips[i];
        return null;
    }

    public GameObject Find(string name)
    {
        if (map == null)
        {
            map = new Dictionary<string, GameObject>();
            if (names != null && prefabs != null)
                for (int i = 0; i < names.Length && i < prefabs.Length; i++) map[names[i]] = prefabs[i];
        }
        map.TryGetValue(name, out GameObject g);
        return g;
    }
}
