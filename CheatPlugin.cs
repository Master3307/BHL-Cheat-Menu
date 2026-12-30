using System;
using System.Linq;
using BattleheartMods;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

/// <summary>A window with cheats. Everything is off when the game starts, and nothing is switched on by itself.</summary>
[BepInPlugin("de.mrkoby07.bhl.cheatmenu", "BHL Cheat Menu", "1.0.0")]
[BepInDependency(Library.Guid)]
public class CheatPlugin : BaseUnityPlugin
{
    public static bool Immortal, NoCooldowns, Potions, OneHit, Critical, Unseen, NoRequirements, Fast, Healing, MoreXp, MoreGold, Peaceful;
    public static ConfigEntry<int> Gold, Points;
    public static ConfigEntry<float> Speed, Regeneration, XpTimes, GoldTimes;

    private ConfigEntry<KeyCode> key;
    private Traverse database;
    private object found;

    private static ManualLogSource log;
    private void Awake()
    {
        log = Logger;
        key = Config.Bind("General", "Key", KeyCode.F11, "Opens and closes the cheat menu.");
        Gold = Config.Bind("Cheats", "Gold per click", 1000, new ConfigDescription("How much one click gives.", new AcceptableValueRange<int>(100, 100000)));
        Points = Config.Bind("Cheats", "Stat points per click", 5, new ConfigDescription("How many one click gives.", new AcceptableValueRange<int>(1, 50)));
        Speed = Config.Bind("Cheats", "Walking speed", 1.6f, new ConfigDescription("How much faster you walk with fast walking on.", new AcceptableValueRange<float>(1.1f, 3)));
        Regeneration = Config.Bind("Cheats", "Health per second", 25f, new ConfigDescription("How fast you heal with quick healing on.", new AcceptableValueRange<float>(1, 200)));
        XpTimes = Config.Bind("Cheats", "Times experience", 3f, new ConfigDescription("How much more experience you get with more experience on.", new AcceptableValueRange<float>(1.5f, 20)));
        GoldTimes = Config.Bind("Cheats", "Times gold", 3f, new ConfigDescription("How much more gold you get with more gold on.", new AcceptableValueRange<float>(1.5f, 20)));

        var harmony = new Harmony(Info.Metadata.GUID);
        harmony.Patch(AccessTools.Method("MotherBrain_Ground:harmPlayer"), prefix: Hook(nameof(BeforeHarm)));
        harmony.Patch(AccessTools.Method("Target:takeDamage"), prefix: Hook(nameof(BeforeHit)));
        harmony.Patch(AccessTools.Method("MotherBrain_Map:prereqCheck"), postfix: Hook(nameof(AfterRequirements)));
        harmony.Patch(AccessTools.Method("Database:calculateDerivedStats"), postfix: Hook(nameof(AfterStats)));
        harmony.Patch(AccessTools.Method("Target:findTarget"), prefix: Hook(nameof(BeforeLooking)), postfix: Hook(nameof(AfterLooking)));
        harmony.Patch(AccessTools.Method("MotherBrain_Map:Update"), prefix: Hook(nameof(BeforeMap)));
    }

    private static HarmonyMethod Hook(string name)
    {
        return new HarmonyMethod(typeof(CheatPlugin), name);
    }

    public static bool BeforeHarm()
    {
        return !Immortal;
    }

    /// <summary>Only for enemies: pets and townspeople take damage through the same method.</summary>
    public static void BeforeHit(ref float damageIntake, bool ___hostile)
    {
        if (OneHit && ___hostile) damageIntake = Mathf.Max(damageIntake, 1000000);
    }

    public static void AfterRequirements(ref bool __result)
    {
        __result |= NoRequirements;
    }

    /// <summary>The game works these out anew each time, so nothing adds up and nothing is left when a switch goes off.</summary>
    public static void AfterStats(ref float ___playerSpeed, ref float ___meleeCritChance, ref float ___spellCritChance, ref float ___healthRegen, ref float ___bonusXP, ref float ___bonusGold)
    {
        if (Fast) ___playerSpeed *= Speed.Value;
        if (Critical) ___meleeCritChance = ___spellCritChance = 100;
        if (Healing) ___healthRegen += Regeneration.Value;
        // Bonuses are parts of the normal amount: 2 more on top make it three times as much.
        if (MoreXp) ___bonusXP += XpTimes.Value - 1;
        if (MoreGold) ___bonusGold += GoldTimes.Value - 1;
    }

    /// <summary>Enemies that look around with no range don't find anybody. Those who are hit still fight back.</summary>
    public static void BeforeLooking(ref float ___aggroRange, out float __state)
    {
        __state = ___aggroRange;
        if (Unseen) ___aggroRange = 0;
    }

