using UnityEngine.UIElements;

/// <summary>把 UXML 里指定名字的文本元素设为当前语言的译文。</summary>
public static class LocalizationUiExtensions
{
    public static void SetLocalizedText(this VisualElement root, string elementName, string key)
    {
        if (root == null) return;
        var element = root.Q<TextElement>(elementName);
        if (element != null) element.text = Localization.Get(key);
    }
}
