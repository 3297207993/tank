using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// InputBindings 的按键映射测试。测试会临时改 PlayerPrefs，结束后恢复原绑定。
/// </summary>
public class InputBindingsTests
{
    readonly Dictionary<GameAction, KeyCode> saved = new Dictionary<GameAction, KeyCode>();

    [SetUp]
    public void SaveAndReset()
    {
        saved.Clear();
        foreach (var action in InputBindings.Actions)
            saved[action] = InputBindings.GetKey(action);
        InputBindings.ResetToDefaults();
    }

    [TearDown]
    public void Restore()
    {
        InputBindings.ResetToDefaults();
        foreach (var action in InputBindings.Actions)
            InputBindings.SetKey(action, saved[action]);
    }

    [Test]
    public void Defaults_MatchOriginalControls()
    {
        Assert.AreEqual(KeyCode.W, InputBindings.GetKey(GameAction.Forward));
        Assert.AreEqual(KeyCode.S, InputBindings.GetKey(GameAction.Backward));
        Assert.AreEqual(KeyCode.A, InputBindings.GetKey(GameAction.TurnLeft));
        Assert.AreEqual(KeyCode.D, InputBindings.GetKey(GameAction.TurnRight));
        Assert.AreEqual(KeyCode.Comma, InputBindings.GetKey(GameAction.TurretLeft));
        Assert.AreEqual(KeyCode.Period, InputBindings.GetKey(GameAction.TurretRight));
        Assert.AreEqual(KeyCode.Space, InputBindings.GetKey(GameAction.Fire));
    }

    [Test]
    public void SetKey_ChangesOnlyTargetAction()
    {
        InputBindings.SetKey(GameAction.TurnLeft, KeyCode.Q);

        Assert.AreEqual(KeyCode.Q, InputBindings.GetKey(GameAction.TurnLeft));
        Assert.AreEqual(KeyCode.D, InputBindings.GetKey(GameAction.TurnRight));
        Assert.AreEqual(KeyCode.W, InputBindings.GetKey(GameAction.Forward));
    }

    [Test]
    public void SetKey_WhenKeyIsTaken_SwapsBothActions()
    {
        InputBindings.SetKey(GameAction.Forward, KeyCode.S);

        Assert.AreEqual(KeyCode.S, InputBindings.GetKey(GameAction.Forward));
        Assert.AreEqual(KeyCode.W, InputBindings.GetKey(GameAction.Backward));
    }

    [Test]
    public void SetKey_RejectsEscapeAndNone()
    {
        InputBindings.SetKey(GameAction.Fire, KeyCode.Escape);
        Assert.AreEqual(KeyCode.Space, InputBindings.GetKey(GameAction.Fire));

        InputBindings.SetKey(GameAction.Fire, KeyCode.None);
        Assert.AreEqual(KeyCode.Space, InputBindings.GetKey(GameAction.Fire));
    }

    [Test]
    public void ResetToDefaults_RestoresAllActions()
    {
        InputBindings.SetKey(GameAction.Forward, KeyCode.I);
        InputBindings.SetKey(GameAction.Fire, KeyCode.F);

        InputBindings.ResetToDefaults();

        foreach (var action in InputBindings.Actions)
            Assert.AreEqual(InputBindings.GetDefaultKey(action), InputBindings.GetKey(action));
    }
}
