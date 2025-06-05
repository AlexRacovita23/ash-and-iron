using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class HexMovementController : MonoBehaviour
{
    // References to required components
    public HexGrid hexGrid;
    private Camera mainCamera;

    // Current cell where player is located
    private HexCell currentCell;

    // Movement properties
    public float moveSpeed = 5f;
    private bool isMoving = false;
    private Vector3 targetPosition;

    //Fog of War properties
    public Tilemap fogOfWar;
    public int vision = 1;

    // Animation properties
    [Header("Pre-Movement Animation")]
    public GameObject movementArrow; // Added separate GameObject for the arrow
    private SpriteRenderer arrowSpriteRenderer; // Reference to the arrow's sprite renderer
    public Sprite[] animationSprites;
    public float frameDuration = 0.1f;
    private bool isAnimating = false;
    private int currentFrame = 0;

    // Direction properties
    [Header("Direction Settings")]
    public bool rotateToMovementDirection = true;
    [Tooltip("Rotation angle in degrees for each direction (0=E, 1=NE, 2=NW, 3=W, 4=SW, 5=SE)")]
    public float[] directionAngles = { 0f, 60f, 120f, 180f, 240f, 300f };

    void Start()
    {
        // Get reference to main camera
        mainCamera = Camera.main;

        // Get sprite renderer component from the movement arrow
        if (movementArrow != null)
        {
            arrowSpriteRenderer = movementArrow.GetComponent<SpriteRenderer>();
            if (arrowSpriteRenderer == null)
            {
                arrowSpriteRenderer = movementArrow.AddComponent<SpriteRenderer>();
                Debug.LogWarning("SpriteRenderer was missing from movementArrow and has been added automatically.");
            }
            // Hide the arrow initially
            arrowSpriteRenderer.enabled = false;
        }
        else
        {
            Debug.LogError("Movement Arrow reference is missing! Please assign it in the inspector.");
        }

        if (hexGrid == null)
        {
            Debug.LogError("HexGrid reference missing on PlayerMovement script!");
            return;
        }

        // Find the initial cell for the player
        FindInitialPlayerCell();
    }

    void Update()
    {
        // Handle right-click for movement
        if (Input.GetMouseButtonDown(1) && !isMoving && !isAnimating)
        {
            HandleMovementSelection();
        }

        // Perform movement if we're currently moving
        if (isMoving)
        {
            MoveTowardsTarget();
        }
    }

    void FindInitialPlayerCell()
    {
        // Get cell at the player's current position
        currentCell = hexGrid.GetCellAtWorldPosition(transform.position);
        SnapToCell(currentCell);

        if (currentCell == null)
        {
            // If no cell was found, try to find the nearest cell
            float closestDistance = float.MaxValue;

            foreach (HexCell cell in hexGrid.allCells)
            {
                // Get the world position of this cell
                Vector3 cellWorldPos = cell.GetTilemap().CellToWorld(cell.tilemapPosition);
                cellWorldPos.z = 0f; // Ensure we're on the same Z plane

                float distance = Vector3.Distance(transform.position, cellWorldPos);

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    currentCell = cell;
                }
            }

            // Move the player to the center of the found cell
            if (currentCell != null)
            {
                SnapToCell(currentCell);
            }
            else
            {
                Debug.LogError("Could not find any cell for player position!");
            }
        }
    }

    void SnapToCell(HexCell cell)
    {
        Vector3 cellWorldPos = cell.GetTilemap().CellToWorld(cell.tilemapPosition);

        // Center the position within the hex
        cellWorldPos.z = transform.position.z; // Maintain current z position

        // Set player position
        transform.position = cellWorldPos;
    }

    void HandleMovementSelection()
    {
        // Get mouse position in world space
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0; // Ensure we're on the 2D plane

        // Find the cell at this position
        HexCell targetCell = hexGrid.GetCellAtWorldPosition(mouseWorldPos);

        if (targetCell != null && targetCell.isWalkable)
        {
            // Check if the cell is a direct neighbor of the current cell
            if (IsNeighborCell(currentCell, targetCell))
            {
                // Get direction between cells
                int direction = GetDirectionBetweenCells(currentCell, targetCell);

                // Start the animation before movement
                StartCoroutine(PlayMoveAnimation(direction, targetCell));
            }
            else
            {
                Debug.Log("Selected cell is not a direct neighbor");
            }
        }
        else if (targetCell != null)
        {
            Debug.Log("Selected cell is not walkable");
        }
    }

    bool IsNeighborCell(HexCell fromCell, HexCell toCell)
    {
        // Convert both cells to hex coordinates
        HexCoordinates fromCoord = fromCell.coordinates;
        HexCoordinates toCoord = toCell.coordinates;

        // Calculate the difference in coordinates
        int diffQ = toCoord.Q - fromCoord.Q;
        int diffR = toCoord.R - fromCoord.R;
        int diffS = toCoord.S - fromCoord.S;

        // In a hex grid, neighbors differ by exactly one coordinate by ±1
        // The sum of the absolute differences should be 2
        // (Since in cubic coordinates, q + r + s = 0)
        return Mathf.Abs(diffQ) + Mathf.Abs(diffR) + Mathf.Abs(diffS) == 2;
    }

    /// <summary>
    /// Plays the animation sequence and then begins movement to the target cell
    /// </summary>
    IEnumerator PlayMoveAnimation(int direction, HexCell targetCell)
    {
        // Set animating flag
        isAnimating = true;
        currentFrame = 0;

        // Reset arrow position to player position
        if (movementArrow != null)
        {
            movementArrow.transform.position = transform.position;
            movementArrow.transform.rotation = Quaternion.Euler(0, 0, 0);
            // Only rotate the arrow, not the entire player
            if (rotateToMovementDirection)
            {
                movementArrow.transform.rotation = Quaternion.Euler(0, 0, directionAngles[direction]);
            }
            // Enable the arrow sprite
            arrowSpriteRenderer.enabled = true;
        }

        // Calculate offset based on direction (for arrow positioning)
        Vector3 offset = Vector3.zero;
        switch (direction)
        {
            case 0: // East
                offset = new Vector3(0.5f, 0, 0);
                break;
            case 1: // Northeast
                offset = new Vector3(0.25f, 0.5f, 0);
                break;
            case 2: // Northwest
                offset = new Vector3(-0.25f, 0.5f, 0);
                break;
            case 3: // West
                offset = new Vector3(-0.5f, 0, 0);
                break;
            case 4: // Southwest
                offset = new Vector3(-0.25f, -0.5f, 0);
                break;
            case 5: // Southeast
                offset = new Vector3(0.25f, -0.5f, 0);
                break;
        }

        // Position the arrow slightly in the movement direction
        if (movementArrow != null)
        {
            movementArrow.transform.position = transform.position + offset;
        }
        // Play through all sprites in the animation sequence
        while (currentFrame < animationSprites.Length)
        {
            // Set the current sprite on the arrow
            if (arrowSpriteRenderer != null && currentFrame < animationSprites.Length)
            {
                arrowSpriteRenderer.sprite = animationSprites[currentFrame];
            }
            // Check if this is the last frame of animation
            if (currentFrame == animationSprites.Length - 1)
            {
                // Start the movement when the last frame begins
                StartMovementTo(targetCell);
            }
            // Wait for the frame duration
            yield return new WaitForSeconds(frameDuration);
            // Increment frame
            currentFrame++;

            // Check if animation was cancelled
            if (!isAnimating)
                break;
        }
        // Hide the arrow sprite once movement is complete
        if (arrowSpriteRenderer != null)
        {
            arrowSpriteRenderer.enabled = false;
        }
        // Animation complete, clear flag
        isAnimating = false;
    }

    void StartMovementTo(HexCell targetCell)
    {
        // Calculate world position of the target cell
        Vector3 cellWorldPos = targetCell.GetTilemap().CellToWorld(targetCell.tilemapPosition);

        // Set the target position
        targetPosition = cellWorldPos;
        isMoving = true;

        // Update the current cell reference
        currentCell = targetCell;

        Debug.Log($"Moving to {targetCell.coordinates}");
    }

    void MoveTowardsTarget()
    {
        // Calculate movement step
        float step = moveSpeed * Time.deltaTime;

        // Move player towards the target
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, step);

        // Check if we've reached the target
        if (Vector3.Distance(transform.position, targetPosition) < 0.01f)
        {
            // Movement complete
            transform.position = targetPosition;
            isMoving = false;
            UpdateFogOfWar();
        }
    }

    public int GetDirectionBetweenCells(HexCell fromCell, HexCell toCell)
    {
        if (fromCell == null || toCell == null)
            return 0;

        // Calculate coordinate differences
        int diffQ = toCell.coordinates.Q - fromCell.coordinates.Q;
        int diffR = toCell.coordinates.R - fromCell.coordinates.R;

        // Determine direction based on coordinate changes
        // East: (1, 0)
        if (diffQ == 1 && diffR == 0)
            return 0; // East
        // Northeast: (0, 1)
        else if (diffQ == 0 && diffR == 1)
            return 1; // Northeast
        // Northwest: (-1, 1)
        else if (diffQ == -1 && diffR == 1)
            return 2; // Northwest
        // West: (-1, 0)
        else if (diffQ == -1 && diffR == 0)
            return 3; // West
        // Southwest: (0, -1)
        else if (diffQ == 0 && diffR == -1)
            return 4; // Southwest
        // Southeast: (1, -1)
        else if (diffQ == 1 && diffR == -1)
            return 5; // Southeast

        // Fallback (should not happen for adjacent cells)
        Debug.LogWarning("Cells are not adjacent or have unexpected coordinates difference");
        return 0;
    }

    void UpdateFogOfWar()
    {
        Vector3Int currentPlayerTile = fogOfWar.WorldToCell(transform.position);

        //Clear the surrounding tiles
        for (int x = -vision; x < vision; x++)
        {
            for (int y = -vision; y <= vision; y++)
            {
                fogOfWar.SetTile(currentPlayerTile + new Vector3Int(x, y, 0), null);
            }

        }

    }
}