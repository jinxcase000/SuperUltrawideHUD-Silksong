// Part of Super Ultrawide HUD (Silksong), GPL-3.0.
// Adapted from UltrawideFixes by p1xel8ted (https://github.com/p1xel8ted/UltrawideFixes),
// Copyright (c) 2023-2026 p1xel8ted, licensed under the GNU GPL v3. Changes by jinxcase000:
// turned from a BepInEx plugin into a static part of this mod, settings moved into the
// "00. ULTRAWIDE" F1 section, HUD offset given as a percentage of the way to the screen edge
// (so it follows the aspect ratio) plus a fine nudge, and the whole thing stays off when the
// original UltrawideFixes plugin is installed so the two never patch the game twice.

using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SuperUltrawideHUD.Ultrawide;

internal static class UltrawideCore
{
    internal const string OriginalGuid = "p1xel8ted.silksonghollowknight.ultrawide";
    private const string Section = "00. ULTRAWIDE";

    public const float NativeAspect = 16f / 9f;

    // Height of the HUD camera's view, in HUD units (orthographic size 8.710664 x 2).
    private const float HudHalfHeight = 8.710664f;

    private const float MinThresholdBuffer = 0f;
    private const float MaxThresholdBuffer = 1f;
    private const float RoundingMultiplier = 40f; // rounds slider values to 0.025 steps

    private const float MinFOV = -5f;
    private const float MaxFOV = 25f;
    private const float DefaultFOV = 0f;

    internal static ManualLogSource Log => Plugin.Log;

    /// <summary>True once our copy of the ultrawide fix is patched in (false if the original mod is installed).</summary>
    internal static bool Active { get; private set; }

    private static readonly Dictionary<Type, Array> CachedUIElements = new();
    private static bool _uiCacheValid;

    public static ConfigEntry<float> CameraFieldOfView { get; private set; }
    public static ConfigEntry<bool> ReduceHeroLight { get; private set; }
    public static ConfigEntry<bool> HeroLight { get; private set; }
    public static ConfigEntry<bool> ShowMainResolutionOnly { get; private set; }
    public static ConfigEntry<bool> SplashScreens { get; private set; }
    public static ConfigEntry<bool> Vignette { get; private set; }
    public static ConfigEntry<bool> MenuClutter { get; private set; }
    public static ConfigEntry<int> HudPosition { get; private set; }
    public static ConfigEntry<float> HudNudge { get; private set; }
    public static ConfigEntry<float> VignetteAlpha { get; private set; }
    private static ConfigEntry<EdgeFixQuality> EdgeQuality { get; set; }
    private static ConfigEntry<float> EdgeThresholdBuffer { get; set; }

    public static float CurrentAspect => Screen.width / (float)Screen.height;

    /// <summary>
    /// HUD anchor X position. 0% = vanilla 16:9 spot, 100% = the real screen edge, which is
    /// half the extra width the screen has over 16:9 (15.49 HUD units at 32:9), plus the nudge.
    /// </summary>
    public static float HudOffsetValue
    {
        get
        {
            float extraHalfWidth = Mathf.Max(0f, HudHalfHeight * (CurrentAspect - NativeAspect));
            return -extraHalfWidth * HudPosition.Value / 100f + HudNudge.Value;
        }
    }

    public enum EdgeFixQuality
    {
        Off,       // Never fix edges (original game behaviour)
        Automatic, // Fix edges when needed, keep feathering
        High       // Fix edges and remove feathering for cleaner visuals
    }

    private const float BaseThreshold = 4.7056f;
    private const float FOVFactor = 0.1192f;

    // Subtracting the buffer lowers the threshold, so edge scaling kicks in earlier.
    private static float EdgeThreshold => BaseThreshold - FOVFactor * CameraFieldOfView.Value - EdgeThresholdBuffer.Value;

    public static bool ShouldScaleBlackEdges =>
        EdgeQuality.Value != EdgeFixQuality.Off && CurrentAspect > EdgeThreshold;

    public static bool ShouldRemoveFeathering => EdgeQuality.Value == EdgeFixQuality.High && ShouldScaleBlackEdges;

