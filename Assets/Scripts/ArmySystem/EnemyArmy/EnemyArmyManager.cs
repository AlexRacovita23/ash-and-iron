using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.Linq;
using ArmySystem;

public class EnemyArmyManager : MonoBehaviour
{
    public static EnemyArmyManager Instance { get; private set; }

    [Header("Enemy Army Configuration")]
    public GameObject enemyArmyPrefab; // Prefab similar to player army but with different sprite
    public Transform gridTransform; // Reference to Grid gameobject to parent enemy armies
    public HexGrid hexGrid; // Reference to hex grid for spawning locations

    [Header("Spawn Configuration")]
    public TileBase spawnLocationTile; // The specific tile sprite to spawn near
    public int maxSpawnDistance = 2; // Maximum distance from spawn tile
    public int minEnemyArmies = 3;
    public int maxEnemyArmies = 8;

    [Header("Enemy Names Pool")]
    public List<string> enemyArmyNames = new List<string>
    {
        "Marauding Warband",
        "Iron Wolves",
        "Black Banner Company",
        "Crimson Raiders",
        "Northern Reapers",
        "Desert Scorpions",
        "Mountain Eagles",
        "Storm Riders",
        "Shadow Legion",
        "Wild Hunt"
    };

    // Active enemy armies
    private List<GameObject> enemyArmies = new List<GameObject>();
    private List<Army> enemyArmyComponents = new List<Army>();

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
        // Wait a frame to ensure everything is initialized
        Invoke(nameof(SpawnEnemyArmies), 0.1f);
    }

    public void SpawnEnemyArmies()
    {
        if (enemyArmyPrefab == null)
        {
            Debug.LogError("Enemy Army Prefab not assigned!");
            return;
        }

        if (hexGrid == null)
        {
            Debug.LogError("HexGrid reference not assigned!");
            return;
        }

        if (gridTransform == null)
        {
            Debug.LogError("Grid Transform reference not assigned!");
            return;
        }

        // Find spawn locations
        List<HexCell> spawnLocations = FindSpawnLocations();

        if (spawnLocations.Count == 0)
        {
            Debug.LogWarning("No valid spawn locations found for enemy armies!");
            return;
        }

        // Determine number of armies to spawn
        int armiesToSpawn = Random.Range(minEnemyArmies, maxEnemyArmies + 1);
        armiesToSpawn = Mathf.Min(armiesToSpawn, spawnLocations.Count);

        // Spawn armies
        for (int i = 0; i < armiesToSpawn; i++)
        {
            HexCell spawnLocation = spawnLocations[Random.Range(0, spawnLocations.Count)];
            spawnLocations.Remove(spawnLocation); // Prevent multiple armies on same cell

            SpawnEnemyArmy(spawnLocation);
        }

        Debug.Log($"Spawned {armiesToSpawn} enemy armies");
    }

    private List<HexCell> FindSpawnLocations()
    {
        List<HexCell> validLocations = new List<HexCell>();

        if (spawnLocationTile == null)
        {
            Debug.LogWarning("Spawn location tile not set, using random walkable cells");
            // Fallback: use random walkable cells
            validLocations = hexGrid.allCells.Where(cell => cell.isWalkable).ToList();
            return validLocations;
        }

        // Find cells with the specified tile
        List<HexCell> spawnTileCells = new List<HexCell>();

        foreach (HexCell cell in hexGrid.allCells)
        {
            Tilemap tilemap = cell.GetTilemap();
            if (tilemap != null && tilemap.GetTile(cell.tilemapPosition) == spawnLocationTile)
            {
                spawnTileCells.Add(cell);
            }
        }

        // Find cells near spawn tiles
        foreach (HexCell spawnCell in spawnTileCells)
        {
            // Add cells within spawn distance
            for (int distance = 0; distance <= maxSpawnDistance; distance++)
            {
                List<HexCell> cellsAtDistance = GetCellsAtDistance(spawnCell, distance);
                foreach (HexCell cell in cellsAtDistance)
                {
                    if (cell.isWalkable && !validLocations.Contains(cell))
                    {
                        validLocations.Add(cell);
                    }
                }
            }
        }

        return validLocations;
    }

    private List<HexCell> GetCellsAtDistance(HexCell center, int distance)
    {
        List<HexCell> result = new List<HexCell>();

        if (distance == 0)
        {
            result.Add(center);
            return result;
        }

        // Use BFS to find cells at exact distance
        Queue<(HexCell cell, int dist)> queue = new Queue<(HexCell, int)>();
        HashSet<HexCell> visited = new HashSet<HexCell>();

        queue.Enqueue((center, 0));
        visited.Add(center);

        while (queue.Count > 0)
        {
            var (currentCell, currentDist) = queue.Dequeue();

            if (currentDist == distance)
            {
                result.Add(currentCell);
                continue;
            }

            if (currentDist < distance)
            {
                foreach (HexCell neighbor in currentCell.GetAllNeighbors())
                {
                    if (neighbor != null && !visited.Contains(neighbor))
                    {
                        visited.Add(neighbor);
                        queue.Enqueue((neighbor, currentDist + 1));
                    }
                }
            }
        }

        return result;
    }

    private void SpawnEnemyArmy(HexCell spawnLocation)
    {
        // Instantiate enemy army
        GameObject enemyArmyObj = Instantiate(enemyArmyPrefab, gridTransform);

        // Position it at the spawn location
        Vector3 worldPos = spawnLocation.GetTilemap().CellToWorld(spawnLocation.tilemapPosition);
        worldPos.z = enemyArmyObj.transform.position.z; // Maintain Z position
        enemyArmyObj.transform.position = worldPos;

        // Get components
        EnemyPathfindingController pathfindingController = enemyArmyObj.GetComponent<EnemyPathfindingController>();
        EnemyArmyController enemyController = enemyArmyObj.GetComponent<EnemyArmyController>();

        if (pathfindingController == null)
        {
            Debug.LogError("Enemy army prefab missing EnemyPathfindingController!");
            Destroy(enemyArmyObj);
            return;
        }

        if (enemyController == null)
        {
            Debug.LogError("Enemy army prefab missing EnemyArmyController!");
            Destroy(enemyArmyObj);
            return;
        }

        // Setup pathfinding controller
        pathfindingController.hexGrid = hexGrid;


        // Generate army composition
        ArmyTemplate template = GetRandomTemplate();
        Army enemyArmy = ArmyTemplateGenerator.CreateArmyFromTemplate(template, spawnLocation);

        // Set army name
        string armyName = GetRandomArmyName();
        enemyArmy.armyName = armyName;
        enemyArmyObj.name = $"EnemyArmy_{armyName}";
        // Assign faction - 70% chance to be enemy, 30% neutral
        //enemyArmy.faction = Random.value < 0.7f ? Faction.EnemyKingdom : Faction.NeutralKingdom;
        enemyArmy.faction = Faction.EnemyKingdom; // Always enemy for now

        // Initialize enemy controller
        enemyController.Initialize(enemyArmy, spawnLocation);

        // Add to tracking lists
        enemyArmies.Add(enemyArmyObj);
        enemyArmyComponents.Add(enemyArmy);

        Debug.Log($"Spawned enemy army '{armyName}' at {spawnLocation.coordinates} with {enemyArmy.GetTotalTroopCount()} troops");
    }

    private ArmyTemplate GetRandomTemplate()
    {
        var templates = ArmyTemplateGenerator.CreateDefaultTemplates();
        return templates[Random.Range(0, templates.Count)];
    }

    private string GetRandomArmyName()
    {
        if (enemyArmyNames.Count == 0)
        {
            return $"Enemy Army {Random.Range(1000, 9999)}";
        }

        return enemyArmyNames[Random.Range(0, enemyArmyNames.Count)];
    }

    // Public methods for external access
    public List<Army> GetAllEnemyArmies()
    {
        return new List<Army>(enemyArmyComponents);
    }

    public GameObject GetEnemyArmyGameObject(Army army)
    {
        int index = enemyArmyComponents.IndexOf(army);
        if (index >= 0 && index < enemyArmies.Count)
        {
            return enemyArmies[index];
        }
        return null;
    }

    public void RemoveEnemyArmy(Army army)
    {
        int index = enemyArmyComponents.IndexOf(army);
        if (index >= 0)
        {
            if (index < enemyArmies.Count)
            {
                Destroy(enemyArmies[index]);
                enemyArmies.RemoveAt(index);
            }
            enemyArmyComponents.RemoveAt(index);
        }
    }

    // Method to manually spawn an enemy army at a specific location (for testing)
    public void SpawnEnemyArmyAt(HexCell location, ArmyTemplateType templateType = ArmyTemplateType.Balanced)
    {
        if (location != null && location.isWalkable)
        {
            var templates = ArmyTemplateGenerator.CreateDefaultTemplates();
            var template = templates.FirstOrDefault(t => t.templateType == templateType) ?? templates[0];

            SpawnEnemyArmy(location);
        }
    }
}