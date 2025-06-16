using UnityEngine;
using UnityEngine.SceneManagement;
using ArmySystem;
using System.Linq;

public class GameStateManager : MonoBehaviour
{
    public static GameStateManager Instance { get; private set; }

    [Header("End Game UI Panels")]
    public GameObject victoryPanel;
    public GameObject defeatPanel;

    [Header("UI Elements to Hide on Game End")]
    public GameObject[] uiElementsToHide; // Assign UI elements that should be hidden when game ends

    [System.NonSerialized]
    public bool gameEnded = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // Hide end game panels initially
        if (victoryPanel) victoryPanel.SetActive(false);
        if (defeatPanel) defeatPanel.SetActive(false);

        // Start checking for game end conditions
        InvokeRepeating(nameof(CheckGameEndConditions), 5f, 5f); // Check every 5 seconds
    }

    void CheckGameEndConditions()
    {
        if (gameEnded) return;

        // Check defeat condition first (player army completely dead)
        if (CheckDefeatCondition())
        {
            TriggerDefeat();
            return;
        }

        // Check victory condition (all enemy armies defeated)
        if (CheckVictoryCondition())
        {
            TriggerVictory();
            return;
        }
    }

    private bool CheckDefeatCondition()
    {
        Army playerArmy = ArmyManager.Instance?.GetPlayerArmy();
        if (playerArmy == null) return false;

        // Check if all troops are dead (not wounded, not fled, but actually dead)
        var allTroops = playerArmy.units.SelectMany(u => u.troops);
        var aliveTroops = allTroops.Where(t => t.status == TroopStatus.Active);

        return !aliveTroops.Any(); // No alive troops = defeat
    }

    private bool CheckVictoryCondition()
    {
        // Check if all enemy armies are defeated
        if (EnemyArmyManager.Instance == null) return false;

        return EnemyArmyManager.Instance.GetActiveEnemyArmyCount() == 0;
    }

    public void TriggerVictory()
    {
        if (gameEnded) return;
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.Pause();
        }
        gameEnded = true;
        Debug.Log("Victory achieved! All enemy armies defeated!");

        // Pause the game
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.Pause();
        }

        // Hide other UI elements
        HideGameUI();

        // Show victory panel
        if (victoryPanel)
        {
            victoryPanel.SetActive(true);
        }
    }

    public void TriggerDefeat()
    {
        if (gameEnded) return;
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.Pause();
        }
        gameEnded = true;
        Debug.Log("Defeat! All player troops are dead!");

        // Pause the game
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.Pause();
        }

        // Hide other UI elements
        HideGameUI();

        // Show defeat panel
        if (defeatPanel)
        {
            defeatPanel.SetActive(true);
        }
    }

    private void HideGameUI()
    {
        // Hide specified UI elements
        foreach (GameObject uiElement in uiElementsToHide)
        {
            if (uiElement != null)
            {
                uiElement.SetActive(false);
            }
        }
    }

    // UI Button Methods
    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Game is quitting");
    }

    // Public method to manually check victory (call this when an enemy army is defeated)
    public void OnEnemyArmyDefeated()
    {
        if (!gameEnded)
        {
            CheckGameEndConditions();
        }
    }
    public void ReturnToMainMenuFromGame()
    {
        // Destroy all persistent managers
        if (GameTimeManager.Instance != null) Destroy(GameTimeManager.Instance.gameObject);
        if (ArmyManager.Instance != null) Destroy(ArmyManager.Instance.gameObject);
        if (BattleManager.Instance != null) Destroy(BattleManager.Instance.gameObject);
        if (EnemyArmyManager.Instance != null) Destroy(EnemyArmyManager.Instance.gameObject);

        // Destroy self last
        Destroy(gameObject);

        SceneManager.LoadScene(0);
    }
}