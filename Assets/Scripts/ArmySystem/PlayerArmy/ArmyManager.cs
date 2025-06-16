using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using ArmySystem;
using static UnityEditor.FilePathAttribute;

public class ArmyManager : MonoBehaviour
{
    public static ArmyManager Instance { get; private set; }

    [Header("Player Army")]
    public GameObject playerCharacter; // The object that moves on the hex map
    public Army playerArmy;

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

        ArmyTemplate playerArmyTemplate = new ArmyTemplate
        {
            templateName = "Player Warband",
            templateType = ArmyTemplateType.Balanced,
            minHorses = 10,
            maxHorses = 20,
            units = new List<UnitComposition>
            {
                new UnitComposition { troopType = TroopType.Knights, minCount = 15, maxCount = 20, weight = 1f },
                new UnitComposition { troopType = TroopType.MenAtArms, minCount = 15, maxCount = 20, weight = 1f },
                new UnitComposition { troopType = TroopType.Crossbowmen, minCount = 20, maxCount = 30, weight = 1f },
                new UnitComposition { troopType = TroopType.Pikemen, minCount = 20, maxCount = 30, weight = 1f },
                new UnitComposition { troopType = TroopType.LightCavalry, minCount = 20, maxCount = 30, weight = 1f }
            }
        };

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
                playerArmy.Initialize("Player's Warband", startingCell, 20, 10000, Faction.PlayerKingdom);
                foreach (var unitComp in playerArmyTemplate.units)
                {
                    // Use weight to determine if this unit type should be included
                    if (Random.value <= unitComp.weight)
                    {
                        int count = Random.Range(unitComp.minCount, unitComp.maxCount + 1);
                        if (count > 0)
                        {
                            playerArmy.AddUnit(unitComp.troopType, count);
                        }
                    }
                }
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

    // Method to be called when player moves
    public void OnPlayerMoved(HexCell newCell)
    {
        UpdatePlayerArmyLocation(newCell);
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
            minHorses = 10,
            maxHorses = 20,
            units = new List<UnitComposition>
            {
                new UnitComposition { troopType = TroopType.Knights, minCount = 2, maxCount = 5, weight = 1f },
                new UnitComposition { troopType = TroopType.MenAtArms, minCount = 5, maxCount = 12, weight = 1f },
                new UnitComposition { troopType = TroopType.Archers, minCount = 8, maxCount = 15, weight = 1f },
                new UnitComposition { troopType = TroopType.Spearmen, minCount = 10, maxCount = 20, weight = 1f },
                new UnitComposition { troopType = TroopType.PeasantLevy, minCount = 15, maxCount = 30, weight = 1f }
            }
        });

        // Cavalry Heavy
        templates.Add(new ArmyTemplate
        {
            templateName = "Horse Thieves Band",
            templateType = ArmyTemplateType.CavalryHeavy,
            minHorses = 20,
            maxHorses = 40,
            units = new List<UnitComposition>
            {
                new UnitComposition { troopType = TroopType.LightCavalry, minCount = 10, maxCount = 20, weight = 1f },
                new UnitComposition { troopType = TroopType.PeasantLevy, minCount = 8, maxCount = 16, weight = 1f },
                new UnitComposition { troopType = TroopType.Archers, minCount = 10, maxCount = 15, weight = 0.8f }
            }
        });

        // Infantry Heavy
        templates.Add(new ArmyTemplate
        {
            templateName = "Petty Thieves",
            templateType = ArmyTemplateType.InfantryHeavy,
            minHorses = 3,
            maxHorses = 10,
            units = new List<UnitComposition>
            {
                new UnitComposition { troopType = TroopType.PeasantLevy, minCount = 10, maxCount = 20, weight = 1f },
                new UnitComposition { troopType = TroopType.Spearmen, minCount = 5, maxCount = 10, weight = 1f },
                new UnitComposition { troopType = TroopType.Archers, minCount = 5, maxCount = 10, weight = 1f },
            }
        });

        // Elite Army
        templates.Add(new ArmyTemplate
        {
            templateName = "Deserters",
            templateType = ArmyTemplateType.Elite,
            minHorses = 25,
            maxHorses = 50,
            units = new List<UnitComposition>
            {
                new UnitComposition { troopType = TroopType.LightCavalry, minCount = 10, maxCount = 20, weight = 1f },
                new UnitComposition { troopType = TroopType.MenAtArms, minCount = 20, maxCount = 30, weight = 1f },
                new UnitComposition { troopType = TroopType.Mercenaries, minCount = 15, maxCount = 20, weight = 1f },
                new UnitComposition { troopType = TroopType.Crossbowmen, minCount = 15, maxCount = 20, weight = 1f }
            }
        });

        // Militia
        templates.Add(new ArmyTemplate
        {
            templateName = "Local Militia",
            templateType = ArmyTemplateType.Militia,
            minHorses = 1,
            maxHorses = 5,
            units = new List<UnitComposition>
            {
                new UnitComposition { troopType = TroopType.PeasantLevy, minCount = 30, maxCount = 60, weight = 1f },
                new UnitComposition { troopType = TroopType.Spearmen, minCount = 10, maxCount = 20, weight = 1f },
                new UnitComposition { troopType = TroopType.Archers, minCount = 5, maxCount = 15, weight = 1f },
                new UnitComposition { troopType = TroopType.MenAtArms, minCount = 1, maxCount = 3, weight = 0.5f }
            }
        });

        return templates;
    }

    public static Army CreateArmyFromTemplate(ArmyTemplate template, HexCell location)
    {
        Army army = new Army();
        int horseCount = Random.Range(template.minHorses, template.maxHorses + 1);
        army.Initialize(template.templateName, location, horseCount, 10000, Faction.NeutralKingdom);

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