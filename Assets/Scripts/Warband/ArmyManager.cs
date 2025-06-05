using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using ArmySystem;

public class ArmyManager : MonoBehaviour
{
    public static ArmyManager Instance { get; private set; }

    [Header("Player Army")]
    public GameObject playerCharacter; // The object that moves on the hex map
    public Army playerArmy;

    [Header("Enemy Armies")]
    public List<EnemyArmyController> enemyArmies = new List<EnemyArmyController>();
    public GameObject enemyArmyPrefab; // Prefab for enemy army game objects

    [Header("Army Templates")]
    public List<ArmyTemplate> armyTemplates = new List<ArmyTemplate>();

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
        InitializeDefaultTemplates();
        InitializePlayerArmy();
    }

    void InitializeDefaultTemplates()
    {
        if (armyTemplates.Count == 0)
        {
            armyTemplates = ArmyTemplateGenerator.CreateDefaultTemplates();
        }
    }

    void InitializePlayerArmy()
    {
        if (playerCharacter != null)
        {
            HexPathfindingController pathfinding = playerCharacter.GetComponent<HexPathfindingController>();
            if (pathfinding != null && pathfinding.hexGrid != null)
            {
                // Find the player's current cell
                HexCell startingCell = pathfinding.hexGrid.GetCellAtWorldPosition(playerCharacter.transform.position);
                if (startingCell == null && pathfinding.hexGrid.allCells.Count > 0)
                {
                    startingCell = pathfinding.hexGrid.allCells[0]; // Fallback to first cell
                }

                // Create a basic starting army for the player
                playerArmy = new Army();
                playerArmy.Initialize("Player's Warband", startingCell, 15); // Start with 15 horses

                // Add a basic starting composition
                playerArmy.AddUnit(TroopType.Knights, 3);
                playerArmy.AddUnit(TroopType.MenAtArms, 8);
                playerArmy.AddUnit(TroopType.Archers, 12);
                playerArmy.AddUnit(TroopType.Spearmen, 15);
                playerArmy.AddUnit(TroopType.PeasantLevy, 20);

                Debug.Log($"Player army initialized with {playerArmy.GetTotalTroopCount()} troops");
            }
        }
    }

    public Army GetPlayerArmy()
    {
        return playerArmy;
    }

    public void UpdatePlayerArmyLocation(HexCell newLocation)
    {
        if (playerArmy != null)
        {
            playerArmy.currentLocation = newLocation;
        }
    }

    public EnemyArmyController SpawnEnemyArmy(HexCell location, ArmyTemplate template = null, float strengthModifier = 1f)
    {
        if (enemyArmyPrefab == null)
        {
            Debug.LogError("Enemy army prefab not assigned!");
            return null;
        }

        // Create enemy army game object
        GameObject enemyObj = Instantiate(enemyArmyPrefab);
        Vector3 worldPos = location.GetTilemap().CellToWorld(location.tilemapPosition);
        enemyObj.transform.position = worldPos;

        // Generate army composition
        if (template == null)
        {
            template = GenerateRandomArmyTemplate(strengthModifier);
        }

        // Create and configure army
        Army enemyArmy = ArmyTemplateGenerator.CreateArmyFromTemplate(template, location);

        // Configure enemy army controller
        EnemyArmyController controller = enemyObj.GetComponent<EnemyArmyController>();
        if (controller == null)
        {
            controller = enemyObj.AddComponent<EnemyArmyController>();
        }

        controller.Initialize(enemyArmy, location);
        enemyArmies.Add(controller);

        Debug.Log($"Spawned enemy army '{enemyArmy.armyName}' at {location.coordinates} with {enemyArmy.GetTotalTroopCount()} troops");

        return controller;
    }

    ArmyTemplate GenerateRandomArmyTemplate(float strengthModifier)
    {
        // Compare to player army strength
        float playerStrength = CalculateArmyStrength(playerArmy);
        float targetStrength = playerStrength * strengthModifier;

        // Choose a random template type
        ArmyTemplateType templateType = (ArmyTemplateType)Random.Range(0, System.Enum.GetValues(typeof(ArmyTemplateType)).Length);

        return ArmyTemplateGenerator.GenerateScaledTemplate(templateType, targetStrength);
    }

    public float CalculateArmyStrength(Army army)
    {
        if (army == null) return 100f;

        float strength = 0f;
        foreach (var unit in army.units)
        {
            foreach (var troop in unit.troops.Where(t => t.status == TroopStatus.Active))
            {
                strength += GetTroopStrengthValue(troop.troopType);
            }
        }
        return strength;
    }

    float GetTroopStrengthValue(TroopType type)
    {
        switch (type)
        {
            case TroopType.PeasantLevy: return 1f;
            case TroopType.Spearmen: return 2f;
            case TroopType.Archers: return 2.5f;
            case TroopType.Crossbowmen: return 3f;
            case TroopType.Pikemen: return 3.5f;
            case TroopType.Mercenaries: return 4f;
            case TroopType.LightCavalry: return 5f;
            case TroopType.MenAtArms: return 6f;
            case TroopType.Knights: return 10f;
            case TroopType.Siege: return 8f;
            default: return 1f;
        }
    }

    public void RemoveEnemyArmy(EnemyArmyController controller)
    {
        enemyArmies.Remove(controller);
        if (controller != null && controller.gameObject != null)
        {
            Destroy(controller.gameObject);
        }
    }

    // Method to be called when player moves
    public void OnPlayerMoved(HexCell newCell)
    {
        UpdatePlayerArmyLocation(newCell);

        // Check for encounters with enemy armies
        CheckForArmyEncounters(newCell);
    }

    void CheckForArmyEncounters(HexCell playerCell)
    {
        foreach (var enemyController in enemyArmies.ToList())
        {
            if (enemyController.army.currentLocation == playerCell)
            {
                // Trigger battle encounter
                TriggerBattleEncounter(enemyController);
                break; // Only one battle at a time
            }
        }
    }

    void TriggerBattleEncounter(EnemyArmyController enemyController)
    {
        Debug.Log($"Battle encounter! Player army vs {enemyController.army.armyName}");

        // Here you would integrate with your battle system
        // For now, just log the encounter
        float playerStrength = CalculateArmyStrength(playerArmy);
        float enemyStrength = CalculateArmyStrength(enemyController.army);

        Debug.Log($"Player strength: {playerStrength:F0}, Enemy strength: {enemyStrength:F0}");

        // Placeholder battle resolution
        bool playerWins = playerStrength > enemyStrength;
        if (playerWins)
        {
            Debug.Log("Player wins the battle!");
            RemoveEnemyArmy(enemyController);
        }
        else
        {
            Debug.Log("Enemy wins the battle!");
            // Handle player defeat
        }
    }
}

