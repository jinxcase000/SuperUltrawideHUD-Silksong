using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace SuperUltrawideHUD
{
    // When you change inventory tabs, the "Inventory Control" FSM slides the old pane out to the side
    // and the new one in from the other side. The slide distance is tuned for 16:9: at 32:9 the
    // "off-screen" end point is still on screen, so the old pane (Journal creature, needle, ...) is
    // seen hanging at the edge while it fades. Scale the slide distance by the screen width so the
    // panes leave the screen the way they do at 16:9 (same time, so they just move faster).
    internal class PaneSlideFix : MonoBehaviour
    {
        private static readonly string[] States = { "Set R Increment", "Set L Increment" };

        private PlayMakerFSM fsm;
        private readonly Dictionary<FsmFloat, float> originals = new Dictionary<FsmFloat, float>();
        private float applied = -1f;
        private float nextLook;

        private void Update()
        {
            try
            {
                if (fsm == null)
                {
                    originals.Clear();
                    applied = -1f;
                    if (Time.unscaledTime < nextLook) return;
                    nextLook = Time.unscaledTime + 1f;
                    var list = FindFirstObjectByType<InventoryPaneList>();
                    if (list == null) return;
                    fsm = PlayMakerFSM.FindFsmOnGameObject(list.gameObject, "Inventory Control");
                    if (fsm == null) return;
                    Collect();
                }

                float aspect = (float)Screen.width / Screen.height;
                float factor = Plugin.TabSlide.Value ? Mathf.Max(1f, aspect / (16f / 9f)) : 1f;
                if (Mathf.Approximately(factor, applied)) return;
                foreach (var kv in originals) kv.Key.Value = kv.Value * factor;
                applied = factor;
                Plugin.Log.LogInfo($"pane slide: distance x{factor:F2} ({originals.Count} values)");
            }
            catch (Exception e) { Plugin.Log.LogError(e); fsm = null; }
        }

        private void Collect()
        {
            foreach (FsmState state in fsm.FsmStates)
            {
                if (Array.IndexOf(States, state.Name) < 0) continue;
                foreach (FsmStateAction action in state.Actions)
                {
                    if (action is SetFloatValue sf) Add(sf.floatValue, state.Name + " start X");
                    else if (action is SetVector3XYZ sv) Add(sv.x, state.Name + " end X");
                }
            }
        }

        private void Add(FsmFloat f, string what)
        {
            // Only literal values; a value read from another variable isn't ours to scale.
            if (f == null || f.UsesVariable || originals.ContainsKey(f)) return;
            originals[f] = f.Value;
            Plugin.Log.LogInfo($"pane slide: {what} = {f.Value}");
        }
    }
}
