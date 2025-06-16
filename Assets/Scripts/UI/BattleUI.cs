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

        Canvas.ForceUpdateCanvases();
        UpdateBattleDisplay();
        UpdateBattleLog();
        UpdateTacticHistory();
        Canvas.ForceUpdateCanvases();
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

        // Force size estimate (only fighting troops)
        int activeCount = army.GetActiveTroopCount();
        int totalArmySize = army.originalArmy.GetTotalTroopCount();
        int woundedNotFighting = army.originalArmy.units.Sum(u => u.GetWoundedCount());

        summary += $"<b>Force Size:</b> {GetTroopCountEstimate(activeCount)}";

        // Show wounded troops not participating
        if (woundedNotFighting > 0)
        {
            summary += $"\n<i>({woundedNotFighting} wounded not fighting)</i>";
        }

        // Retreat status
        if (army.isRetreating)
        {
            summary += $"\n<i>(Retreating: {army.armyRetreatTurns} turns)</i>";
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

        // Get available tactics based on current army composition
        var availableTactics = GetAvailableTactics(playerBattleArmy);

        // ALWAYS include Hold tactic as a fallback
        if (!availableTactics.Contains(BattleTactic.Hold))
        {
            availableTactics.Add(BattleTactic.Hold);
        }

        // Create buttons for available tactics
        foreach (var tactic in availableTactics)
        {
            CreateTacticButton(tactic);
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

    List<BattleTactic> GetAvailableTactics(BattleArmy army)
    {
        var tactics = new List<BattleTactic>();

        // Always available basic tactics
        tactics.Add(BattleTactic.Hold);
        tactics.Add(BattleTactic.AllOutAttack);
        tactics.Add(BattleTactic.DefensiveLine);
        tactics.Add(BattleTactic.FullRetreat);

        // Add tactics based on troop composition
        bool hasInfantry = army.GetTroopsByCategory(TroopCategory.Infantry).Count > 0;
        bool hasCavalry = army.GetTroopsByCategory(TroopCategory.Cavalry).Count > 0;
        bool hasSkirmishers = army.GetTroopsByCategory(TroopCategory.Skirmisher).Count > 0;

        if (hasSkirmishers)
        {
            tactics.Add(BattleTactic.SkirmishFocus);
            tactics.Add(BattleTactic.SkirmishAndRetreat);
        }

        if (hasInfantry)
        {
            tactics.Add(BattleTactic.InfantryAssault);
            tactics.Add(BattleTactic.ShieldWall);
        }

        if (hasCavalry)
        {
            tactics.Add(BattleTactic.CavalryCharge);
        }

        if (hasInfantry && hasCavalry)
        {
            tactics.Add(BattleTactic.HammerAndAnvil);
            tactics.Add(BattleTactic.FeintedRetreat);
        }

        if (hasSkirmishers && (hasInfantry || hasCavalry))
        {
            tactics.Add(BattleTactic.OrderedRetreat);
        }

        return tactics;
    }

    void CreateTacticButton(BattleTactic tactic)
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
    }

    string GetTacticDisplayName(BattleTactic tactic)
    {
        switch (tactic)
        {
            // Offensive tactics
            case BattleTactic.SkirmishFocus: return "Skirmish Focus";
            case BattleTactic.InfantryAssault: return "Infantry Assault";
            case BattleTactic.CavalryCharge: return "Cavalry Charge";
            case BattleTactic.AllOutAttack: return "All-Out Attack";

            // Defensive tactics
            case BattleTactic.DefensiveLine: return "Defensive Line";
            case BattleTactic.SkirmishAndRetreat: return "Skirmish & Retreat";
            case BattleTactic.ShieldWall: return "Shield Wall";

            // Specialized tactics
            case BattleTactic.HammerAndAnvil: return "Hammer & Anvil";
            case BattleTactic.FeintedRetreat: return "Feinted Retreat";

            // Retreat tactics
            case BattleTactic.OrderedRetreat: return "Ordered Retreat";
            case BattleTactic.FullRetreat: return "Full Retreat";

            // Default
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
            var playerHistoryList = currentBattle.GetTacticHistory(playerBattleArmy);

            foreach (var (phase, tactic) in playerHistoryList)
            {
                playerHistory += $"Phase {phase}: {GetTacticDisplayName(tactic)}\n";
            }

            if (string.IsNullOrEmpty(playerHistory))
            {
                playerHistory = "No tactics selected yet";
            }

            playerTacticsHistoryText.text = playerHistory;
        }

        // Update enemy tactic history
        if (enemyTacticsHistoryText != null)
        {
            string enemyHistory = "";
            var enemyHistoryList = currentBattle.GetTacticHistory(enemyBattleArmy);

            foreach (var (phase, tactic) in enemyHistoryList)
            {
                enemyHistory += $"Phase {phase}: {GetTacticDisplayName(tactic)}\n";
            }

            if (string.IsNullOrEmpty(enemyHistory))
            {
                enemyHistory = "No tactics selected yet";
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
        if (isPlayerInitiator && !enemyBattleArmy.hasSelectedTactic)
        {
            SelectAITactic();
        }
    }

    void SelectAITactic()
    {
        var availableTactics = GetAvailableTactics(enemyBattleArmy);

        // Remove Hold from AI choices
        availableTactics.Remove(BattleTactic.Hold);

        // AI strategy based on army composition and state
        float morale = enemyBattleArmy.GetAverageBattleMorale();
        var enemySkirmishers = enemyBattleArmy.GetTroopsByCategory(TroopCategory.Skirmisher);
        var enemyCavalry = enemyBattleArmy.GetTroopsByCategory(TroopCategory.Cavalry);

        BattleTactic selectedTactic = BattleTactic.Hold;

        if (morale < 30f)
        {
            // Low morale - prefer retreat
            if (availableTactics.Contains(BattleTactic.OrderedRetreat))
                selectedTactic = BattleTactic.OrderedRetreat;
            else
                selectedTactic = BattleTactic.FullRetreat;
        }
        else if (enemySkirmishers.Count > 0 && morale > 50f)
        {
            // Has skirmishers and decent morale - use skirmish tactics
            if (Random.value < 0.6f && availableTactics.Contains(BattleTactic.SkirmishFocus))
                selectedTactic = BattleTactic.SkirmishFocus;
            else if (availableTactics.Contains(BattleTactic.HammerAndAnvil))
                selectedTactic = BattleTactic.HammerAndAnvil;
            else
                selectedTactic = BattleTactic.DefensiveLine;
        }
        else if (enemyCavalry.Count > 0 && morale > 60f)
        {
            // Has cavalry and good morale - aggressive tactics
            if (availableTactics.Contains(BattleTactic.CavalryCharge))
                selectedTactic = BattleTactic.CavalryCharge;
            else if (availableTactics.Contains(BattleTactic.HammerAndAnvil))
                selectedTactic = BattleTactic.HammerAndAnvil;
            else
                selectedTactic = BattleTactic.AllOutAttack;
        }
        else
        {
            // Default strategy
            float random = Random.value;
            if (random < 0.4f)
                selectedTactic = BattleTactic.DefensiveLine;
            else if (random < 0.7f && availableTactics.Contains(BattleTactic.InfantryAssault))
                selectedTactic = BattleTactic.InfantryAssault;
            else
                selectedTactic = BattleTactic.AllOutAttack;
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