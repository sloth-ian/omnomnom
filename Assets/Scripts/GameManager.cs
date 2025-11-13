
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Win/Lose Settings")]
    public int candiesNeededToWin = 20;
    public int winSceneIndex = 4;      // Scene 4 = Win Scene
    public int loseSceneIndex = 3;     // Scene 3 = Lose Scene

    // Internal tracking
    private int candiesCollected = 0;
    private bool gameEnded = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // Reset game state
        gameEnded = false;
        candiesCollected = 0;
        Time.timeScale = 1; // Make sure game isn't paused
    }

    // ===== CALLED WHEN PLAYER COLLECTS A CANDY =====
    public void UpdateCandy(int numCandies)
    {
        if (gameEnded) return;

        candiesCollected = numCandies;
        Debug.Log($"Candy collected! Total: {candiesCollected}/{candiesNeededToWin}");

        // Check if player won
        if (candiesCollected >= candiesNeededToWin)
        {
            WinGame();
        }
    }

    // ===== CALLED WHEN HUNTER CATCHES PLAYER =====
    public void LoseGame()
    {
        if (gameEnded) return;

        gameEnded = true;

        LoadLoseScene();
    }

    // ===== CALLED WHEN PLAYER COLLECTS 20 CANDIES =====
    void WinGame()
    {
        if (gameEnded) return;

        gameEnded = true;

        LoadWinScene();
    }

    // ===== SCENE LOADING =====
    void LoadWinScene()
    {
        Time.timeScale = 1; // Ensure game isn't paused
        SceneManager.LoadScene(winSceneIndex);
    }

    void LoadLoseScene()
    {
        Time.timeScale = 1; // Ensure game isn't paused
        SceneManager.LoadScene(loseSceneIndex);
    }

    // ===== PUBLIC GETTERS =====
    public int GetCandiesCollected()
    {
        return candiesCollected;
    }

    public int GetCandiesNeeded()
    {
        return candiesNeededToWin;
    }

    public bool IsGameEnded()
    {
        return gameEnded;
    }
}
