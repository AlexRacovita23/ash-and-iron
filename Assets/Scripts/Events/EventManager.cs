using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System;
using ArmySystem;
using UnityEngine.Tilemaps;

public class EventTileManager : MonoBehaviour
{
    public static EventTileManager Instance { get; private set; }

    [Header("Event Tile Configuration")]
    [SerializeField] private TileBase foodEventTile;
    [SerializeField] private TileBase campQualityEventTile;
    [SerializeField] private TileBase fogOfWarEventTile;
    [SerializeField] private TileBase troopReinforcementEventTile;

    [Header("Horse Event Configuration")]
    [SerializeField] private float horseEventChance = 0.05f; // 5% chance
    [SerializeField] private int horseEventCooldownDays = 7;
    private DateTime lastHorseEventTime;

    [Header("Troop Reinforcement Configuration")]
    [SerializeField] private TroopType reinforcementTroopType = TroopType.Spearmen;
    [SerializeField] private int reinforcementMinCount = 5;
    [SerializeField] private int reinforcementMaxCount = 10;

    [Header("Event UI")]
    [SerializeField] private GameObject eventPanel;
    [SerializeField] private TextMeshProUGUI eventTitleText;
    [SerializeField] private TextMeshProUGUI eventDescriptionText;
    [SerializeField] private Button acknowledgeButton;

    // Track visited tiles to ensure one-time events
    private HashSet<Vector3Int> visitedEventTiles = new HashSet<Vector3Int>();
    private HashSet<Vector3Int> visitedHorseTiles = new HashSet<Vector3Int>();
    private int campEventCount = 2;
    private int medicEventCount = 2;

    // Track if an event is currently being displayed
    private bool isEventActive = false;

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
        if (eventPanel != null)
            eventPanel.SetActive(false);

        if (acknowledgeButton != null)
            acknowledgeButton.onClick.AddListener(AcknowledgeEvent);

