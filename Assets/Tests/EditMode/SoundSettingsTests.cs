using NUnit.Framework;
using UnityEngine;

/// <summary>
/// SoundSettings 的音量测试。测试会临时改 PlayerPrefs 和 AudioListener.volume，结束后恢复。
/// </summary>
public class SoundSettingsTests
{
    float savedListenerVolume;

    [SetUp]
    public void SaveAndReset()
    {
        savedListenerVolume = AudioListener.volume;
        SoundSettings.ResetToDefaults();
    }

    [TearDown]
    public void Restore()
    {
        SoundSettings.ResetToDefaults();
        AudioListener.volume = savedListenerVolume;
    }

    [Test]
    public void Defaults_AreFullVolume()
    {
        Assert.AreEqual(100, SoundSettings.VolumePercent);
        Assert.AreEqual(1f, SoundSettings.Volume, 0.0001f);
    }

    [Test]
    public void SetVolumePercent_UpdatesVolumeAndListener()
    {
        SoundSettings.SetVolumePercent(40);

        Assert.AreEqual(40, SoundSettings.VolumePercent);
        Assert.AreEqual(0.4f, SoundSettings.Volume, 0.0001f);
        Assert.AreEqual(0.4f, AudioListener.volume, 0.0001f);
    }

    [Test]
    public void SetVolumePercent_ClampsToRange()
    {
        SoundSettings.SetVolumePercent(150);
        Assert.AreEqual(SoundSettings.MaxVolumePercent, SoundSettings.VolumePercent);
        Assert.AreEqual(1f, AudioListener.volume, 0.0001f);

        SoundSettings.SetVolumePercent(-20);
        Assert.AreEqual(SoundSettings.MinVolumePercent, SoundSettings.VolumePercent);
        Assert.AreEqual(0f, AudioListener.volume, 0.0001f);
    }

    [Test]
    public void ResetToDefaults_RestoresFullVolume()
    {
        SoundSettings.SetVolumePercent(25);

        SoundSettings.ResetToDefaults();

        Assert.AreEqual(SoundSettings.DefaultVolumePercent, SoundSettings.VolumePercent);
        Assert.AreEqual(1f, AudioListener.volume, 0.0001f);
    }
}
