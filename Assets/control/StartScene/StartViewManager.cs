using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

//开始菜单：把按钮接到 StartSceneControler，并负责语言选择和设置面板
public class StartViewManager : MonoBehaviour
{
    //操作项在设置面板里显示的名字，新增操作时在这里补一条
    static readonly Dictionary<GameAction, string> ActionTextKeys = new Dictionary<GameAction, string>
    {
        { GameAction.Forward, "settings.action.forward" },
        { GameAction.Backward, "settings.action.backward" },
        { GameAction.TurnLeft, "settings.action.turnLeft" },
        { GameAction.TurnRight, "settings.action.turnRight" },
        { GameAction.TurretLeft, "settings.action.turretLeft" },
        { GameAction.TurretRight, "settings.action.turretRight" },
        { GameAction.Fire, "settings.action.fire" },
    };

    //等待改绑时逐帧检查的按键列表，Esc 留给取消，不参与改绑
    static readonly KeyCode[] BindableKeys = BuildBindableKeys();

    Button newRoomButton;
    Button joinRoomButton;
    Button quitButton;
    Button languageButton;
    VisualElement languageOptions;

    Button settingsButton;
    VisualElement settingsOverlay;
    Button closeSettingsButton;
    Button resetSettingsButton;
    Label settingsTitle;
    Label settingsSubtitle;
    Label controlsTitle;
    Label settingsHint;
    VisualElement bindingRows;
    readonly Dictionary<GameAction, Label> bindingLabels = new Dictionary<GameAction, Label>();
    readonly Dictionary<GameAction, Button> bindingButtons = new Dictionary<GameAction, Button>();

    Label audioTitle;
    Label volumeLabel;
    Slider volumeSlider;
    Label volumeValue;
    Label displayTitle;
    Label resolutionLabel;
    Label resolutionValue;
    Button resolutionPrevButton;
    Button resolutionNextButton;
    Label displayModeLabel;
    Button fullscreenToggleButton;

    GameAction? capturingAction;
    int captureStartFrame;

    void Start()
    {
        var controller = GetComponent<StartSceneControler>();
        var root = GetComponent<UIDocument>().rootVisualElement;
        newRoomButton = root.Q<Button>("newRoom");
        joinRoomButton = root.Q<Button>("joinRoom");
        quitButton = root.Q<Button>("quit");
        languageButton = root.Q<Button>("language");
        languageOptions = root.Q<VisualElement>("languageOptions");
        settingsButton = root.Q<Button>("settings");
        settingsOverlay = root.Q<VisualElement>("settingsOverlay");
        closeSettingsButton = root.Q<Button>("closeSettings");
        resetSettingsButton = root.Q<Button>("resetSettings");
        settingsTitle = root.Q<Label>("settingsTitle");
        settingsSubtitle = root.Q<Label>("settingsSubtitle");
        controlsTitle = root.Q<Label>("controlsTitle");
        settingsHint = root.Q<Label>("settingsHint");
        bindingRows = root.Q<VisualElement>("bindingRows");
        audioTitle = root.Q<Label>("audioTitle");
        volumeLabel = root.Q<Label>("volumeLabel");
        volumeSlider = root.Q<Slider>("volumeSlider");
        volumeValue = root.Q<Label>("volumeValue");
        displayTitle = root.Q<Label>("displayTitle");
        resolutionLabel = root.Q<Label>("resolutionLabel");
        resolutionValue = root.Q<Label>("resolutionValue");
        resolutionPrevButton = root.Q<Button>("resolutionPrev");
        resolutionNextButton = root.Q<Button>("resolutionNext");
        displayModeLabel = root.Q<Label>("displayModeLabel");
        fullscreenToggleButton = root.Q<Button>("fullscreenToggle");

        //设置面板里的按钮和滑块不参与键盘焦点，避免改绑按键时被空格/方向键误触
        closeSettingsButton.focusable = false;
        resetSettingsButton.focusable = false;
        resolutionPrevButton.focusable = false;
        resolutionNextButton.focusable = false;
        fullscreenToggleButton.focusable = false;

        volumeSlider.lowValue = SoundSettings.MinVolumePercent;
        volumeSlider.highValue = SoundSettings.MaxVolumePercent;
        volumeSlider.SetValueWithoutNotify(SoundSettings.VolumePercent);
        volumeSlider.RegisterValueChangedCallback(OnVolumeSliderChanged);

        BuildLanguageOptions();
        BuildBindingRows();

        newRoomButton.clicked += () => controller.NewRoom();
        joinRoomButton.clicked += () => controller.JoinRoom();
        quitButton.clicked += () => controller.QuitGame();
        languageButton.clicked += ToggleLanguageOptions;
        settingsButton.clicked += OpenSettings;
        closeSettingsButton.clicked += CloseSettings;
        resetSettingsButton.clicked += ResetSettings;
        resolutionPrevButton.clicked += () =>
        {
            DisplaySettings.SelectPreviousResolution();
            RefreshDisplayRows();
        };
        resolutionNextButton.clicked += () =>
        {
            DisplaySettings.SelectNextResolution();
            RefreshDisplayRows();
        };
        fullscreenToggleButton.clicked += () =>
        {
            DisplaySettings.SetFullscreen(!DisplaySettings.Fullscreen);
            RefreshDisplayRows();
        };
        //点遮罩空白处也能退出设置
        settingsOverlay.RegisterCallback<ClickEvent>(evt =>
        {
            if (evt.target == settingsOverlay) CloseSettings();
        });

        Localization.LanguageChanged += RefreshTexts;
        RefreshTexts();
    }

