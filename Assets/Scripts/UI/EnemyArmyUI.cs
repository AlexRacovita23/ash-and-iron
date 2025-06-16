using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Linq;
using ArmySystem;

public class EnemyArmyUI : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject quickInfoPanel; // Small panel that follows the army
    public GameObject detailedInfoPanel; // Large panel with full information

    [Header("Quick Info Components")]
    public TextMeshProUGUI quickInfoText;
    public Button showDetailsButton;

    [Header("Detailed Info Components")]
    public TextMeshProUGUI detailedInfoText;
    public Button closeDetailsButton;

    [Header("Settings")]
    public Vector3 quickInfoOffset = new Vector3(0, 2f, 0); // Offset from army position

    private Camera mainCamera;
    private EnemyArmyController selectedArmy;
    private bool isDetailedPanelOpen = false;

    void Start()
    {
        mainCamera = Camera.main;

        // Hide panels initially
        if (quickInfoPanel) quickInfoPanel.SetActive(false);
        if (detailedInfoPanel) detailedInfoPanel.SetActive(false);

        // Setup button events
        if (showDetailsButton)
            showDetailsButton.onClick.AddListener(ShowDetailedInfo);

        if (closeDetailsButton)
            closeDetailsButton.onClick.AddListener(CloseDetailedInfo);
    }

    void Update()
    {
        // Handle input for selecting enemy armies
        if (Input.GetMouseButtonDown(0))
        {
            HandleEnemyArmyClick();
        }

        // Handle ESC key to close detailed panel
        if (Input.GetKeyDown(KeyCode.Escape) && isDetailedPanelOpen)
        {
            CloseDetailedInfo();
        }

        // Update quick info panel position to follow selected army
        if (selectedArmy != null && quickInfoPanel != null && quickInfoPanel.activeSelf)
        {
            UpdateQuickInfoPosition();
        }
    }

    void HandleEnemyArmyClick()
    {
        // Check if player is in battle - if so, don't allow opening enemy UI
        if (BattleManager.Instance != null && !BattleManager.Instance.CanOpenUI())
        {
            Debug.Log("Cannot inspect enemy armies during battle!");
            return;
        }

        // Check if we clicked on UI first - if so, don't process army clicks
        if (EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0;

        // Find clicked enemy army
        EnemyArmyController clickedArmy = FindEnemyArmyAtPosition(mouseWorldPos);

        if (clickedArmy != null)
        {
            if (selectedArmy == clickedArmy)
            {
                // Clicking same army - hide quick info
                HideQuickInfo();
            }
            else
            {
                // Select new army
                SelectEnemyArmy(clickedArmy);
            }
        }
    }

    EnemyArmyController FindEnemyArmyAtPosition(Vector3 worldPosition)
    {
        // Find all enemy army controllers and check which one is closest to click position
        EnemyArmyController[] allEnemies = FindObjectsOfType<EnemyArmyController>();
        EnemyArmyController closest = null;
        float closestDistance = float.MaxValue;
        float clickRadius = 0.5f; // Reduced radius to be more precise for sprite clicking

        foreach (var enemy in allEnemies)
        {
            // Check if the enemy has a collider or sprite renderer for more precise clicking
            SpriteRenderer spriteRenderer = enemy.GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                // Use sprite bounds for more accurate clicking
                Bounds spriteBounds = spriteRenderer.bounds;
                if (spriteBounds.Contains(worldPosition))
                {
                    float distance = Vector3.Distance(enemy.transform.position, worldPosition);
                    if (distance < closestDistance)
                    {
                        closest = enemy;
                        closestDistance = distance;
                    }
                }
            }
            else
            {
                // Fallback to distance check
                float distance = Vector3.Distance(enemy.transform.position, worldPosition);
                if (distance < clickRadius && distance < closestDistance)
                {
                    closest = enemy;
                    closestDistance = distance;
                }
            }
        }

        return closest;
    }

    void SelectEnemyArmy(EnemyArmyController army)
    {
        selectedArmy = army;
        ShowQuickInfo();
    }

    void ShowQuickInfo()
    {
        if (selectedArmy == null) return;

        // Close detailed panel if open
        if (isDetailedPanelOpen)
        {
            CloseDetailedInfo();
        }

        // Update quick info content
        UpdateQuickInfoContent();

        // Show and position quick info panel
        if (quickInfoPanel)
        {
            quickInfoPanel.SetActive(true);
            UpdateQuickInfoPosition();
        }
    }

    void UpdateQuickInfoPosition()
    {
        if (selectedArmy == null || quickInfoPanel == null) return;

        // Convert army world position to screen position
        Vector3 screenPos = mainCamera.WorldToScreenPoint(selectedArmy.transform.position + quickInfoOffset);

        // Convert screen position to UI position
        if (quickInfoPanel.GetComponent<RectTransform>() != null)
        {
            quickInfoPanel.GetComponent<RectTransform>().position = screenPos;
        }
    }

    void UpdateQuickInfoContent()
    {
        if (selectedArmy == null || quickInfoText == null) return;

        Army army = selectedArmy.GetArmy();
        if (army == null) return;

        string quickInfo = $"<b>{army.armyName}</b>\n";
        quickInfo += $"Troops: {army.GetTotalTroopCount()}\n";
        quickInfo += $"Horses: {army.excessHorses}\n";
        quickInfo += GetArmyConditionDescription(army);

        quickInfoText.text = quickInfo;
    }

    void ShowDetailedInfo()
    {
        if (selectedArmy == null) return;

        Debug.Log("ShowDetailedInfo called"); // Debug line

        // Hide quick info
        if (quickInfoPanel) quickInfoPanel.SetActive(false);

        // Update detailed info content
        UpdateDetailedInfoContent();

        // Show detailed panel
        if (detailedInfoPanel)
        {
            detailedInfoPanel.SetActive(true);
            isDetailedPanelOpen = true;
        }
    }

    void UpdateDetailedInfoContent()
    {
        if (selectedArmy == null || detailedInfoText == null) return;

        Army army = selectedArmy.GetArmy();
        if (army == null) return;

        string detailedInfo = $"<b>{army.armyName}</b>\n\n";

        // Army overview
        detailedInfo += $"<b>Army Overview:</b>\n";
        detailedInfo += $"Total Troops: {army.GetTotalTroopCount()}\n";
        detailedInfo += $"Excess Horses: {army.excessHorses}\n";
        detailedInfo += $"Supply Level: {army.currentSupplyLevel}\n";
        detailedInfo += $"Movement State: {army.movementState}\n";
        detailedInfo += $"Food: {army.totalFood:F1}\n\n";

        // Army condition
        detailedInfo += $"<b>Army Condition:</b>\n";
        detailedInfo += GetDetailedArmyConditionDescription(army) + "\n\n";

        // Unit composition
        detailedInfo += $"<b>Unit Composition:</b>\n";
        foreach (var unit in army.units)
        {
            if (unit.GetAliveCount() > 0)
            {
                detailedInfo += $"• {unit.unitName}: {unit.GetAliveCount()}\n";

                // Show unit condition indicators
                int wounded = unit.GetWoundedCount();
                float avgMorale = unit.GetAverageMorale();
                float avgFatigue = unit.GetAverageFatigue();
                float avgHunger = unit.GetAverageHunger();

                if (wounded > 0 || avgMorale < 50 || avgFatigue > 50 || avgHunger > 30)
                {
                    detailedInfo += "  ";
                    if (wounded > 0) detailedInfo += $"({wounded} wounded) ";
                    if (avgMorale < 30) detailedInfo += "(low morale) ";
                    else if (avgMorale < 50) detailedInfo += "(poor morale) ";
                    if (avgFatigue > 70) detailedInfo += "(exhausted) ";
                    else if (avgFatigue > 50) detailedInfo += "(tired) ";
                    if (avgHunger > 60) detailedInfo += "(starving) ";
                    else if (avgHunger > 30) detailedInfo += "(hungry) ";
                    detailedInfo += "\n";
                }
            }
        }

        detailedInfoText.text = detailedInfo;
    }

    string GetArmyConditionDescription(Army army)
    {
        var allTroops = army.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);

        if (!allTroops.Any())
            return "No active troops";

        float avgHealth = allTroops.Average(t => t.health);
        float avgMorale = allTroops.Average(t => t.morale);
        float avgFatigue = allTroops.Average(t => t.fatigue);
        float avgHunger = allTroops.Average(t => t.hunger);
        int woundedCount = allTroops.Count(t => t.isWounded);
        int totalTroops = allTroops.Count();

        // Determine overall condition
        string condition = "";

        // Health assessment
        if (avgHealth > 80 && woundedCount == 0)
            condition += "healthy";
        else if (avgHealth > 60 && woundedCount < totalTroops * 0.2f)
            condition += "in good health";
        else if (avgHealth > 40 && woundedCount < totalTroops * 0.4f)
            condition += "somewhat wounded";
        else
            condition += "badly wounded";

        // Fatigue assessment
        if (avgFatigue > 70)
            condition += " and exhausted";
        else if (avgFatigue > 40)
            condition += " but tired";
        else
            condition += " and well-rested";

        // Hunger assessment
        if (avgHunger > 60)
            condition += ", starving";
        else if (avgHunger > 30)
            condition += ", hungry";

        // Morale assessment
        if (avgMorale < 30)
            condition += ", demoralized";
        else if (avgMorale < 50)
            condition += ", low morale";

        return $"Condition: {condition.Trim(',', ' ')}";
    }

    string GetDetailedArmyConditionDescription(Army army)
    {
        var allTroops = army.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);

        if (!allTroops.Any())
            return "This army has no active troops remaining.";

        float avgHealth = allTroops.Average(t => t.health);
        float avgMorale = allTroops.Average(t => t.morale);
        float avgFatigue = allTroops.Average(t => t.fatigue);
        float avgHunger = allTroops.Average(t => t.hunger);
        int woundedCount = allTroops.Count(t => t.isWounded);
        int totalTroops = allTroops.Count();

        string description = "The army ";

        // Overall appearance
        if (avgHealth > 80 && avgMorale > 70 && avgFatigue < 30 && avgHunger < 20)
        {
            description += "looks to be in excellent condition. ";
        }
        else if (avgHealth > 60 && avgMorale > 50 && avgFatigue < 50 && avgHunger < 40)
        {
            description += "appears to be in good shape overall. ";
        }
        else if (avgHealth > 40 && avgMorale > 30 && avgFatigue < 70 && avgHunger < 60)
        {
            description += "looks to be in fair condition. ";
        }
        else
        {
            description += "appears to be in poor shape. ";
        }

        // Specific conditions
        if (woundedCount > totalTroops * 0.3f)
        {
            description += "Many troops bear wounds from recent battles. ";
        }
        else if (woundedCount > 0)
        {
            description += "Some troops show signs of injury. ";
        }

        if (avgFatigue > 70)
        {
            description += "The soldiers look exhausted and struggle to maintain formation. ";
        }
        else if (avgFatigue > 40)
        {
            description += "The troops appear somewhat fatigued but still capable. ";
        }

        if (avgHunger > 60)
        {
            description += "The men look gaunt and desperate for food. ";
        }
        else if (avgHunger > 30)
        {
            description += "The soldiers appear hungry and restless. ";
        }

        if (avgMorale < 30)
        {
            description += "Morale seems very low - some troops look ready to desert.";
        }
        else if (avgMorale < 50)
        {
            description += "The troops' spirits appear dampened.";
        }
        else if (avgMorale > 70)
        {
            description += "The soldiers appear confident and ready for battle.";
        }

        return description.Trim();
    }

    void CloseDetailedInfo()
    {
        if (detailedInfoPanel)
        {
            detailedInfoPanel.SetActive(false);
            isDetailedPanelOpen = false;
        }

        // Show quick info again if we have a selected army
        if (selectedArmy != null)
        {
            ShowQuickInfo();
        }
    }

    void HideQuickInfo()
    {
        selectedArmy = null;
        if (quickInfoPanel) quickInfoPanel.SetActive(false);
        if (isDetailedPanelOpen) CloseDetailedInfo();
    }

    // Public method that can be called from other scripts when they handle clicks
    public void HideQuickInfoFromExternalClick()
    {
        HideQuickInfo();
    }
}