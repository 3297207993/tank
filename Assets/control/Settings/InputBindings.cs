using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>玩家的操作项。新增操作时在枚举末尾追加，并补上默认键。</summary>
public enum GameAction
{
    Forward,
    Backward,
    TurnLeft,
    TurnRight,
    TurretLeft,
    TurretRight,
    Fire,
}

/// <summary>
/// 按键绑定：每个操作对应一个可修改的按键，绑定结果存 PlayerPrefs。
/// 主菜单的设置面板负责改绑；游戏内通过 IsHeld / WasPressedThisFrame 读取。
/// </summary>
public static class InputBindings
{
    const string PrefsKeyPrefix = "tank.input.";

    static readonly GameAction[] AllActions =
    {
        GameAction.Forward,
        GameAction.Backward,
        GameAction.TurnLeft,
        GameAction.TurnRight,
        GameAction.TurretLeft,
        GameAction.TurretRight,
        GameAction.Fire,
    };

    static readonly Dictionary<GameAction, KeyCode> DefaultKeys = new Dictionary<GameAction, KeyCode>
    {
        { GameAction.Forward, KeyCode.W },
        { GameAction.Backward, KeyCode.S },
        { GameAction.TurnLeft, KeyCode.A },
        { GameAction.TurnRight, KeyCode.D },
        { GameAction.TurretLeft, KeyCode.Comma },
        { GameAction.TurretRight, KeyCode.Period },
        { GameAction.Fire, KeyCode.Space },
    };

    static readonly Dictionary<GameAction, KeyCode> keys = new Dictionary<GameAction, KeyCode>();
    static bool initialized;

    /// <summary>设置面板按这个顺序生成按键行。</summary>
    public static IReadOnlyList<GameAction> Actions => AllActions;

    /// <summary>Esc 留给关闭界面，None 表示未绑定，都不能拿来当操作键。</summary>
    public static bool IsBindable(KeyCode key)
    {
        return key != KeyCode.None && key != KeyCode.Escape;
    }

    public static KeyCode GetDefaultKey(GameAction action)
    {
        return DefaultKeys[action];
    }

    public static KeyCode GetKey(GameAction action)
    {
        EnsureInitialized();
        return keys[action];
    }

    /// <summary>
    /// 改绑一个操作。新键已被其他操作占用时，两者互换，保证一个按键只触发一个操作。
    /// </summary>
    public static void SetKey(GameAction action, KeyCode key)
    {
        if (!IsBindable(key)) return;
        EnsureInitialized();

        var previousKey = keys[action];
        if (previousKey == key) return;

        foreach (var other in AllActions)
        {
            if (other == action || keys[other] != key) continue;
            keys[other] = previousKey;
            Save(other);
            break;
        }

        keys[action] = key;
        Save(action);
    }

    public static void ResetToDefaults()
    {
        EnsureInitialized();
        foreach (var action in AllActions)
        {
            keys[action] = DefaultKeys[action];
            Save(action);
        }
    }

    public static bool IsHeld(GameAction action)
    {
        return Input.GetKey(GetKey(action));
    }

    public static bool WasPressedThisFrame(GameAction action)
    {
        return Input.GetKeyDown(GetKey(action));
    }

    static void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        foreach (var action in AllActions)
        {
            var saved = PlayerPrefs.GetString(PrefsKeyPrefix + action, string.Empty);
            keys[action] = Enum.TryParse(saved, out KeyCode key) && IsBindable(key)
                ? key
                : DefaultKeys[action];
        }
    }

    static void Save(GameAction action)
    {
        PlayerPrefs.SetString(PrefsKeyPrefix + action, keys[action].ToString());
        PlayerPrefs.Save();
    }
}
