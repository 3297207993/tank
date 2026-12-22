using UnityEngine;

/// <summary>
/// 声音设置：主音量百分比（0~100），存 PlayerPrefs。
/// 主菜单的设置面板负责修改；改动后立即写入 AudioListener.volume，启动时自动读取并应用。
/// </summary>
public static class SoundSettings
{
    const string VolumePrefsKey = "tank.sound.volume";

    public const int MinVolumePercent = 0;
    public const int MaxVolumePercent = 100;
    public const int DefaultVolumePercent = 100;

    static bool initialized;
    static int volumePercent;

    /// <summary>主音量百分比（0~100），设置面板显示这个值。</summary>
    public static int VolumePercent
    {
        get
        {
            EnsureInitialized();
            return volumePercent;
        }
    }

    /// <summary>主音量（0~1），等价于 AudioListener.volume。</summary>
    public static float Volume => VolumePercent / 100f;

    /// <summary>修改主音量：自动夹到 0~100，保存并立即生效。</summary>
    public static void SetVolumePercent(int percent)
    {
        EnsureInitialized();
        percent = Mathf.Clamp(percent, MinVolumePercent, MaxVolumePercent);
        if (volumePercent == percent)
        {
            Apply();
            return;
        }

        volumePercent = percent;
        PlayerPrefs.SetInt(VolumePrefsKey, volumePercent);
        PlayerPrefs.Save();
        Apply();
    }

    public static void ResetToDefaults()
    {
        SetVolumePercent(DefaultVolumePercent);
    }

    /// <summary>把当前音量写入 AudioListener，影响游戏里所有声音。</summary>
    public static void Apply()
    {
        AudioListener.volume = Volume;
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
        volumePercent = Mathf.Clamp(
            PlayerPrefs.GetInt(VolumePrefsKey, DefaultVolumePercent),
            MinVolumePercent,
            MaxVolumePercent);
    }
}
