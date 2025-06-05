using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using ArmySystem;

public class SupplyManagementUI : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject supplyManagementPanel;
    public GameObject armyStatusPanel;

    [Header("Supply Control")]
    public Button wellSuppliedButton;
    public Button normalSupplyButton;
    public Button lowSupplyButton;
    public Button starvingButton;
    public TextMeshProUGUI currentSupplyLevelText;
    public TextMeshProUGUI supplyChangeStatusText;

    [Header("Army Status Display")]
    public TextMeshProUGUI armyOverviewText;
    public TextMeshProUGUI foodStatusText;
    public TextMeshProUGUI fatigueStatusText;
    public TextMeshProUGUI movementStateText; // Moved here from status panel

    [Header("Food Management")]
    public Button addFoodButton;
    public TMP_InputField addFoodInput;
    public TextMeshProUGUI dailyFoodConsumptionText;

    [Header("Controls")]
    public KeyCode toggleSupplyPanelKey = KeyCode.S;
    public KeyCode toggleStatusPanelKey = KeyCode.T;

    private Army playerArmy;

    void Start()
    {
        SetupUI();
        SetupButtons();

        // Hide panels initially
        if (supplyManagementPanel) supplyManagementPanel.SetActive(false);
        if (armyStatusPanel) armyStatusPanel.SetActive(false);

        // Update display regularly
        InvokeRepeating(nameof(UpdateAllDisplays), 1f, 2f);
    }

    void SetupUI()
    {
        // Validate all UI components
        if (supplyManagementPanel == null)
            Debug.LogWarning("Supply Management Panel not assigned!");

        if (armyStatusPanel == null)
            Debug.LogWarning("Army Status Panel not assigned!");
    }

    void SetupButtons()
    {
        // Supply level buttons
        if (wellSuppliedButton)
            wellSuppliedButton.onClick.AddListener(() => ChangeSupplyLevel(SupplyLevel.WellSupplied));

        if (normalSupplyButton)
            normalSupplyButton.onClick.AddListener(() => ChangeSupplyLevel(SupplyLevel.Normal));

        if (lowSupplyButton)
            lowSupplyButton.onClick.AddListener(() => ChangeSupplyLevel(SupplyLevel.Low));

        if (starvingButton)
            starvingButton.onClick.AddListener(() => ChangeSupplyLevel(SupplyLevel.Starving));

        // Food management
        if (addFoodButton)
            addFoodButton.onClick.AddListener(AddFood);
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleSupplyPanelKey))
        {
            ToggleSupplyPanel();
        }

        if (Input.GetKeyDown(toggleStatusPanelKey))
        {
            ToggleStatusPanel();
        }

        // Get player army reference if we don't have it
        if (playerArmy == null && ArmyManager.Instance != null)
        {
            playerArmy = ArmyManager.Instance.GetPlayerArmy();
        }
    }

    public void ToggleSupplyPanel()
    {
        if (supplyManagementPanel)
        {
            bool isActive = supplyManagementPanel.activeSelf;
            supplyManagementPanel.SetActive(!isActive);

            if (!isActive)
            {
                UpdateSupplyDisplay();
            }
        }
    }

    public void ToggleStatusPanel()
    {
        if (armyStatusPanel)
        {
            bool isActive = armyStatusPanel.activeSelf;
            armyStatusPanel.SetActive(!isActive);

            if (!isActive)
            {
                UpdateStatusDisplay();
            }
        }
    }

    void ChangeSupplyLevel(SupplyLevel newLevel)
    {
        if (playerArmy == null)
        {
            Debug.LogWarning("No player army found!");
            return;
        }

        bool success = playerArmy.TryChangeSupplyLevel(newLevel);

        if (success)
        {
            Debug.Log($"Supply level change initiated to {newLevel}");
            UpdateSupplyDisplay();
        }
        else
        {
            Debug.Log("Supply level change failed - check if another change is in progress");
        }
    }

    void AddFood()
    {
        if (playerArmy == null || addFoodInput == null)
        {
            Debug.LogWarning("Cannot add food - missing army or input field!");
            return;
        }

        if (float.TryParse(addFoodInput.text, out float amount))
        {
            playerArmy.AddFood(amount);
            addFoodInput.text = "";
            UpdateFoodDisplay();
            Debug.Log($"Added {amount} food to army");
        }
        else
        {
            Debug.LogWarning("Invalid food amount entered!");
        }
    }

    void UpdateAllDisplays()
    {
        if (playerArmy == null) return;

        if (supplyManagementPanel && supplyManagementPanel.activeSelf)
        {
            UpdateSupplyDisplay();
        }

        if (armyStatusPanel && armyStatusPanel.activeSelf)
        {
            UpdateStatusDisplay();
        }
    }

    void UpdateSupplyDisplay()
    {
        if (playerArmy == null) return;

        // Current supply level
        if (currentSupplyLevelText)
        {
            currentSupplyLevelText.text = $"Current: {playerArmy.currentSupplyLevel}";
        }

        // Supply change status
        if (supplyChangeStatusText)
        {
            if (playerArmy.isSupplyChangeInProgress)
            {
                supplyChangeStatusText.text = $"Changing to {playerArmy.pendingSupplyLevel} in {playerArmy.daysUntilSupplyChange} days";
                supplyChangeStatusText.color = Color.yellow;
            }
            else
            {
                supplyChangeStatusText.text = "No changes pending";
                supplyChangeStatusText.color = Color.white;
            }
        }

        // Update button interactability
        UpdateSupplyButtons();

        // Update food display
        UpdateFoodDisplay();
    }

    void UpdateSupplyButtons()
    {
        if (playerArmy == null) return;

        bool canChange = !playerArmy.isSupplyChangeInProgress;

        if (wellSuppliedButton)
        {
            wellSuppliedButton.interactable = canChange && playerArmy.currentSupplyLevel != SupplyLevel.WellSupplied;
            wellSuppliedButton.GetComponent<Image>().color = playerArmy.currentSupplyLevel == SupplyLevel.WellSupplied ? Color.green : Color.white;
        }

        if (normalSupplyButton)
        {
            normalSupplyButton.interactable = canChange && playerArmy.currentSupplyLevel != SupplyLevel.Normal;
            normalSupplyButton.GetComponent<Image>().color = playerArmy.currentSupplyLevel == SupplyLevel.Normal ? Color.green : Color.white;
        }

        if (lowSupplyButton)
        {
            lowSupplyButton.interactable = canChange && playerArmy.currentSupplyLevel != SupplyLevel.Low;
            lowSupplyButton.GetComponent<Image>().color = playerArmy.currentSupplyLevel == SupplyLevel.Low ? Color.yellow : Color.white;
        }

        if (starvingButton)
        {
            starvingButton.interactable = canChange && playerArmy.currentSupplyLevel != SupplyLevel.Starving;
            starvingButton.GetComponent<Image>().color = playerArmy.currentSupplyLevel == SupplyLevel.Starving ? Color.red : Color.white;
        }
    }

    void UpdateFoodDisplay()
    {
        if (playerArmy == null) return;

        if (foodStatusText)
        {
            float dailyConsumption = CalculateDailyFoodConsumption();
            int daysOfFood = dailyConsumption > 0 ? Mathf.FloorToInt(playerArmy.totalFood / dailyConsumption) : 999;

            string foodText = $"Food: {playerArmy.totalFood:F1} units\n";
            foodText += $"Daily Consumption: {dailyConsumption:F1} units\n";
            foodText += $"Days of Food: {(daysOfFood > 30 ? "30+" : daysOfFood.ToString())}";

            if (daysOfFood < 3)
                foodStatusText.color = Color.red;
            else if (daysOfFood < 7)
                foodStatusText.color = Color.yellow;
            else
                foodStatusText.color = Color.white;

            foodStatusText.text = foodText;
        }

        if (dailyFoodConsumptionText)
        {
            float consumption = CalculateDailyFoodConsumption();
            dailyFoodConsumptionText.text = $"Daily Food Need: {consumption:F1} units";
        }
    }

    float CalculateDailyFoodConsumption()
    {
        if (playerArmy == null) return 0f;

        float totalConsumption = 0f;
        float supplyMultiplier = playerArmy.GetSupplyMultiplier();

        var allTroops = playerArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);

        foreach (var troop in allTroops)
        {
            totalConsumption += troop.GetBaseFoodRequirement() * supplyMultiplier;
        }

        return totalConsumption;
    }

    void UpdateStatusDisplay()
    {
        if (playerArmy == null) return;

        UpdateArmyOverview();
        UpdateFatigueDisplay();
        UpdateMovementDisplay(); // Movement display stays here as read-only
    }

    void UpdateArmyOverview()
    {
        if (armyOverviewText == null || playerArmy == null) return;

        var allTroops = playerArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);

        if (allTroops.Any())
        {
            float avgHealth = allTroops.Average(t => t.health);
            float avgMorale = allTroops.Average(t => t.morale);
            float avgHunger = allTroops.Average(t => t.hunger);
            int woundedCount = allTroops.Count(t => t.isWounded);

            string overview = $"<b>{playerArmy.armyName}</b>\n\n";
            overview += $"Total Troops: {playerArmy.GetTotalTroopCount()}\n";
            overview += $"Horses: {playerArmy.horsesInUse}/{playerArmy.totalHorses}\n\n";
            overview += $"<b>Army Condition:</b>\n";
            overview += $"Avg Health: {avgHealth:F0}/100\n";
            overview += $"Avg Morale: {avgMorale:F0}/100\n";
            overview += $"Avg Hunger: {avgHunger:F0}/100\n";
            overview += $"Wounded: {woundedCount}\n\n";
            overview += $"Combat Modifier: {playerArmy.GetCombatEffectivenessModifier():P0}";

            armyOverviewText.text = overview;
        }
    }

    void UpdateFatigueDisplay()
    {
        if (fatigueStatusText == null || playerArmy == null) return;

        var allTroops = playerArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);

        if (allTroops.Any())
        {
            float avgFatigue = allTroops.Average(t => t.fatigue);
            int highFatigueCount = allTroops.Count(t => t.fatigue > 70f);

            string fatigueText = $"<b>Fatigue Status:</b>\n";
            fatigueText += $"Average: {avgFatigue:F1}/100\n";
            fatigueText += $"Heavily Fatigued: {highFatigueCount}\n";

            if (avgFatigue > 70f)
            {
                fatigueText += "<color=red>⚠ Army Exhausted!</color>";
                fatigueStatusText.color = Color.red;
            }
            else if (avgFatigue > 40f)
            {
                fatigueText += "<color=orange>⚠ Army Getting Tired</color>";
                fatigueStatusText.color = Color.yellow;
            }
            else
            {
                fatigueText += "<color=green>✓ Army Well Rested</color>";
                fatigueStatusText.color = Color.white;
            }

            fatigueStatusText.text = fatigueText;
        }
    }

    void UpdateMovementDisplay()
    {
        if (movementStateText == null || playerArmy == null) return;

        string movementText = $"<b>Movement:</b> {playerArmy.movementState}\n";
        movementText += $"Speed: {playerArmy.GetAverageMovementSpeed():F2}";

        movementStateText.text = movementText;

        // Color coding for movement state
        if (playerArmy.movementState == MovementState.Marching)
        {
            movementStateText.color = Color.yellow;
        }
        else
        {
            movementStateText.color = Color.green;
        }
    }

    // Debug/Testing methods
    [ContextMenu("Test Supply Change to Well Supplied")]
    public void TestWellSupplied()
    {
        ChangeSupplyLevel(SupplyLevel.WellSupplied);
    }

    [ContextMenu("Test Supply Change to Starving")]
    public void TestStarving()
    {
        ChangeSupplyLevel(SupplyLevel.Starving);
    }

    [ContextMenu("Add 500 Food")]
    public void Add500Food()
    {
        if (playerArmy != null)
        {
            playerArmy.AddFood(500f);
            UpdateFoodDisplay();
        }
    }

    [ContextMenu("Simulate 1 Day")]
    public void Simulate1Day()
    {
        if (playerArmy != null && GameTimeManager.Instance != null)
        {
            playerArmy.OnTimeUpdate(GameTimeManager.Instance.CurrentGameTime.AddDays(1));
            UpdateAllDisplays();
        }
    }

    [ContextMenu("Test March for 4 Hours")]
    public void TestMarching()
    {
        if (playerArmy != null && GameTimeManager.Instance != null)
        {
            playerArmy.SetMovementState(MovementState.Marching);

            for (int i = 1; i <= 4; i++)
            {
                playerArmy.OnTimeUpdate(GameTimeManager.Instance.CurrentGameTime.AddHours(i));
            }

            UpdateAllDisplays();
            Debug.Log("Simulated 4 hours of marching");
        }
    }

    [ContextMenu("Test Rest for 4 Hours")]
    public void TestResting()
    {
        if (playerArmy != null && GameTimeManager.Instance != null)
        {
            playerArmy.SetMovementState(MovementState.Stationary);

            for (int i = 1; i <= 4; i++)
            {
                playerArmy.OnTimeUpdate(GameTimeManager.Instance.CurrentGameTime.AddHours(i));
            }

            UpdateAllDisplays();
            Debug.Log("Simulated 4 hours of rest");
        }
    }
}