[System.Serializable]
public class ArmyTemplate
{
    public string templateName;
    public ArmyTemplateType templateType;
    public List<UnitComposition> units = new List<UnitComposition>();
    public int minHorses = 5;
    public int maxHorses = 30;
    public float strengthRating = 100f; // Relative strength for scaling
}

[System.Serializable]
public class UnitComposition
{
    public TroopType troopType;
    public int minCount;
    public int maxCount;
    public float weight = 1f; // How likely this unit is to appear
}

public enum ArmyTemplateType
{
    Balanced,
    CavalryHeavy,
    InfantryHeavy,
    ArcherHeavy,
    Elite,
    Militia,
    Mercenary,
    Raiding,
    Siege
}

public static class ArmyTemplateGenerator
{
    public static List<ArmyTemplate> CreateDefaultTemplates()
    {
        var templates = new List<ArmyTemplate>();

        // Balanced Army
        templates.Add(new ArmyTemplate
        {
            templateName = "Balanced Warband",
            templateType = ArmyTemplateType.Balanced,
            strengthRating = 100f,
            minHorses = 10,
            maxHorses = 20,
            units = new List<UnitComposition>
            {
                new UnitComposition { troopType = TroopType.Knights, minCount = 2, maxCount = 5, weight = 1f },
                new UnitComposition { troopType = TroopType.MenAtArms, minCount = 5, maxCount = 12, weight = 1.5f },
                new UnitComposition { troopType = TroopType.Archers, minCount = 8, maxCount = 15, weight = 1.2f },
                new UnitComposition { troopType = TroopType.Spearmen, minCount = 10, maxCount = 20, weight = 1.3f },
                new UnitComposition { troopType = TroopType.PeasantLevy, minCount = 15, maxCount = 30, weight = 1f }
            }
        });

        // Cavalry Heavy
        templates.Add(new ArmyTemplate
        {
            templateName = "Noble Cavalry",
            templateType = ArmyTemplateType.CavalryHeavy,
            strengthRating = 150f,
            minHorses = 20,
            maxHorses = 40,
            units = new List<UnitComposition>
            {
                new UnitComposition { troopType = TroopType.Knights, minCount = 8, maxCount = 15, weight = 2f },
                new UnitComposition { troopType = TroopType.LightCavalry, minCount = 10, maxCount = 20, weight = 2f },
                new UnitComposition { troopType = TroopType.MenAtArms, minCount = 8, maxCount = 15, weight = 1.5f },
                new UnitComposition { troopType = TroopType.Archers, minCount = 5, maxCount = 10, weight = 0.8f }
            }
        });

        // Infantry Heavy
        templates.Add(new ArmyTemplate
        {
            templateName = "Infantry Host",
            templateType = ArmyTemplateType.InfantryHeavy,
            strengthRating = 90f,
            minHorses = 3,
            maxHorses = 10,
            units = new List<UnitComposition>
            {
                new UnitComposition { troopType = TroopType.Pikemen, minCount = 15, maxCount = 30, weight = 2f },
                new UnitComposition { troopType = TroopType.Spearmen, minCount = 20, maxCount = 40, weight = 2f },
                new UnitComposition { troopType = TroopType.Crossbowmen, minCount = 10, maxCount = 20, weight = 1.5f },
                new UnitComposition { troopType = TroopType.MenAtArms, minCount = 3, maxCount = 8, weight = 1f }
            }
        });

        // Elite Army
        templates.Add(new ArmyTemplate
        {
            templateName = "Royal Guard",
            templateType = ArmyTemplateType.Elite,
            strengthRating = 200f,
            minHorses = 25,
            maxHorses = 50,
            units = new List<UnitComposition>
            {
                new UnitComposition { troopType = TroopType.Knights, minCount = 10, maxCount = 20, weight = 2f },
                new UnitComposition { troopType = TroopType.MenAtArms, minCount = 15, maxCount = 25, weight = 2f },
                new UnitComposition { troopType = TroopType.Mercenaries, minCount = 10, maxCount = 20, weight = 1.5f },
                new UnitComposition { troopType = TroopType.Crossbowmen, minCount = 8, maxCount = 15, weight = 1f }
            }
        });

        // Militia
        templates.Add(new ArmyTemplate
        {
            templateName = "Local Militia",
            templateType = ArmyTemplateType.Militia,
            strengthRating = 50f,
            minHorses = 1,
            maxHorses = 5,
            units = new List<UnitComposition>
            {
                new UnitComposition { troopType = TroopType.PeasantLevy, minCount = 30, maxCount = 60, weight = 3f },
                new UnitComposition { troopType = TroopType.Spearmen, minCount = 10, maxCount = 20, weight = 1.5f },
                new UnitComposition { troopType = TroopType.Archers, minCount = 5, maxCount = 15, weight = 1f },
                new UnitComposition { troopType = TroopType.MenAtArms, minCount = 1, maxCount = 3, weight = 0.5f }
            }
        });

        return templates;
    }

