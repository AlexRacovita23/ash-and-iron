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

    // Optional UI elements for editing cell properties
    public Slider elevationSlider;
    public Toggle walkableToggle;
    public TMP_InputField resourceInput;

    void Start()
    {
        mainCamera = Camera.main;

        // Validate UI components
        ValidateUIComponents();

        // Hide cell info panel initially
        if (cellInfoPanel) cellInfoPanel.SetActive(false);

        // Hook up UI event listeners
        if (elevationSlider)
            elevationSlider.onValueChanged.AddListener(OnElevationChanged);

        if (walkableToggle)
            walkableToggle.onValueChanged.AddListener(OnWalkableChanged);

        if (resourceInput)
            resourceInput.onEndEdit.AddListener(OnResourceChanged);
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

        // Log missing optional UI components as warnings
        if (elevationSlider == null)
        {
            Debug.LogWarning("Elevation Slider reference is missing on HexGridInteraction!");
        }

        if (walkableToggle == null)
        {
            Debug.LogWarning("Walkable Toggle reference is missing on HexGridInteraction!");
        }

        if (resourceInput == null)
        {
            Debug.LogWarning("Resource Input reference is missing on HexGridInteraction!");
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
        // Get mouse position in world space
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0; // Ensure we're on the 2D plane

        // Find the cell at this position
        HexCell cell = hexGrid.GetCellAtWorldPosition(mouseWorldPos);

        if (cell != null)
        {
            SelectCell(cell);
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

            // If using Canvas Group, check alpha
            CanvasGroup cg = cellInfoPanel.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                Debug.Log("Panel CanvasGroup alpha: " + cg.alpha + ", interactable: " + cg.interactable);
                cg.alpha = 1;
                cg.interactable = true;
                cg.blocksRaycasts = true;
            }
        }
        else
        {
            Debug.LogError("Cannot show cell info panel - reference is null");
        }

        // Log for debugging
        Debug.Log($"Selected cell: {cell.coordinates}, Type: {cell.tilemapType}, Walkable: {cell.isWalkable}");

        // Force update the UI again after a short delay (sometimes helps with UI refresh issues)
        Invoke("UpdateCellInfoUI", 0.05f);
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

        // Update UI controls without triggering their events
        if (elevationSlider)
        {
            elevationSlider.SetValueWithoutNotify(selectedCell.elevation);
        }

        if (walkableToggle)
        {
            walkableToggle.SetIsOnWithoutNotify(selectedCell.isWalkable);
        }

        if (resourceInput)
        {
            resourceInput.SetTextWithoutNotify(selectedCell.resourceAmount.ToString());
        }

        // Force UI refresh
        if (cellInfoPanel)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(cellInfoPanel.GetComponent<RectTransform>());
        }
    }

    // UI Event Handlers
    void OnElevationChanged(float value)
    {
        if (selectedCell != null)
        {
            selectedCell.elevation = Mathf.RoundToInt(value);
            UpdateCellInfoUI();
        }
    }

    void OnWalkableChanged(bool value)
    {
        if (selectedCell != null)
        {
            selectedCell.isWalkable = value;
            UpdateCellInfoUI();
        }
    }

    void OnResourceChanged(string value)
    {
        if (selectedCell != null && int.TryParse(value, out int resources))
        {
            selectedCell.resourceAmount = resources;
            UpdateCellInfoUI();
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