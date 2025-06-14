using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using ArmySystem;

public class BattleUI : MonoBehaviour
{
    [Header("Main Battle Panel")]
    public GameObject battlePanel;
    public TextMeshProUGUI battleTitleText; // BattleName in hierarchy

    [Header("Army Summary Components")]
    public ScrollRect playerArmySummaryScrollView;
    public TextMeshProUGUI playerArmySummaryText;
    public ScrollRect enemyArmySummaryScrollView;
    public TextMeshProUGUI enemyArmySummaryText;

    [Header("Battle Log")]
    public ScrollRect battleLogScrollView;
    public TextMeshProUGUI battleLogText;

    [Header("Tactic History")]
    public ScrollRect playerTacticsHistoryScrollView;
    public TextMeshProUGUI playerTacticsHistoryText;
    public ScrollRect enemyTacticsHistoryScrollView;
    public TextMeshProUGUI enemyTacticsHistoryText;

    [Header("Player Tactic Selection")]
    public ScrollRect playerNextTacticsScrollView;
    public Transform playerNextTacticsContent; // Content object inside the scroll view
    public GameObject tacticButtonPrefab; // Prefab for tactic buttons

    [Header("Tactic Button Customization")]
    public Color availableTacticColor = Color.white;
    public Color disabledTacticTextColor = Color.gray;
    public float buttonHeight = 40f;
    public float buttonSpacing = 5f;

    private Battle currentBattle;
    private BattleArmy playerBattleArmy;
    private BattleArmy enemyBattleArmy;
    private bool isPlayerInitiator;

    // Store created tactic buttons for cleanup
    private List<GameObject> tacticButtons = new List<GameObject>();

    // Store initial tactics available at battle start
    private List<BattleTactic> initialAvailableTactics = new List<BattleTactic>();

    private Dictionary<BattleTactic, string> tacticDescriptions = new Dictionary<BattleTactic, string>
    {
        { BattleTactic.InfantryAttack, "Order infantry to engage enemy forces in melee combat" },
        { BattleTactic.CavalryCharge, "Cavalry charges enemy lines, effective against skirmishers and retreating units" },
        { BattleTactic.SkirmisherVolley, "Skirmishers attack from range, infantry cannot counter-attack" },
        { BattleTactic.DefendAll, "All units take defensive positions, reducing damage taken" },
        { BattleTactic.DefendInfantry, "Infantry takes defensive positions" },
        { BattleTactic.DefendCavalry, "Cavalry takes defensive positions" },
        { BattleTactic.DefendSkirmishers, "Skirmishers take defensive positions" },
        { BattleTactic.RetreatAll, "Entire army begins retreat (2 turns to escape)" },
        { BattleTactic.RetreatInfantry, "Infantry begins retreat" },
        { BattleTactic.RetreatCavalry, "Cavalry begins retreat" },
        { BattleTactic.RetreatSkirmishers, "Skirmishers begins retreat" },
        { BattleTactic.Hold, "Maintain current orders" }
    };

    void Start()
    {
        HideBattlePanel();
    }

    public void ShowBattle(Battle battle)
    {
        currentBattle = battle;
        battlePanel.SetActive(true);

        // Determine which army is the player's
        var playerArmy = ArmyManager.Instance.GetPlayerArmy();
        if (battle.initiator.originalArmy == playerArmy)
        {
            playerBattleArmy = battle.initiator;
            enemyBattleArmy = battle.defender;
            isPlayerInitiator = true;
        }
        else
        {
            playerBattleArmy = battle.defender;
            enemyBattleArmy = battle.initiator;
            isPlayerInitiator = false;
        }

        if (battleTitleText != null)
            battleTitleText.text = $"Battle of {battle.battleLocation.coordinates}";

        // Store initial tactics available at battle start
        initialAvailableTactics = GetAvailableTactics(playerBattleArmy);

        UpdateBattleDisplay();
        UpdateBattleLog();
        UpdateTacticHistory();
    }

    public void UpdateBattleDisplay()
    {
        if (currentBattle == null) return;

        // Update army summaries
        UpdateArmySummary(playerBattleArmy, playerArmySummaryText);
        UpdateArmySummary(enemyBattleArmy, enemyArmySummaryText);

        // Update tactic selection availability
        bool canSelectTactic = (isPlayerInitiator && !playerBattleArmy.hasSelectedTactic) ||
                             (!isPlayerInitiator && enemyBattleArmy.hasSelectedTactic && !playerBattleArmy.hasSelectedTactic);

        if (canSelectTactic)
        {
            UpdateTacticButtons();
        }
        else
        {
            ClearTacticButtons();
        }

        UpdateBattleLog();
        UpdateTacticHistory();
    }

