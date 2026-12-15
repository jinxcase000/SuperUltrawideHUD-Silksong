using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SuperUltrawideHUD
{
    // Debug aid: press F10 in game to append a list of the large renderers in view
    // (masks, blackouts, scene-edge covers) to scene_dump.txt next to the mod dll.
    // Positions are given relative to the camera, plus which part of the screen they cover:
    // "centre" = inside the vanilla 16:9 area, "L-wing"/"R-wing" = the extra 32:9 area.
    internal class SceneDump : MonoBehaviour
    {
        private static bool startedThisSession;   // first dump of a game session overwrites the file
        private const float MinArea = 4f;   // world units^2; skip small decoration

        private void Update()
        {
            if (!Plugin.DebugDump.Value || !Input.GetKeyDown(KeyCode.F10)) return;
            try
            {
                string path = Path.Combine(Plugin.PluginDir, "scene_dump.txt");
                var sb = new StringBuilder();
                GameCameras gc = GameCameras.instance;
                Camera cam = gc != null ? gc.mainCamera : null;
                if (cam == null) { Plugin.Log.LogWarning("scene dump: no main camera"); return; }

                Vector3 cp = cam.transform.position;
                // visible half-size at z = 0 (gameplay plane)
                float depth = -cp.z;
                Vector3 tr = cam.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
                float halfW = tr.x - cp.x, halfH = tr.y - cp.y;
                float halfW169 = halfH * 16f / 9f;

                sb.AppendLine($"===== SCENE DUMP {DateTime.Now:HH:mm:ss} scene='{SceneManager.GetActiveScene().name}' screen={Screen.width}x{Screen.height} =====");
                sb.AppendLine($"mainCamera pos={V(cp)} ortho={cam.orthographic} fov={cam.fieldOfView:F2} halfW={halfW:F2} halfH={halfH:F2} halfW16:9={halfW169:F2}");
                Transform hero = HeroController.instance != null ? HeroController.instance.transform : null;
                if (hero != null) sb.AppendLine($"hero pos={V(hero.position)}");

                var rends = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                    .Where(r => r != null && r.enabled && r.gameObject.activeInHierarchy && r.isVisible)
                    .Select(r => new { r, b = r.bounds })
                    .Where(x => x.b.size.x * x.b.size.y >= MinArea)
                    .Where(x => x.b.max.x > cp.x - halfW && x.b.min.x < cp.x + halfW && x.b.max.y > cp.y - halfH && x.b.min.y < cp.y + halfH)
                    .OrderBy(x => x.r.sortingLayerID).ThenBy(x => x.r.sortingOrder);

                foreach (var x in rends)
                {
                    Renderer r = x.r; Bounds b = x.b;
                    float l = b.min.x - cp.x, rgt = b.max.x - cp.x;
                    string where = (rgt <= -halfW169 ? "L-wing" : l >= halfW169 ? "R-wing" :
                                    (l < -halfW169 && rgt > halfW169) ? "spans" : (l < -halfW169 ? "centre+L" : rgt > halfW169 ? "centre+R" : "centre"));
                    var comps = r.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name);
                    var parentComps = r.transform.parent != null
                        ? r.transform.parent.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name)
                        : Enumerable.Empty<string>();
                    string col = "";
                    if (r is SpriteRenderer sr) col = $" sprite={(sr.sprite != null ? sr.sprite.name : "null")} color={sr.color}";
                    string mat = r.sharedMaterial != null ? r.sharedMaterial.name : "null";
                    sb.AppendLine($"[{where}] {PathOf(r.transform)} x=({l:F1}..{rgt:F1}) y=({b.min.y - cp.y:F1}..{b.max.y - cp.y:F1}) z={b.center.z:F1} " +
                                  $"layer={r.gameObject.layer} sort={r.sortingLayerName}/{r.sortingOrder} mat={mat}{col} " +
                                  "{" + string.Join(",", comps) + "} parent{" + string.Join(",", parentComps) + "}");
                }
                if (startedThisSession) File.AppendAllText(path, sb.ToString()); else { File.WriteAllText(path, sb.ToString()); startedThisSession = true; }
                Plugin.Log.LogInfo("Scene dump written to " + path);
            }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }

        private static string PathOf(Transform t)
        {
            string p = t.name;
            while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }

        private static string V(Vector3 v) => $"({v.x:F2},{v.y:F2},{v.z:F2})";
    }
}
