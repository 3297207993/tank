using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>界面上可选的分辨率，只关心宽高，刷新率沿用系统默认。</summary>
public readonly struct DisplayResolution : IEquatable<DisplayResolution>
{
    public readonly int width;
    public readonly int height;

    public DisplayResolution(int width, int height)
    {
        this.width = width;
        this.height = height;
    }

    public bool IsValid => width > 0 && height > 0;

    public bool Equals(DisplayResolution other)
    {
        return width == other.width && height == other.height;
    }

    public override bool Equals(object obj)
    {
        return obj is DisplayResolution other && Equals(other);
    }

    public override int GetHashCode()
    {
        return (width * 397) ^ height;
    }

    public override string ToString()
    {
        return width + " × " + height;
    }
}

/// <summary>
/// 显示设置：窗口分辨率 + 窗口/全屏，存 PlayerPrefs。
/// 主菜单的设置面板负责修改；启动时自动读取并应用。
/// 编辑器里不会真的改 Game 视图尺寸，以构建包为准。
/// </summary>
public static class DisplaySettings
{
    const string WidthPrefsKey = "tank.display.width";
    const string HeightPrefsKey = "tank.display.height";
    const string FullscreenPrefsKey = "tank.display.fullscreen";

    public const bool DefaultFullscreen = false;
    const int DefaultWidth = 1920;
    const int DefaultHeight = 1080;

    static bool initialized;
    static bool fullscreen;
    static DisplayResolution resolution;
    static readonly List<DisplayResolution> availableResolutions = new List<DisplayResolution>();

    /// <summary>是否全屏。</summary>
    public static bool Fullscreen
    {
        get
        {
            EnsureInitialized();
            return fullscreen;
        }
    }

    /// <summary>当前选择的分辨率。</summary>
    public static DisplayResolution Resolution
    {
        get
        {
            EnsureInitialized();
            return resolution;
        }
    }

    /// <summary>可选的分辨率：去重、从小到大排好，并保证包含当前窗口分辨率。</summary>
    public static IReadOnlyList<DisplayResolution> AvailableResolutions
    {
        get
        {
            EnsureInitialized();
            return availableResolutions;
        }
    }

    /// <summary>切换到指定分辨率并立即应用，不在可选列表里的值会被忽略。</summary>
    public static void SetResolution(DisplayResolution value)
    {
        EnsureInitialized();
        if (!value.IsValid || !availableResolutions.Contains(value)) return;
        if (resolution.Equals(value)) return;

        resolution = value;
        Save();
        Apply();
    }

    public static void SelectNextResolution()
    {
        StepResolution(1);
    }

    public static void SelectPreviousResolution()
    {
        StepResolution(-1);
    }

    /// <summary>切换窗口 / 全屏并立即应用。</summary>
    public static void SetFullscreen(bool value)
    {
        EnsureInitialized();
        if (fullscreen == value) return;

        fullscreen = value;
        Save();
        Apply();
    }

    /// <summary>恢复默认：窗口模式 + 最接近 1920×1080 的可选分辨率。</summary>
    public static void ResetToDefaults()
    {
        EnsureInitialized();
        fullscreen = DefaultFullscreen;

        var target = new DisplayResolution(DefaultWidth, DefaultHeight);
        resolution = availableResolutions.Count > 0
            ? availableResolutions[FindClosestIndex(availableResolutions, target)]
            : target;

        Save();
        Apply();
    }

    /// <summary>
    /// 按当前设置调整窗口：窗口模式为可调整大小的窗口，全屏用独占全屏并切到所选分辨率。
    /// </summary>
    public static void Apply()
    {
        EnsureInitialized();
        // 编辑器里 Screen.SetResolution 改不了 Game 视图，只在构建包里生效
        if (Application.isEditor) return;

        var mode = fullscreen ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.Windowed;
        Screen.SetResolution(resolution.width, resolution.height, mode);
    }

