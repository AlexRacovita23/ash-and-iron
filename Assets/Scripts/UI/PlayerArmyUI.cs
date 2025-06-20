using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using System.Collections.Generic;
using ArmySystem;

public class PlayerArmyUI : MonoBehaviour
{
    [Header("Main UI Panel")]
    public GameObject mainPanel;

    [Header("Food Management")]
    public TextMeshProUGUI currentFoodText;
    public TextMeshProUGUI dailyConsumptionText;
    public TextMeshProUGUI averageHungerText;
    public Button extraRationsButton;
    public Button normalRationsButton;
    public Button reducedRationsButton;
    public Button halfRationsButton;

    [Header("Fatigue & Movement")]
    public TextMeshProUGUI averageFatigueText;
    public TextMeshProUGUI fatigueGrowthText;
    public TextMeshProUGUI movementSpeedText;
    public TextMeshProUGUI movementStateText;

    [Header("Army Stats")]
    public TextMeshProUGUI averageMoraleText;
    public TextMeshProUGUI averageHealthText;
    public TextMeshProUGUI woundedTroopsText;
    public TextMeshProUGUI excessHorsesText;

    [Header("Troop Composition")]
    public Transform troopCompositionParent;
    public GameObject troopDisplayPrefab; // TextMeshPro prefab for each troop type
    public Button showAllTroopsButton; // Button to open individual troops panel

    [Header("Unit Stats")]
    public Transform unitStatsParent;
    public GameObject unitStatsPrefab; // Prefab for unit stats display

    [Header("Individual Troops Panel")]
    public GameObject allTroopsPanel; // Panel that shows all individual troops
    public Transform troopsListParent; // Parent for individual troop buttons
    public GameObject individualTroopButtonPrefab; // Button prefab for individual troops
    public Button closeAllTroopsButton;
    public TextMeshProUGUI troopDetailText; // Add this for the detail text in same panel

    [Header("Controls")]
    public KeyCode togglePanelKey = KeyCode.Tab;

    private Army playerArmy;
    private List<GameObject> troopDisplays = new List<GameObject>();
    private List<GameObject> unitStatsDisplays = new List<GameObject>();
    private List<GameObject> individualTroopButtons = new List<GameObject>();

    void Start()
    {
        SetupButtons();

        // Hide panels initially
        if (mainPanel) mainPanel.SetActive(false);
        if (allTroopsPanel) allTroopsPanel.SetActive(false);

        // Update display regularly
        InvokeRepeating(nameof(UpdateDisplay), 1f, 1f);

        // Subscribe to movement state changes for immediate updates
        Army.OnMovementStateChanged += OnArmyMovementStateChanged;
    }

    void OnDestroy()
    {
        Army.OnMovementStateChanged -= OnArmyMovementStateChanged;
    }

    void SetupButtons()
    {
        // Supply level buttons
        if (extraRationsButton)
            extraRationsButton.onClick.AddListener(() => ChangeSupplyLevel(SupplyLevel.extraRations));

        if (normalRationsButton)
            normalRationsButton.onClick.AddListener(() => ChangeSupplyLevel(SupplyLevel.normalRations));

        if (reducedRationsButton)
            reducedRationsButton.onClick.AddListener(() => ChangeSupplyLevel(SupplyLevel.reducedRations));

        if (halfRationsButton)
            halfRationsButton.onClick.AddListener(() => ChangeSupplyLevel(SupplyLevel.halfRations));

        // Show all troops button
        if (showAllTroopsButton)
            showAllTroopsButton.onClick.AddListener(ShowAllTroopsPanel);

        // Close panels buttons
        if (closeAllTroopsButton)
            closeAllTroopsButton.onClick.AddListener(CloseAllTroopsPanel);
    }

    void Update()
    {
        if (Input.GetKeyDown(togglePanelKey))
        {
            // Only respond to toggle if not in battle
            if (BattleManager.Instance == null || BattleManager.Instance.CanOpenUI())
            {
                TogglePanel();
            }
            else
            {
                Debug.Log("Cannot toggle army panel during battle!");
            }
        }

        // Get player army reference if we don't have it
        if (playerArmy == null && ArmyManager.Instance != null)
        {
            playerArmy = ArmyManager.Instance.GetPlayerArmy();
        }
    }

    private void OnArmyMovementStateChanged(Army army)
    {
        if (army == playerArmy && mainPanel != null && mainPanel.activeSelf)
        {
            UpdateMovementDisplay();
        }
    }

