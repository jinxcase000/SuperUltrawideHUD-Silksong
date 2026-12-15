using System;
using System.IO;
using System.Linq;
using System.Text;
using HutongGames.PlayMaker;
using UnityEngine;

namespace SuperUltrawideHUD
{
    // Debug aid: press F9 in game to append a dump of the inventory menu's object tree
    // (positions, renderers, components, FSMs) to menu_dump.txt next to the mod dll.
    internal class MenuDump : MonoBehaviour
    {
        private static bool startedThisSession;   // first dump of a game session overwrites the file
        private const int MaxDepth = 6;

        private void Update()
        {
            if (!Plugin.DebugDump.Value || !Input.GetKeyDown(KeyCode.F9)) return;
            try
            {
                string path = Path.Combine(Plugin.PluginDir, "menu_dump.txt");
                var sb = new StringBuilder();
                sb.AppendLine($"===== DUMP {DateTime.Now:HH:mm:ss} screen={Screen.width}x{Screen.height} =====");

                GameCameras gc = GameCameras.instance;
                Camera hud = gc != null ? gc.hudCamera : null;
                if (hud != null)
                    sb.AppendLine($"hudCamera ortho={hud.orthographic} size={hud.orthographicSize} aspect={hud.aspect} rect={hud.rect} pos={V(hud.transform.position)}");

                InventoryPaneList list = UnityEngine.Object.FindFirstObjectByType<InventoryPaneList>(FindObjectsInactive.Include);
                if (list == null) { sb.AppendLine("InventoryPaneList: not found"); }
                else
                {
                    Transform root = list.transform;
                    sb.AppendLine("InventoryPaneList path: " + PathOf(root));
                    // Walk from one level above the pane list so the border/backdrop siblings show too.
                    Transform start = root.parent != null ? root.parent : root;
                    Walk(start, 0, sb);
                }
                // Main menu: the save profile (continue game) screen is a uGUI canvas under UIManager.
                UIManager ui = UIManager.instance;
                if (ui != null && ui.saveProfileScreen != null)
                {
                    Transform sp = ui.saveProfileScreen.transform;
                    sb.AppendLine($"saveProfileScreen path: {PathOf(sp)} active={sp.gameObject.activeInHierarchy} alpha={ui.saveProfileScreen.alpha}");
                    Canvas cv = sp.GetComponentInParent<Canvas>();
                    if (cv != null)
                    {
                        RectTransform crt = cv.GetComponent<RectTransform>();
                        sb.AppendLine($"canvas '{cv.name}' mode={cv.renderMode} scale={cv.scaleFactor} size={crt.rect.size} cam={(cv.worldCamera != null ? cv.worldCamera.name : "null")}");
                    }
                    if (sp.gameObject.activeInHierarchy) Walk(sp, 0, sb);
                }
                // Title screen: main menu buttons, plus everything else on the UI canvas (logo, version text...).
                if (ui != null && ui.mainMenuScreen != null && ui.mainMenuScreen.gameObject.activeInHierarchy)
                {
                    Transform canvasRoot = ui.mainMenuScreen.transform.parent;
                    sb.AppendLine($"mainMenuScreen path: {PathOf(ui.mainMenuScreen.transform)} alpha={ui.mainMenuScreen.alpha}");
                    if (canvasRoot != null)
                        foreach (Transform c in canvasRoot)
                            if (c.gameObject.activeInHierarchy && c != sp(ui)) Walk(c, 0, sb);
                }
                // Shop windows (spawned at scene root by the shopkeeper).
                foreach (ShopMenuStock st in UnityEngine.Object.FindObjectsByType<ShopMenuStock>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (st == null || !st.gameObject.scene.IsValid() || !st.gameObject.activeInHierarchy) continue;
                    if (st.transform.parent != null && st.transform.parent.GetComponentInParent<ShopMenuStock>() != null) continue;
                    sb.AppendLine($"shop: {PathOf(st.transform)}");
                    Walk(st.transform, 0, sb);
                }
                // Anything with a name like the studio logo / version, wherever it lives (UI or world).
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                {
                    string n = tr.name.ToLowerInvariant();
                    if (tr.gameObject.activeInHierarchy && (n.Contains("cherry") || n.Contains("logo") || n.Contains("version")))
                        sb.AppendLine("named: " + PathOf(tr) + (tr is RectTransform r2 ? $" ap=({r2.anchoredPosition.x:F1},{r2.anchoredPosition.y:F1}) size=({r2.rect.width:F1},{r2.rect.height:F1}) amin=({r2.anchorMin.x:F2},{r2.anchorMin.y:F2}) amax=({r2.anchorMax.x:F2},{r2.anchorMax.y:F2})" : $" wp={V(tr.position)}"));
                }
                if (startedThisSession) File.AppendAllText(path, sb.ToString()); else { File.WriteAllText(path, sb.ToString()); startedThisSession = true; }
                Plugin.Log.LogInfo("Dump written to " + path);
            }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }

