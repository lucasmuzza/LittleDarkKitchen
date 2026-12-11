using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-10000)]
[DisallowMultipleComponent]
public sealed class SceneLifecycleSystem : MonoBehaviour
{
    public static SceneLifecycleSystem Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private string persistentSceneName = "ManagersScene";
    [SerializeField] private bool showDebugLogs = true;

    private readonly Dictionary<int, SceneInitializer> initializedScenes =
        new Dictionary<int, SceneInitializer>();

    private bool isShuttingDown;

    public event Action<Scene> OnSceneInitialized;
    public event Action<Scene> OnSceneShutdown;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (transform.parent == null)
        {
            DontDestroyOnLoad(gameObject);
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        SceneManager.sceneUnloaded += HandleSceneUnloaded;
    }

    private void Start()
    {
        InitializeAlreadyLoadedScenes();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneUnloaded -= HandleSceneUnloaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // =========================================================
    // SCENE REGISTRATION
    // =========================================================

    private void InitializeAlreadyLoadedScenes()
    {
        int sceneCount = SceneManager.sceneCount;

        for (int i = 0; i < sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);

            if (!scene.IsValid() || !scene.isLoaded)
            {
                continue;
            }

            InitializeScene(scene);
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        InitializeScene(scene);
    }

    public bool InitializeScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Logger.Warning(
                isEnabled: showDebugLogs,
                category: nameof(SceneLifecycleSystem),
                message: "Tentativa de inicializar uma cena inválida ou não carregada.",
                context: this
            );

            return false;
        }

        if (initializedScenes.ContainsKey(scene.handle))
        {
            return true;
        }

        SceneInitializer initializer = FindSceneInitializer(scene);

        if (initializer == null)
        {
            Logger.Error(
                category: nameof(SceneLifecycleSystem),
                message: $"A cena '{scene.name}' não possui um SceneInitializer configurado.",
                context: this
            );

            return false;
        }

        try
        {
            initializer.Initialize(this);

            if (!initializer.IsInitialized)
            {
                Logger.Error(
                    category: nameof(SceneLifecycleSystem),
                    message: $"O SceneInitializer da cena '{scene.name}' não conseguiu inicializar.",
                    context: initializer
                );

                SafeShutdownInitializer(initializer, scene);

                return false;
            }

            initializedScenes.Add(scene.handle, initializer);

            Logger.Debug(
                isEnabled: showDebugLogs,
                category: nameof(SceneLifecycleSystem),
                message: $"Cena inicializada: {scene.name}.",
                context: this
            );

            OnSceneInitialized?.Invoke(scene);

            return true;
        }
        catch (Exception exception)
        {
            Logger.Error(
                category: nameof(SceneLifecycleSystem),
                message: $"Erro ao inicializar a cena '{scene.name}': {exception}",
                context: this
            );

            // Roll back partial initialization so that managers which already
            // registered themselves (e.g. LobbyManager.Instance) don't leak.
            SafeShutdownInitializer(initializer, scene);

            return false;
        }
    }

    private void SafeShutdownInitializer(SceneInitializer initializer, Scene scene)
    {
        if (initializer == null)
        {
            return;
        }

        try
        {
            initializer.Shutdown();
        }
        catch (Exception exception)
        {
            Logger.Warning(
                isEnabled: showDebugLogs,
                category: nameof(SceneLifecycleSystem),
                message: $"Erro ao encerrar a inicialização parcial da cena '{scene.name}': {exception}",
                context: this
            );
        }
    }

    private SceneInitializer FindSceneInitializer(Scene scene)
    {
        GameObject[] rootObjects = scene.GetRootGameObjects();

        for (int i = 0; i < rootObjects.Length; i++)
        {
            SceneInitializer initializer =
                rootObjects[i].GetComponentInChildren<SceneInitializer>(true);

            if (initializer != null)
            {
                return initializer;
            }
        }

        return null;
    }

    // =========================================================
    // SCENE SHUTDOWN
    // =========================================================

    public bool PrepareSceneForUnload(Scene scene)
    {
        if (!scene.IsValid())
        {
            return false;
        }

        if (IsPersistentScene(scene))
        {
            Logger.Warning(
                isEnabled: showDebugLogs,
                category: nameof(SceneLifecycleSystem),
                message: $"A cena persistente '{scene.name}' não pode ser descarregada pelo ciclo normal.",
                context: this
            );

            return false;
        }

        return ShutdownScene(scene);
    }

    public bool ShutdownScene(Scene scene)
    {
        if (!scene.IsValid())
        {
            return false;
        }

        if (!initializedScenes.TryGetValue(
            scene.handle,
            out SceneInitializer initializer))
        {
            return true;
        }

        // Remove primeiro para impedir chamadas duplicadas.
        initializedScenes.Remove(scene.handle);

        if (initializer != null)
        {
            initializer.Shutdown();
        }

        Logger.Debug(
            isEnabled: showDebugLogs,
            category: nameof(SceneLifecycleSystem),
            message: $"Cena encerrada: {scene.name}.",
            context: this
        );

        OnSceneShutdown?.Invoke(scene);

        return true;
    }

    private void HandleSceneUnloaded(Scene scene)
    {
        // Fallback para descarregamentos externos ao TransitionSystem.
        // O caminho recomendado continua sendo PrepareSceneForUnload()
        // antes de iniciar o descarregamento.
        if (initializedScenes.ContainsKey(scene.handle))
        {
            Logger.Warning(
                isEnabled: showDebugLogs,
                category: nameof(SceneLifecycleSystem),
                message: $"A cena '{scene.name}' foi descarregada sem preparação explícita.",
                context: this
            );

            ShutdownScene(scene);
        }
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private bool IsPersistentScene(Scene scene)
    {
        return !string.IsNullOrWhiteSpace(persistentSceneName) &&
               string.Equals(
                   scene.name,
                   persistentSceneName,
                   StringComparison.Ordinal
               );
    }

    public bool IsSceneInitialized(Scene scene)
    {
        return scene.IsValid() &&
               initializedScenes.ContainsKey(scene.handle);
    }

    public bool IsSceneInitialized(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            return false;
        }

        Scene scene = SceneManager.GetSceneByName(sceneName);

        return scene.IsValid() && IsSceneInitialized(scene);
    }
}