        // Initialize last horse event time to allow first event
        if (GameTimeManager.Instance != null)
            lastHorseEventTime = GameTimeManager.Instance.CurrentGameTime.AddDays(-horseEventCooldownDays);
    }

    public void CheckForEventTile(HexCell cell)
    {
        if (cell == null || isEventActive) return;

        Vector3Int tilePos = cell.tilemapPosition;
        TileBase currentTile = cell.GetTilemap().GetTile(tilePos);

        if (currentTile == null) return;

        // Check for one-time events
        if (!visitedEventTiles.Contains(tilePos))
        {
            if (currentTile == foodEventTile)
            {
                TriggerFoodEvent(tilePos);
                return;
            }
            else if (currentTile == campQualityEventTile)
            {
                TriggerCampQualityEvent(tilePos);
                return;
            }
            else if (currentTile == fogOfWarEventTile)
            {
                TriggerFogOfWarEvent(tilePos);
                return;
            }
            else if (currentTile == troopReinforcementEventTile)
            {
                TriggerTroopReinforcementEvent(tilePos);
                return;
            }
        }

        // Check for horse event (5% chance with cooldown)
        CheckForHorseEvent(tilePos);
    }

    private void TriggerFoodEvent(Vector3Int tilePos)
    {
        visitedEventTiles.Add(tilePos);

        Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
        if (playerArmy == null) return;

        playerArmy.AddFood(5000f);

        ShowEventUI(
            "Supply Cache Found!",
            "Your scouts have discovered a hidden supply cache containing preserved food.\n\n+5000 Food added to your supplies."
        );
    }

    private void TriggerCampQualityEvent(Vector3Int tilePos)
    {
        visitedEventTiles.Add(tilePos);

        Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
        if (playerArmy == null) return;

        if (UnityEngine.Random.value <= 0.5 && campEventCount > 0)
        {
            playerArmy.armyCampQuality += 0.1f;
            campEventCount--;
            ShowEventUI(
                "Expert Camp Followers Join!",
                $"A group of experienced camp followers has joined your army, improving camp conditions.\n\nCamp Quality increased to {playerArmy.armyCampQuality:F1}"
            );
        }
        else if (medicEventCount > 0)
        {
            playerArmy.armyMedicModifier += 0.1f;
            medicEventCount--;
            ShowEventUI(
                "Field Medics Join!",
                $"Skilled field medics have joined your army, improving medical care.\n\nMedic Quality increased to {playerArmy.armyMedicModifier:F1}"
            );
        }
    }

    private void TriggerFogOfWarEvent(Vector3Int tilePos)
    {
        visitedEventTiles.Add(tilePos);

        HexPathfindingController pathfinding = ArmyManager.Instance.playerCharacter?.GetComponent<HexPathfindingController>();
        if (pathfinding == null) return;

        pathfinding.visionRange += 3;

        ShowEventUI(
            "Scout Tower Discovered!",
            "You've found an abandoned scout tower with maps of the surrounding area.\n\nVision range permanently increased by 3!"
        );
    }

    private void TriggerTroopReinforcementEvent(Vector3Int tilePos)
    {
        visitedEventTiles.Add(tilePos);

        Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
        if (playerArmy == null) return;

        int troopCount = UnityEngine.Random.Range(reinforcementMinCount, reinforcementMaxCount + 1);

        // Check if we already have a unit of this type
        Unit existingUnit = playerArmy.units.Find(u => u.troopType == reinforcementTroopType);

        if (existingUnit != null)
        {
            // Add troops to existing unit
            for (int i = 0; i < troopCount; i++)
            {
                Troop newTroop = new Troop();
                newTroop.Initialize(reinforcementTroopType);
                newTroop.parentUnit = existingUnit;
                existingUnit.troops.Add(newTroop);
            }
        }
        else
        {
            // Create new unit
            playerArmy.AddUnit(reinforcementTroopType, troopCount);
        }

        string troopTypeName = GetTroopTypeName(reinforcementTroopType);
        ShowEventUI(
            "Reinforcements Arrive!",
            $"Local militia have decided to join your cause!\n\n+{troopCount} {troopTypeName} added to your army."
        );
    }

    private void CheckForHorseEvent(Vector3Int tilePos)
    {
        // Skip if already visited this tile for horses
        if (visitedHorseTiles.Contains(tilePos)) return;

        // Check cooldown
        if (GameTimeManager.Instance != null)
        {
            TimeSpan timeSinceLastEvent = GameTimeManager.Instance.CurrentGameTime - lastHorseEventTime;
            if (timeSinceLastEvent.TotalDays < horseEventCooldownDays)
                return;
        }

        // Roll for horse event
        if (UnityEngine.Random.value <= horseEventChance)
        {
            visitedHorseTiles.Add(tilePos);
            lastHorseEventTime = GameTimeManager.Instance.CurrentGameTime;

            Army playerArmy = ArmyManager.Instance.GetPlayerArmy();
            if (playerArmy == null) return;

            playerArmy.AddHorses(10);

            ShowEventUI(
                "Wild Horses Found!",
                "Your scouts have found and captured a small herd of wild horses!\n\n+10 Horses added to your army."
            );
        }
    }

    private void ShowEventUI(string title, string description)
    {
        if (eventPanel == null || eventTitleText == null || eventDescriptionText == null)
        {
            Debug.LogError("Event UI components not properly assigned!");
            return;
        }

        isEventActive = true;

        // Pause the game
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.Pause();
        }

        // Set UI text
        eventTitleText.text = title;
        eventDescriptionText.text = description;

        // Show panel
        eventPanel.SetActive(true);
    }

    private void AcknowledgeEvent()
    {
        if (eventPanel != null)
            eventPanel.SetActive(false);

        isEventActive = false;

        // Resume the game
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.Resume();
        }
    }

    private string GetTroopTypeName(TroopType type)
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

    // Method to check if an event is currently being displayed
    public bool IsEventActive()
    {
        return isEventActive;
    }
}