        private static Transform sp(UIManager ui) => ui.saveProfileScreen != null ? ui.saveProfileScreen.transform : null;

        private static string PathOf(Transform t)
        {
            string p = t.name;
            while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }

        private static string V(Vector3 v) => $"({v.x:F2},{v.y:F2},{v.z:F2})";

        private static void Walk(Transform t, int depth, StringBuilder sb)
        {
            string ind = new string(' ', depth * 2);
            GameObject go = t.gameObject;
            var comps = go.GetComponents<Component>().Where(c => c != null && !(c is Transform)).ToArray();
            sb.Append($"{ind}{go.name} [{(go.activeInHierarchy ? "ON" : go.activeSelf ? "on-parentOff" : "off")}] lp={V(t.localPosition)} wp={V(t.position)} ls={V(t.localScale)} layer={go.layer}");
            sb.Append(" {" + string.Join(",", comps.Select(c => c.GetType().Name)) + "}");
            if (t is RectTransform rt)
                sb.Append($" rect[ap=({rt.anchoredPosition.x:F1},{rt.anchoredPosition.y:F1}) size=({rt.rect.width:F1},{rt.rect.height:F1}) amin=({rt.anchorMin.x:F2},{rt.anchorMin.y:F2}) amax=({rt.anchorMax.x:F2},{rt.anchorMax.y:F2}) pivot=({rt.pivot.x:F2},{rt.pivot.y:F2})]");
            foreach (var c in comps)
            {
                var sp = c.GetType().GetProperty("spacing");
                if (sp != null && sp.PropertyType == typeof(float)) sb.Append($" {c.GetType().Name}.spacing={sp.GetValue(c)}");
            }
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
                sb.Append($" rend[en={r.enabled} vis={r.isVisible} min={V(r.bounds.min)} max={V(r.bounds.max)} sortLayer={r.sortingLayerName} order={r.sortingOrder} mat={(r.sharedMaterial != null ? r.sharedMaterial.name : "null")} shader={(r.sharedMaterial != null && r.sharedMaterial.shader != null ? r.sharedMaterial.shader.name : "null")}]");
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr != null) sb.Append($" sprite={(sr.sprite != null ? sr.sprite.name : "null")} color={sr.color} mask={sr.maskInteraction}");
            sb.AppendLine();

            foreach (PlayMakerFSM fsm in go.GetComponents<PlayMakerFSM>())
            {
                sb.AppendLine($"{ind}  FSM '{fsm.FsmName}' state='{fsm.ActiveStateName}'");
                FsmVariables v = fsm.FsmVariables;
                foreach (var f in v.FloatVariables) sb.AppendLine($"{ind}    float {f.Name}={f.Value}");
                foreach (var f in v.Vector3Variables) sb.AppendLine($"{ind}    vec3 {f.Name}={V(f.Value)}");
                if (depth <= 2)
                    foreach (FsmState st in fsm.FsmStates)
                        sb.AppendLine($"{ind}    state '{st.Name}': " + string.Join(",", st.Actions.Select(a => a.GetType().Name)));
            }

            if (depth >= MaxDepth) { if (t.childCount > 0) sb.AppendLine($"{ind}  ... {t.childCount} children not shown"); return; }
            foreach (Transform c in t) Walk(c, depth + 1, sb);
        }
    }
}
