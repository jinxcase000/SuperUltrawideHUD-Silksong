using System;
using System.Collections.Generic;
using UnityEngine;

namespace SuperUltrawideHUD
{
    // Moves inventory-menu parts sideways for 32:9.
    //
    // Shifts are persistent (not render-only like the HK version): the Silksong cursor snaps to
    // its target's world position every LateUpdate, so moved items carry the cursor with them.
    // Each part remembers the position the game last gave it: if the game writes a new position,
    // that becomes the new base and our offset goes on top, so nothing ever stacks.
    internal class MenuLayout : MonoBehaviour
    {
        private class Part
        {
            public string path;                 // relative to the InventoryPaneList object
            public Func<Part, float> dx;        // sideways shift, HUD units (world)
            public Func<Part, float> dy;        // vertical shift, HUD units (world); null = leave y alone
            public float baseY, lastY;
            public Func<float> sx;              // x-scale multiplier (null = leave scale alone)
            public Func<bool> hide;             // hide renderers on this object (null = never)
            public bool optional;               // don't warn if missing
            public Func<bool> raise;            // draw above the menu's dark edge (Menu_Border_Black, order 100)
            public Renderer[] childRends;
            public int[] origOrder;
            public bool raised;
            public Transform t;
            public bool init;
            public float baseX, lastX, baseScale, lastScale;
            public float side;                  // +1 / -1: which half of the screen it lives in
            public Renderer[] rends;
            public bool hidden;
        }

        private readonly List<Part> parts = new List<Part>();

        // World-space x shift currently applied to each moved transform (read by CursorClampPatch).
        internal static readonly Dictionary<Transform, float> Applied = new Dictionary<Transform, float>();
        private Transform root;
        private float nextLookup, nextRefind;
        private InventoryItemToolManager toolManager;
        private float pickerBlend;   // 0 = normal crest view, 1 = crest picker
        private string lastLog;

        // Extra half-width this screen has over 16:9, in HUD units (15.49 at 32:9).
        private static float Extra(Camera hud)
        {
            float aspect = (float)Screen.width / Screen.height;
            return Mathf.Max(0f, hud.orthographicSize * (aspect - 16f / 9f));
        }

        private float X;           // Extra() for this screen
        private float E;           // X * BorderPercent: how far the frame is pushed
        private const int RaisedOrder = 101;       // same as the frame's own pane arrows
        private const float BlackHalfW = 16.40f; // Menu_Border_Black's vanilla half-width