    public void TogglePanel()
    {
        // Check if player is in battle - if so, don't allow opening UI
        if (BattleManager.Instance != null && !BattleManager.Instance.CanOpenUI())
        {
            Debug.Log("Cannot open army panel during battle!");
            return;
        }
        if (allTroopsPanel != null && allTroopsPanel.activeSelf)
        {
            // If troops panel is open, close it and show main panel
            CloseAllTroopsPanel();
        }
        else if (mainPanel != null)
        {
            bool isActive = mainPanel.activeSelf;
            mainPanel.SetActive(!isActive);

            if (!isActive)
            {
                UpdateDisplay();
                // Always close troops panel when opening main panel
                if (allTroopsPanel) allTroopsPanel.SetActive(false);
            }
            else
            {
                // Close troops panel when closing main panel
                if (allTroopsPanel) allTroopsPanel.SetActive(false);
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

    void UpdateDisplay()
    {
        if (playerArmy == null || !mainPanel.activeSelf) return;

        UpdateFoodDisplay();
        UpdateFatigueDisplay();
        UpdateMovementDisplay();
        UpdateArmyStatsDisplay();
        UpdateTroopComposition();
        UpdateUnitStats();
        UpdateSupplyDisplay();
    }

    void UpdateFoodDisplay()
    {
        if (playerArmy == null) return;

        // Current food amount
        if (currentFoodText)
        {
            currentFoodText.text = $"Food: {playerArmy.totalFood:F1} units";
        }

        // Daily consumption
        if (dailyConsumptionText)
        {
            float dailyConsumption = CalculateDailyFoodConsumption();
            dailyConsumptionText.text = $"Daily Consumption: {dailyConsumption:F1} units";
        }

        // Average hunger
        if (averageHungerText)
        {
            var allTroops = playerArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);
            if (allTroops.Any())
            {
                float avgHunger = allTroops.Average(t => t.hunger);
                averageHungerText.text = $"Avg Hunger: {avgHunger:F1}/100";

                // Color coding
                if (avgHunger > 60f)
                    averageHungerText.color = Color.red;
                else if (avgHunger > 30f)
                    averageHungerText.color = Color.yellow;
                else
                    averageHungerText.color = Color.white;
            }
            else
            {
                averageHungerText.text = "Avg Hunger: N/A";
                averageHungerText.color = Color.white;
            }
        }
    }

    void UpdateFatigueDisplay()
    {
        if (playerArmy == null) return;

        var allTroops = playerArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);
        if (!allTroops.Any()) return;

        // Average fatigue
        if (averageFatigueText)
        {
            float avgFatigue = allTroops.Average(t => t.fatigue);
            averageFatigueText.text = $"Avg Fatigue: {avgFatigue:F1}/100";

            // Color coding
            if (avgFatigue > 70f)
                averageFatigueText.color = Color.red;
            else if (avgFatigue > 40f)
                averageFatigueText.color = Color.yellow;
            else
                averageFatigueText.color = Color.white;
        }

        // Fatigue growth prediction
        if (fatigueGrowthText)
        {
            // Calculate average effective fatigue change considering horses
            float fatigueChange = playerArmy.fatigueChange;
            float totalEffectiveFatigueChange = 0f;
            int troopCount = 0;

            string growthText;

            if (playerArmy.movementState == MovementState.Marching)
            {
                foreach (var troop in allTroops)
                {
                    float effectiveFatigueChange = playerArmy.fatigueChange;

                    // Apply same horse logic as AddFatigue method
                    if (troop.hasHorse)
                    {
                        effectiveFatigueChange *= (1f - troop.horseFatigueReduction);
                    }

                    totalEffectiveFatigueChange += effectiveFatigueChange;
                    troopCount++;
                }
                float avgEffectiveFatigueChange = troopCount > 0 ? totalEffectiveFatigueChange / troopCount : playerArmy.fatigueChange;

                growthText = $"Fatigue Growth: +{avgEffectiveFatigueChange:F1}/hour";
                fatigueGrowthText.color = Color.red;
            }
            else
            {
                growthText = $"Fatigue Recovery: -{fatigueChange:F1}/hour";
                fatigueGrowthText.color = Color.green;
            }

            fatigueGrowthText.text = growthText;
        }
    }

    void UpdateMovementDisplay()
    {
        if (playerArmy == null) return;

        // Movement speed without terrain modifiers
        if (movementSpeedText)
        {
            float baseSpeed = playerArmy.GetAverageMovementSpeed();
            movementSpeedText.text = $"Movement Speed: {baseSpeed:F2}";
        }

        // Movement state
        if (movementStateText)
        {
            movementStateText.text = $"State: {playerArmy.movementState}";

            // Color coding
            if (playerArmy.movementState == MovementState.Marching)
                movementStateText.color = Color.yellow;
            else
                movementStateText.color = Color.green;
        }
    }

    void UpdateArmyStatsDisplay()
    {
        if (playerArmy == null) return;

        var allTroops = playerArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);
        if (!allTroops.Any()) return;

        // Average morale
        if (averageMoraleText)
        {
            float avgMorale = allTroops.Average(t => t.morale);
            averageMoraleText.text = $"Avg Morale: {avgMorale:F1}/100";

            // Color coding
            if (avgMorale < 30f)
                averageMoraleText.color = Color.red;
            else if (avgMorale < 50f)
                averageMoraleText.color = Color.yellow;
            else
                averageMoraleText.color = Color.white;
        }

        // Average health
        if (averageHealthText)
        {
            float avgHealth = allTroops.Average(t => t.health);
            averageHealthText.text = $"Avg Health: {avgHealth:F1}/100";

            // Color coding
            if (avgHealth < 40f)
                averageHealthText.color = Color.red;
            else if (avgHealth < 70f)
                averageHealthText.color = Color.yellow;
            else
                averageHealthText.color = Color.white;
        }

        // Wounded troops
        if (woundedTroopsText)
        {
            var woundedTroops = allTroops.Where(t => t.isWounded).ToList();
            int totalWounded = woundedTroops.Count;

            if (totalWounded == 0)
            {
                woundedTroopsText.text = "Wounded: None";
                woundedTroopsText.color = Color.white;
            }
            else
            {
                int mildWounds = woundedTroops.Count(t => t.woundSeverity <= 0.2f);
                int wounds = woundedTroops.Count(t => t.woundSeverity > 0.2f && t.woundSeverity <= 0.4f);
                int grievousWounds = woundedTroops.Count(t => t.woundSeverity > 0.4f);

                string woundText = $"Wounded: {totalWounded}\n";
                if (mildWounds > 0) woundText += $"Mild: {mildWounds} ";
                if (wounds > 0) woundText += $"Moderate: {wounds} ";
                if (grievousWounds > 0) woundText += $"Grievous: {grievousWounds}";

                woundedTroopsText.text = woundText.Trim();
                woundedTroopsText.color = grievousWounds > 0 ? Color.red : (wounds > 0 ? Color.yellow : Color.white);
            }
        }

        // Excess horses
        if (excessHorsesText)
        {
            excessHorsesText.text = $"Excess Horses: {playerArmy.excessHorses}";
        }
    }

