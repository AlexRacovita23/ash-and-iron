using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using ArmySystem;

public class ArmyCustomizationUI : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject armyStatusPanel;
    public TextMeshProUGUI armyStatusText;

    [Header("Controls")]
    public Button toggleStatusButton;
    public KeyCode toggleKey = KeyCode.A;

    void Start()
    {
        SetupUI();

        // Hide panels initially
        if (armyStatusPanel) armyStatusPanel.SetActive(false);

        // Update display every few seconds
        InvokeRepeating(nameof(UpdateArmyDisplay), 1f, 3f);
    }

    void SetupUI()
    {
        if (toggleStatusButton)
            toggleStatusButton.onClick.AddListener(() => ToggleArmyStatus());
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleArmyStatus();
        }
    }

    public void ToggleArmyStatus()
    {
        if (armyStatusPanel)
        {
            bool isActive = armyStatusPanel.activeSelf;
            armyStatusPanel.SetActive(!isActive);

            if (!isActive)
            {
                UpdateArmyDisplay();
            }
        }
    }

    void UpdateArmyDisplay()
    {
        Army playerArmy = ArmyManager.Instance?.GetPlayerArmy();
        if (playerArmy == null || armyStatusText == null) return;

        string statusInfo = GenerateArmyStatusText(playerArmy);
        armyStatusText.text = statusInfo;
    }

    string GenerateArmyStatusText(Army army)
    {
        string status = $"<b>{army.armyName}</b>\n\n";

        // Basic stats
        status += $"<b>Total Troops:</b> {army.GetTotalTroopCount()}\n";

        float strength = ArmyManager.Instance != null ?
            ArmyManager.Instance.CalculateArmyStrength(army) : 0f;
        status += $"<b>Army Strength:</b> {strength:F0}\n";

        status += $"<b>Movement Speed:</b> {army.GetAverageMovementSpeed():F2}\n";
        status += $"<b>Horses:</b> {army.horsesInUse}/{army.totalHorses}\n\n";

        // Unit breakdown
        status += "<b>Unit Composition:</b>\n";
        var unitGroups = army.units.GroupBy(u => u.troopType).ToList();

        foreach (var group in unitGroups)
        {
            int totalCount = group.Sum(u => u.GetAliveCount());
            if (totalCount > 0)
            {
                string unitName = GetUnitDisplayName(group.Key);
                status += $"• {unitName}: {totalCount}\n";
            }
        }

        // Horse allocation details
        status += "\n<b>Horse Allocation:</b>\n";
        var troopsWithHorses = army.units.SelectMany(u => u.troops)
            .Where(t => t.status == TroopStatus.Active && t.hasHorse)
            .GroupBy(t => t.troopType)
            .ToList();

        foreach (var group in troopsWithHorses)
        {
            string unitName = GetUnitDisplayName(group.Key);
            status += $"• {unitName}: {group.Count()} mounted\n";
        }

        var troopsNeedingHorses = army.units.SelectMany(u => u.troops)
            .Count(t => t.status == TroopStatus.Active && t.requiredHorses > 0 && !t.hasHorse);

        if (troopsNeedingHorses > 0)
        {
            status += $"\n<color=red>⚠ {troopsNeedingHorses} troops lack required horses!</color>";
        }

        return status;
    }

    string GetUnitDisplayName(TroopType type)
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
            default: return type.ToString();
        }
    }

    // Simple recruitment methods for testing
    [ContextMenu("Add 5 Knights")]
    public void AddKnights()
    {
        Army playerArmy = ArmyManager.Instance?.GetPlayerArmy();
        if (playerArmy != null)
        {
            playerArmy.AddUnit(TroopType.Knights, 5);
            UpdateArmyDisplay();
        }
    }

    [ContextMenu("Add 10 Horses")]
    public void AddHorses()
    {
        Army playerArmy = ArmyManager.Instance?.GetPlayerArmy();
        if (playerArmy != null)
        {
            playerArmy.AddHorses(10);
            UpdateArmyDisplay();
        }
    }

    [ContextMenu("Add Mixed Troops")]
    public void AddMixedTroops()
    {
        Army playerArmy = ArmyManager.Instance?.GetPlayerArmy();
        if (playerArmy != null)
        {
            playerArmy.AddUnit(TroopType.Archers, 10);
            playerArmy.AddUnit(TroopType.Spearmen, 15);
            playerArmy.AddUnit(TroopType.LightCavalry, 5);
            UpdateArmyDisplay();
        }
    }
}