    public static void AfterLooking(ref float ___aggroRange, float __state)
    {
        // Unless the game gave it a new range meanwhile.
        if (Unseen && ___aggroRange == 0) ___aggroRange = __state;
    }

    /// <summary>The map counts down to the next ambush while you travel.</summary>
    public static void BeforeMap(ref float ___randomEncounterTimer)
    {
        if (Peaceful) ___randomEncounterTimer = 10;
    }

    private void Update()
    {
        if (Input.GetKeyDown(key.Value)) OpenMenu();
        if (!NoCooldowns && !Potions) return;

        if (found == null || found.Equals(null))
        {
            found = FindObjectOfType(AccessTools.TypeByName("Database"));
            if (found == null) return;
            database = Traverse.Create(found);
        }
        if (Potions && database.Field("potionCount").GetValue<int>() < 5) database.Field("potionCount").SetValue(5);
        if (!NoCooldowns) return;
        // Almost over instead of over, so the game still runs its own end of the cooldown.
        var cooldowns = database.Field("remainingCooldowns").GetValue<float[]>();
        for (var i = 0; i < cooldowns.Length; i++) cooldowns[i] = Mathf.Min(cooldowns[i], .01f);
    }

    public static void Say(string text)
    {
        log.LogInfo(text);
    }

    /// <summary>The mod menu calls this for its "Open" button.</summary>
    public void OpenMenu()
    {
        if (Panel.Playing()) Panel.Toggle<CheatPanel>();
    }
}

/// <summary>The window: switches on the left, one-time gifts on the right.</summary>
public class CheatPanel : Panel
{
    private Traverse database;
    private MonoBehaviour ground;
    private string note = "Cheats are only on until you quit the game. Gifts stay in your save.";
    private int row, column;
    private static int tab;

    private const int StartStat = 5; // what every new character has
    private static readonly string[] Tabs = { "Fight", "Hero", "World" };

    private void Start()
    {
        Title = "Cheats";
        database = Traverse.Create(Game("Database"));
        ground = (MonoBehaviour)Game("MotherBrain_Ground");
    }

    protected override void Draw()
    {
        for (var i = 0; i < Tabs.Length; i++)
            if (Tab(new Rect(170 + i * 154, 4, 150, 36), Tabs[i], i, i == tab)) tab = i;
        row = column = 0;
        if (tab == 0) Fight();
        else if (tab == 1) Hero();
        else World();
        Write(new Rect(40, 548, Width - 80, 140), note, 26, Ink, TextAnchor.MiddleLeft, true);
    }

    private void Fight()
    {
        Switch("Cannot be hurt", ref CheatPlugin.Immortal, "Nothing takes health from you.");
        Switch("One hit kills", ref CheatPlugin.OneHit, "Every hit on an enemy is deadly.");
        Switch("Always critical hits", ref CheatPlugin.Critical, "Weapons and spells always hit critically.");
        Switch("No cooldowns", ref CheatPlugin.NoCooldowns, "Skills are ready again at once.");
        Switch("Endless potions", ref CheatPlugin.Potions, "You always have five potions.");
        Switch("Nobody notices you", ref CheatPlugin.Unseen, "Enemies only fight once you hit them.");

        Gifts();
        // Healing and fighting belong to the hero in a level. There is none on the map.
        if (Gift("Full health", ground))
        {
            database.Field("health").SetValue(database.Field("maxHealth").GetValue<float>());
            note = "Healed.";
        }
        if (Gift("Defeat all enemies", ground)) note = "Enemies defeated: " + Defeat() + ".";
    }

