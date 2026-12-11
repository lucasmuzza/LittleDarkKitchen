
using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UISystem : MonoBehaviour
{
    public static UISystem Instance { get; private set; }

    private readonly Dictionary<Type, IUIScreen> registeredScreens = new();
    private readonly Stack<IUIScreen> screenStack = new();

    [Header("Screens")]
    [Tooltip("Aceita tanto UIScreen (MonoBehaviour) quanto NetworkUIScreen (NetworkBehaviour).")]
    [SerializeField] private List<MonoBehaviour> screensToRegister;

    [Header("Camera Input")]
    [SerializeField] private CinemachineInputAxisController gameplayCameraInputController;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private bool screenCameraInputLocked;
    private bool presentationCameraInputLocked;
    private bool manualCameraInputLocked;

    private bool cameraInputStateCaptured;
    private bool originalCameraInputEnabled;

    public bool IsScreenAllowedInScene(IUIScreen screen, string sceneName)
    {
        if (screen == null)
        {
            return false;
        }

        return screen.IsAllowedInScene(sceneName);
    }

    public void RegisterScreen(IUIScreen screen)
    {
        if (screen == null)
        {
            return;
        }

        Type screenType = screen.GetType();

        if (registeredScreens.TryGetValue(
            screenType,
            out IUIScreen existing))
        {
            if (existing == screen)
            {
                return;
            }

            Logger.Warning(
                isEnabled: showDebugLogs,
                category: nameof(UISystem),
                message: $"Já existe uma tela registrada do tipo {screenType.Name}. " +
                         $"Substituindo {existing.name} por {screen.name}.",
                context: this
            );
        }

        registeredScreens[screenType] = screen;
    }

    public void UnregisterScreen(IUIScreen screen)
    {
        if (screen == null)
            return;

        Type screenType = screen.GetType();

        if (!registeredScreens.TryGetValue(screenType, out IUIScreen registeredScreen))
            return;

        if (registeredScreen != screen)
            return;

        registeredScreens.Remove(screenType);
    }

    public bool TryGetScreen<T>(out T screen) where T : MonoBehaviour, IUIScreen
    {
        Type screenType = typeof(T);

        if (registeredScreens.TryGetValue(screenType, out IUIScreen registeredScreen))
        {
            if (registeredScreen is T registeredTypedScreen && registeredTypedScreen != null)
            {
                screen = registeredTypedScreen;
                return true;
            }

            registeredScreens.Remove(screenType);
        }

        T foundScreen = FindFirstObjectByType<T>(FindObjectsInactive.Include);

        if (foundScreen != null)
        {
            RegisterScreen(foundScreen);

            screen = foundScreen;
            return true;
        }

        screen = null;
        return false;
    }

    public T GetScreen<T>() where T : MonoBehaviour, IUIScreen
    {
        if (TryGetScreen(out T screen))
        {
            return screen;
        }

        Logger.Warning(
            isEnabled: showDebugLogs,
            category: nameof(UISystem),
            message: $"A tela do tipo {typeof(T).Name} não foi encontrada.",
            context: this
        );

        return null;
    }

    public void Open<T>() where T : MonoBehaviour, IUIScreen
    {
        TryOpen<T>();
    }

    public void Open(IUIScreen screen)
    {
        TryOpen(screen);
    }

    public bool TryOpen<T>() where T : MonoBehaviour, IUIScreen
    {
        if (!TryGetScreen(out T screen))
        {
            return false;
        }

        return TryOpen(screen);
    }


    public bool TryOpen(IUIScreen screen)
    {
        if (screen == null)
        {
            return false;
        }

        string currentSceneName = TransitionSystem.Instance != null
            ? TransitionSystem.Instance.CurrentGameplayScene
            : SceneManager.GetActiveScene().name;

        if (!IsScreenAllowedInScene(screen, currentSceneName))
        {
            Logger.Warning(
                isEnabled: showDebugLogs,
                category: nameof(UISystem),
                message: $"Não foi possível abrir a tela '{screen.name}'. A tela não está disponível na cena '{currentSceneName}'.",
                context: this
            );

            return false;
        }

        if (screenStack.Count > 0 && screenStack.Peek() == screen)
        {
            return true;
        }

        if (screenStack.Count > 0)
        {
            IUIScreen previous = screenStack.Peek();

            if (previous != null)
            {
                if (screen.IsOverlay)
                {
                    previous.SetScreenInteractable(false);
                }
                else
                {
                    previous.Hide();
                }
            }
        }

        screenStack.Push(screen);

        CheckStackAndSwitchInput();
        screen.Show();
        RefreshUIState();

        Logger.Debug(
            isEnabled: showDebugLogs,
            category: nameof(UISystem),
            message: $"Tela aberta: {screen.name}. Cena proprietária: {currentSceneName}.",
            context: this
        );

        return true;
    }


    public void Back()
    {
        if (screenStack.Count == 0)
        {
            CheckStackAndSwitchInput();
            RefreshUIState();

            return;
        }

        IUIScreen current = screenStack.Peek();

        if (IsRootScreen(current))
        {
            Logger.Warning(
                isEnabled: showDebugLogs,
                category: nameof(UISystem),
                message: $"Back ignorado: a tela do topo ('{current.name}') é uma tela raiz.",
                context: this
            );

            return;
        }

        if (current == null)
        {
            screenStack.Pop();

            CheckStackAndSwitchInput();
            RefreshUIState();

            return;
        }

        if (IsRootScreen(current))
        {
            return;
        }

        screenStack.Pop();

        current.Hide();

        if (screenStack.Count > 0)
        {
            IUIScreen previous = screenStack.Peek();

            if (previous != null)
            {
                if (current.IsOverlay)
                {
                    previous.SetScreenInteractable(true);
                }
                else
                {
                    previous.Show();
                }
            }
        }

        CheckStackAndSwitchInput();
        RefreshUIState();

        PrintStack();
    }

    public void Close(IUIScreen screen)
    {
        if (screen == null)
        {
            return;
        }

        if (IsRootScreen(screen))
        {
            Logger.Warning(
                isEnabled: showDebugLogs,
                category: nameof(UISystem),
                message: $"Close ignorado: '{screen.name}' é uma tela raiz.",
                context: this
            );

            return;
        }

        if (!screenStack.Contains(screen))
        {
            screen.Hide();
            return;
        }

        if (screenStack.Peek() == screen)
        {
            Back();
            return;
        }

        Remove(screen);   // not on top: drop it without touching the screens above it
        screen.Hide();

        PrintStack();
    }

    public void Remove(IUIScreen screen)
    {
        if (screen == null ||
            screenStack.Count == 0)
        {
            return;
        }

        if (IsRootScreen(screen))
        {
            return;
        }

        Stack<IUIScreen> temporaryStack = new();

        while (screenStack.Count > 0)
        {
            IUIScreen current = screenStack.Pop();

            if (current != screen)
            {
                temporaryStack.Push(current);
            }
        }

        while (temporaryStack.Count > 0)
        {
            screenStack.Push(temporaryStack.Pop());
        }

        CheckStackAndSwitchInput();
        RefreshUIState();
    }

    public void ClearStack()
    {
        while (screenStack.Count > 0)
        {
            IUIScreen current = screenStack.Peek();

            if (IsRootScreen(current))
            {
                break;
            }

            screenStack.Pop();

            if (current != null)
            {
                current.Hide();
            }
        }

        if (screenStack.Count > 0)
        {
            IUIScreen root = screenStack.Peek();

            if (IsRootScreen(root))
            {
                root.Show();
            }
        }

        CheckStackAndSwitchInput();
        RefreshUIState();

        PrintStack();
    }

    public IUIScreen CurrentScreen()
    {
        return screenStack.Count > 0 ? screenStack.Peek() : null;
    }

    public void FreezeMainCamera()
    {
        manualCameraInputLocked = true;
        RefreshCameraInputLock();
    }

    public void UnfreezeCamera()
    {
        manualCameraInputLocked = false;
        RefreshCameraInputLock();
    }

    public void SetPresentationCameraInputLocked(bool locked)
    {
        presentationCameraInputLocked = locked;
        RefreshCameraInputLock();
    }

    private void RefreshCameraInputLock()
    {
        if (gameplayCameraInputController == null)
        {
            return;
        }

        bool shouldLock =
            screenCameraInputLocked ||
            presentationCameraInputLocked ||
            manualCameraInputLocked;

        if (shouldLock)
        {
            if (!cameraInputStateCaptured)
            {
                originalCameraInputEnabled =
                    gameplayCameraInputController.enabled;

                cameraInputStateCaptured = true;
            }

            gameplayCameraInputController.enabled = false;
            return;
        }

        if (cameraInputStateCaptured)
        {
            gameplayCameraInputController.enabled =
                originalCameraInputEnabled;

            cameraInputStateCaptured = false;
        }
    }

    private void HandleConfirmPressed()
    {
        IUIScreen currentScreen = CurrentScreen();

        if (currentScreen == null ||
            currentScreen is GameplayMenuScreen)
        {
            return;
        }
    }

    private void OnSceneChanged(Scene oldScene, Scene newScene)
    {
        ValidateActiveStackForScene(newScene.name);
        RegisterScreensForScene(newScene.name);
        InitializeRootScreen(newScene.name);
        RefreshUIState();
    }

    private void RegisterScreensForScene(string sceneName)
    {
        if (screensToRegister == null)
        {
            Logger.Error(
                category: nameof(UISystem),
                message: "screensToRegister não foi configurado.",
                context: this
            );

            return;
        }

        for (int i = 0; i < screensToRegister.Count; i++)
        {
            MonoBehaviour candidate = screensToRegister[i];

            if (candidate == null)
            {
                Logger.Warning(
                    isEnabled: showDebugLogs,
                    category: nameof(UISystem),
                    message: $"screensToRegister[{i}] está vazio.",
                    context: this
                );

                continue;
            }

            if (candidate is not IUIScreen screen)
            {
                Logger.Warning(
                    isEnabled: showDebugLogs,
                    category: nameof(UISystem),
                    message: $"'{candidate.name}' em screensToRegister não implementa IUIScreen.",
                    context: this
                );

                continue;
            }

            bool allowed = IsScreenAllowedInScene(
                screen,
                sceneName
            );

            if (allowed)
            {
                RegisterScreen(screen);
            }
        }
    }

    private void ValidateActiveStackForScene(string sceneName)
    {
        if (screenStack.Count == 0)
        {
            return;
        }

        while (screenStack.Count > 0)
        {
            IUIScreen current = screenStack.Peek();

            if (current != null &&
                !IsScreenAllowedInScene(
                    current,
                    sceneName))
            {
                screenStack.Pop();
                current.Hide();
            }
            else
            {
                break;
            }
        }

        RefreshUIState();
    }

    private void InitializeRootScreen(string sceneName)
    {
        if (screenStack.Count > 0)
        {
            return;
        }

        MainMenuScreen mainMenuScreen = GetScreen<MainMenuScreen>();

        if (mainMenuScreen != null &&
            IsScreenAllowedInScene(
                mainMenuScreen,
                sceneName))
        {
            PushRootScreen(mainMenuScreen);
            return;
        }

        GameplayMenuScreen gameplayScreen = GetScreen<GameplayMenuScreen>();

        if (gameplayScreen != null &&
            IsScreenAllowedInScene(
                gameplayScreen,
                sceneName))
        {
            PushRootScreen(gameplayScreen);
        }
    }

    private void PushRootScreen(IUIScreen rootScreen)
    {
        Logger.Debug(
            isEnabled: showDebugLogs,
            category: nameof(UISystem),
            message: $"Inicializando tela raiz: {rootScreen.name}.",
            context: this
        );

        screenStack.Push(rootScreen);

        rootScreen.Show();

        CheckStackAndSwitchInput();
        RefreshUIState();

        PrintStack();
    }

    private bool IsRootScreen(IUIScreen screen)
    {
        if (screen == null)
        {
            return false;
        }

        return screen is GameplayMenuScreen ||
               screen is MainMenuScreen;
    }

    private void RefreshUIState()
    {
        RefreshCursor();
        RefreshCamera();
    }

    private void RefreshCursor()
    {
        IUIScreen currentScreen = CurrentScreen();

        if (currentScreen == null)
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
            return;
        }

        Cursor.lockState = currentScreen.ShowCursor
            ? CursorLockMode.None
            : CursorLockMode.Locked;

        Cursor.visible = currentScreen.ShowCursor;
    }

    private void RefreshCamera()
    {
        IUIScreen currentScreen = CurrentScreen();

        screenCameraInputLocked =
            currentScreen != null &&
            currentScreen.FreezeCamera;

        RefreshCameraInputLock();
    }

    private void CheckStackAndSwitchInput()
    {
        if (PlayerInputHandler.Instance == null)
        {
            return;
        }

        IUIScreen topScreen = CurrentScreen();

        if (topScreen == null ||
            topScreen is GameplayMenuScreen)
        {
            PlayerInputHandler.Instance.SwitchToGameplay();
            return;
        }

        PlayerInputHandler.Instance.SwitchToUI();
    }

    private void HandleReturnPressed()
    {
        IUIScreen currentScreen = CurrentScreen();

        if (currentScreen == null)
        {
            Back();
            return;
        }

        if (!currentScreen.CanBackFromScreen)
        {
            return;
        }

        currentScreen.Return();
    }

    private void PrintStack()
    {
        Logger.Debug(
            isEnabled: showDebugLogs,
            category: nameof(UISystem),
            message: $"STACK COUNT -> {screenStack.Count}.",
            context: this
        );

        foreach (IUIScreen screen in screenStack)
        {
            if (screen == null)
            {
                continue;
            }

            Logger.Debug(
                isEnabled: showDebugLogs,
                category: nameof(UISystem),
                message: $"STACK ITEM -> {screen.name} " +
                         $"(Overlay: {screen.IsOverlay}).",
                context: this
            );
        }
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        if (PlayerInputHandler.Instance != null)
        {
            PlayerInputHandler.Instance.OnReturnPressed += HandleReturnPressed;
            PlayerInputHandler.Instance.OnConfirmPressed += HandleConfirmPressed;
        }
        else
        {
            Logger.Warning(
                isEnabled: showDebugLogs,
                category: nameof(UISystem),
                message: "PlayerInputHandler.Instance está nulo durante o Start.",
                context: this
            );
        }

        SceneManager.activeSceneChanged += OnSceneChanged;

        string currentScene = SceneManager.GetActiveScene().name;

        RegisterScreensForScene(currentScene);
        InitializeRootScreen(currentScene);
        RefreshUIState();
    }

    private void Update()
    {
        string currentScene = SceneManager.GetActiveScene().name;

        if (gameplayCameraInputController != null ||
            currentScene != "Lucas")
        {
            return;
        }

        gameplayCameraInputController =
            FindFirstObjectByType<CinemachineInputAxisController>();
    }

    private void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnSceneChanged;

        if (PlayerInputHandler.Instance != null)
        {
            PlayerInputHandler.Instance.OnReturnPressed -= HandleReturnPressed;
            PlayerInputHandler.Instance.OnConfirmPressed -= HandleConfirmPressed;
        }

        screenCameraInputLocked = false;
        presentationCameraInputLocked = false;
        manualCameraInputLocked = false;

        RefreshCameraInputLock();

        if (Instance == this)
        {
            Instance = null;
        }
    }
}
