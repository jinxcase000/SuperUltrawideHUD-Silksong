using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace SuperUltrawideHUD
{
    [BepInPlugin(Guid, "Super Ultrawide HUD (32:9)", "1.1.0")]
    // Load after p1xel8ted's UltrawideFixes if it is installed, so we can see it and stand our ultrawide part down.
    [BepInDependency(Ultrawide.UltrawideCore.OriginalGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "jinxcase000.SuperUltrawideHUD";
        internal static ManualLogSource Log;
        internal static string PluginDir;

        internal static ConfigEntry<bool> DebugDump;

        // ---- Menu frame (shared by every inventory screen) ----
        internal static ConfigEntry<bool> FrameFix;
        internal static ConfigEntry<int> BorderPercent;
        internal static ConfigEntry<bool> TabSlide;

        // ---- Inventory screen ----
        internal static ConfigEntry<bool> InvLayout;
        internal static ConfigEntry<float> InvLeft;
        internal static ConfigEntry<float> InvRight;
        internal static ConfigEntry<bool> InvHideDividers;

        // ---- Crest screen ----
        internal static ConfigEntry<bool> CrestLayout;
        internal static ConfigEntry<float> CrestLeft;
        internal static ConfigEntry<float> CrestRight;
        internal static ConfigEntry<float> CrestTools;
        internal static ConfigEntry<bool> CrestHideDivider;
        internal static ConfigEntry<float> CrestCounter;
        internal static ConfigEntry<float> CrestAuxGap;
        internal static ConfigEntry<int> PickerArrowPercent;
        internal static ConfigEntry<float> PickerArrowNudgeY;

        // ---- Journal screen ----
        internal static ConfigEntry<bool> JournalLayout;
        internal static ConfigEntry<float> JournalLeft;
        internal static ConfigEntry<float> JournalRight;
        internal static ConfigEntry<bool> JournalHideDividers;

        // ---- Tasks screen ----
        internal static ConfigEntry<bool> TasksLayout;
        internal static ConfigEntry<float> TasksLeft;
        internal static ConfigEntry<float> TasksRight;
        internal static ConfigEntry<bool> TasksHideDivider;

        // ---- Map screen + prompts ----
        internal static ConfigEntry<bool> MapLayout;
        internal static ConfigEntry<int> MapArrowPercent;
        internal static ConfigEntry<int> LegendBoxWidth;
        internal static ConfigEntry<float> LegendNudge;
        internal static ConfigEntry<bool> PromptsFix;
        internal static ConfigEntry<int> PromptPercent;

        // ---- Title screens ----
        internal static ConfigEntry<bool> ProfileLayoutOn;
        internal static ConfigEntry<int> ProfileSpread;
        internal static ConfigEntry<bool> LogoToCorner;

        // ---- Shops ----
        internal static ConfigEntry<bool> ShopFix;
        internal static ConfigEntry<float> ShopOffset;

        // ---- Gameplay ----
        internal static ConfigEntry<bool> BlackoutFix;

        // Offsets are tuned for 32:9. Content offsets are scaled by how much extra width the screen has
        // compared with 32:9: 1.0 at 32:9, ~0.31 at 21:9, 0 at 16:9. (Untested below 32:9.)
        internal static float AspectK()
        {
            float aspect = (float)Screen.width / Screen.height;
            return Mathf.Max(0f, (aspect - 16f / 9f) / (16f / 9f));
        }
        internal static float Scaled(float v) => v * AspectK();

        // v0.x settings files used a different section order; rename those sections in place so saved
        // values carry over, and drop entries that no longer exist.
        private void MigrateConfig()
        {
            try
            {
                string path = Config.ConfigFilePath;
                if (!System.IO.File.Exists(path)) return;
                string[] lines = System.IO.File.ReadAllLines(path);
                var map = new System.Collections.Generic.Dictionary<string, string>
                {
                    // v0.x layout
                    { "[08. Journal]", "[05. JOURNAL]" }, { "[05. Map]", "[06. MAP]" },
                    { "[06. Button Prompts]", "[07. BUTTON PROMPTS]" }, { "[10. Shops]", "[08. SHOPS]" },
                    { "[07. Gameplay]", "[10. GAMEPLAY]" },
                    // v1.0.0 layout (mixed case) and sections whose number never changed
                    { "[01. Menu Frame]", "[01. MENU FRAME]" }, { "[02. Inventory]", "[02. INVENTORY]" },
                    { "[03. Crest]", "[03. CREST]" }, { "[04. Tasks]", "[04. TASKS]" }, { "[05. Journal]", "[05. JOURNAL]" },
                    { "[06. Map]", "[06. MAP]" }, { "[07. Button Prompts]", "[07. BUTTON PROMPTS]" },
                    { "[08. Shops]", "[08. SHOPS]" }, { "[09. Title Screens]", "[09. TITLE SCREENS]" },
                    { "[10. Gameplay]", "[10. GAMEPLAY]" }, { "[99. Debug]", "[99. DEBUG]" },
                };
                bool needed = false;
                foreach (string l in lines) { string t = l.TrimEnd(); if (t == "[Debug]" || map.ContainsKey(t)) { needed = true; break; } }
                if (!needed) return;
                var outLines = new System.Collections.Generic.List<string>();
                bool skipSection = false;
                foreach (string raw in lines)
                {
                    string line = raw.TrimEnd();
                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        skipSection = line == "[Debug]";
                        if (skipSection) continue;
                        if (map.TryGetValue(line, out string renamed)) line = renamed;
                    }
                    else if (skipSection) continue;
                    if (line.StartsWith("Tool Controls Offset =")) continue;
                    outLines.Add(line);
                }
                System.IO.File.WriteAllLines(path, outLines);
                Config.Reload();
                Logger.LogInfo("Migrated settings file to the v1.0 section layout (capitalised section titles)");
            }
            catch (System.Exception e) { Logger.LogWarning("Settings migration skipped: " + e.Message); }
        }

        private void Awake()
        {
            Log = Logger;
            PluginDir = System.IO.Path.GetDirectoryName(Info.Location);
            MigrateConfig();

            // Note: all "Offset" values below are tuned for 32:9 and scaled automatically for other widths.
            FrameFix = Config.Bind("01. MENU FRAME", "Wide Frame", true,
                "Push the menu border, title, tabs and pane arrows out to the screen edges and remove the black side bars.");
            BorderPercent = Config.Bind("01. MENU FRAME", "Border Position", 100,
                new ConfigDescription("0 = vanilla 16:9 spot, 100 = screen edges.", new AcceptableValueRange<int>(0, 100)));
            TabSlide = Config.Bind("01. MENU FRAME", "Wide Tab Slide", true,
                "When changing tabs, slide the old and new panes across the full screen width so the old one doesn't linger at the screen edge.");

            InvLayout = Config.Bind("02. INVENTORY", "Wide Layout", true,
                "Spread the equipment block (left) and description block (right) apart. The item grid stays put.");
            InvLeft = Config.Bind("02. INVENTORY", "Equipment Offset", -10f,
                new ConfigDescription("Needle / crest / currency block, in HUD units. Negative = left.", new AcceptableValueRange<float>(-20f, 5f)));
            InvRight = Config.Bind("02. INVENTORY", "Description Offset", 10f,
                new ConfigDescription("Item name / description block, in HUD units. Positive = right.", new AcceptableValueRange<float>(-5f, 20f)));
            InvHideDividers = Config.Bind("02. INVENTORY", "Hide Dividers", true,
                "Hide the two vertical divider lines (otherwise they sit halfway between the blocks).");

            CrestLayout = Config.Bind("03. CREST", "Wide Layout", true,
                "Three columns: crest on the left, tool list in the centre, tool description on the right.");
            CrestLeft = Config.Bind("03. CREST", "Crest Block Offset", -4.5f,
                new ConfigDescription("Crest, crest picker and the extra tool slots column beside it, in HUD units. Negative = left.", new AcceptableValueRange<float>(-20f, 5f)));
            CrestTools = Config.Bind("03. CREST", "Tool List Offset", 0f,
                new ConfigDescription("Tool list, in HUD units. 0 = its vanilla spot, which is already about centre.", new AcceptableValueRange<float>(-15f, 15f)));
            CrestHideDivider = Config.Bind("03. CREST", "Hide Divider", true,
                "Hide the vertical line between the tool list and the description.");
            CrestAuxGap = Config.Bind("03. CREST", "Extra Slots Position", -6.5f,
                new ConfigDescription("Late-game extra tool slots column, placed relative to the crest's centre, in HUD units. Negative = left of the crest.", new AcceptableValueRange<float>(-10f, 10f)));
            PickerArrowPercent = Config.Bind("03. CREST", "Picker Arrow Position", 100,
                new ConfigDescription("Crest picker (Change Crest) left/right arrows: 0 = vanilla spot next to the crest, 100 = screen edges where the pane arrows sit.", new AcceptableValueRange<int>(0, 100)));
            PickerArrowNudgeY = Config.Bind("03. CREST", "Picker Arrow Height", 0f,
                new ConfigDescription("Crest picker arrows are lined up with the pane arrows automatically; this nudges them further, in HUD units. Positive = up.", new AcceptableValueRange<float>(-2f, 2f)));
            CrestCounter = Config.Bind("03. CREST", "Tool Counter Offset", 1.5f,
                new ConfigDescription("The tools-collected counter (e.g. 57 / 62) under the tool list, in HUD units. Positive = right.", new AcceptableValueRange<float>(-5f, 10f)));
            CrestRight = Config.Bind("03. CREST", "Description Offset", 9f,
                new ConfigDescription("Tool name / description block, in HUD units. Positive = right.", new AcceptableValueRange<float>(-5f, 20f)));

            JournalLayout = Config.Bind("05. JOURNAL", "Wide Layout", true,
                "Three columns: enemy list on the left, portrait in the centre, notes on the right.");
            JournalLeft = Config.Bind("05. JOURNAL", "List Offset", -10f,
                new ConfigDescription("Enemy list block, in HUD units. Negative = left.", new AcceptableValueRange<float>(-20f, 5f)));
            JournalRight = Config.Bind("05. JOURNAL", "Notes Offset", 10f,
                new ConfigDescription("Name / description / notes / totals block, in HUD units. Positive = right.", new AcceptableValueRange<float>(-5f, 20f)));
            JournalHideDividers = Config.Bind("05. JOURNAL", "Hide Dividers", true,
                "Hide the two vertical lines either side of the portrait.");

            TasksLayout = Config.Bind("04. TASKS", "Wide Layout", true,
                "Move the task list left and the task description right, about equally far from the frame edges.");
            TasksLeft = Config.Bind("04. TASKS", "List Offset", -11.5f,
                new ConfigDescription("Task list block, in HUD units. Negative = left.", new AcceptableValueRange<float>(-20f, 5f)));
            TasksRight = Config.Bind("04. TASKS", "Description Offset", 6.5f,
                new ConfigDescription("Task description block, in HUD units. Positive = right.", new AcceptableValueRange<float>(-5f, 20f)));
            TasksHideDivider = Config.Bind("04. TASKS", "Hide Divider", true,
                "Hide the vertical line between the task list and the description.");

            MapLayout = Config.Bind("06. MAP", "Wide Pan Arrows", true,
                "Move the map's left/right pan arrows outward, and the map legend (key) out to the right with the corner prompts.");
            MapArrowPercent = Config.Bind("06. MAP", "Pan Arrow Position", 100,
                new ConfigDescription("0 = vanilla spot, 100 = as far out as the frame border.", new AcceptableValueRange<int>(0, 100)));

            LegendBoxWidth = Config.Bind("06. MAP", "Legend Box Width", 75,
                new ConfigDescription("Width of the legend's dark backing box, in percent of vanilla, trimmed from the right. 100 = vanilla.", new AcceptableValueRange<int>(50, 100)));
            LegendNudge = Config.Bind("06. MAP", "Legend Offset", 1.2f,
                new ConfigDescription("Extra sideways nudge for the whole legend (box, icons and words), in HUD units. Negative = left.", new AcceptableValueRange<float>(-10f, 5f)));

            PromptsFix = Config.Bind("07. BUTTON PROMPTS", "Move Prompts Out", true,
                "Move corner button prompts (Zoom, Equip Tool, Change Crest, Toggle Completed...) out toward the frame corners.");
            PromptPercent = Config.Bind("07. BUTTON PROMPTS", "Prompt Position", 85,
                new ConfigDescription("0 = vanilla spot, 100 = as far out as the frame border.", new AcceptableValueRange<int>(0, 100)));

            ShopFix = Config.Bind("08. SHOPS", "Move Shop Window", true,
                "Move the shop window right so it doesn't cover Hornet when she talks to a shopkeeper from the right.");
            ShopOffset = Config.Bind("08. SHOPS", "Shop Window Offset", 10.5f,
                new ConfigDescription("How far right to move the shop window, in HUD units. 0 = vanilla.", new AcceptableValueRange<float>(-10f, 20f)));

            BlackoutFix = Config.Bind("10. GAMEPLAY", "Full-Width Secret Blackout", true,
                "Widen the blackout that hides the level while you are inside a secret area, so no strip of level shows at the screen edges.");

            ProfileLayoutOn = Config.Bind("09. TITLE SCREENS", "Wide Profile Select", true,
                "Spread the four save slots on the profile select (continue game) screen across the wider screen.");
            ProfileSpread = Config.Bind("09. TITLE SCREENS", "Profile Slot Spread", 160,
                new ConfigDescription("Distance between save slots, in percent of vanilla. 100 = vanilla, 200 = double.", new AcceptableValueRange<int>(100, 230)));

            LogoToCorner = Config.Bind("09. TITLE SCREENS", "Studio Logo In Corner", true,
                "Move the Team Cherry logo and version number to the real bottom-left corner, keeping its vanilla distance from the edge.");

            DebugDump = Config.Bind("99. DEBUG", "DebugDump", false,
                "F9: dump the open menu's object tree to menu_dump.txt. F10: dump large renderers in view (masks, scene edges) to scene_dump.txt. Both next to the mod dll; each file starts fresh every game session, then further presses add to it.");

            var harmony = new HarmonyLib.Harmony(Guid);
            harmony.PatchAll(typeof(CursorClampPatch));
            harmony.PatchAll(typeof(CursorSetClampPatch));
            Ultrawide.UltrawideCore.Init(Config, harmony);

            var go = new GameObject("SuperUltrawideHUD");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<MenuDump>();
            go.AddComponent<SceneDump>();
            go.AddComponent<BlackoutFix>();
            go.AddComponent<ProfileLayout>();
            go.AddComponent<ShopLayout>();
            go.AddComponent<MenuLayout>();
            go.AddComponent<PaneSlideFix>();
            Log.LogInfo("Loaded");
        }
    }
}