    void UpdateTroopComposition()
    {
        if (playerArmy == null || troopCompositionParent == null || troopDisplayPrefab == null) return;

        // Clear existing displays
        foreach (GameObject display in troopDisplays)
        {
            if (display != null) Destroy(display);
        }
        troopDisplays.Clear();

        // Group troops by type
        var troopsByType = new Dictionary<TroopType, List<Troop>>();

        foreach (var unit in playerArmy.units)
        {
            var activeTroops = unit.troops.Where(t => t.status == TroopStatus.Active).ToList();
            if (activeTroops.Count > 0)
            {
                TroopType type = activeTroops[0].troopType;
                if (!troopsByType.ContainsKey(type))
                    troopsByType[type] = new List<Troop>();

                troopsByType[type].AddRange(activeTroops);
            }
        }

        // Create displays for each troop type
        foreach (var kvp in troopsByType)
        {
            TroopType troopType = kvp.Key;
            List<Troop> troops = kvp.Value;

            GameObject displayObj = Instantiate(troopDisplayPrefab, troopCompositionParent);
            troopDisplays.Add(displayObj);

            // Setup display text
            TextMeshProUGUI displayText = displayObj.GetComponent<TextMeshProUGUI>();
            if (displayText)
            {
                displayText.text = $"{GetTroopTypeName(troopType)}: {troops.Count}";
            }
        }
    }

