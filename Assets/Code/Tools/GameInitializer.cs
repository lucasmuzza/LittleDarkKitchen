using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameInitializer : MonoBehaviour
{
    [Header("Cena Inicial")]
    [Tooltip("Cena inicial carregada de forma aditiva quando o jogo inicia pela cena de sistemas.")]
    [SerializeField] private string firstSceneName = "MainMenu";

    [Header("Nome da Cena de Sistemas")]
    [SerializeField] private string persistentSceneName = "ManagersScene";


    [SerializeField] private bool showDebugLogs = true;
    private bool isLoadingFirstScene;
    private bool hasSyncedTransitionSystem;

    private void Awake()
    {
        string hostSceneName = gameObject.scene.name;

        // Caso 1: Iniciou pela cena de persistência (padrão de build ou Play direto nela).
        if (hostSceneName == persistentSceneName)
        {
            if (!string.IsNullOrEmpty(firstSceneName) && !IsSceneLoaded(firstSceneName))
            {
                isLoadingFirstScene = true;
                SceneManager.sceneLoaded += HandleFirstSceneLoaded;
                SceneManager.LoadScene(firstSceneName, LoadSceneMode.Additive);
                Debug.Log($"[GameInitializer]: Carregando cena inicial aditivamente: {firstSceneName}");
            }
        }

        // Caso 2: Iniciou por uma cena de gameplay/teste.
        else
        {
            if (TransitionSystem.Instance == null && !IsSceneLoaded(persistentSceneName))
            {
                Logger.Debug(showDebugLogs, "GameInitializer", $"Iniciado por '{hostSceneName}'. Carregando '{persistentSceneName}' aditivamente...");
                SceneManager.LoadScene(persistentSceneName, LoadSceneMode.Additive);
            }
        }
    }

    private void Start()
    {
        TrySyncTransitionSystem();
    }

    private void Update()
    {
        if (!hasSyncedTransitionSystem && TransitionSystem.Instance != null)
        {
            TrySyncTransitionSystem();
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleFirstSceneLoaded;
    }

    private void HandleFirstSceneLoaded(Scene loadedScene, LoadSceneMode mode)
    {
        if (loadedScene.name != firstSceneName)
        {
            return;
        }

        SceneManager.sceneLoaded -= HandleFirstSceneLoaded;
        isLoadingFirstScene = false;
        SceneManager.SetActiveScene(loadedScene);
        TrySyncTransitionSystem();
    }

    private void TrySyncTransitionSystem()
    {
        if (TransitionSystem.Instance == null)
        {
            return;
        }

        string hostSceneName = gameObject.scene.name;

        if (hostSceneName == persistentSceneName)
        {
            if (!string.IsNullOrEmpty(firstSceneName))
            {
                TransitionSystem.Instance.SetInitialGameplayScene(firstSceneName);
                hasSyncedTransitionSystem = true;
            }
        }
        else if (string.IsNullOrEmpty(TransitionSystem.Instance.CurrentGameplayScene))
        {
            TransitionSystem.Instance.SetInitialGameplayScene(hostSceneName);
            hasSyncedTransitionSystem = true;
        }
    }

    private static bool IsSceneLoaded(string sceneName)
    {
        int sceneCount = SceneManager.sceneCount;
        for (int i = 0; i < sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.isLoaded && scene.name == sceneName)
            {
                return true;
            }
        }

        return false;
    }
}