        private void Awake()
        {
            // ---- frame ----
            Func<Part, float> left = p => Plugin.FrameFix.Value ? -E : 0f;
            Func<Part, float> right = p => Plugin.FrameFix.Value ? E : 0f;
            Add("Border/Inv_Border_TopLeft", left);
            Add("Border/Inv_Border_BottomLeft", left);
            Add("Border/Inv_Border_TopRight", right);
            Add("Border/Inv_Border_BottomRight", right);
            Add("Border/Pane Name", left);
            Add("Border/PaneListDisplay", right);
            Add("Border/Arrows/Arrow Left", left);
            Add("Border/Arrows/Arrow Right", right);
            // The game masks everything past 16:9 with these two black slabs; push them off screen.
            Add("Border/border left", left);
            Add("Border/border right", right);
            // Dark backing behind the panes: widen it to the new frame.
            parts.Add(new Part { path = "Border/Menu_Border_Black", dx = p => 0f,
                                 sx = () => Plugin.FrameFix.Value ? (BlackHalfW + E) / BlackHalfW : 1f });

            // ---- Inventory screen ----
            Func<Part, float> invL = p => Plugin.InvLayout.Value ? Plugin.Scaled(Plugin.InvLeft.Value) : 0f;
            Func<Part, float> invR = p => Plugin.InvLayout.Value ? Plugin.Scaled(Plugin.InvRight.Value) : 0f;
            Add("Inv/Inv_Items", invL);
            foreach (string n in new[] { "Description Pane", "Text Desc Low", "Text Completion", "Button Prompts",
                                          "Tool Pouch Desc Section(Clone)", "Silk Spool Desc Section(Clone)" })
                Add("Inv/" + n, invR, optional: n.EndsWith("(Clone)"));
            Func<bool> hideDiv = () => Plugin.InvLayout.Value && Plugin.InvHideDividers.Value;
            parts.Add(new Part { path = "Inv/Divider L", dx = p => invL(p) * 0.5f, hide = hideDiv });
            parts.Add(new Part { path = "Inv/Divider R", dx = p => invR(p) * 0.5f, hide = hideDiv });

            // ---- Crest screen (pane "Tools") ----
            Func<Part, float> crL = p => Plugin.CrestLayout.Value ? Plugin.Scaled(Plugin.CrestLeft.Value) : 0f;
            Func<Part, float> crR = p => Plugin.CrestLayout.Value ? Plugin.Scaled(Plugin.CrestRight.Value) : 0f;
            // Normal view: crest block on the left. Crest picker ("Change Crest"): the selected crest
            // and its name/description centred on screen. Blended so the switch follows the game's own
            // move between the two modes instead of snapping.
            Part crestList = Add("Tools/Crest List", p => Plugin.CrestLayout.Value ? Mathf.Lerp(crL(p), ToCentre(p), pickerBlend) : 0f);
            Add("Tools/Crest Group", p => Plugin.CrestLayout.Value ? Mathf.Lerp(crL(p), 0f, pickerBlend) : 0f);
            // Late game: an extra column of tool slots next to the crest; keep it beside the crest.
            // Placed relative to wherever the crest currently is (crest is processed first each frame).
            Add("Tools/Tool Group/Floating Slots", p =>
            {
                if (!Plugin.CrestLayout.Value || crestList.t == null) return 0f;
                return crestList.t.position.x + Plugin.CrestAuxGap.Value - BaseWorldX(p);
            }, optional: true);
            Func<Part, float> crT = p => Plugin.CrestLayout.Value ? Plugin.Scaled(Plugin.CrestTools.Value) : 0f;
            Add("Tools/Tool Group/Tool List", crT);
            Add("Tools/Tool Group/Arrow Up", crT);
            Add("Tools/Tool Group/Arrow Down", crT);
            // The whole right column moves as one: the game positions the control hint and the rosary
            // count *inside* this panel from cached local positions (SetToolUsePrompt), so moving those
            // children individually got the offsets baked into the game's cache and doubled up.
            Add("Tools/Tool Group/Tool Description Panel", crR);
            // ...except the tools-collected counter, which belongs under the tool list: undo the panel move.
            Add("Tools/Tool Group/Tool Description Panel/Text Completion",
                p => Plugin.CrestLayout.Value ? Plugin.CrestCounter.Value - Plugin.Scaled(Plugin.CrestRight.Value) : 0f);
            parts.Add(new Part { path = "Tools/Tool Group/Tool Description Panel/Divider", dx = p => 0f,
                                 hide = () => Plugin.CrestLayout.Value && Plugin.CrestHideDivider.Value });

            // ---- Journal screen: list | portrait | notes ----
            Func<Part, float> jL = p => Plugin.JournalLayout.Value ? Plugin.Scaled(Plugin.JournalLeft.Value) : 0f;
            Func<Part, float> jR = p => Plugin.JournalLayout.Value ? Plugin.Scaled(Plugin.JournalRight.Value) : 0f;
            Add("Journal/Enemy List Parent", jL);
            Add("Journal/Arrow Up", jL);
            Add("Journal/Arrow Down", jL);
            Add("Journal/Light", p => Plugin.JournalLayout.Value ? ToCentre(p) : 0f);
            Add("Journal/Enemy Sprite", p => Plugin.JournalLayout.Value ? ToCentre(p) : 0f);
            foreach (string n in new[] { "Text Name", "Text Desc", "Notes Desc", "Text Completion", "Next Action", "Return Action" })
                Add("Journal/" + n, jR);
            Func<bool> jHide = () => Plugin.JournalLayout.Value && Plugin.JournalHideDividers.Value;
            parts.Add(new Part { path = "Journal/divider", dx = p => 0f, hide = jHide });
            parts.Add(new Part { path = "Journal/divider (1)", dx = p => 0f, hide = jHide });

            // Crest picker ("Change Crest"): its left/right arrows go where the frame's pane arrows sit,
            // clear of the crest row.
            Part frameL = parts.Find(q => q.path == "Border/Arrows/Arrow Left");
            Part frameR = parts.Find(q => q.path == "Border/Arrows/Arrow Right");
            Part pickL = Add("Tools/Crest Group/Arrow Left", p => Plugin.CrestLayout.Value && frameL.t != null ? (frameL.t.position.x - RestWorldX(p)) * Plugin.PickerArrowPercent.Value / 100f : 0f);
            Part pickR = Add("Tools/Crest Group/Arrow Right", p => Plugin.CrestLayout.Value && frameR.t != null ? (frameR.t.position.x - RestWorldX(p)) * Plugin.PickerArrowPercent.Value / 100f : 0f);

            // These sit under the menu's dark edge (Menu_Border_Black, sorting order 100) at order 10.
            // The frame's own pane arrows use 101, so match that once they are moved out to the edge.
            pickL.raise = pickR.raise = () => Plugin.CrestLayout.Value;
            // Vanilla puts them ~0.2 units higher than the pane arrows; line them up (plus a manual nudge)
            // so nothing jumps when the picker opens or closes.
            pickL.dy = p => Plugin.CrestLayout.Value && frameL.t != null ? frameL.t.position.y - BaseWorldY(p) + Plugin.PickerArrowNudgeY.Value : 0f;
            pickR.dy = p => Plugin.CrestLayout.Value && frameR.t != null ? frameR.t.position.y - BaseWorldY(p) + Plugin.PickerArrowNudgeY.Value : 0f;

            // ---- Tasks screen (pane "Quests") ----
            Func<Part, float> tkL = p => Plugin.TasksLayout.Value ? Plugin.Scaled(Plugin.TasksLeft.Value) : 0f;
            Func<Part, float> tkR = p => Plugin.TasksLayout.Value ? Plugin.Scaled(Plugin.TasksRight.Value) : 0f;
            Add("Quests/Quest List", tkL);
            Add("Quests/Arrow Up", tkL);
            Add("Quests/Arrow Down", tkL);
            Add("Quests/Description Pane", tkR);
            parts.Add(new Part { path = "Quests/Divider", dx = p => Plugin.TasksLayout.Value ? ToCentre(p) : 0f,
                                 hide = () => Plugin.TasksLayout.Value && Plugin.TasksHideDivider.Value });

            // ---- Map screen: pan arrows ----
            Func<Part, float> pan = p => Plugin.MapLayout.Value ? p.side * X * Plugin.MapArrowPercent.Value / 100f : 0f;
            Add("Map/World Map/Pan Arrows/Arrow L", pan).raise = () => Plugin.MapLayout.Value;
            Add("Map/World Map/Pan Arrows/Arrow R", pan).raise = () => Plugin.MapLayout.Value;

            // Map legend (Map Key): out to the right with the corner prompts, keeping its vanilla spacing to them.
            Add("Map/Map Key", p => Plugin.MapLayout.Value ? PromptDx() + Plugin.Scaled(Plugin.LegendNudge.Value) : 0f, optional: true);
            // Its dark backing box is sized for the longest entry in any language; trim it from the right,
            // keeping its left edge where it is.
            parts.Add(new Part
            {
                path = "Map/Map Key/Keys/Backboard Canvas/Backboard", optional = true,
                sx = () => Plugin.MapLayout.Value ? Plugin.LegendBoxWidth.Value / 100f : 1f,
                dx = p =>
                {
                    if (!Plugin.MapLayout.Value || !(p.t is RectTransform rt) || p.t.parent == null) return 0f;
                    float halfW = rt.rect.width * Mathf.Abs(p.baseScale) * Mathf.Abs(p.t.parent.lossyScale.x) * 0.5f;
                    return -(1f - Plugin.LegendBoxWidth.Value / 100f) * halfW;
                },
            });

            // ---- corner button prompts: pushed out toward whichever side they sit on ----
            Func<Part, float> prompt = p => Plugin.PromptsFix.Value ? p.side * X * Plugin.PromptPercent.Value / 100f : 0f;
            foreach (string n in new[] { "Map/World Map/Confirm Action", "Map/World Map/Key Action",
                                          "Map/World Map/Map Marker Action", "Map/World Map/Marker Cancel Action",
                                          "Map/Marker Change Action",
                                          "Tools/Prompts BR", "Tools/Change Crest Prompt", "Tools/Cancel Action", "Tools/Select Crest Action",
                                          "Quests/Toggle Completed Action" })
                Add(n, prompt);
        }

