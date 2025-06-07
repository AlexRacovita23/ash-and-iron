using UnityEngine;
using TMPro;
using System.Linq;
using ArmySystem;
using System;

public class EnemyArmyController : MonoBehaviour, ITimeDependent
{
    [System.NonSerialized] // Don't serialize army to prevent crashes
    public Army army;
    [System.NonSerialized] // Don't serialize hex cell
    public HexCell currentCell;

    [Header("AI Behavior")]
    public float movementCooldown = 24f; // Hours between moves
    private float lastMoveTime;
    public bool isAggressive = true;
    public float detectionRange = 2f; // Hex cells

    [Header("Visual")]
    public SpriteRenderer armySprite;
    public TextMeshPro armyLabel;

    void Start()
    {
        SetupClickDetection();
    }

    void SetupClickDetection()
    {
        // Add collider for click detection if missing
        CircleCollider2D collider = GetComponent<CircleCollider2D>();
        if (collider == null)
        {
            collider = gameObject.AddComponent<CircleCollider2D>();
            collider.radius = 0.8f;
            collider.isTrigger = true;
        }

        // Ensure sprite renderer exists
        if (armySprite == null)
        {
            armySprite = GetComponent<SpriteRenderer>();
            if (armySprite == null)
            {
                armySprite = gameObject.AddComponent<SpriteRenderer>();
                // Set a default sprite if you have one
                armySprite.color = Color.red;
            }
        }
    }

    public void Initialize(Army armyData, HexCell startingCell)
    {
        army = armyData;
        currentCell = startingCell;
        lastMoveTime = 0f;

        // Set up visuals
        if (armySprite == null)
        {
            armySprite = GetComponent<SpriteRenderer>();
            if (armySprite == null)
            {
                armySprite = gameObject.AddComponent<SpriteRenderer>();
            }
        }

        if (armyLabel == null)
        {
            GameObject labelObj = new GameObject("ArmyLabel");
            labelObj.transform.SetParent(transform);
            labelObj.transform.localPosition = Vector3.up * 0.5f;
            armyLabel = labelObj.AddComponent<TextMeshPro>();
            armyLabel.text = army.armyName;
            armyLabel.fontSize = 2f;
            armyLabel.alignment = TextAlignmentOptions.Center;
        }

        // Register with time manager if available
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.RegisterTimeDependent(this);
        }

        UpdateVisuals();
    }

    void UpdateVisuals()
    {
        if (armyLabel != null)
        {
            armyLabel.text = $"{army.armyName}\n({army.GetTotalTroopCount()} troops)";
        }

        // Color coding based on army strength
        if (armySprite != null)
        {
            float strength = ArmyManager.Instance != null ?
                ArmyManager.Instance.CalculateArmyStrength(army) : 100f;

            if (strength < 50f)
                armySprite.color = Color.yellow; // Weak
            else if (strength < 150f)
                armySprite.color = Color.red; // Normal
            else
                armySprite.color = Color.magenta; // Strong
        }
    }
    public void OnHourUpdate(DateTime newTime)
    {

    }
    public void OnDayUpdate(DateTime newTime)
    {

    }
    public void OnTimeUpdate(System.DateTime newTime)
    {
        // Simple AI: move occasionally
        float gameHours = GameTimeManager.Instance != null ?
            GameTimeManager.Instance.GetGameHoursPassed(System.DateTime.Now.AddHours(-lastMoveTime)) : 24f;

        if (gameHours >= movementCooldown)
        {
            TryMove();
            lastMoveTime = 0f;
        }
    }

    public void OnPause()
    {
        // Handle pause state if needed
    }

    public void OnResume()
    {
        // Handle resume state if needed
    }

    public void ProcessTimeUpdate(System.DateTime currentTime)
    {
        OnTimeUpdate(currentTime);
    }

    void TryMove()
    {
        if (currentCell == null) return;

        var neighbors = currentCell.GetWalkableNeighbors();
        if (neighbors.Count > 0)
        {
            HexCell newCell = neighbors[UnityEngine.Random.Range(0, neighbors.Count)];
            MoveTo(newCell);
        }
    }

    public void MoveTo(HexCell newCell)
    {
        currentCell = newCell;
        army.currentLocation = newCell;

        Vector3 worldPos = newCell.GetTilemap().CellToWorld(newCell.tilemapPosition);
        transform.position = worldPos;

        UpdateVisuals();
    }

    void OnDestroy()
    {
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.UnregisterTimeDependent(this);
        }
    }
}