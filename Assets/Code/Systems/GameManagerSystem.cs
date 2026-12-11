using UnityEngine;

public class GameManagerSystem : MonoBehaviour
{
    public static GameManagerSystem Instance { get; private set; }

    public bool IsGamePaused => isGamePaused;

    [SerializeField] private bool isGamePaused;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        PlayerInputHandler.Instance.OnPausePressed += PauseGame;
        Cursor.lockState = CursorLockMode.Confined;
    }

    public void PauseGame()
    {
        if (UISystem.Instance.CurrentScreen() is not GameplayMenuScreen)
            return;

        Logger.Debug(true, "GameManager", "Pausing the game!");
        isGamePaused = true;
        UISystem.Instance.Open<PauseMenuScreen>();
    }

    public void UnpauseGame()
    {
        isGamePaused = false;
    }
}