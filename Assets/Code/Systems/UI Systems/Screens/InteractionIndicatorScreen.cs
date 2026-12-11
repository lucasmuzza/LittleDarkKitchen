using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Unity.Properties;

public class InteractionIndicatorScreen : UIScreen
{
    [Header("Banco de Ícones")]
    [SerializeField] private InputIconsDatabase inputIcons;

    [Header("Configurações de Posicionamento")]
    [SerializeField] private float horizontalOffset = 40f;
    [SerializeField] private float verticalOffset = 50f;
    [SerializeField] private float minScreenY = 0.08f;
    [SerializeField] private float maxScreenY = 0.92f;

    [Header("Configurações do Prompt")]
    [SerializeField] private string interactLocalizationKey = "interaction.default.interact";
    [SerializeField] private bool showActionLabel = false;

    private VisualElement indicatorContainer;
    private IInteractable targetInteractable;
    private Transform targetTransform;
    private Camera mainCamera;

    public void SetupIndicator(IInteractable interactable)
    {
        targetInteractable = interactable;

        if (!IsInteractableAvailable(interactable))
        {
            targetTransform = null;
            HideIndicator();
            return;
        }

        // targetTransform = interactable.GetInteractionTransform();

        if (targetTransform == null)
        {
            Logger.Warning(
                isEnabled: showDebugLogs,
                category: nameof(InteractionIndicatorScreen),
                message: "O objeto interativo não possui um Transform válido.",
                context: this
            );

            HideIndicator();
            return;
        }

        BuildPrompt();
    }

    public void HideWorldIndicator()
    {
        targetInteractable = null;
        targetTransform = null;

        HideIndicator();
    }

    private bool IsInteractableAvailable(IInteractable interactable)
    {
        if (ReferenceEquals(interactable, null))
        {
            return false;
        }

        if (interactable is UnityEngine.Object unityObject &&
            unityObject == null)
        {
            return false;
        }

        return true;
    }

    private void BuildPrompt()
    {
        if (indicatorContainer == null)
        {
            return;
        }

        indicatorContainer.Clear();

        VisualElement row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;

        row.style.paddingLeft = 8;
        row.style.paddingRight = showActionLabel ? 12 : 8;
        row.style.paddingTop = 6;
        row.style.paddingBottom = 6;

        SetBorderRadius(
            element: row,
            value: 6
        );

        row.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);

        if (inputIcons != null &&
            PlayerInputHandler.Instance != null)
        {
            InputDeviceType device =
                PlayerInputHandler.Instance.CurrentDeviceType;

            VisualElement actionIcon = CreateIconElement();

            Sprite actionSprite = inputIcons.GetIcon(
                InputActionType.Interact,
                device
            );

            if (actionSprite != null)
            {
                actionIcon.style.backgroundImage =
                    new StyleBackground(actionSprite);
            }

            row.Add(actionIcon);
        }

        if (showActionLabel &&
            !string.IsNullOrWhiteSpace(interactLocalizationKey))
        {
            Label label = new Label();
            label.style.color = Color.white;
            label.style.fontSize = 16;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.marginLeft = 6;
            label.style.marginRight = 4;
            label.dataSourcePath = new PropertyPath(interactLocalizationKey);

            row.Add(label);
        }

        indicatorContainer.Add(row);

        if (showActionLabel &&
            TryGetComponent<AutoLocalizer>(out AutoLocalizer localizer))
        {
            localizer.RefreshLocalization();
        }

        indicatorContainer.style.visibility = Visibility.Visible;
        indicatorContainer.style.display = DisplayStyle.Flex;
    }

    private VisualElement CreateIconElement()
    {
        VisualElement icon = new VisualElement();

        icon.style.width = 24;
        icon.style.height = 24;

        icon.style.backgroundRepeat =
            new BackgroundRepeat(
                Repeat.NoRepeat,
                Repeat.NoRepeat
            );

        icon.style.backgroundSize =
            new BackgroundSize(
                BackgroundSizeType.Contain
            );

        return icon;
    }

    private void HideIndicator()
    {
        if (indicatorContainer == null)
        {
            return;
        }

        indicatorContainer.style.display = DisplayStyle.None;
        indicatorContainer.style.visibility = Visibility.Visible;
        indicatorContainer.Clear();
    }

    private void SetBorderRadius(
        VisualElement element,
        int value)
    {
        element.style.borderTopLeftRadius = value;
        element.style.borderTopRightRadius = value;
        element.style.borderBottomLeftRadius = value;
        element.style.borderBottomRightRadius = value;
    }

    protected override void Awake()
    {
        base.Awake();

        indicatorContainer =
            rootVisualElement.Q<VisualElement>("indicatorContainer");

        if (indicatorContainer == null)
        {
            Logger.Error(
                category: nameof(InteractionIndicatorScreen),
                message: "O UXML não contém o elemento 'indicatorContainer'.",
                context: this
            );

            return;
        }

        visualizationRoot = indicatorContainer;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    protected override void Start()
    {
        base.Start();

        if (indicatorContainer != null)
        {
            indicatorContainer.style.display = DisplayStyle.None;
        }

        FindCorrectCamera();
    }

    private void LateUpdate()
    {
        if (targetTransform == null ||
            indicatorContainer == null ||
            indicatorContainer.style.display == DisplayStyle.None)
        {
            return;
        }

        if (mainCamera == null)
        {
            FindCorrectCamera();

            if (mainCamera == null)
            {
                return;
            }
        }

        Vector3 viewportPosition =
            mainCamera.WorldToViewportPoint(targetTransform.position);

        if (viewportPosition.z < 0f)
        {
            indicatorContainer.style.visibility = Visibility.Hidden;
            return;
        }

        indicatorContainer.style.visibility = Visibility.Visible;

        if (rootVisualElement.panel == null)
        {
            return;
        }

        float screenX = viewportPosition.x * Screen.width;
        float screenY = viewportPosition.y * Screen.height;

        screenX += horizontalOffset;
        screenY += verticalOffset;

        float minY = Screen.height * minScreenY;
        float maxY = Screen.height * maxScreenY;

        screenY = Mathf.Clamp(
            screenY,
            minY,
            maxY
        );

        Vector2 panelPosition =
            RuntimePanelUtils.ScreenToPanel(
                rootVisualElement.panel,
                new Vector2(
                    screenX,
                    Screen.height - screenY
                )
            );

        float width = indicatorContainer.resolvedStyle.width;

        if (!float.IsNaN(width) && width > 0f)
        {
            panelPosition.x -= width * 0.5f;
        }

        indicatorContainer.style.left = panelPosition.x;
        indicatorContainer.style.top = panelPosition.y;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void FindCorrectCamera()
    {
        mainCamera = Camera.main ?? FindFirstObjectByType<Camera>();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        FindCorrectCamera();
    }
}