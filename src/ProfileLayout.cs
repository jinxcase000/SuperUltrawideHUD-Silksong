using System;
using UnityEngine;
using UnityEngine.UI;

namespace SuperUltrawideHUD
{
    // Profile select (continue game) screen: spread the four save slots apart.
    // The slots sit in a HorizontalLayoutGroup ("SaveSlots", spacing 120, slots 475 wide) inside a
    // fixed-width "Content" box, laid out from its left padding. We set the spacing for the requested
    // slot-to-slot distance and widen Content to match, so the row stays centred.
    internal class ProfileLayout : MonoBehaviour
    {
        private HorizontalLayoutGroup row;
        private RectTransform content, slotsRect;
        private float baseSpacing, baseContentW, slotW;
        private int slotCount;
        private float nextLookup;
        private float applied = -1f;

        // Title screen: Team Cherry logo + version, bottom-left of the 16:9 area in vanilla.
        private RectTransform logo;
        private float logoBaseX, logoLastX;
        private bool logoInit;
        private float nextLogoLookup;

        private void LateUpdate()
        {
            UpdateLogo();
            try
            {
                if (row == null)
                {
                    if (Time.unscaledTime < nextLookup) return;
                    nextLookup = Time.unscaledTime + 1f;
                    UIManager ui = UIManager.instance;
                    if (ui == null || ui.saveProfileScreen == null) return;
                    Transform slots = ui.saveProfileScreen.transform.Find("Content/SaveSlots");
                    if (slots == null) return;
                    row = slots.GetComponent<HorizontalLayoutGroup>();
                    if (row == null) return;
                    slotsRect = (RectTransform)slots;
                    content = slots.parent as RectTransform;
                    baseSpacing = row.spacing;
                    baseContentW = content.sizeDelta.x;
                    slotCount = 0; slotW = 0f;
                    foreach (Transform c in slots)
                    {
                        if (c.GetComponent<LayoutElement>() is LayoutElement le && le.ignoreLayout) continue;
                        slotCount++;
                        slotW = Mathf.Max(slotW, ((RectTransform)c).rect.width);
                    }
                    applied = -1f;
                    Plugin.Log.LogInfo($"profiles: found row spacing={baseSpacing} slots={slotCount} slotW={slotW} contentW={baseContentW}");
                }

                bool wide = (float)Screen.width / Screen.height > 16f / 9f + 0.01f;
                float pct = Plugin.ProfileLayoutOn.Value && wide ? 1f + Plugin.Scaled(Plugin.ProfileSpread.Value / 100f - 1f) : 1f;
                if (Mathf.Abs(pct - applied) < 0.0001f) return;
                applied = pct;

                // Distance between slot centres scales by pct.
                float pitch = (slotW + baseSpacing) * pct;
                float spacing = pitch - slotW;
                row.spacing = spacing;
                // Grow the box by exactly the extra row width so left/right padding (and centring) are kept.
                float extra = (spacing - baseSpacing) * Mathf.Max(0, slotCount - 1);
                Vector2 sd = content.sizeDelta; sd.x = baseContentW + extra; content.sizeDelta = sd;
                LayoutRebuilder.MarkLayoutForRebuild(slotsRect);
                Plugin.Log.LogInfo($"profiles: spread={pct * 100f:F0}% spacing={spacing:F1} contentW={sd.x:F1}");
            }
            catch (Exception e) { Plugin.Log.LogError(e); row = null; }
        }

        // Keep the logo's distance from the left edge, measured from the real screen edge instead of the
        // 16:9 one: shift left by the extra half-width the screen has (15.49 HUD units at 32:9).
        private void UpdateLogo()
        {
            try
            {
                if (logo == null)
                {
                    if (Time.unscaledTime < nextLogoLookup) return;
                    nextLogoLookup = Time.unscaledTime + 1f;
                    UIManager ui = UIManager.instance;
                    if (ui == null || ui.mainMenuScreen == null) return;
                    logo = ui.mainMenuScreen.transform.Find("TeamCherryLogo") as RectTransform;
                    logoInit = false;
                    if (logo == null) return;
                }
                GameCameras gc = GameCameras.instance;
                Camera cam = gc != null ? gc.hudCamera : null;
                if (cam == null) return;

                Vector2 ap = logo.anchoredPosition;
                if (!logoInit) { logoInit = true; logoBaseX = ap.x; logoLastX = ap.x; }
                if (Mathf.Abs(ap.x - logoLastX) > 0.01f) logoBaseX = ap.x;   // game moved it

                float aspect = (float)Screen.width / Screen.height;
                float extraWorld = Mathf.Max(0f, cam.orthographicSize * (aspect - 16f / 9f));
                float psx = logo.parent != null ? Mathf.Abs(logo.parent.lossyScale.x) : 1f;
                if (psx < 1e-6f) psx = 1f;
                float dx = Plugin.LogoToCorner.Value ? -extraWorld / psx : 0f;

                ap.x = logoBaseX + dx;
                logo.anchoredPosition = ap;
                logoLastX = ap.x;
            }
            catch (Exception e) { Plugin.Log.LogError(e); logo = null; }
        }
    }
}
