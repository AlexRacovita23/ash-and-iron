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
    public TextMeshProUGUI battleTitleText;

    [Header("Army Summary Panels")]
    public TextMeshProUGUI playerArmySummaryText;
    public TextMeshProUGUI enemyArmySummaryText;

    [Header("Tactic History")]
    public Transform playerTacticHistoryParent;
    public Transform enemyTacticHistoryParent;
    public GameObject tacticHistoryItemPrefab;

    [Header("Tactic Selection")]
    public GameObject tacticButtonsPanel;

    [Header("Battle Log")]
    public ScrollRect battleLogScrollRect;
    public TextMeshProUGUI battleLogText;

    [Header("Detailed Army Info")]
    public GameObject detailedInfoPanel;
    public TextMeshProUGUI detailedInfoText;
    public Button closeDetailsButton;

    private Battle currentBattle;
    private BattleArmy playerBattleArmy;
    private BattleArmy enemyBattleArmy;
    private bool isPlayerInitiator;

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
        SetupButtons();
        HideBattlePanel();
    }

    void SetupButtons()
    {
        if (closeDetailsButton)
            closeDetailsButton.onClick.AddListener(() => detailedInfoPanel.SetActive(false));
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
        }
        else
        {
            playerBattleArmy = battle.defender;
            enemyBattleArmy = battle.initiator;
            isPlayerInitiator = battle.initiator == battle.defender;
        }

        battleTitleText.text = $"Battle of {battle.battleLocation.coordinates}";

        UpdateBattleDisplay();
        UpdateBattleLog();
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

        tacticButtonsPanel.SetActive(canSelectTactic);

        if (canSelectTactic)
        {
            UpdateTacticButtons();
        }

        UpdateBattleLog();
    }

    void UpdateArmySummary(BattleArmy army, TextMeshProUGUI summaryText)
    {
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
        if (playerBattleArmy == null || tacticButtonsPanel == null) return;

        // Clear existing buttons
        foreach (Transform child in tacticButtonsPanel.transform)
        {
            Destroy(child.gameObject);
        }

        // Get available tactics
        var availableTactics = GetAvailableTactics(playerBattleArmy);

        // Create buttons
        foreach (var tactic in availableTactics)
        {
            CreateTacticButton(tactic);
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

    void CreateTacticButton(BattleTactic tactic)
    {
        GameObject buttonObj = new GameObject($"TacticButton_{tactic}");
        buttonObj.transform.SetParent(tacticButtonsPanel.transform, false);

        Button button = buttonObj.AddComponent<Button>();
        Image buttonImage = buttonObj.AddComponent<Image>();
        buttonImage.color = Color.white;

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);
        TextMeshProUGUI buttonText = textObj.AddComponent<TextMeshProUGUI>();
        buttonText.text = GetTacticDisplayName(tactic);
        buttonText.color = Color.black;
        buttonText.alignment = TextAlignmentOptions.Center;
        buttonText.fontSize = 14;

        RectTransform buttonRect = buttonObj.GetComponent<RectTransform>();
        buttonRect.sizeDelta = new Vector2(200, 30);

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;
        textRect.anchoredPosition = Vector2.zero;

        button.onClick.AddListener(() => SelectTactic(tactic));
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

        if (battleLogScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            battleLogScrollRect.verticalNormalizedPosition = 0f;
        }
    }

    void SelectTactic(BattleTactic tactic)
    {
        if (currentBattle == null || !currentBattle.isActive) return;

        BattleManager.Instance.SelectTacticForCurrentBattle(playerBattleArmy, tactic);
        AddTacticToHistory(playerTacticHistoryParent, tactic);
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
        AddTacticToHistory(enemyTacticHistoryParent, selectedTactic);
    }

    void AddTacticToHistory(Transform parent, BattleTactic tactic)
    {
        if (tacticHistoryItemPrefab == null || parent == null) return;

        var historyItem = Instantiate(tacticHistoryItemPrefab, parent);
        var text = historyItem.GetComponent<TextMeshProUGUI>();
        if (text != null)
        {
            text.text = $"Phase {currentBattle.currentPhase + 1}: {GetTacticDisplayName(tactic)}";
            text.fontSize = 12;
        }
    }

    void ShowArmyDetails(BattleArmy army)
    {
        if (army == null || detailedInfoPanel == null) return;

        detailedInfoPanel.SetActive(true);

        string details = $"<b>{army.originalArmy.armyName}</b>\n\n";

        details += "<b>Infantry:</b>\n";
        var infantry = army.battleUnits.Where(u => u.category == TroopCategory.Infantry);
        foreach (var unit in infantry)
        {
            int active = unit.battleTroops.Count(t => t.combatState == CombatState.InCombat);
            int retreating = unit.battleTroops.Count(t => t.combatState == CombatState.Retreating);
            int fled = unit.battleTroops.Count(t => t.combatState == CombatState.Fled);
            details += $"  {unit.originalUnit.unitName}: {active} active";
            if (retreating > 0) details += $", {retreating} retreating";
            if (fled > 0) details += $", {fled} fled";
            details += "\n";
        }

        details += "\n<b>Cavalry:</b>\n";
        var cavalry = army.battleUnits.Where(u => u.category == TroopCategory.Cavalry);
        foreach (var unit in cavalry)
        {
            int active = unit.battleTroops.Count(t => t.combatState == CombatState.InCombat);
            int retreating = unit.battleTroops.Count(t => t.combatState == CombatState.Retreating);
            int fled = unit.battleTroops.Count(t => t.combatState == CombatState.Fled);
            details += $"  {unit.originalUnit.unitName}: {active} active";
            if (retreating > 0) details += $", {retreating} retreating";
            if (fled > 0) details += $", {fled} fled";
            details += "\n";
        }

        details += "\n<b>Skirmishers:</b>\n";
        var skirmishers = army.battleUnits.Where(u => u.category == TroopCategory.Skirmisher);
        foreach (var unit in skirmishers)
        {
            int active = unit.battleTroops.Count(t => t.combatState == CombatState.InCombat);
            int retreating = unit.battleTroops.Count(t => t.combatState == CombatState.Retreating);
            int fled = unit.battleTroops.Count(t => t.combatState == CombatState.Fled);
            details += $"  {unit.originalUnit.unitName}: {active} active";
            if (retreating > 0) details += $", {retreating} retreating";
            if (fled > 0) details += $", {fled} fled";
            details += "\n";
        }

        detailedInfoText.text = details;
    }

    public void HideBattlePanel()
    {
        if (battlePanel) battlePanel.SetActive(false);
        if (detailedInfoPanel) detailedInfoPanel.SetActive(false);
        currentBattle = null;
    }
}