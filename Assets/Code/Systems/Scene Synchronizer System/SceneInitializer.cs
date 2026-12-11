using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SceneInitializer : MonoBehaviour
{
    [Header("Scene Managers")]
    [SerializeField] private List<MonoBehaviour> sceneManagers = new List<MonoBehaviour>();

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private readonly List<ISceneManager> initializedManagers = new List<ISceneManager>();

    private SceneContext context;
    private bool isInitialized;

    public bool IsInitialized => isInitialized;

    public void Initialize(SceneLifecycleSystem lifecycle)
    {
        if (isInitialized)
        {
            return;
        }

        context = new SceneContext(gameObject.scene, lifecycle);

        initializedManagers.Clear();

        for (int i = 0; i < sceneManagers.Count; i++)
        {
            MonoBehaviour behaviour = sceneManagers[i];

            if (behaviour == null)
            {
                Logger.Warning(
                    isEnabled: showDebugLogs,
                    category: nameof(SceneInitializer),
                    message: $"Manager na posição {i} está nulo na cena '{context.SceneName}'.",
                    context: this
                );

                continue;
            }

            if (behaviour is not ISceneManager sceneManager)
            {
                Logger.Warning(
                    isEnabled: showDebugLogs,
                    category: nameof(SceneInitializer),
                    message: $"{behaviour.GetType().Name} não implementa ISceneManager.",
                    context: behaviour
                );

                continue;
            }

            try
            {
                sceneManager.OnSceneInitialize(context);
                initializedManagers.Add(sceneManager);

                Logger.Debug(
                    isEnabled: showDebugLogs,
                    category: nameof(SceneInitializer),
                    message: $"Manager inicializado: {behaviour.GetType().Name}.",
                    context: behaviour
                );
            }
            catch (Exception exception)
            {
                Logger.Error(
                    category: nameof(SceneInitializer),
                    message: $"Erro inicializando {behaviour.GetType().Name}: {exception}",
                    context: behaviour
                );
            }
        }

        isInitialized = true;
    }

    public void Shutdown()
    {
        if (!isInitialized)
        {
            return;
        }

        for (int i = initializedManagers.Count - 1; i >= 0; i--)
        {
            ISceneManager sceneManager = initializedManagers[i];

            if (sceneManager == null)
            {
                continue;
            }

            try
            {
                sceneManager.OnSceneShutdown();
            }
            catch (Exception exception)
            {
                Logger.Error(
                    category: nameof(SceneInitializer),
                    message: $"Erro encerrando {sceneManager.GetType().Name}: {exception}",
                    context: this
                );
            }
        }

        initializedManagers.Clear();
        isInitialized = false;
        context = null;
    }
}