    void UpdateArmySummary(BattleArmy army, TextMeshProUGUI summaryText)
    {
        if (summaryText == null) return;

        string summary = $"<b>{army.originalArmy.armyName}</b>\n\n";

        // Force size estimate
        int activeCount = army.GetActiveTroopCount();
        summary += $"<b>Force Size:</b> {GetTroopCountEstimate(activeCount)}";

        // Retreat status
        if (army.isRetreating)
        {
            summary += $" <i>(Retreating: {army.armyRetreatTurns} turns)</i>";
        }
        summary += "\n\n";

        // Army condition description
        summary += GetArmyBattleDescription(army);

        summaryText.text = summary;
    }

    string GetTroopCountEstimate(int count)
    {
        if (count == 0) return "No troops remaining";
        if (count < 10) return "A handful of soldiers";
        if (count < 25) return "A small force";
        if (count < 50) return "A moderate force";
        if (count < 100) return "A sizeable force";
        if (count < 200) return "A large army";
        return "A massive host";
    }

    string GetArmyBattleDescription(BattleArmy army)
    {
        var allTroops = army.battleUnits.SelectMany(u => u.battleTroops)
            .Where(t => t.combatState == CombatState.InCombat || t.combatState == CombatState.Retreating)
            .ToList();

        if (!allTroops.Any())
            return "The army has fled the field.";

        float avgMorale = allTroops.Average(t => t.battleMorale);
        int retreatingCount = allTroops.Count(t => t.combatState == CombatState.Retreating);
        int totalCount = allTroops.Count;
        float retreatingPercent = totalCount > 0 ? (retreatingCount / (float)totalCount) : 0;

        int woundedCount = allTroops.Count(t => t.originalTroop.isWounded);
        float woundedPercent = totalCount > 0 ? (woundedCount / (float)totalCount) : 0;

        string description = "";

        // Overall army state
        if (avgMorale > 70 && woundedPercent < 0.2f)
        {
            description = "The troops stand firm with unwavering resolve. ";
        }
        else if (avgMorale > 50 && woundedPercent < 0.4f)
        {
            description = "The soldiers maintain their discipline despite the chaos. ";
        }
        else if (avgMorale > 30)
        {
            description = "The ranks begin to waver under pressure. ";
        }
        else
        {
            description = "Panic spreads through the ranks. ";
        }

        // Specific conditions
        if (retreatingPercent > 0.5f)
        {
            description += "Many soldiers are fleeing the battlefield. ";
        }
        else if (retreatingPercent > 0.2f)
        {
            description += "Some units have begun to retreat. ";
        }

        if (woundedPercent > 0.5f)
        {
            description += "The field is littered with wounded. ";
        }
        else if (woundedPercent > 0.3f)
        {
            description += "Many soldiers bear fresh wounds. ";
        }
        else if (woundedPercent > 0.1f)
        {
            description += "Blood stains the armor of several fighters. ";
        }

        if (avgMorale < 30)
        {
            description += "Terror grips the hearts of the soldiers.";
        }
        else if (avgMorale < 50)
        {
            description += "Fear is visible in the soldiers' eyes.";
        }

        return description.Trim();
    }

    void UpdateTacticButtons()
    {
        if (playerBattleArmy == null || playerNextTacticsContent == null || tacticButtonPrefab == null)
        {
            Debug.LogWarning("Missing references for tactic buttons");
            return;
        }

        // Clear existing buttons
        ClearTacticButtons();

        // Get initial tactics (what was available at start) and current availability
        var initialTactics = GetInitialAvailableTactics(playerBattleArmy);
        var currentlyAvailableTactics = GetAvailableTactics(playerBattleArmy);

        // Create buttons only for tactics that were initially available
        float yPosition = 0f;
        foreach (var tactic in initialTactics)
        {
            bool isCurrentlyAvailable = currentlyAvailableTactics.Contains(tactic);
            CreateTacticButton(tactic, yPosition, isCurrentlyAvailable);
            yPosition -= (buttonHeight + buttonSpacing);
        }

        // Update content size
        if (playerNextTacticsContent.GetComponent<RectTransform>() != null)
        {
            RectTransform contentRect = playerNextTacticsContent.GetComponent<RectTransform>();
            float totalHeight = initialTactics.Count * (buttonHeight + buttonSpacing);
            contentRect.sizeDelta = new Vector2(contentRect.sizeDelta.x, totalHeight);
        }
    }

    void ClearTacticButtons()
    {
        foreach (GameObject button in tacticButtons)
        {
            if (button != null)
                Destroy(button);
        }
        tacticButtons.Clear();
    }