    void UpdateUnitStats()
    {
        if (playerArmy == null || unitStatsParent == null || unitStatsPrefab == null) return;

        // Clear existing displays
        foreach (GameObject display in unitStatsDisplays)
        {
            if (display != null) Destroy(display);
        }
        unitStatsDisplays.Clear();

        // Create display for each unit
        foreach (var unit in playerArmy.units)
        {
            if (unit.GetAliveCount() > 0)
            {
                GameObject displayObj = Instantiate(unitStatsPrefab, unitStatsParent);
                unitStatsDisplays.Add(displayObj);

                // Setup unit stats text
                TextMeshProUGUI statsText = displayObj.GetComponentInChildren<TextMeshProUGUI>();
                if (statsText)
                {
                    string unitText = $"<b>{unit.unitName}</b> ({unit.GetAliveCount()})\n";
                    unitText += $"Morale: {unit.GetAverageMorale():F1} ";
                    unitText += $"Fatigue: {unit.GetAverageFatigue():F1} ";
                    unitText += $"Hunger: {unit.GetAverageHunger():F1}\n";
                    unitText += $"Speed: {unit.GetMovementSpeed():F2} ";
                    if (unit.GetWoundedCount() > 0)
                        unitText += $"Wounded: {unit.GetWoundedCount()}";

                    statsText.text = unitText;
                }
            }
        }
    }

    void ShowAllTroopsPanel()
    {
        if (allTroopsPanel == null || troopsListParent == null || individualTroopButtonPrefab == null) return;

        if (troopDetailText) troopDetailText.text = "Select a troop to view details";

        // Clear existing buttons
        foreach (GameObject button in individualTroopButtons)
        {
            if (button != null) Destroy(button);
        }
        individualTroopButtons.Clear();

        // Get all individual troops
        var allTroops = playerArmy.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active).ToList();

        // Create button for each individual troop
        foreach (Troop troop in allTroops)
        {
            GameObject buttonObj = Instantiate(individualTroopButtonPrefab, troopsListParent);
            individualTroopButtons.Add(buttonObj);

            // Setup button text
            TextMeshProUGUI buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText)
            {
                buttonText.text = $"{GetTroopTypeName(troop.troopType)} - {troop.troopName}";
            }

