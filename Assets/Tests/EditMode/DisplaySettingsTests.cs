using System.Collections.Generic;
using NUnit.Framework;

/// <summary>
/// DisplaySettings 的分辨率测试。测试会临时改 PlayerPrefs，结束后恢复原设置。
/// 编辑器里不会真的调用 Screen.SetResolution，只验证状态和保存逻辑。
/// </summary>
public class DisplaySettingsTests
{
    bool savedFullscreen;
    DisplayResolution savedResolution;

    [SetUp]
    public void SaveAndReset()
    {
        savedFullscreen = DisplaySettings.Fullscreen;
        savedResolution = DisplaySettings.Resolution;
        DisplaySettings.ResetToDefaults();
    }

    [TearDown]
    public void Restore()
    {
        DisplaySettings.SetFullscreen(savedFullscreen);
        DisplaySettings.SetResolution(savedResolution);
    }

    [Test]
    public void BuildAvailableList_DedupesSortsAndAddsCurrent()
    {
        var raw = new[]
        {
            new DisplayResolution(1920, 1080),
            new DisplayResolution(1280, 720),
            new DisplayResolution(1920, 1080),
            new DisplayResolution(0, 0),
            new DisplayResolution(1366, 768),
        };

        var list = DisplaySettings.BuildAvailableList(raw, new DisplayResolution(1600, 900));

        CollectionAssert.AreEqual(
            new[]
            {
                new DisplayResolution(1280, 720),
                new DisplayResolution(1366, 768),
                new DisplayResolution(1600, 900),
                new DisplayResolution(1920, 1080),
            },
            list);
    }

    [Test]
    public void BuildAvailableList_EmptySystemList_KeepsCurrent()
    {
        var list = DisplaySettings.BuildAvailableList(
            new DisplayResolution[0],
            new DisplayResolution(1600, 900));

        CollectionAssert.AreEqual(new[] { new DisplayResolution(1600, 900) }, list);
    }

    [Test]
    public void FindClosestIndex_PicksNearestResolution()
    {
        var options = new List<DisplayResolution>
        {
            new DisplayResolution(1280, 720),
            new DisplayResolution(1600, 900),
            new DisplayResolution(1920, 1080),
        };

        Assert.AreEqual(2, DisplaySettings.FindClosestIndex(options, new DisplayResolution(1900, 1000)));
        Assert.AreEqual(0, DisplaySettings.FindClosestIndex(options, new DisplayResolution(1024, 768)));
        Assert.AreEqual(-1, DisplaySettings.FindClosestIndex(new List<DisplayResolution>(), new DisplayResolution(1920, 1080)));
    }

    [Test]
    public void AvailableResolutions_AreSortedUniqueAndContainCurrent()
    {
        var list = new List<DisplayResolution>(DisplaySettings.AvailableResolutions);

        Assert.GreaterOrEqual(list.Count, 1);
        CollectionAssert.Contains(list, DisplaySettings.Resolution);
        CollectionAssert.AllItemsAreUnique(list);

        for (int i = 1; i < list.Count; i++)
        {
            bool ordered = list[i - 1].width < list[i].width
                || (list[i - 1].width == list[i].width && list[i - 1].height < list[i].height);
            Assert.IsTrue(ordered, "分辨率应按宽高从小到大排序");
        }
    }

    [Test]
    public void SetFullscreen_UpdatesState()
    {
        DisplaySettings.SetFullscreen(true);
        Assert.IsTrue(DisplaySettings.Fullscreen);

        DisplaySettings.SetFullscreen(false);
        Assert.IsFalse(DisplaySettings.Fullscreen);
    }

    [Test]
    public void SetResolution_RejectsInvalidOrUnknownValues()
    {
        var before = DisplaySettings.Resolution;

        DisplaySettings.SetResolution(new DisplayResolution(0, 0));
        DisplaySettings.SetResolution(new DisplayResolution(-1, 720));
        DisplaySettings.SetResolution(new DisplayResolution(99999, 99999));

        Assert.AreEqual(before, DisplaySettings.Resolution);
    }

    [Test]
    public void SelectNextAndPreviousResolution_WrapAround()
    {
        var list = new List<DisplayResolution>(DisplaySettings.AvailableResolutions);
        if (list.Count < 2) Assert.Inconclusive("需要至少两个可选分辨率");

        DisplaySettings.SetResolution(list[list.Count - 1]);
        DisplaySettings.SelectNextResolution();
        Assert.AreEqual(list[0], DisplaySettings.Resolution);

        DisplaySettings.SelectPreviousResolution();
        Assert.AreEqual(list[list.Count - 1], DisplaySettings.Resolution);
    }

    [Test]
    public void ResetToDefaults_UsesWindowedAndClosestTo1920x1080()
    {
        DisplaySettings.SetFullscreen(true);
        if (DisplaySettings.AvailableResolutions.Count > 1)
            DisplaySettings.SelectPreviousResolution();

        DisplaySettings.ResetToDefaults();

        Assert.IsFalse(DisplaySettings.Fullscreen);
        var list = new List<DisplayResolution>(DisplaySettings.AvailableResolutions);
        int expected = DisplaySettings.FindClosestIndex(list, new DisplayResolution(1920, 1080));
        Assert.AreEqual(list[expected], DisplaySettings.Resolution);
    }
}
