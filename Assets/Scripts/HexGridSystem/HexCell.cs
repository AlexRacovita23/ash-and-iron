using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class HexCell : MonoBehaviour
{
    // Core data
    public HexCoordinates coordinates;

    // Tilemap properties
    public TilemapType tilemapType;
    public Vector3Int tilemapPosition;

    // Basic properties
    public int elevation;
    public HexCellType cellType;
    public bool isWalkable = true;
    public bool isRevealed = false;

    // Resources and gameplay properties
    public int resourceAmount;
    public float movementCost = 1f;
    public int defenseBonus = 0;

    // References to tilemaps
    private Tilemap associatedTilemap;

    // Neighbor cells - array of 6 neighbors (can be null if no neighbor in that direction)
    // Index corresponds to direction: 0=E, 1=NE, 2=NW, 3=W, 4=SW, 5=SE
    public HexCell[] neighbors = new HexCell[6];

    public void Initialize(TilemapType type, Vector3Int tilePos, HexCoordinates coords)
    {
        tilemapType = type;
        tilemapPosition = tilePos;
        coordinates = coords;

        // Set default properties based on type
        SetDefaultPropertiesForType(type);
    }

    private void SetDefaultPropertiesForType(TilemapType type)
    {
        switch (type)
        {
            case TilemapType.Water:
                cellType = HexCellType.Water;
                isWalkable = false;
                movementCost = 2f;
                elevation = 0;
                break;

            case TilemapType.Hill:
                cellType = HexCellType.Hill;
                isWalkable = true;
                movementCost = 1.5f;
                defenseBonus = 1;
                elevation = 1;
                break;

            case TilemapType.Mountain:
                cellType = HexCellType.Mountain;
                isWalkable = true;
                movementCost = 2f;
                defenseBonus = 2;
                elevation = 2;
                break;

            case TilemapType.ImpassableMountain:
                cellType = HexCellType.ImpassableMountain;
                isWalkable = false;
                movementCost = 0f;
                defenseBonus = 0;
                elevation = 3;
                break;

            case TilemapType.Base:
            default:
                cellType = HexCellType.Grass;
                isWalkable = true;
                movementCost = 1f;
                defenseBonus = 0;
                elevation = 0;
                break;
        }
    }

    public void SetTilemap(Tilemap tilemap)
    {
        associatedTilemap = tilemap;
    }

    public Tilemap GetTilemap()
    {
        return associatedTilemap;
    }
    // Add a neighbor cell at the specified direction index
    public void AddNeighbor(int direction, HexCell neighbor)
    {
        if (direction >= 0 && direction < 6)
        {
            neighbors[direction] = neighbor;
        }
        else
        {
            Debug.LogError($"Invalid neighbor direction: {direction}");
        }
    }

    // Get a neighbor at the specified direction
    public HexCell GetNeighbor(int direction)
    {
        if (direction >= 0 && direction < 6)
        {
            return neighbors[direction];
        }
        return null;
    }

    // Get all neighbors (may include null entries if no neighbor in that direction)
    public HexCell[] GetAllNeighbors()
    {
        return neighbors;
    }

    // Get only walkable neighbors
    public List<HexCell> GetWalkableNeighbors()
    {
        List<HexCell> walkableNeighbors = new List<HexCell>();

        for (int i = 0; i < 6; i++)
        {
            if (neighbors[i] != null && neighbors[i].isWalkable)
            {
                walkableNeighbors.Add(neighbors[i]);
            }
        }

        return walkableNeighbors;
    }

    // This will be called to highlight a cell when selected
    public void HighlightCell(bool highlight)
    {
        if (associatedTilemap != null)
        {
            // Clear any existing tile flags to allow color modification
            associatedTilemap.SetTileFlags(tilemapPosition, TileFlags.None);

            if (highlight)
            {
                // Create a bright yellow tint for highlighting
                // The 0.8f value maintains some of the original tile color
                associatedTilemap.SetColor(tilemapPosition, new Color(1f, 1f, 0.5f, 1f));
            }
            else
            {
                // Reset to default color (pure white with no tint)
                associatedTilemap.SetColor(tilemapPosition, Color.white);
            }
        }
    }

    // For debugging purposes - visually shows cell coordinates
    public void CreateDebugLabel(Transform parent)
    {
        GameObject labelObj = new GameObject("CellLabel");
        labelObj.transform.SetParent(parent);

        // Convert tilemap position to world position
        Vector3 worldPos = associatedTilemap.CellToWorld(tilemapPosition);
        labelObj.transform.position = worldPos + new Vector3(0.5f, 0.5f, 0);

        TextMesh textMesh = labelObj.AddComponent<TextMesh>();
        textMesh.text = coordinates.ToString();
        textMesh.fontSize = 4;
        textMesh.alignment = TextAlignment.Center;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.color = Color.black;

        // Scale the text to be easily readable
        labelObj.transform.localScale = new Vector3(0.1f, 0.1f, 1f);
    }
}

// Tilemap type enum that matches your existing tilemaps
public enum TilemapType
{
    Water,
    Hill,
    Mountain,
    ImpassableMountain,
    Base
}

// Cell type enum
public enum HexCellType
{
    Grass,
    Water,
    Hill,
    Mountain,
    ImpassableMountain,
    Desert,
    Forest,
    Custom
}