        // How far corner prompts are pushed out (world units).
        private float PromptDx() => Plugin.PromptsFix.Value ? X * Plugin.PromptPercent.Value / 100f : 0f;

        private Part Add(string path, Func<Part, float> dx, bool optional = false)
        {
            var p = new Part { path = path, dx = dx, optional = optional };
            parts.Add(p);
            return p;
        }

        // World x of this part at its vanilla (game-given) local position.
        private static float BaseWorldX(Part p)
        {
            Transform parent = p.t.parent;
            Vector3 lp = p.t.localPosition; lp.x = p.baseX;
            return parent != null ? parent.TransformPoint(lp).x : lp.x;
        }

        // Shift that puts this object's vanilla position at screen centre (world x = 0).
        private static float BaseWorldY(Part p)
        {
            Transform parent = p.t.parent;
            Vector3 lp = p.t.localPosition; lp.y = p.baseY;
            return parent != null ? parent.TransformPoint(lp).y : lp.y;
        }

        // How far the pane this part belongs to is currently slid sideways (tab change animation).
        // Panes rest at local x = 0 under the InventoryPaneList; while you change tabs the game
        // slides them out/in. Anything we place against a fixed screen spot (centre, frame) has to
        // ride along with that slide, or it stays pinned on screen while its pane leaves.
        private static float PaneShift(Part p)
        {
            Transform t = p.t;
            while (t.parent != null && t.parent.GetComponent<InventoryPaneList>() == null) t = t.parent;
            if (t.parent == null) return 0f;
            return t.position.x - t.parent.position.x;
        }

