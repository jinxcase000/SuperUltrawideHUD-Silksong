using System;
using UnityEngine;

namespace SuperUltrawideHUD
{
    // Shop window: spawned per shop (ShopOwnerBase instantiates a ShopMenuStock prefab at scene root).
    // Move the whole window right so it clears Hornet when she talks to the shopkeeper from the right.
    // Same base-tracking as the menu parts: if the game repositions the window, that becomes the base.
    internal class ShopLayout : MonoBehaviour
    {
        private ShopMenuStock shop;
        private Transform root;
        private float nextLookup;
        private bool init;
        private float baseX, lastX;
        private string lastLog;

        private void LateUpdate()
        {
            try
            {
                if (shop == null)
                {
                    root = null;
                    if (Time.unscaledTime < nextLookup) return;
                    nextLookup = Time.unscaledTime + 1f;
                    foreach (ShopMenuStock s in UnityEngine.Object.FindObjectsByType<ShopMenuStock>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        if (s == null || !s.gameObject.scene.IsValid()) continue;
                        if (s.transform.parent != null && s.transform.parent.GetComponentInParent<ShopMenuStock>() != null) continue;
                        shop = s; break;
                    }
                    if (shop == null) return;
                    root = shop.transform;
                    init = false;
                    Plugin.Log.LogInfo($"shop: found '{root.name}' parent='{(root.parent != null ? root.parent.name : "<scene>")}' layer={root.gameObject.layer} pos={root.position}");
                }

                Vector3 lp = root.localPosition;
                if (!init) { init = true; baseX = lp.x; lastX = lp.x; }
                if (Mathf.Abs(lp.x - lastX) > 0.0005f) baseX = lp.x;   // game moved it

                bool wide = (float)Screen.width / Screen.height > 16f / 9f + 0.01f;
                float psx = root.parent != null ? Mathf.Abs(root.parent.lossyScale.x) : 1f;
                if (psx < 1e-5f) psx = 1f;
                float dx = wide && Plugin.ShopFix.Value ? Plugin.Scaled(Plugin.ShopOffset.Value) / psx : 0f;
                lp.x = baseX + dx;
                root.localPosition = lp;
                lastX = lp.x;

                string msg = $"shop: base={baseX:F2} dx={dx:F2} world={root.position}";
                if (msg != lastLog && root.gameObject.activeInHierarchy) { lastLog = msg; Plugin.Log.LogInfo(msg); }
            }
            catch (Exception e) { Plugin.Log.LogError(e); shop = null; }
        }
    }
}
