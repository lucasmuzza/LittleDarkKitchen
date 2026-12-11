using System;
using System.Collections;
using UnityConsole;
using UnityEngine;

[DisallowMultipleComponent]
[ConsoleContainer("transitionSystem")]
public sealed partial class TransitionSystem : MonoBehaviour
{
    private const string LogCategory = nameof(TransitionSystem);

    public static TransitionSystem Instance { get; private set; }

    public string CurrentGameplayScene { get; private set; }
    public bool IsTransitioning => isTransitioning;

    [Header("Transition Settings")]
    [SerializeField] private float fadeDuration = 1.5f;
    [SerializeField] private bool showLoadingScreenOnTransition = true;
    [SerializeField] private float minimumLoadingDuration = 3f;
    [SerializeField] private float sceneEventTimeoutSeconds = 120f;
    [SerializeField] private float setupTimeoutSeconds = 30f;
    [SerializeField] private float networkShutdownTimeoutSeconds = 10f;
    [SerializeField] private string defaultLoadingMessage = "Carregando...";
    [SerializeField] private bool showDebugLogs = true;

    [Header("Persistent Scene")]
    [SerializeField] private string persistentSceneName = "ManagersScene";
    [SerializeField] private bool dontDestroyOnLoad = true;

    private Coroutine activeTransitionCoroutine;
    private bool isTransitioning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (dontDestroyOnLoad)
        {
            DontDestroyOnLoad(gameObject);
        }
    }

    private void Start()
    {

    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SetInitialGameplayScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            return;
        }

        CurrentGameplayScene = sceneName;
    }

    private void StartTransitionCoroutine(IEnumerator routine)
    {
        if (activeTransitionCoroutine != null)
        {
            StopCoroutine(activeTransitionCoroutine);
        }

        activeTransitionCoroutine = StartCoroutine(routine);
    }

    private void LogError(string message) => Logger.Error(category: LogCategory, message: message, context: this);

    private void LogWarning(string message) => Logger.Warning(isEnabled: true, category: LogCategory, message: message, context: this);

    private void LogDebug(string message) => Logger.Debug(isEnabled: showDebugLogs, category: LogCategory, message: message, context: this);
}