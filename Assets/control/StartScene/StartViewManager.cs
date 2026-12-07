using UnityEngine;
using UnityEngine.UIElements;

//开始菜单：把按钮接到 StartSceneControler，并负责中英文切换
public class StartViewManager : MonoBehaviour
{
    Button newRoomButton;
    Button joinRoomButton;
    Button quitButton;
    Button languageButton;

    void Start()
    {
        var controller = GetComponent<StartSceneControler>();
        var root = GetComponent<UIDocument>().rootVisualElement;
        newRoomButton = root.Q<Button>("newRoom");
        joinRoomButton = root.Q<Button>("joinRoom");
        quitButton = root.Q<Button>("quit");
        languageButton = root.Q<Button>("language");

        newRoomButton.clicked += () => controller.NewRoom();
        joinRoomButton.clicked += () => controller.JoinRoom();
        quitButton.clicked += () => controller.QuitGame();
        languageButton.clicked += Localization.ToggleLanguage;

        Localization.LanguageChanged += RefreshTexts;
        RefreshTexts();
    }

    void OnDestroy()
    {
        Localization.LanguageChanged -= RefreshTexts;
    }

    void RefreshTexts()
    {
        newRoomButton.text = Localization.Get("menu.newRoom");
        joinRoomButton.text = Localization.Get("menu.joinRoom");
        quitButton.text = Localization.Get("menu.quit");
        languageButton.text = Localization.Format("menu.language", Localization.CurrentLanguageName);
    }
}