    public static ArmyTemplate GenerateScaledTemplate(ArmyTemplateType type, float targetStrength)
    {
        var baseTemplates = CreateDefaultTemplates();
        var baseTemplate = baseTemplates.FirstOrDefault(t => t.templateType == type);

        if (baseTemplate == null)
        {
            baseTemplate = baseTemplates.First(); // Fallback to first template
        }

        float scaleFactor = targetStrength / baseTemplate.strengthRating;
        scaleFactor = Mathf.Clamp(scaleFactor, 0.3f, 3f); // Reasonable limits

        var scaledTemplate = new ArmyTemplate
        {
            templateName = $"{baseTemplate.templateName} (Scaled)",
            templateType = baseTemplate.templateType,
            strengthRating = targetStrength,
            minHorses = Mathf.RoundToInt(baseTemplate.minHorses * scaleFactor),
            maxHorses = Mathf.RoundToInt(baseTemplate.maxHorses * scaleFactor),
            units = new List<UnitComposition>()
        };

        foreach (var unit in baseTemplate.units)
        {
            scaledTemplate.units.Add(new UnitComposition
            {
                troopType = unit.troopType,
                minCount = Mathf.Max(1, Mathf.RoundToInt(unit.minCount * scaleFactor)),
                maxCount = Mathf.Max(1, Mathf.RoundToInt(unit.maxCount * scaleFactor)),
                weight = unit.weight
            });
        }

        return scaledTemplate;
    }

    public static Army CreateArmyFromTemplate(ArmyTemplate template, HexCell location)
    {
        Army army = new Army();
        int horseCount = Random.Range(template.minHorses, template.maxHorses + 1);
        army.Initialize(template.templateName, location, horseCount);

        foreach (var unitComp in template.units)
        {
            // Use weight to determine if this unit type should be included
            if (Random.value <= unitComp.weight)
            {
                int count = Random.Range(unitComp.minCount, unitComp.maxCount + 1);
                if (count > 0)
                {
                    army.AddUnit(unitComp.troopType, count);
                }
            }
        }

        return army;
    }
}