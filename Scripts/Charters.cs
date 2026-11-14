using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Town charters (after Against the Storm's choices). When a new era begins the game pauses and offers three charters
/// that suit the age; the one chosen shapes the town for the rest of the game (a wool town, a river port, a spa, a
/// railway junction...). Each gives a lasting, readable bonus. Only in the 1,000 Years game.
/// </summary>
public class Charters : MonoBehaviour
{
    public class Charter { public string name, text; public int era; }

    public static readonly Charter[] List =
    {
        new Charter { era = 0, name = "Abbey town", text = "Monks keep a school and a hospital: every home counts as having schooling and a doctor." },
        new Charter { era = 0, name = "Ford town", text = "Travellers cross here: shops earn 20% more." },
        new Charter { era = 0, name = "Royal manor", text = "The king's own estate: the town starts every era with a gift of money." },
        new Charter { era = 1, name = "Wool town", text = "English wool sells across Europe: farms grow 30% more and industry earns 20% more." },
        new Charter { era = 1, name = "River port", text = "Barges carry trade: exports earn 50% more and imports cost 20% less." },
        new Charter { era = 1, name = "Cathedral city", text = "Pilgrims come to pray: the Church's approval never falls below half." },
        new Charter { era = 2, name = "Market town", text = "The busiest market in the shire: shops earn 25% more." },
        new Charter { era = 2, name = "Grammar school town", text = "A famous school: schooling and books count as met everywhere." },
        new Charter { era = 2, name = "Stone town", text = "Built of the local stone: stone costs half." },
        new Charter { era = 3, name = "Spa town", text = "Visitors take the waters: +8% approval and shops earn 15% more." },
        new Charter { era = 3, name = "Coaching town", text = "Inns on the London road: tolls bring in money every day." },
        new Charter { era = 3, name = "Canal town", text = "Coal and goods by canal: materials bought in cost 40% less." },
        new Charter { era = 4, name = "Railway junction", text = "Four lines meet here: more people want to live here and bought-in goods cost less." },
        new Charter { era = 4, name = "Mill town", text = "Cotton and wool mills: industry earns 40% more." },
        new Charter { era = 4, name = "Model town", text = "Built by a philanthropist: needs count as half met everywhere." },
        new Charter { era = 5, name = "New town", text = "Planned for growth: land costs half and housing demand is high." },
        new Charter { era = 5, name = "Holiday town", text = "Visitors every summer: approval +5%." },
        new Charter { era = 5, name = "University town", text = "Students and science: schooling and books count as met everywhere." },
        new Charter { era = 6, name = "Heritage town", text = "Tourists come to see the old town: visitors bring in money every day." },
        new Charter { era = 6, name = "Tech town", text = "Start-ups move in: shops and offices earn 25% more." },
        new Charter { era = 6, name = "Green town", text = "Wind, sun and rivers: approval +5%." },
    };

    public static int Chosen;                 // bit per charter taken (saved)
    public static bool Has(string name) { for (int i = 0; i < List.Length; i++) if (List[i].name == name) return Eras.On && (Chosen & (1 << i)) != 0; return false; }

    // modifiers read by other systems
    public static float ShopIncome { get { return Decisions.ShopMult * (Has("Ford town") ? 1.2f : 1f) * (Has("Market town") ? 1.25f : 1f) * (Has("Spa town") ? 1.15f : 1f) * (Has("Tech town") ? 1.25f : 1f); } }
    public static float IndustryIncome { get { return Decisions.IndustryMult * (Has("Wool town") ? 1.2f : 1f) * (Has("Mill town") ? 1.4f : 1f); } }
    public static float FoodMult { get { return Decisions.FoodMult * (Has("Wool town") ? 1.3f : 1f); } }
    public static float ImportMult { get { return WharfImport * (Has("River port") ? 0.8f : 1f) * (Has("Canal town") ? 0.6f : 1f) * (Has("Railway junction") ? 0.85f : 1f); } }
    public static float ExportMult { get { return WharfExport * (Has("River port") ? 1.5f : 1f); } }
    // a quay or wharf: goods by water were far cheaper than by road, until the railway took the trade (to about half)
    static bool HasWharf { get { return GameState.HasService(Tool.Wharf) && (!Eras.On || Eras.Current < Eras.Modern); } }
    static float WharfExport { get { return HasWharf ? (History.Railway ? 1.12f : 1.25f) : 1f; } }
    static float WharfImport { get { return HasWharf ? (History.Railway ? 0.93f : 0.85f) : 1f; } }
    public static float Approval { get { return Decisions.Approval - RiverHealth.ApprovalPenalty + Future.Approval + (Has("Spa town") ? 8f : 0f) + (Has("Holiday town") ? 5f : 0f) + (Has("Green town") ? 5f : 0f); } }
    public static float DailyIncome { get { return Decisions.DailyIncome + (Has("Coaching town") ? 30f : 0f) + (Has("Heritage town") ? 40f : 0f); } }
    public static float NeedsFloor { get { return Has("Model town") ? 0.5f : 0f; } }
    public static float LandPrice { get { return Has("New town") ? 0.5f : 1f; } }
    public static float HousingDemand { get { return Decisions.HousingDemand + (Has("New town") ? 0.3f : 0f) + (Has("Railway junction") ? 0.15f : 0f); } }
    public static bool FreeNeed(int need)
    {
        // need numbers as in ZoneSystem: 4 schooling, 8 books, 9 doctor
        if (Decisions.FreeNeed(need)) return true;
        if (Has("Abbey town") && (need == 4 || need == 9)) return true;
        if (Has("Grammar school town") && (need == 4 || need == 8)) return true;
        if (Has("University town") && (need == 4 || need == 8)) return true;
        return false;
    }

    // ---------- the choice when an era begins ----------
    public static bool Choosing;
    public static bool offerFirst;           // a new game offers the Norman charters once play begins
    static readonly List<int> offer = new List<int>();
    GUIStyle title, body, button;

    public static void Offer(int era)
    {
        offer.Clear();
        for (int i = 0; i < List.Length; i++) if (List[i].era == era) offer.Add(i);
        if (offer.Count == 0 || GameState.demo) return;
        Choosing = true;
        GameState.speed = 0; Time.timeScale = 0f;
    }

    void OnGUI()
    {
        if (!Choosing || GameState.menuOpen) return;
        GUI.matrix = Matrix4x4.identity;
        float s = Screen.height / 900f * GameState.uiScale;
        if (title == null)
        {
            title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
            body = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = true };
            button = new GUIStyle(GUI.skin.button) { wordWrap = true, alignment = TextAnchor.UpperCenter };
            title.normal.textColor = body.normal.textColor = Color.white;
        }
        title.fontSize = Mathf.RoundToInt(26 * s); body.fontSize = Mathf.RoundToInt(15 * s); button.fontSize = Mathf.RoundToInt(15 * s);
        GUI.color = new Color(0f, 0f, 0f, 0.6f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white;
        var e = Eras.List[Eras.Current];
        GUI.Label(new Rect(0, Screen.height * 0.18f, Screen.width, 40 * s), e.start + ": " + Town.Name + " becomes a " + e.name.ToLowerInvariant(), title);
        GUI.Label(new Rect(Screen.width * 0.2f, Screen.height * 0.18f + 44 * s, Screen.width * 0.6f, 30 * s), "Choose the charter that will shape the town for the centuries to come.", body);
        float w = 300 * s, h = 190 * s, gap = 24 * s, x0 = (Screen.width - (offer.Count * w + (offer.Count - 1) * gap)) / 2f, y = Screen.height * 0.36f;
        for (int k = 0; k < offer.Count; k++)
        {
            var c = List[offer[k]];
            if (GUI.Button(new Rect(x0 + k * (w + gap), y, w, h), "\n" + c.name.ToUpperInvariant() + "\n\n" + c.text, button))
            {
                Chosen |= 1 << offer[k];
                Choosing = false;
                GameState.speed = 1; Time.timeScale = 1f;
                if (c.name == "Royal manor") GameState.money += 5000f;
                Chronicle.Add(Chronicle.Kind.Civic, Town.Name + " received its charter as a " + c.name.ToLowerInvariant() + ". " + c.text);
                GameState.Toast("Charter granted: " + c.name);
            }
        }
    }

    void Update()
    {
        if (offerFirst && Eras.On && !GameState.menuOpen) { offerFirst = false; Offer(Eras.Current); }
        // the Royal manor's gift at each new era
        if (Has("Royal manor") && lastEra != Eras.Current && lastEra >= 0) GameState.money += 5000f;
        lastEra = Eras.Current;
    }
    int lastEra = -1;
}