            // Setup button click
            Button button = buttonObj.GetComponent<Button>();
            if (button != null)
            {
                Troop capturedTroop = troop; // Capture for closure
                button.onClick.AddListener(() => ShowIndividualTroopDetails(capturedTroop));
            }
        }
        if (mainPanel) mainPanel.SetActive(false);
        allTroopsPanel.SetActive(true);
    }

    void CloseAllTroopsPanel()
    {
        if (allTroopsPanel) allTroopsPanel.SetActive(false);
        if (mainPanel) mainPanel.SetActive(true);

        // Update display when returning to main panel
        UpdateDisplay();
    }

    void ShowIndividualTroopDetails(Troop troop)
    {
        string detailText = $"<b>{troop.troopName}</b>\n\n";

        // Basic Info
        detailText += $"<b>Basic Information:</b>\n";
        detailText += $"Type: {GetTroopTypeName(troop.troopType)}\n";
        detailText += $"Status: {troop.status}\n";
        detailText += $"Rank: {troop.rank}\n";
        detailText += $"Experience: {troop.experience:F1}\n";
        detailText += $"Battles Participated: {troop.battlesParticipated}\n";
        detailText += $"Enemies Killed: {troop.enemiesKilled}\n";
        if (!string.IsNullOrEmpty(troop.personalTrait))
            detailText += $"Trait: {troop.personalTrait}\n";
        detailText += "\n";

        // Health System
        detailText += $"<b>Health:</b>\n";
        detailText += $"Health: {troop.health:F1}/{troop.maxHealth:F1}\n";
        detailText += $"Wounded: {(troop.isWounded ? "Yes" : "No")}\n";
        if (troop.isWounded)
            detailText += $"Wound Severity: {troop.woundSeverity:F2}\n";
        detailText += $"Death Save Failures: {troop.deathSavesFailures}\n";
        detailText += $"Daily Health Regen: {troop.dailyHealthRegen:F1}\n";
        detailText += $"Disease Modifier: {troop.diseaseModifier:F2}\n";
        detailText += "\n";

        // Morale System
        detailText += $"<b>Morale:</b>\n";
        detailText += $"Morale: {troop.morale:F1}/{troop.maxMorale:F1}\n";
        detailText += $"Base Morale: {troop.baseMorale:F1}\n";
        detailText += $"Food Modifier: {troop.moraleFoodModifier:F1}\n";
        detailText += $"Battle Modifier: {troop.moraleBattleModifier:F1}\n";
        detailText += $"Camp Modifier: {troop.moraleCampModifier:F1}\n";
        detailText += $"Health Modifier: {troop.moraleHealthModifier:F1}\n";
        detailText += $"Fatigue Modifier: {troop.moraleFatigueModifier:F1}\n";
        detailText += $"Desertion Save Failures: {troop.desertionSavesFailures}\n";
        detailText += "\n";

        // Physical Stats
        detailText += $"<b>Physical Stats:</b>\n";
        detailText += $"Fatigue: {troop.fatigue:F1}/{troop.maxFatigue:F1}\n";
        detailText += $"Fatigue Modifier: {troop.fatigueModifier:F2}\n";
        detailText += $"Fatigue Regen: {troop.fatigueRegen:F1}\n";
        detailText += $"Hunger: {troop.hunger:F1}/{troop.maxHunger:F1}\n";
        detailText += $"Starving: {(troop.isStarving ? "Yes" : "No")}\n";
        detailText += $"Last Food Received: {troop.lastFoodReceived:F1}\n";
        detailText += "\n";

        // Combat Stats
        detailText += $"<b>Combat Stats:</b>\n";
        detailText += $"Armor: {troop.armor:F1}\n";
        detailText += $"Defense: {troop.defense:F1}\n";
        detailText += $"Soft Attack: {troop.softAttack:F1}\n";
        detailText += $"Hard Attack: {troop.hardAttack:F1}\n";
        detailText += $"Combat Effectiveness: {troop.CalculateCombatEffectiveness():F2}\n";
        detailText += "\n";

        // Horse Management
        detailText += $"<b>Horse & Movement:</b>\n";
        detailText += $"Has Horse: {(troop.hasHorse ? "Yes" : "No")}\n";
        detailText += $"Required Horses: {troop.requiredHorses}\n";
        detailText += $"Base Movement Speed: {troop.GetBaseMovementSpeed():F2}\n";
        detailText += $"Current Movement Speed: {troop.GetMovementSpeed():F2}\n";
        detailText += $"Base Food Requirement: {troop.GetBaseFoodRequirement():F1}\n";

        troopDetailText.text = detailText;
    }

    void UpdateSupplyDisplay()
    {
        if (playerArmy == null) return;

        bool canChange = !playerArmy.isSupplyChangeInProgress;

        if (extraRationsButton)
        {
            extraRationsButton.interactable = canChange && playerArmy.currentSupplyLevel != SupplyLevel.extraRations;
            extraRationsButton.GetComponent<Image>().color = playerArmy.currentSupplyLevel == SupplyLevel.extraRations ? Color.green : Color.white;
        }

        if (normalRationsButton)
        {
            normalRationsButton.interactable = canChange && playerArmy.currentSupplyLevel != SupplyLevel.normalRations;
            normalRationsButton.GetComponent<Image>().color = playerArmy.currentSupplyLevel == SupplyLevel.normalRations ? Color.green : Color.white;
        }

        if (reducedRationsButton)
        {
            reducedRationsButton.interactable = canChange && playerArmy.currentSupplyLevel != SupplyLevel.reducedRations;
            reducedRationsButton.GetComponent<Image>().color = playerArmy.currentSupplyLevel == SupplyLevel.reducedRations ? Color.yellow : Color.white;
        }

        if (halfRationsButton)
        {
            halfRationsButton.interactable = canChange && playerArmy.currentSupplyLevel != SupplyLevel.halfRations;
            halfRationsButton.GetComponent<Image>().color = playerArmy.currentSupplyLevel == SupplyLevel.halfRations ? Color.red : Color.white;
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

    string GetTroopTypeName(TroopType type)
    {
        switch (type)
        {
            case TroopType.PeasantLevy: return "Peasant Levy";
            case TroopType.Spearmen: return "Spearmen";
            case TroopType.Pikemen: return "Pikemen";
            case TroopType.Archers: return "Archers";
            case TroopType.Crossbowmen: return "Crossbowmen";
            case TroopType.LightCavalry: return "Light Cavalry";
            case TroopType.MenAtArms: return "Men-at-Arms";
            case TroopType.Knights: return "Knights";
            case TroopType.Mercenaries: return "Mercenaries";
            case TroopType.Siege: return "Siege Engineers";
            default: return "Unknown";
        }
    }
}