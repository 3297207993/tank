using UnityEngine;
using UnityEngine.UIElements;

//开始菜单：把按钮接到 StartSceneControler，并负责语言选择和展开
public class StartViewManager : MonoBehaviour
{
    Button newRoomButton;
    Button joinRoomButton;
    Button quitButton;
    Button languageButton;
    VisualElement languageOptions;

    void Start()
    {
        var controller = GetComponent<StartSceneControler>();
        var root = GetComponent<UIDocument>().rootVisualElement;
        newRoomButton = root.Q<Button>("newRoom");
        joinRoomButton = root.Q<Button>("joinRoom");
        quitButton = root.Q<Button>("quit");
        languageButton = root.Q<Button>("language");
        languageOptions = root.Q<VisualElement>("languageOptions");
        BuildLanguageOptions();

        newRoomButton.clicked += () => controller.NewRoom();
        joinRoomButton.clicked += () => controller.JoinRoom();
        quitButton.clicked += () => controller.QuitGame();
        languageButton.clicked += ToggleLanguageOptions;

        Localization.LanguageChanged += RefreshTexts;
        RefreshTexts();
    }

    void OnDestroy()
    {
        Localization.LanguageChanged -= RefreshTexts;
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

    void RefreshTexts()
    {
        newRoomButton.text = Localization.Get("menu.newRoom");
        joinRoomButton.text = Localization.Get("menu.joinRoom");
        quitButton.text = Localization.Get("menu.quit");
        languageButton.text = Localization.Format("menu.language", Localization.CurrentLanguageName);

        foreach (var option in languageOptions.Children())
        {
            var selected = option.userData is GameLanguage language && language == Localization.Current;
            option.EnableInClassList("start-language-option--selected", selected);
        }
    }
}