    /// <summary>Called from Plugin.Awake.</summary>
    internal static void Init(ConfigFile config, Harmony harmony)
    {
        SetupConfigs(config);

        if (Chainloader.PluginInfos.ContainsKey(OriginalGuid))
        {
            Log.LogWarning("UltrawideFixes by p1xel8ted is installed, so it handles the 32:9 view and HUD offset. " +
                           "The 00. ULTRAWIDE settings here are not used. Remove UltrawideFixes to use them instead.");
            return;
        }

        ValidateAllSettings();
        SetupConfigBindings();

        SceneManager.sceneLoaded += OnSceneLoaded;
        ResChangeAction.OnResolutionChange += OnResolutionChanged;

        harmony.PatchAll(typeof(UwPatches));
        harmony.PatchAll(typeof(ResChangeAction));
        Active = true;
        UwPatches.UpdateConfigCache();
        Log.LogInfo("Ultrawide view fix active (adapted from UltrawideFixes by p1xel8ted)");
    }

    private static float Round(float v) => (float)Math.Round(v * RoundingMultiplier) / RoundingMultiplier;

    private static void ValidateAllSettings()
    {
        CameraFieldOfView.Value = Round(CameraFieldOfView.Value);
        VignetteAlpha.Value = Round(VignetteAlpha.Value);
        HudNudge.Value = Round(HudNudge.Value);

        if (CameraFieldOfView.Value is < MinFOV or > MaxFOV) CameraFieldOfView.Value = DefaultFOV;

        // Reduce Hero Light only makes sense with Hero Light on.
        if (!HeroLight.Value && ReduceHeroLight.Value) ReduceHeroLight.Value = false;

        if (EdgeThresholdBuffer.Value is < MinThresholdBuffer or > MaxThresholdBuffer) EdgeThresholdBuffer.Value = 0.2f;

        LogEdgeStatus();
        Log.LogInfo($"Ultrawide settings: FOV={CameraFieldOfView.Value:F1}, Aspect={CurrentAspect:F3}, " +
                    $"EdgeQuality={EdgeQuality.Value}, HUD={HudPosition.Value}% {HudNudge.Value:+0.00;-0.00} ({HudOffsetValue:F2})");
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        InvalidateUICache();
        UwPatches.ResetFovTracking();
    }

    // The HUD offset follows the aspect ratio by itself, so a resolution change only needs a refresh.
    private static void OnResolutionChanged(Vector2 newRes)
    {
        UwPatches.UpdateConfigCache();
        UwPatches.UpdateHudOffset();
    }

    private static T[] GetCachedUIElements<T>() where T : UnityEngine.Object
    {
        var type = typeof(T);
        if (!_uiCacheValid || !CachedUIElements.ContainsKey(type))
            CachedUIElements[type] = Resources.FindObjectsOfTypeAll<T>();
        return (T[])CachedUIElements[type];
    }

    private static void InvalidateUICache()
    {
        CachedUIElements.Clear();
        _uiCacheValid = false;
    }

    private static void LogEdgeStatus()
    {
        Log.LogInfo($"Edge fix: Quality={EdgeQuality.Value}, Threshold={EdgeThreshold:F3}, Aspect={CurrentAspect:F3}, " +
                    $"Scaling={ShouldScaleBlackEdges}, RemoveFeather={ShouldRemoveFeathering}");
    }

    private static ConfigDescription Desc(string text, AcceptableValueBase range, int order) =>
        new(text, range, new ConfigurationManagerAttributes { Order = order });