    void OnDestroy()
    {
        Localization.LanguageChanged -= RefreshTexts;
    }

    void Update()
    {
        if (!settingsOverlay.ClassListContains("is-open")) return;

        if (capturingAction.HasValue)
        {
            //点击改绑按钮的那一帧不要立刻把鼠标左键绑上去
            if (Time.frameCount <= captureStartFrame) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                StopCapture();
                return;
            }

            foreach (var key in BindableKeys)
            {
                if (!Input.GetKeyDown(key)) continue;
                InputBindings.SetKey(capturingAction.Value, key);
                StopCapture();
                return;
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape)) CloseSettings();
    }

    //按当前支持的语言生成子选项，后续加语种不用改界面
    void BuildLanguageOptions()
    {
        languageOptions.Clear();
        foreach (var language in Localization.SupportedLanguages)
        {
            var option = new Button { text = Localization.GetNativeLanguageName(language) };
            option.AddToClassList("start-link");
            option.AddToClassList("start-link--language-option");
            option.userData = language;
            option.clicked += () => SelectLanguage(language);
            languageOptions.Add(option);
        }
    }

    //按操作项生成“名称 + 当前按键”的行，后续加操作只改 InputBindings
    void BuildBindingRows()
    {
        bindingRows.Clear();
        bindingLabels.Clear();
        bindingButtons.Clear();

        foreach (var action in InputBindings.Actions)
        {
            var row = new VisualElement();
            row.AddToClassList("settings-row");

            var label = new Label();
            label.AddToClassList("settings-row-label");
            row.Add(label);

            var button = new Button();
            button.AddToClassList("settings-key-btn");
            //不让按钮获得焦点，避免改绑时空格/回车又触发一次按钮点击
            button.focusable = false;
            var capturedAction = action;
            button.clicked += () => BeginCapture(capturedAction);
            row.Add(button);

            bindingRows.Add(row);
            bindingLabels[action] = label;
            bindingButtons[action] = button;
        }
    }

    void SelectLanguage(GameLanguage language)
    {
        Localization.SetLanguage(language);
        SetOptionsOpen(false);
    }

    void ToggleLanguageOptions()
    {
        SetOptionsOpen(!languageOptions.ClassListContains("is-open"));
    }

    void SetOptionsOpen(bool open)
    {
        languageOptions.EnableInClassList("is-open", open);
        languageButton.EnableInClassList("start-link--expanded", open);
    }

    void OpenSettings()
    {
        SetOptionsOpen(false);
        StopCapture();
        SetMenuFocusable(false);
        settingsOverlay.AddToClassList("is-open");
        settingsOverlay.Focus();
    }

    void CloseSettings()
    {
        StopCapture();
        settingsOverlay.RemoveFromClassList("is-open");
        SetMenuFocusable(true);
        settingsButton.Focus();
    }

    //设置打开时把焦点锁在面板上，防止方向键把焦点移回被遮住的菜单
    void SetMenuFocusable(bool focusable)
    {
        newRoomButton.focusable = focusable;
        joinRoomButton.focusable = focusable;
        quitButton.focusable = focusable;
        languageButton.focusable = focusable;
        settingsButton.focusable = focusable;
    }

    void ResetSettings()
    {
        StopCapture();
        InputBindings.ResetToDefaults();
        SoundSettings.ResetToDefaults();
        DisplaySettings.ResetToDefaults();
        RefreshBindingRows();
        RefreshVolumeRow();
        RefreshDisplayRows();
    }

    void OnVolumeSliderChanged(ChangeEvent<float> evt)
    {
        SoundSettings.SetVolumePercent(Mathf.RoundToInt(evt.newValue));
        RefreshVolumeRow();
    }

    void BeginCapture(GameAction action)
    {
        StopCapture();
        capturingAction = action;
        captureStartFrame = Time.frameCount;
        RefreshBindingRows();
    }

    void StopCapture()
    {
        if (!capturingAction.HasValue) return;
        capturingAction = null;
        RefreshBindingRows();
    }

    void RefreshTexts()
    {
        newRoomButton.text = Localization.Get("menu.newRoom");
        joinRoomButton.text = Localization.Get("menu.joinRoom");
        quitButton.text = Localization.Get("menu.quit");
        languageButton.text = Localization.Format("menu.language", Localization.CurrentLanguageName);
        settingsButton.text = Localization.Get("menu.settings");

        settingsTitle.text = Localization.Get("settings.title");
        settingsSubtitle.text = Localization.Get("settings.subtitle");
        controlsTitle.text = Localization.Get("settings.controls");
        resetSettingsButton.text = Localization.Get("settings.reset");
        closeSettingsButton.text = Localization.Get("settings.back");
        audioTitle.text = Localization.Get("settings.audio");
        volumeLabel.text = Localization.Get("settings.volume");
        displayTitle.text = Localization.Get("settings.display");
        resolutionLabel.text = Localization.Get("settings.resolution");
        displayModeLabel.text = Localization.Get("settings.displayMode");

        foreach (var pair in bindingLabels)
        {
            pair.Value.text = ActionTextKeys.TryGetValue(pair.Key, out var textKey)
                ? Localization.Get(textKey)
                : pair.Key.ToString();
        }

        RefreshBindingRows();
        RefreshVolumeRow();
        RefreshDisplayRows();

        foreach (var option in languageOptions.Children())
        {
            var selected = option.userData is GameLanguage language && language == Localization.Current;
            option.EnableInClassList("start-language-option--selected", selected);
        }
    }

    void RefreshBindingRows()
    {
        foreach (var pair in bindingButtons)
        {
            var capturing = capturingAction.HasValue && capturingAction.Value == pair.Key;
            pair.Value.text = capturing
                ? Localization.Get("settings.pressKey")
                : GetKeyLabel(InputBindings.GetKey(pair.Key));
            pair.Value.EnableInClassList("is-capturing", capturing);
        }

        settingsHint.text = Localization.Get(capturingAction.HasValue
            ? "settings.capturingHint"
            : "settings.hint");
    }

    void RefreshVolumeRow()
    {
        int percent = SoundSettings.VolumePercent;
        if (!Mathf.Approximately(volumeSlider.value, percent))
            volumeSlider.SetValueWithoutNotify(percent);
        volumeValue.text = percent + "%";
    }

    void RefreshDisplayRows()
    {
        resolutionValue.text = DisplaySettings.Resolution.ToString();
        fullscreenToggleButton.text = Localization.Get(DisplaySettings.Fullscreen
            ? "settings.fullscreen"
            : "settings.windowed");

        //只有一种分辨率时左右箭头没有意义，置灰
        bool canSwitch = DisplaySettings.AvailableResolutions.Count > 1;
        resolutionPrevButton.SetEnabled(canSwitch);
        resolutionNextButton.SetEnabled(canSwitch);
    }

    //把 KeyCode 转成界面上的短名字，常见按键比 ToString 更直观
    static string GetKeyLabel(KeyCode key)
    {
        switch (key)
        {
            case KeyCode.Space: return Localization.Get("key.space");
            case KeyCode.Comma: return ",";
            case KeyCode.Period: return ".";
            case KeyCode.Slash: return "/";
            case KeyCode.Backslash: return "\\";
            case KeyCode.Semicolon: return ";";
            case KeyCode.Quote: return "'";
            case KeyCode.LeftBracket: return "[";
            case KeyCode.RightBracket: return "]";
            case KeyCode.Minus: return "-";
            case KeyCode.Equals: return "=";
            case KeyCode.BackQuote: return "`";
            case KeyCode.UpArrow: return "↑";
            case KeyCode.DownArrow: return "↓";
            case KeyCode.LeftArrow: return "←";
            case KeyCode.RightArrow: return "→";
            case KeyCode.Return: return "Enter";
            case KeyCode.KeypadEnter: return "Num Enter";
            case KeyCode.Mouse0: return Localization.Get("key.mouseLeft");
            case KeyCode.Mouse1: return Localization.Get("key.mouseRight");
            case KeyCode.Mouse2: return Localization.Get("key.mouseMiddle");
        }

        var name = key.ToString();
        if (name.StartsWith("Alpha")) return name.Substring("Alpha".Length);
        if (name.StartsWith("Keypad")) return "Num " + name.Substring("Keypad".Length);
        return name;
    }

    static KeyCode[] BuildBindableKeys()
    {
        var allKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));
        var result = new List<KeyCode>(allKeys.Length);
        foreach (var key in allKeys)
        {
            if (InputBindings.IsBindable(key)) result.Add(key);
        }
        return result.ToArray();
    }
}
