using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class HexGrid : MonoBehaviour
{
    // References to your tilemaps
    public Tilemap waterTilemap;
    public Tilemap hillTilemap;
    public Tilemap mountainTilemap;
    public Tilemap impassableMountainTilemap;
    public Tilemap baseTilemap;

    [Header("Impassable Tile Sprites")]
    public List<TileBase> impassableTiles = new List<TileBase>();

    // Debug visualization
    public bool showDebugLabels = true;
    public Transform debugLabelsParent;

    // HexCell parent
    public Transform HexCellParent;

    // Dictionary to store cells by coordinates
    private Dictionary<Vector3Int, HexCell> cellsByPosition = new Dictionary<Vector3Int, HexCell>();
    private Dictionary<HexCoordinates, HexCell> cellsByCoordinates = new Dictionary<HexCoordinates, HexCell>();

    // Lists of cells organized by type
    public List<HexCell> allCells = new List<HexCell>();
    public List<HexCell> waterCells = new List<HexCell>();
    public List<HexCell> hillCells = new List<HexCell>();
    public List<HexCell> mountainCells = new List<HexCell>();
    public List<HexCell> impassableMountainCells = new List<HexCell>();
    public List<HexCell> baseCells = new List<HexCell>();

    void Awake()
    {
        if (debugLabelsParent == null)
        {
            debugLabelsParent = new GameObject("DebugLabels").transform;
            debugLabelsParent.SetParent(transform);
        }
        if(HexCellParent == null)
        {
            HexCellParent = new GameObject("HexCells").transform;
            HexCellParent.SetParent(transform);
        }

        // Make sure all required tilemaps are assigned
        if (waterTilemap && hillTilemap && mountainTilemap &&
            impassableMountainTilemap && baseTilemap)
        {
            InitializeGrid();
        }
        else
        {
            Debug.LogError("Missing tilemap references in HexGrid!");
        }
    }

    void InitializeGrid()
    {
        // First clear any existing data
        cellsByPosition.Clear();
        cellsByCoordinates.Clear();
        allCells.Clear();
        waterCells.Clear();
        hillCells.Clear();
        mountainCells.Clear();
        impassableMountainCells.Clear();
        baseCells.Clear();

        // Process each tilemap in order
        ProcessTilemap(waterTilemap, TilemapType.Water, waterCells);
        ProcessTilemap(hillTilemap, TilemapType.Hill, hillCells);
        ProcessTilemap(mountainTilemap, TilemapType.Mountain, mountainCells);
        ProcessTilemap(impassableMountainTilemap, TilemapType.ImpassableMountain, impassableMountainCells);
        ProcessTilemap(baseTilemap, TilemapType.Base, baseCells);

        // After all cells are created, connect neighbors
        ConnectNeighbors();

        Debug.Log($"Initialized hex grid with {allCells.Count} cells");
    }

    void ProcessTilemap(Tilemap tilemap, TilemapType type, List<HexCell> cellList)
    {
        // Get bounds of the tilemap
        tilemap.CompressBounds();
        BoundsInt bounds = tilemap.cellBounds;

        for (int x = bounds.min.x; x < bounds.max.x; x++)
        {
            for (int y = bounds.min.y; y < bounds.max.y; y++)
            {
                Vector3Int tilePos = new Vector3Int(x, y, 0);

                // Check if there's a tile at this position
                if (tilemap.HasTile(tilePos))
                {
                    TileBase tile = tilemap.GetTile(tilePos);

                    // Convert to hex coordinates (assuming pointy-top hex grid)
                    HexCoordinates hexCoord = ConvertToHexCoordinates(tilePos);

                    // Create cell
                    GameObject cellObj = new GameObject($"HexCell_{type}_{x}_{y}");
                    cellObj.transform.SetParent(HexCellParent);
                    HexCell cell = cellObj.AddComponent<HexCell>();

                    // Initialize the cell
                    cell.Initialize(type, tilePos, hexCoord);
                    cell.SetTilemap(tilemap);

                    if (IsImpassableTile(tile))
                    {
                        cell.isWalkable = false;
                        cell.movementCost = 0f; // No movement through impassable tiles
                        Debug.Log($"Marked cell at {hexCoord} as impassable due to specific tile sprite");
                    }

                    // Add to collections
                    cellsByPosition[tilePos] = cell;
                    cellsByCoordinates[hexCoord] = cell;
                    allCells.Add(cell);
                    cellList.Add(cell);

                    // Create debug label if enabled
                    if (showDebugLabels)
                    {
                        cell.CreateDebugLabel(debugLabelsParent);
                    }
                }
            }
        }
    }


    bool IsImpassableTile(TileBase tile)
    {
        if (tile == null || impassableTiles == null || impassableTiles.Count == 0)
            return false;

        // Check if this tile is in our list of impassable tiles
        return impassableTiles.Contains(tile);
    }

    HexCoordinates ConvertToHexCoordinates(Vector3Int tilePos)
    {
        // Convert from offset coords to axial coords
        int q = tilePos.x - (tilePos.y - (tilePos.y & 1)) / 2;
        int r = tilePos.y;

        return new HexCoordinates(q, r);
    }


    void ConnectNeighbors()
    {

        // Define the 6 neighbor directions in axial coordinates (q,r)
        // These represent the 6 directions around a hex
        Vector2Int[] directions = new Vector2Int[]
        {
                new Vector2Int(1, 0),   // East
                new Vector2Int(0, 1),  // Northeast
                new Vector2Int(-1, 1),  // Northwest
                new Vector2Int(-1, 0),  // West
                new Vector2Int(0, -1),  // Southwest
                new Vector2Int(1, -1)    // Southeast
        };
        // For each cell, determine its neighbors
        foreach (HexCell cell in allCells)
        {
            // Check each direction for a neighbor
            for (int i = 0; i < 6; i++)
            {
                // Calculate the neighbor's coordinates
                int neighborQ = cell.coordinates.Q + directions[i].x;
                int neighborR = cell.coordinates.R + directions[i].y;

                // Create neighbor coordinates
                HexCoordinates neighborCoords = new HexCoordinates(neighborQ, neighborR);

                // Try to get the neighbor from our collection
                if (cellsByCoordinates.TryGetValue(neighborCoords, out HexCell neighbor))
                {
                    // Add the neighbor to this cell's neighbors list
                    cell.AddNeighbor(i, neighbor);
                }
            }
        }
    }

    // Get a cell at world position (for mouse clicks)
    public HexCell GetCellAtWorldPosition(Vector3 worldPosition)
    {
        // Find which tilemap was clicked first
        Tilemap[] tilemaps = new Tilemap[]
        {
            waterTilemap,
            hillTilemap,
            mountainTilemap,
            impassableMountainTilemap,
            baseTilemap
        };

        foreach (Tilemap tilemap in tilemaps)
        {
            Vector3Int cellPos = tilemap.WorldToCell(worldPosition);

            // Check if we have a cell at this position
            if (tilemap.HasTile(cellPos) && cellsByPosition.TryGetValue(cellPos, out HexCell cell))
            {
                return cell;
            }
        }

        return null;
    }

    // Get a cell by hex coordinates
    public HexCell GetCellByCoordinates(HexCoordinates coordinates)
    {
        if (cellsByCoordinates.TryGetValue(coordinates, out HexCell cell))
        {
            return cell;
        }
        return null;
    }
}