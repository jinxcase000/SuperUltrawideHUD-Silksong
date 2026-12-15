using System;
using UnityEngine;

namespace SuperUltrawideHUD
{
    // The camera carries a "Masker Blackout" sprite (MaskerBlackout) that fades in to hide the
    // rest of the level while you are inside a secret area. Vanilla sizes it to about +-26.6
    // world units at the gameplay plane: plenty for 21:9 (+-18.9 visible) but short of 32:9
    // (+-28.8 visible), which leaves a ~200 px strip of level showing on each side.
    // Widen it to the camera's real view (with a small margin) whenever it is narrower.
    internal class BlackoutFix : MonoBehaviour
    {
        private const float Margin = 1.10f;

        private MaskerBlackout target;
        private SpriteRenderer sr;
        private float nextLookup;
        private bool init;
        private float baseScale, lastScale;
        private string lastLog;

        private void LateUpdate()
        {
            try
            {
                if (target == null)
                {
                    if (Time.unscaledTime < nextLookup) return;
                    nextLookup = Time.unscaledTime + 1f;
                    target = UnityEngine.Object.FindFirstObjectByType<MaskerBlackout>(FindObjectsInactive.Include);
                    if (target == null) return;
                    sr = target.GetComponent<SpriteRenderer>();
                    init = false;
                    Plugin.Log.LogInfo("blackout: found '" + target.name + "'");
                }
                if (sr == null || sr.sprite == null) return;

                GameCameras gc = GameCameras.instance;
                Camera cam = gc != null ? gc.mainCamera : null;
                if (cam == null) return;

                Transform t = target.transform;
                Vector3 ls = t.localScale;
                if (!init) { init = true; baseScale = ls.x; lastScale = ls.x; }
                if (Mathf.Abs(ls.x - lastScale) > 0.0005f) baseScale = ls.x;   // game rescaled it

                // Half-width the sprite covers at its vanilla scale, in world units.
                float psx = t.parent != null ? Mathf.Abs(t.parent.lossyScale.x) : 1f;
                float vanillaHalf = sr.sprite.bounds.extents.x * Mathf.Abs(baseScale) * psx;

                // Half-width the camera actually sees at the sprite's depth.
                float depth = Vector3.Dot(t.position - cam.transform.position, cam.transform.forward);
                float needHalf;
                if (cam.orthographic) needHalf = cam.orthographicSize * cam.aspect;
                else needHalf = Mathf.Max(0f, depth) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect;
                needHalf += Mathf.Abs(cam.transform.position.x - t.position.x);   // in case it isn't centred

                float factor = 1f;
                if (Plugin.BlackoutFix.Value && vanillaHalf > 0.01f)
                    factor = Mathf.Max(1f, needHalf * Margin / vanillaHalf);

                ls.x = baseScale * factor;
                t.localScale = ls;
                lastScale = ls.x;

                string msg = $"blackout: vanillaHalf={vanillaHalf:F2} viewHalf={needHalf:F2} factor={factor:F3}";
                if (msg != lastLog) { lastLog = msg; Plugin.Log.LogInfo(msg); }
            }
            catch (Exception e) { Plugin.Log.LogError(e); target = null; }
        }
    }
}