    List<BattleTactic> GetInitialAvailableTactics(BattleArmy army)
    {
        // Return stored initial tactics, or calculate them if not yet stored
        if (initialAvailableTactics.Count > 0)
        {
            return new List<BattleTactic>(initialAvailableTactics);
        }
        else
        {
            return GetAvailableTactics(army);
        }
    }

    List<BattleTactic> GetAvailableTactics(BattleArmy army)
    {
        var tactics = new List<BattleTactic>();

        bool hasInfantry = army.GetTroopsByCategory(TroopCategory.Infantry).Count > 0;
        bool hasCavalry = army.GetTroopsByCategory(TroopCategory.Cavalry).Count > 0;
        bool hasSkirmishers = army.GetTroopsByCategory(TroopCategory.Skirmisher).Count > 0;

        if (hasInfantry)
        {
            tactics.Add(BattleTactic.InfantryAttack);
            tactics.Add(BattleTactic.DefendInfantry);
            tactics.Add(BattleTactic.RetreatInfantry);
        }

        if (hasCavalry)
        {
            tactics.Add(BattleTactic.CavalryCharge);
            tactics.Add(BattleTactic.DefendCavalry);
            tactics.Add(BattleTactic.RetreatCavalry);
        }

        if (hasSkirmishers)
        {
            tactics.Add(BattleTactic.SkirmisherVolley);
            tactics.Add(BattleTactic.DefendSkirmishers);
            tactics.Add(BattleTactic.RetreatSkirmishers);
        }

        // Always available
        tactics.Add(BattleTactic.DefendAll);
        tactics.Add(BattleTactic.RetreatAll);
        tactics.Add(BattleTactic.Hold);

        return tactics;
    }

    void CreateTacticButton(BattleTactic tactic, float yPosition, bool isAvailable = true)
    {
        GameObject buttonObj = Instantiate(tacticButtonPrefab, playerNextTacticsContent);
        tacticButtons.Add(buttonObj);

        // Setup button text
        TextMeshProUGUI buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
        if (buttonText != null)
        {
            string tacticName = GetTacticDisplayName(tactic);
            buttonText.text = tacticName;
            buttonText.color = Color.black; // Or whatever your normal text color is
        }

        // Setup button component
        Button button = buttonObj.GetComponent<Button>();
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => SelectTactic(tactic));
            button.interactable = true;