    /// <summary>
    /// 把系统分辨率列表去重并按宽高从小到大排序，再确保包含当前窗口分辨率。
    /// 纯函数，便于单元测试。
    /// </summary>
    public static List<DisplayResolution> BuildAvailableList(
        IEnumerable<DisplayResolution> systemResolutions,
        DisplayResolution current)
    {
        var list = new List<DisplayResolution>();
        if (systemResolutions != null)
        {
            foreach (var item in systemResolutions)
            {
                if (!item.IsValid || list.Contains(item)) continue;
                list.Add(item);
            }
        }

        if (current.IsValid && !list.Contains(current)) list.Add(current);
        list.Sort(CompareByWidthThenHeight);
        return list;
    }

    /// <summary>在候选列表里找和 target 最接近的分辨率（宽高差之和最小），空列表返回 -1。</summary>
    public static int FindClosestIndex(IReadOnlyList<DisplayResolution> options, DisplayResolution target)
    {
        if (options == null || options.Count == 0) return -1;

        int bestIndex = 0;
        long bestScore = long.MaxValue;
        for (int i = 0; i < options.Count; i++)
        {
            long score = Math.Abs((long)options[i].width - target.width)
                         + Math.Abs((long)options[i].height - target.height);
            if (score >= bestScore) continue;
            bestScore = score;
            bestIndex = i;
        }
        return bestIndex;
    }

    static int CompareByWidthThenHeight(DisplayResolution a, DisplayResolution b)
    {
        int result = a.width.CompareTo(b.width);
        return result != 0 ? result : a.height.CompareTo(b.height);
    }

    static void StepResolution(int step)
    {
        EnsureInitialized();
        if (availableResolutions.Count <= 1) return;

        int index = availableResolutions.IndexOf(resolution);
        if (index < 0) index = FindClosestIndex(availableResolutions, resolution);
        index = (index + step + availableResolutions.Count) % availableResolutions.Count;
        SetResolution(availableResolutions[index]);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplyOnStartup()
    {
        // 关闭域重载时静态字段会跨 Play 保留，这里重新读一次存档
        initialized = false;
        EnsureInitialized();
        Apply();
    }

    static void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        var current = GetCurrentWindowResolution();
        availableResolutions.Clear();
        availableResolutions.AddRange(BuildAvailableList(ReadSystemResolutions(), current));

        fullscreen = PlayerPrefs.GetInt(FullscreenPrefsKey, DefaultFullscreen ? 1 : 0) != 0;

        int savedWidth = PlayerPrefs.GetInt(WidthPrefsKey, 0);
        int savedHeight = PlayerPrefs.GetInt(HeightPrefsKey, 0);
        if (savedWidth > 0 && savedHeight > 0)
        {
            var saved = new DisplayResolution(savedWidth, savedHeight);
            if (availableResolutions.Contains(saved) || availableResolutions.Count == 0)
                resolution = saved;
            else
                // 换了显示器后存档里的分辨率可能不在列表里，选最接近的
                resolution = availableResolutions[FindClosestIndex(availableResolutions, saved)];
        }
        else
        {
            // 第一次启动：以当前窗口大小为准（由 Player Settings 的默认分辨率决定）
            resolution = current.IsValid ? current : new DisplayResolution(DefaultWidth, DefaultHeight);
            if (availableResolutions.Count > 0 && !availableResolutions.Contains(resolution))
                resolution = availableResolutions[FindClosestIndex(availableResolutions, resolution)];
        }
    }

    static DisplayResolution GetCurrentWindowResolution()
    {
        return Screen.width > 0 && Screen.height > 0
            ? new DisplayResolution(Screen.width, Screen.height)
            : default;
    }

    static List<DisplayResolution> ReadSystemResolutions()
    {
        var list = new List<DisplayResolution>();
        foreach (var item in Screen.resolutions)
            list.Add(new DisplayResolution(item.width, item.height));
        return list;
    }

    static void Save()
    {
        PlayerPrefs.SetInt(WidthPrefsKey, resolution.width);
        PlayerPrefs.SetInt(HeightPrefsKey, resolution.height);
        PlayerPrefs.SetInt(FullscreenPrefsKey, fullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }
}
