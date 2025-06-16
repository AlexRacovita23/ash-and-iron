using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HexGridInteraction : MonoBehaviour
{
    public HexGrid hexGrid;
    private Camera mainCamera;

    // Currently selected cell
    private HexCell selectedCell;

    // UI references for displaying cell info
    public GameObject cellInfoPanel;
    public TextMeshProUGUI cellInfoText;

    void Start()
    {
        mainCamera = Camera.main;

        // Validate UI components
        ValidateUIComponents();

        // Hide cell info panel initially
        if (cellInfoPanel) cellInfoPanel.SetActive(false);
    }

    private void ValidateUIComponents()
    {
        if (hexGrid == null)
        {
            Debug.LogError("HexGrid reference is missing on HexGridInteraction!");
        }

        if (cellInfoPanel == null)
        {
            Debug.LogError("Cell Info Panel reference is missing on HexGridInteraction!");
        }

        if (cellInfoText == null)
        {
            Debug.LogWarning("Cell Info Text reference is missing on HexGridInteraction!");
        }
    }

    void Update()
    {
        // Handle cell selection with mouse click
        if (Input.GetMouseButtonDown(0))
        {
            HandleCellSelection();
        }
    }

    void HandleCellSelection()
    {
        // Check if player is in battle - if so, don't allow cell selection
        if (BattleManager.Instance != null && !BattleManager.Instance.CanOpenUI())
        {
            Debug.Log("Cannot inspect hex cells during battle!");
            return;
        }
        // Get mouse position in world space
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0; // Ensure we're on the 2D plane

        // Find the cell at this position
        HexCell cell = hexGrid.GetCellAtWorldPosition(mouseWorldPos);

        if (cell != null)
        {
            // Check if clicking on the same cell that's already selected
            if (selectedCell == cell)
            {
                // Deselect the current cell
                DeselectCell();
            }
            else
            {
                // Select the new cell
                SelectCell(cell);
            }
        }
    }

    void SelectCell(HexCell cell)
    {
        // Deselect previous cell if any
        if (selectedCell != null)
        {
            selectedCell.HighlightCell(false);
        }

        // Select new cell
        selectedCell = cell;
        selectedCell.HighlightCell(true);

        // Update UI
        UpdateCellInfoUI();

        // Show cell info panel
        if (cellInfoPanel)
        {
            cellInfoPanel.SetActive(true);

            // Ensure the panel is actually visible in the hierarchy
            Debug.Log("Cell info panel active state: " + cellInfoPanel.activeSelf);
        }
        else
        {
            Debug.LogError("Cannot show cell info panel - reference is null");
        }

        // Log for debugging
        Debug.Log($"Selected cell: {cell.coordinates}, Type: {cell.tilemapType}, Walkable: {cell.isWalkable}");
    }
    void DeselectCell()
    {
        // Deselect current cell if any
        if (selectedCell != null)
        {
            selectedCell.HighlightCell(false);
            selectedCell = null;
        }

        // Hide cell info panel
        if (cellInfoPanel)
        {
            cellInfoPanel.SetActive(false);
        }

        Debug.Log("Cell deselected - info panel hidden");
    }

    void UpdateCellInfoUI()
    {
        if (selectedCell == null)
        {
            Debug.LogWarning("Trying to update UI with null selected cell");
            return;
        }

        // Update text display
        if (cellInfoText)
        {
            string infoText = $"Hex Coordinates: {selectedCell.coordinates.Q}, {selectedCell.coordinates.R}\n" +
                              $"Tilemap Position: ({selectedCell.tilemapPosition.x}, {selectedCell.tilemapPosition.y}, {selectedCell.tilemapPosition.z})\n" +
                              $"World Position: {selectedCell.GetTilemap().CellToWorld(selectedCell.tilemapPosition)}\n" +
                              $"Type: {selectedCell.tilemapType}\n" +
                              $"Cell Type: {selectedCell.cellType}\n" +
                              $"Elevation: {selectedCell.elevation}\n" +
                              $"Walkable: {selectedCell.isWalkable}\n" +
                              $"Movement Cost: {selectedCell.movementCost}\n" +
                              $"Resources: {selectedCell.resourceAmount}\n" +
                              $"Defense: {selectedCell.defenseBonus}\n";
            for(int i = 0; i < selectedCell.neighbors.Length; i++)
            {
                if (selectedCell.neighbors[i] != null)
                {
                    infoText += $"Neighbor {i}: {selectedCell.neighbors[i].coordinates}\n";
                }
            }
            cellInfoText.text = infoText;
            Debug.Log("Updated cell info text to: " + infoText);
        }
        else
        {
            Debug.LogWarning("Cannot update cell info text - reference is null");
        }

        // Force UI refresh
        if (cellInfoPanel)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(cellInfoPanel.GetComponent<RectTransform>());
        }
    }
    // Template for UI function to change type
    public void SetCellTypeGrass()
    {
        if (selectedCell != null)
        {
            selectedCell.cellType = HexCellType.Grass;
            UpdateCellInfoUI();
        }
    }
}