            // Set available color
            ColorBlock colors = button.colors;
            colors.normalColor = availableTacticColor;
            colors.highlightedColor = Color.Lerp(availableTacticColor, Color.white, 0.1f);
            colors.pressedColor = Color.Lerp(availableTacticColor, Color.black, 0.1f);
            button.colors = colors;         
        }

    //Optional: Add tooltip component for descriptions
        //TacticTooltip tooltip = buttonObj.GetComponent<TacticTooltip>();
        //if (tooltip != null)
        //{
        //    string description = tacticDescriptions.ContainsKey(tactic) ? tacticDescriptions[tactic] : "";
        //    if (!isAvailable)
        //    {
        //        description += "\n\nThis tactic is no longer available because the required units have fled or been defeated.";
        //    }
        //    tooltip.SetTooltipText(description);
        //}
    }

    string GetTacticDisplayName(BattleTactic tactic)
    {
        switch (tactic)
        {
            case BattleTactic.InfantryAttack: return "Infantry Attack";
            case BattleTactic.CavalryCharge: return "Cavalry Charge";
            case BattleTactic.SkirmisherVolley: return "Skirmisher Volley";
            case BattleTactic.DefendAll: return "Defend All";
            case BattleTactic.DefendInfantry: return "Defend Infantry";
            case BattleTactic.DefendCavalry: return "Defend Cavalry";
            case BattleTactic.DefendSkirmishers: return "Defend Skirmishers";
            case BattleTactic.RetreatAll: return "Full Retreat";
            case BattleTactic.RetreatInfantry: return "Retreat Infantry";
            case BattleTactic.RetreatCavalry: return "Retreat Cavalry";
            case BattleTactic.RetreatSkirmishers: return "Retreat Skirmishers";
            case BattleTactic.Hold: return "Hold Position";
            default: return tactic.ToString();
        }
    }

    void UpdateBattleLog()
    {
        if (currentBattle == null || battleLogText == null) return;

        var recentLogs = currentBattle.battleLog.TakeLast(20);
        battleLogText.text = string.Join("\n", recentLogs);

        if (battleLogScrollView != null)
        {
            Canvas.ForceUpdateCanvases();
            battleLogScrollView.verticalNormalizedPosition = 0f;
        }
    }

    void UpdateTacticHistory()
    {
        if (currentBattle == null) return;

        // Update player tactic history
        if (playerTacticsHistoryText != null)
        {
            string playerHistory = "";
            for (int i = 0; i <= currentBattle.currentPhase && i < 10; i++) // Show last 10 phases
            {
                if (i > 0) // Don't show phase 0
                {
                    playerHistory += $"Phase {i}: {GetTacticDisplayName(BattleTactic.Hold)}\n"; // You'll need to store actual tactic history
                }
            }
            playerTacticsHistoryText.text = playerHistory;
        }

        // Update enemy tactic history
        if (enemyTacticsHistoryText != null)
        {
            string enemyHistory = "";
            for (int i = 0; i <= currentBattle.currentPhase && i < 10; i++) // Show last 10 phases
            {
                if (i > 0) // Don't show phase 0
                {
                    enemyHistory += $"Phase {i}: {GetTacticDisplayName(BattleTactic.Hold)}\n"; // You'll need to store actual tactic history
                }
            }
            enemyTacticsHistoryText.text = enemyHistory;
        }
    }

    void SelectTactic(BattleTactic tactic)
    {
        if (currentBattle == null || !currentBattle.isActive) return;

        BattleManager.Instance.SelectTacticForCurrentBattle(playerBattleArmy, tactic);

        // Clear tactic buttons after selection
        ClearTacticButtons();

        // Add selected tactic to history display immediately
        UpdateTacticHistory();

        UpdateBattleDisplay();

        // If enemy hasn't selected yet, have AI select
        if (!isPlayerInitiator && !enemyBattleArmy.hasSelectedTactic)
        {
            SelectAITactic();
        }
    }

    void SelectAITactic()
    {
        var availableTactics = GetAvailableTactics(enemyBattleArmy);
        availableTactics.Remove(BattleTactic.Hold); // AI shouldn't just hold

        var weightedTactics = new List<(BattleTactic tactic, float weight)>();

        foreach (var tactic in availableTactics)
        {
            float weight = 1f;

            // Increase retreat weight if morale is low
            if (enemyBattleArmy.GetAverageBattleMorale() < 35f)
            {
                if (tactic.ToString().Contains("Retreat"))
                    weight = 3f;
            }

            // Prefer attack tactics if morale is high
            if (enemyBattleArmy.GetAverageBattleMorale() > 60f)
            {
                if (tactic == BattleTactic.InfantryAttack ||
                    tactic == BattleTactic.CavalryCharge ||
                    tactic == BattleTactic.SkirmisherVolley)
                {
                    weight = 2f;
                }
            }

            weightedTactics.Add((tactic, weight));
        }

        // Select weighted random
        float totalWeight = weightedTactics.Sum(t => t.weight);
        float randomValue = Random.Range(0f, totalWeight);
        float currentWeight = 0f;

        BattleTactic selectedTactic = BattleTactic.Hold;
        foreach (var (tactic, weight) in weightedTactics)
        {
            currentWeight += weight;
            if (randomValue <= currentWeight)
            {
                selectedTactic = tactic;
                break;
            }
        }

        BattleManager.Instance.SelectTacticForCurrentBattle(enemyBattleArmy, selectedTactic);
    }

    public void HideBattlePanel()
    {
        if (battlePanel) battlePanel.SetActive(false);
        ClearTacticButtons();
        currentBattle = null;

        // Clear stored initial tactics for next battle
        initialAvailableTactics.Clear();
    }

    void OnDestroy()
    {
        ClearTacticButtons();
    }
}

// Optional: Tooltip component for tactic buttons
public class TacticTooltip : MonoBehaviour
{
    [Header("Tooltip Settings")]
    public GameObject tooltipPanel;
    public TextMeshProUGUI tooltipText;
    public float showDelay = 0.5f;

    private string tooltipContent = "";
    private Coroutine showTooltipCoroutine;

    public void SetTooltipText(string text)
    {
        tooltipContent = text;
    }

    public void OnPointerEnter()
    {
        if (!string.IsNullOrEmpty(tooltipContent))
        {
            showTooltipCoroutine = StartCoroutine(ShowTooltipAfterDelay());
        }
    }

    public void OnPointerExit()
    {
        if (showTooltipCoroutine != null)
        {
            StopCoroutine(showTooltipCoroutine);
            showTooltipCoroutine = null;
        }

        if (tooltipPanel != null)
            tooltipPanel.SetActive(false);
    }

    private System.Collections.IEnumerator ShowTooltipAfterDelay()
    {
        yield return new WaitForSeconds(showDelay);

        if (tooltipPanel != null && tooltipText != null)
        {
            tooltipText.text = tooltipContent;
            tooltipPanel.SetActive(true);
        }
    }
}