        // World x of this part at its vanilla local position, with its pane at rest.
        private static float RestWorldX(Part p) => BaseWorldX(p) - PaneShift(p);

        private static float ToCentre(Part p) => -RestWorldX(p);

        // Which side of the screen an object (or, for a container, its contents) sits on.
        private static float SideOf(Transform t)
        {
            float sum = 0f; int n = 0;
            foreach (Transform c in t.GetComponentsInChildren<Transform>(true))
            {
                if (c == t && t.childCount > 0) continue;
                sum += c.position.x; n++;
            }
            float x = n > 0 ? sum / n : t.position.x;
            return x >= 0f ? 1f : -1f;
        }

        private void LateUpdate()
        {
            try
            {
                if (root == null)
                {
                    if (Time.unscaledTime < nextLookup) return;
                    nextLookup = Time.unscaledTime + 1f;
                    InventoryPaneList list = UnityEngine.Object.FindFirstObjectByType<InventoryPaneList>(FindObjectsInactive.Include);
                    if (list == null) return;
                    root = list.transform;
                    int found = 0;
                    foreach (Part p in parts)
                    {
                        p.t = root.Find(p.path); p.init = false; p.hidden = false;
                        if (p.t != null)
                        {
                            found++;
                            p.rends = p.t.GetComponents<Renderer>();
                            p.side = SideOf(p.t);
                        }
                        else if (!p.optional) Plugin.Log.LogWarning("layout: not found: " + p.path);
                    }
                    Plugin.Log.LogInfo($"layout: attached to {root.name}, parts {found}/{parts.Count}");
                }

                if (Time.unscaledTime >= nextRefind)
                {
                    nextRefind = Time.unscaledTime + 0.5f;
                    foreach (Part p in parts)
                    {
                        if (p.t != null) continue;
                        p.t = root.Find(p.path);
                        if (p.t != null) { p.init = false; p.hidden = false; p.rends = p.t.GetComponents<Renderer>(); p.side = SideOf(p.t); p.childRends = null; }
                    }
                }

                GameCameras gc = GameCameras.instance;
                if (gc == null || gc.hudCamera == null) return;
                X = Extra(gc.hudCamera);

                if (toolManager == null) { Transform tools = root.Find("Tools"); if (tools != null) toolManager = tools.GetComponent<InventoryItemToolManager>(); }
                float want = toolManager != null && toolManager.EquipState == InventoryItemToolManager.EquipStates.SwitchCrest ? 1f : 0f;
                pickerBlend = Mathf.MoveTowards(pickerBlend, want, Time.unscaledDeltaTime / 0.25f);
                E = X * Mathf.Clamp01(Plugin.BorderPercent.Value / 100f);
                bool wide = (float)Screen.width / Screen.height > 16f / 9f + 0.01f;

                foreach (Part p in parts)
                {
                    if (p.t == null) continue;
                    Vector3 lp = p.t.localPosition;
                    Vector3 ls = p.t.localScale;
                    if (!p.init) { p.init = true; p.baseX = lp.x; p.lastX = lp.x; p.baseY = lp.y; p.lastY = lp.y; p.baseScale = ls.x; p.lastScale = ls.x; }
                    if (p.dy != null && Mathf.Abs(lp.y - p.lastY) > 0.0005f) p.baseY = lp.y;   // game moved it
                    if (Mathf.Abs(lp.x - p.lastX) > 0.0005f) p.baseX = lp.x;           // game moved it
                    if (Mathf.Abs(ls.x - p.lastScale) > 0.0005f) p.baseScale = ls.x;   // game rescaled it

                    // dx is in world units; convert through the parent's scale.
                    float psx = p.t.parent != null ? Mathf.Abs(p.t.parent.lossyScale.x) : 1f;
                    if (psx < 1e-5f) psx = 1f;
                    float d = wide ? p.dx(p) : 0f;
                    Applied[p.t] = d;
                    lp.x = p.baseX + d / psx;
                    if (p.dy != null)
                    {
                        float psy = p.t.parent != null ? Mathf.Abs(p.t.parent.lossyScale.y) : 1f;
                        if (psy < 1e-5f) psy = 1f;
                        lp.y = p.baseY + (wide ? p.dy(p) : 0f) / psy;
                        p.lastY = lp.y;
                    }
                    p.t.localPosition = lp;
                    p.lastX = lp.x;

                    if (p.sx != null)
                    {
                        ls.x = p.baseScale * (wide ? p.sx() : 1f);
                        p.t.localScale = ls;
                        p.lastScale = ls.x;
                    }

                    if (p.hide != null && p.rends != null)
                    {
                        bool h = wide && p.hide();
                        if (h)
                            foreach (Renderer r in p.rends) { if (r != null && r.enabled) r.enabled = false; }
                        else if (p.hidden)
                            foreach (Renderer r in p.rends) { if (r != null) r.enabled = true; }
                        p.hidden = h;
                    }
                }

                foreach (Part p in parts)
                {
                    if (p.t == null || p.raise == null) continue;
                    if (p.childRends == null)
                    {
                        p.childRends = p.t.GetComponentsInChildren<Renderer>(true);
                        p.origOrder = new int[p.childRends.Length];
                        for (int i = 0; i < p.childRends.Length; i++) p.origOrder[i] = p.childRends[i] != null ? p.childRends[i].sortingOrder : 0;
                    }
                    bool up = wide && p.raise();
                    if (up || p.raised)
                        for (int i = 0; i < p.childRends.Length; i++)
                        {
                            Renderer r = p.childRends[i];
                            if (r == null) continue;
                            int order = up ? RaisedOrder : p.origOrder[i];
                            if (r.sortingOrder != order) r.sortingOrder = order;   // re-asserted in case the game resets it
                        }
                    p.raised = up;
                }

                string msg = $"layout: screen={Screen.width}x{Screen.height} extra={X:F2} E={E:F2} wide={wide}";
                if (msg != lastLog) { lastLog = msg; Plugin.Log.LogInfo(msg); }
            }
            catch (Exception e) { Plugin.Log.LogError(e); root = null; }
        }
    }
}