    private static void SetupConfigs(ConfigFile config)
    {
        ShowMainResolutionOnly = config.Bind(Section, "Show Main Resolution Only", true,
            Desc("Show only your display's native resolution in the game's resolution menu.", null, 100));

        HudPosition = config.Bind(Section, "HUD Position", 100,
            Desc("Health, silk and currency HUD: 0 = vanilla 16:9 spot, 100 = the real screen edge. Follows the aspect ratio by itself.",
                new AcceptableValueRange<int>(0, 100), 99));
        HudNudge = config.Bind(Section, "HUD Nudge", -0.5f,
            Desc("Fine sideways adjustment for the HUD, in HUD units. Negative = left.",
                new AcceptableValueRange<float>(-3f, 3f), 98));

        CameraFieldOfView = config.Bind(Section, "Field of View", DefaultFOV,
            Desc("Extra camera field of view in degrees. Higher shows more of the level.",
                new AcceptableValueRange<float>(MinFOV, MaxFOV), 97));

        HeroLight = config.Bind(Section, "Hero Light", true,
            Desc("The soft light that follows Hornet.", null, 96));
        ReduceHeroLight = config.Bind(Section, "Reduce Hero Light", false,
            Desc("Dim the hero light instead of turning it off. Needs Hero Light on.", null, 95));

        Vignette = config.Bind(Section, "Vignette", true,
            Desc("The vignette that darkens the edges of the screen.", null, 94));
        VignetteAlpha = config.Bind(Section, "Vignette Strength", 1f,
            Desc("How dark the vignette is. 1 = vanilla.", new AcceptableValueRange<float>(0f, 1f), 93));

        EdgeQuality = config.Bind(Section, "Edge Fix Quality", EdgeFixQuality.High,
            Desc("Fixes black bars at the sides of rooms at wide aspects or high FOV.\n" +
                 "Off: vanilla\nAutomatic: fix when needed (edges may be feathered)\nHigh: fix and remove the feathering",
                null, 92));
        EdgeThresholdBuffer = config.Bind(Section, "Edge Detection Sensitivity", 0.2f,
            Desc("Higher = the edge fix kicks in sooner. Lower = only when edges are obvious.",
                new AcceptableValueRange<float>(MinThresholdBuffer, MaxThresholdBuffer), 91));

        SplashScreens = config.Bind(Section, "Splash Screens", true,
            Desc("Show the splash screens before the main menu. Takes effect on the next game start.", null, 90));
        MenuClutter = config.Bind(Section, "Menu Clutter", true,
            Desc("Show the logo and version number on the main menu.", null, 89));
    }

    private static void SetupConfigBindings()
    {
        ShowMainResolutionOnly.SettingChanged += (_, _) =>
        {
            foreach (var setting in GetCachedUIElements<MenuResolutionSetting>())
                setting.RefreshAvailableResolutions();
        };

        CameraFieldOfView.SettingChanged += (_, _) =>
        {
            CameraFieldOfView.Value = Round(CameraFieldOfView.Value);
            LogEdgeStatus();
            UwPatches.UpdateConfigCache();
        };

        HeroLight.SettingChanged += (_, _) =>
        {
            if (!HeroLight.Value && ReduceHeroLight.Value) ReduceHeroLight.Value = false;
            UwPatches.UpdateConfigCache();
        };

        ReduceHeroLight.SettingChanged += (_, _) =>
        {
            if (ReduceHeroLight.Value && !HeroLight.Value) HeroLight.Value = true;
            UwPatches.UpdateConfigCache();
        };

        Vignette.SettingChanged += (_, _) => UwPatches.UpdateConfigCache();

        VignetteAlpha.SettingChanged += (_, _) =>
        {
            VignetteAlpha.Value = Round(VignetteAlpha.Value);
            UwPatches.UpdateConfigCache();
        };

        MenuClutter.SettingChanged += (_, _) => UpdateMenuClutter();

        HudPosition.SettingChanged += (_, _) => { UwPatches.UpdateConfigCache(); UwPatches.UpdateHudOffset(); };
        HudNudge.SettingChanged += (_, _) =>
        {
            HudNudge.Value = Round(HudNudge.Value);
            UwPatches.UpdateConfigCache();
            UwPatches.UpdateHudOffset();
        };

        EdgeQuality.SettingChanged += (_, _) => { LogEdgeStatus(); UwPatches.UpdateConfigCache(); };
        EdgeThresholdBuffer.SettingChanged += (_, _) => { LogEdgeStatus(); UwPatches.UpdateConfigCache(); };
    }

    private static void UpdateMenuClutter()
    {
        foreach (var logo in GetCachedUIElements<LogoLanguage>()) logo.OnEnable();
        foreach (var version in GetCachedUIElements<SetVersionNumber>()) version.Start();
        foreach (var menu in GetCachedUIElements<MenuButtonList>()) menu.SetupActive();
        _uiCacheValid = true;
    }
}
