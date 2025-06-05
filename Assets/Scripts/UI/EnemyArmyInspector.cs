using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using ArmySystem;
using System.Collections.Generic;

public class EnemyArmyInspector : MonoBehaviour
{
    [Header("Enemy Army UI")]
    public GameObject enemyArmyPanel;
    public TextMeshProUGUI enemyArmyTitle;
    public TextMeshProUGUI enemyArmyInfoText;
    public Button closeButton;

    [Header("Settings")]
    public KeyCode inspectKey = KeyCode.LeftControl;
    public float clickRadius = 1.5f;

    private Camera mainCamera;
    private EnemyArmyController selectedEnemy;
    private bool isInspecting = false;

    void Start()
    {
        mainCamera = Camera.main;

        if (closeButton)
            closeButton.onClick.AddListener(CloseInspector);

        if (enemyArmyPanel)
            enemyArmyPanel.SetActive(false);
    }

    void Update()
    {
        // Hold Ctrl + Left Click to inspect enemy armies
        if (Input.GetKey(inspectKey) && Input.GetMouseButtonDown(0))
        {
            TryInspectEnemyArmy();
        }

        // Escape to close
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CloseInspector();
        }

        // Update display if an enemy is selected
        if (isInspecting && selectedEnemy != null)
        {
            UpdateEnemyDisplay();
        }
    }

    void TryInspectEnemyArmy()
    {
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0;

        // Find the closest enemy army within click radius
        EnemyArmyController closestEnemy = null;
        float closestDistance = float.MaxValue;

        if (ArmyManager.Instance != null)
        {
            foreach (var enemy in ArmyManager.Instance.enemyArmies)
            {
                if (enemy != null && enemy.gameObject != null)
                {
                    float distance = Vector3.Distance(mouseWorldPos, enemy.transform.position);
                    if (distance <= clickRadius && distance < closestDistance)
                    {
                        closestDistance = distance;
                        closestEnemy = enemy;
                    }
                }
            }
        }

        if (closestEnemy != null)
        {
            InspectEnemyArmy(closestEnemy);
        }
        else
        {
            CloseInspector();
        }
    }

    public void InspectEnemyArmy(EnemyArmyController enemy)
    {
        selectedEnemy = enemy;
        isInspecting = true;

        if (enemyArmyPanel)
        {
            enemyArmyPanel.SetActive(true);
            UpdateEnemyDisplay();
        }

        Debug.Log($"Inspecting enemy army: {enemy.army?.armyName}");
    }

    void UpdateEnemyDisplay()
    {
        if (selectedEnemy == null || selectedEnemy.army == null) return;

        Army army = selectedEnemy.army;

        // Update title
        if (enemyArmyTitle)
        {
            enemyArmyTitle.text = $"<color=red>{army.armyName}</color>";
        }

        // Update detailed info
        if (enemyArmyInfoText)
        {
            enemyArmyInfoText.text = GenerateEnemyArmyInfo(army);
        }
    }

    string GenerateEnemyArmyInfo(Army army)
    {
        string info = "";

        // Basic army stats
        info += "<b>ENEMY ARMY INTELLIGENCE</b>\n\n";

        info += $"<b>Total Forces:</b> {army.GetTotalTroopCount()}\n";

        float strength = ArmyManager.Instance != null ?
            ArmyManager.Instance.CalculateArmyStrength(army) : 0f;
        float playerStrength = ArmyManager.Instance != null ?
            ArmyManager.Instance.CalculateArmyStrength(ArmyManager.Instance.GetPlayerArmy()) : 100f;

        info += $"<b>Estimated Strength:</b> {strength:F0}\n";

        // Strength comparison
        if (strength > playerStrength * 1.2f)
            info += "<color=red><b>⚠ SIGNIFICANTLY STRONGER</b></color>\n";
        else if (strength > playerStrength)
            info += "<color=orange><b>⚠ Stronger</b></color>\n";
        else if (strength > playerStrength * 0.8f)
            info += "<color=yellow><b>≈ Similar Strength</b></color>\n";
        else
            info += "<color=green><b>✓ Weaker</b></color>\n";

        info += $"<b>Movement Speed:</b> {army.GetAverageMovementSpeed():F2}\n";
        info += $"<b>Mounted Units:</b> {army.horsesInUse}/{army.totalHorses}\n\n";

        // Unit composition
        info += "<b>OBSERVED FORCES:</b>\n";
        var unitGroups = army.units.GroupBy(u => u.troopType).ToList();

        foreach (var group in unitGroups.OrderByDescending(g => GetTroopThreatLevel(g.Key)))
        {
            int totalCount = group.Sum(u => u.GetAliveCount());
            if (totalCount > 0)
            {
                string unitName = GetUnitDisplayName(group.Key);
                string threatColor = GetThreatColor(group.Key);
                info += $"• <color={threatColor}>{unitName}: {totalCount}</color>\n";
            }
        }

        // Location info
        if (selectedEnemy.currentCell != null)
        {
            info += $"\n<b>Position:</b> {selectedEnemy.currentCell.coordinates}\n";
            info += $"<b>Terrain:</b> {selectedEnemy.currentCell.cellType}\n";
        }

        // Army state analysis
        info += "\n<b>TACTICAL ASSESSMENT:</b>\n";
        info += AnalyzeEnemyArmy(army);

        return info;
    }

    string AnalyzeEnemyArmy(Army army)
    {
        string analysis = "";

        var unitTypes = army.units.GroupBy(u => u.troopType).ToDictionary(g => g.Key, g => g.Sum(u => u.GetAliveCount()));

        int cavalry = unitTypes.GetValueOrDefault(TroopType.Knights) +
                     unitTypes.GetValueOrDefault(TroopType.LightCavalry, 0) +
                     unitTypes.GetValueOrDefault(TroopType.MenAtArms, 0);

        int archers = unitTypes.GetValueOrDefault(TroopType.Archers, 0) +
                     unitTypes.GetValueOrDefault(TroopType.Crossbowmen, 0);

        int infantry = unitTypes.GetValueOrDefault(TroopType.Spearmen, 0) +
                      unitTypes.GetValueOrDefault(TroopType.Pikemen, 0) +
                      unitTypes.GetValueOrDefault(TroopType.PeasantLevy, 0);

        // Tactical analysis
        if (cavalry > army.GetTotalTroopCount() * 0.4f)
            analysis += "• <color=red>Heavy cavalry force - mobile threat</color>\n";
        else if (cavalry > army.GetTotalTroopCount() * 0.2f)
            analysis += "• <color=orange>Significant cavalry presence</color>\n";

        if (archers > army.GetTotalTroopCount() * 0.3f)
            analysis += "• <color=orange>Ranged-heavy composition</color>\n";

        if (infantry > army.GetTotalTroopCount() * 0.6f)
            analysis += "• <color=yellow>Infantry-based army</color>\n";

        // Horse shortage analysis
        int requiredHorses = 0;
        foreach (var unit in army.units)
        {
            foreach (var troop in unit.troops.Where(t => t.status == TroopStatus.Active))
            {
                requiredHorses += troop.requiredHorses;
            }
        }

        if (army.totalHorses < requiredHorses)
        {
            analysis += $"• <color=green>⚠ Horse shortage: {army.totalHorses}/{requiredHorses}</color>\n";
            analysis += "• <color=green>Reduced cavalry effectiveness</color>\n";
        }

        if (analysis == "")
            analysis = "• Balanced army composition\n";

        return analysis;
    }

    int GetTroopThreatLevel(TroopType type)
    {
        switch (type)
        {
            case TroopType.Knights: return 10;
            case TroopType.MenAtArms: return 8;
            case TroopType.LightCavalry: return 7;
            case TroopType.Mercenaries: return 6;
            case TroopType.Crossbowmen: return 5;
            case TroopType.Pikemen: return 4;
            case TroopType.Archers: return 4;
            case TroopType.Spearmen: return 3;
            case TroopType.Siege: return 9;
            case TroopType.PeasantLevy: return 1;
            default: return 2;
        }
    }

    string GetThreatColor(TroopType type)
    {
        switch (type)
        {
            case TroopType.Knights:
            case TroopType.Siege:
                return "red";
            case TroopType.MenAtArms:
            case TroopType.LightCavalry:
            case TroopType.Mercenaries:
                return "orange";
            case TroopType.Crossbowmen:
            case TroopType.Pikemen:
            case TroopType.Archers:
                return "yellow";
            default:
                return "white";
        }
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

    public void CloseInspector()
    {
        isInspecting = false;
        selectedEnemy = null;

        if (enemyArmyPanel)
            enemyArmyPanel.SetActive(false);
    }

    // Helper method to add click detection to enemy armies
    public void SetupEnemyClickDetection()
    {
        if (ArmyManager.Instance != null)
        {
            foreach (var enemy in ArmyManager.Instance.enemyArmies)
            {
                if (enemy != null)
                {
                    // Add collider for click detection if it doesn't exist
                    var collider = enemy.GetComponent<Collider2D>();
                    if (collider == null)
                    {
                        var circleCollider = enemy.gameObject.AddComponent<CircleCollider2D>();
                        circleCollider.radius = 0.5f;
                        circleCollider.isTrigger = true;
                    }
                }
            }
        }
    }

    void OnDrawGizmos()
    {
        // Show click radius in scene view
        if (mainCamera != null)
        {
            Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            mousePos.z = 0;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(mousePos, clickRadius);
        }
    }
}