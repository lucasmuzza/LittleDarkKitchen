using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class AutoLocalizer : MonoBehaviour
{
    [SerializeField]
    private UIDocument document;

    [SerializeField]
    private string tableName;

    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    private void Start()
    {
        RefreshLocalization();
    }

    private void OnLocaleChanged(Locale locale)
    {
        RefreshLocalization();
    }

    public void RefreshLocalization()
    {
        if (document == null)
            return;

        VisualElement root = document.rootVisualElement;

        root.Query<TextElement>()
            .Where(element =>
                !string.IsNullOrEmpty(element.dataSourcePath.ToString()))
            .ForEach(LocalizeElement);
    }

    private void LocalizeElement(TextElement element)
    {
        string key = element.dataSourcePath.ToString();

        string localizedText =
            LocalizationSettings.StringDatabase
                .GetLocalizedString(tableName, key);

        if (string.IsNullOrEmpty(localizedText))
        {
            Debug.LogWarning(
                $"Missing translation: {key} in {tableName}");

            localizedText =
                $"[{key}]";
        }

        element.text = localizedText;
    }
}