using HarmonyLib;
using UnityEngine;

namespace SuperUltrawideHUD
{
    // When an item inside a ScrollView is selected, the game clamps the cursor to the view's
    // bounds, measured from the ScrollView's *parent*. If we moved the ScrollView itself
    // (e.g. the Tasks "Quest List"), the clamp box stays at the vanilla spot and the cursor
    // gets pinned short of the item.
    //
    // SetSelected sets the clamp and then immediately points the cursor at the item, so the
    // correction has to be in place *before* that: SetSelected's prefix records how far the
    // item's ScrollView was moved, and SetClampedPos (called inside SetSelected) adds it.
    // Correcting afterwards made the cursor first snap to the vanilla clamp and then animate
    // across to the item ("flies in from the side").
    [HarmonyPatch(typeof(InventoryItemManager), nameof(InventoryItemManager.SetSelected), new[] { typeof(GameObject), typeof(bool) })]
    internal static class CursorClampPatch
    {
        internal static float Pending;

        private static void Prefix(GameObject selectedGameObject)
        {
            Pending = 0f;
            try
            {
                if (selectedGameObject == null) return;
                ScrollView sv = selectedGameObject.GetComponentInParent<ScrollView>();
                if (sv != null && MenuLayout.Applied.TryGetValue(sv.transform, out float d)) Pending = d;
            }
            catch (System.Exception e) { Plugin.Log.LogError(e); }
        }

        private static void Postfix() => Pending = 0f;
    }

    [HarmonyPatch(typeof(InventoryCursor), nameof(InventoryCursor.SetClampedPos))]
    internal static class CursorSetClampPatch
    {
        private static void Prefix(ref Vector2 min, ref Vector2 max)
        {
            float d = CursorClampPatch.Pending;
            if (Mathf.Abs(d) < 0.0001f) return;
            min.x += d; max.x += d;
        }
    }
}