    private void Hero()
    {
        Switch("No requirements", ref CheatPlugin.NoRequirements, "Wear and wield everything, whatever your level.");
        Switch("Fast walking", ref CheatPlugin.Fast, "How fast is in the settings.");
        Switch("Quick healing", ref CheatPlugin.Healing, "You get " + CheatPlugin.Regeneration.Value + " health back every second. The settings can change it.");
        Switch("More experience", ref CheatPlugin.MoreXp, "Enemies and quests give " + CheatPlugin.XpTimes.Value + " times as much. The settings can change it.");
        Switch("More gold", ref CheatPlugin.MoreGold, "You find " + CheatPlugin.GoldTimes.Value + " times as much. The settings can change it.");

        Gifts();
        if (Gift("+1 level", ground))
        {
            var xp = database.Field("XP");
            xp.SetValue(xp.GetValue<float>() + database.Field("nextLevel").GetValue<float>());
            Traverse.Create(ground).Method("levelUp").GetValue();
            note = "You are level " + database.Field("LVL").GetValue<int>() + ".";
        }
        var points = database.Field("pointsToSpend");
        if (Gift("+" + CheatPlugin.Points.Value + " stat points"))
        {
            points.SetValue(points.GetValue<int>() + CheatPlugin.Points.Value);
            note = "You have " + points.GetValue<int>() + " points to spend.";
        }
        // One passive skill adds to strength for as long as it is chosen. Its share must not become points.
        if (Gift("Take back stat points", !database.Method("passiveEquipped", 13).GetValue<bool>()))
        {
            foreach (var stat in new[] { "STR", "DEX", "INT", "SKL", "END", "CHA" }.Select(n => database.Field(n)))
            {
                points.SetValue(points.GetValue<int>() + Mathf.Max(0, stat.GetValue<int>() - StartStat));
                stat.SetValue(Mathf.Min(StartStat, stat.GetValue<int>()));
            }
            Refresh();
            note = "You have " + points.GetValue<int>() + " points to spend anew.";
        }
        if (Gift("Learn all skills"))
        {
            foreach (var list in new[] { "skills", "passives" })
                foreach (var rank in ((Array)database.Field(list).GetValue()).Cast<object>().Select(s => Traverse.Create(s).Field("currentRank")))
                    if (rank.GetValue<int>() < 0) rank.SetValue(0); // -1 is unknown, 0 the first rank
            note = "You know every skill. Choose them in your inventory.";
        }
    }

    private void World()
    {
        Switch("No ambushes", ref CheatPlugin.Peaceful, "Nobody attacks you while you travel over the map.");

        Gifts();
        if (Gift("+" + CheatPlugin.Gold.Value + " gold"))
        {
            var gold = database.Field("gold");
            gold.SetValue(gold.GetValue<int>() + CheatPlugin.Gold.Value);
            note = "You have " + gold.GetValue<int>() + " gold.";
        }
        if (Gift("One of every item"))
        {
            var missing = ((Array)database.Field("items").GetValue()).Cast<object>().Select(i => Traverse.Create(i).Field("quantity")).Where(q => q.GetValue<int>() < 1).ToArray();
            foreach (var quantity in missing) quantity.SetValue(1);
            note = missing.Length + " new items are in your inventory.";
        }
        if (Gift("New goods in shops"))
        {
            foreach (var shop in (Array)database.Field("merchants").Field("merchants").GetValue()) Traverse.Create(shop).Field("timer").SetValue(0f);
            note = "Every shop has new goods the next time you visit.";
        }
        if (Gift("Show the whole map"))
        {
            foreach (var zone in (Array)database.Field("zones").Field("zones").GetValue()) Traverse.Create(zone).Field("discovered").SetValue(true);
            var map = Game("MotherBrain_Map");
            if (map && !ground) Traverse.Create(map).Method("generateZones").GetValue();
            note = "You know every place. Some still need their quest or your level.";
        }
    }

    // The game's own way, so they drop their loot and count for quests.
    private static int Defeat()
    {
        var enemies = FindObjectsOfType(AccessTools.TypeByName("Target")).Select(Traverse.Create).Where(t => t.Field("hostile").GetValue<bool>() && t.Field("health").GetValue<float>() > 0).ToArray();
        foreach (var enemy in enemies) enemy.Method("murder").GetValue();
        return enemies.Length;
    }

    private void Refresh()
    {
        database.Method("calculateDerivedStats").GetValue();
    }

    // Everything after this goes to the right side.
    private void Gifts()
    {
        row = 0;
        column = 1;
    }

    private Rect Next()
    {
        var width = (Width - 68) / 2;
        return new Rect(34 + column * (width + 6), 68 + row++ * 74, width - 6, 62);
    }

    private void Switch(string text, ref bool on, string about)
    {
        var place = Next();
        if (Over(place) && Event.current.type == EventType.Repaint) note = about;
        var pressed = Button(place, "", on);
        Write(new Rect(place.x + 20, place.y, place.width - 120, place.height), text, 26, Color.white, TextAnchor.MiddleLeft);
        Write(new Rect(place.xMax - 90, place.y, 70, place.height), on ? "On" : "Off", 26, on ? new Color(1, .82f, .3f) : Grey, TextAnchor.MiddleRight);
        if (pressed)
        {
            on = !on;
            CheatPlugin.Say(text + ": " + (on ? "on" : "off"));
            Refresh();
        }
    }

    private bool Gift(string text, bool possible = true)
    {
        if (!Button(Next(), text, false, 26, possible)) return false;
        CheatPlugin.Say("Gift: " + text);
        return true;
    }
}
