using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using ArmySystem;
using System;

public class BattleManager : MonoBehaviour, ITimeDependent
{
    public static BattleManager Instance { get; private set; }

    [Header("Battle Management")]
    private List<Battle> activeBattles = new List<Battle>();
    private List<Army> armiesWaitingForBattle = new List<Army>();
    private Dictionary<HexCell, List<Army>> armiesByLocation = new Dictionary<HexCell, List<Army>>();

    // Track arrival order for determining initiator
    private Dictionary<HexCell, List<Army>> arrivalOrderByLocation = new Dictionary<HexCell, List<Army>>();

    [Header("UI Reference")]
    public BattleUI battleUI;

    [Header("UI Management")]
    public PlayerArmyUI playerArmyUI;
    public EnemyArmyUI enemyArmyUI;
    public HexGridInteraction hexGridInteraction;

    private bool isPlayerInBattle = false;
    public bool IsPlayerInBattle => isPlayerInBattle;

    // Currently viewed battle
    private Battle currentViewedBattle;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Debug.Log("BattleManager initialized and ready");
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // Register with time manager
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.RegisterTimeDependent(this);
        }
    }

    void OnDestroy()
    {
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.UnregisterTimeDependent(this);
        }
    }

    private bool ShouldArmyRetreat(BattleArmy battleArmy)
    {
        return battleArmy.isRetreating || battleArmy.GetAverageBattleMorale() <= 20f ||
               battleArmy.GetActiveTroopCount() == 0;
    }

    // Called whenever an army moves to a new location
    public void RegisterArmyLocation(Army army, HexCell location)
    {
        // Remove from previous location
        RemoveArmyFromLocation(army);

        // Add to new location
        if (!armiesByLocation.ContainsKey(location))
        {
            armiesByLocation[location] = new List<Army>();
        }
        armiesByLocation[location].Add(army);
        // Track arrival order
        if (!arrivalOrderByLocation.ContainsKey(location))
        {
            arrivalOrderByLocation[location] = new List<Army>();
        }
        arrivalOrderByLocation[location].Add(army);

        // Check for battles at this location
        CheckForBattles(location);
    }

    public void RemoveArmyFromLocation(Army army)
    {
        foreach (var kvp in armiesByLocation.ToList())
        {
            if (kvp.Value.Contains(army))
            {
                kvp.Value.Remove(army);
                if (kvp.Value.Count == 0)
                {
                    armiesByLocation.Remove(kvp.Key);
                }
            }
        }
        // Also remove from arrival order tracking
        foreach (var kvp in arrivalOrderByLocation.ToList())
        {
            if (kvp.Value.Contains(army))
            {
                kvp.Value.Remove(army);
                if (kvp.Value.Count == 0)
                {
                    arrivalOrderByLocation.Remove(kvp.Key);
                }
            }
        }
    }

    private void CheckForBattles(HexCell location)
    {
        if (!armiesByLocation.ContainsKey(location) || armiesByLocation[location].Count < 2)
            return;

        var armiesAtLocation = armiesByLocation[location];

        // Check if any armies are already in battle
        var availableArmies = armiesAtLocation.Where(a => !IsArmyInBattle(a) && !armiesWaitingForBattle.Contains(a)).ToList();

        // Debug log for multiple armies on same tile
        if (armiesAtLocation.Count > 1)
        {
            Debug.Log($"[BATTLE MANAGER] {armiesAtLocation.Count} armies on tile {location.coordinates}:");
            foreach (var army in armiesAtLocation)
            {
                Debug.Log($"  - {army.armyName} ({army.faction}) - In Battle: {IsArmyInBattle(army)}, Waiting: {armiesWaitingForBattle.Contains(army)}");
            }
        }

        if (availableArmies.Count < 2)
        {
            if (armiesAtLocation.Count >= 2)
            {
                Debug.Log($"[BATTLE MANAGER] Not enough available armies for battle at {location.coordinates} (some may be in battle or waiting)");
            }
            return;
        }

        // Find pairs of armies at war
        for (int i = 0; i < availableArmies.Count; i++)
        {
            for (int j = i + 1; j < availableArmies.Count; j++)
            {
                var army1 = availableArmies[i];
                var army2 = availableArmies[j];

                if (FactionRelations.AreFactionsAtWar(army1.faction, army2.faction))
                {
                    // Found armies at war - they will fight at next time update
                    if (!armiesWaitingForBattle.Contains(army1))
                        armiesWaitingForBattle.Add(army1);
                    if (!armiesWaitingForBattle.Contains(army2))
                        armiesWaitingForBattle.Add(army2);

                    Debug.Log($"Battle will commence between {army1.armyName} ({army1.faction}) and {army2.armyName} ({army2.faction}) at {location.coordinates}");
                    return; // Only one battle per location at a time
                }
            }
        }
    }

    private bool IsArmyInBattle(Army army)
    {
        return activeBattles.Any(b => b.initiator.originalArmy == army || b.defender.originalArmy == army);
    }

    // ITimeDependent implementation
    public void OnTimeUpdate(DateTime newTime)
    {
        // Start pending battles
        StartPendingBattles();

        // Process active battles every 30 game minutes
        foreach (var battle in activeBattles.ToList())
        {
            if (battle.isActive)
            {
                var timeSinceBattleStart = (newTime - battle.battleStartTime).TotalMinutes;
                if (timeSinceBattleStart >= battle.currentPhase * 30)
                {
                    // Time for next battle phase
                    battle.ProcessBattlePhase();

                    // Update UI if this is the viewed battle
                    if (battle == currentViewedBattle && battleUI != null)
                    {
                        battleUI.UpdateBattleDisplay();

                        // PAUSE TIME again for player to select new tactics
                        if (GameTimeManager.Instance != null && battle.isActive)
                        {
                            GameTimeManager.Instance.Pause();
                        }
                    }

                    // Remove finished battles
                    if (!battle.isActive)
                    {
                        EndBattle(battle);
                    }
                }
            }
        }
    }

    private void StartPendingBattles()
    {
        if (armiesWaitingForBattle.Count < 2)
            return;

        // Group armies by location
        var armiesByLoc = new Dictionary<HexCell, List<Army>>();
        foreach (var army in armiesWaitingForBattle)
        {
            if (army.currentLocation != null)
            {
                if (!armiesByLoc.ContainsKey(army.currentLocation))
                    armiesByLoc[army.currentLocation] = new List<Army>();
                armiesByLoc[army.currentLocation].Add(army);
            }
        }

        // Start battles at each location
        foreach (var kvp in armiesByLoc)
        {
            var location = kvp.Key;
            var armies = kvp.Value;

            if (armies.Count >= 2)
            {
                // Find first pair at war
                for (int i = 0; i < armies.Count; i++)
                {
                    for (int j = i + 1; j < armies.Count; j++)
                    {
                        if (FactionRelations.AreFactionsAtWar(armies[i].faction, armies[j].faction))
                        {
                            StartBattle(armies[i], armies[j], location);
                            armiesWaitingForBattle.Remove(armies[i]);
                            armiesWaitingForBattle.Remove(armies[j]);
                            goto NextLocation; // Only one battle per location
                        }
                    }
                }
            }
        NextLocation:;
        }
    }

    private void StartBattle(Army army1, Army army2, HexCell location)
    {
        // Stop any ongoing movements at current position
        if (army1 == ArmyManager.Instance.GetPlayerArmy())
        {
            var playerPathfinding = ArmyManager.Instance.playerCharacter?.GetComponent<HexPathfindingController>();
            playerPathfinding?.StopMovementForBattle();
        }
        else
        {
            // Find enemy army GameObject and stop movement
            var enemyObj = EnemyArmyManager.Instance?.GetEnemyArmyGameObject(army1);
            if (enemyObj != null)
            {
                var enemyPathfinding = enemyObj.GetComponent<EnemyPathfindingController>();
                enemyPathfinding?.StopMovementForBattle();
            }
        }

        if (army2 == ArmyManager.Instance.GetPlayerArmy())
        {
            var playerPathfinding = ArmyManager.Instance.playerCharacter?.GetComponent<HexPathfindingController>();
            playerPathfinding?.StopMovementForBattle();
        }
        else
        {
            // Find enemy army GameObject and stop movement
            var enemyObj = EnemyArmyManager.Instance?.GetEnemyArmyGameObject(army2);
            if (enemyObj != null)
            {
                var enemyPathfinding = enemyObj.GetComponent<EnemyPathfindingController>();
                enemyPathfinding?.StopMovementForBattle();
            }
        }

        // Determine initiator based on arrival order
        Army initiator = army1;
        Army defender = army2;

        if (arrivalOrderByLocation.ContainsKey(location))
        {
            var arrivalOrder = arrivalOrderByLocation[location];
            int army1Index = arrivalOrder.IndexOf(army1);
            int army2Index = arrivalOrder.IndexOf(army2);

            // The army that arrived second (higher index) is the initiator
            if (army2Index > army1Index)
            {
                initiator = army2;
                defender = army1;
                Debug.Log($"{army2.armyName} arrived second and initiates the battle against {army1.armyName}");
            }
            else
            {
                initiator = army1;
                defender = army2;
                Debug.Log($"{army1.armyName} arrived second and initiates the battle against {army2.armyName}");
            }
        }

        var battle = new Battle(initiator, defender, location);
        activeBattles.Add(battle);

        Debug.Log($"Battle started! {initiator.armyName} (initiator) vs {defender.armyName} (defender) at {location.coordinates}!");

        // Open battle UI if player is involved
        if (army1 == ArmyManager.Instance.GetPlayerArmy() || army2 == ArmyManager.Instance.GetPlayerArmy())
        {
            isPlayerInBattle = true;
            // Close UI panels when battle starts
            CloseUIForBattle();

            ShowBattleUI(battle);

            // PAUSE TIME when player battle starts
            if (GameTimeManager.Instance != null)
            {
                GameTimeManager.Instance.SetPlayerBattleState(true);
                GameTimeManager.Instance.Pause();
            }
        }
    }

    private void EndBattle(Battle battle)
    {
        activeBattles.Remove(battle);

        // Handle army locations after battle
        var location = battle.battleLocation;
        var army1 = battle.initiator.originalArmy;
        var army2 = battle.defender.originalArmy;

        // Check if armies should be removed
        bool army1Defeated = battle.initiator.GetActiveTroopCount() == 0 ||
                            army1.GetTotalTroopCount() == 0;
        bool army2Defeated = battle.defender.GetActiveTroopCount() == 0 ||
                            army2.GetTotalTroopCount() == 0;

        // Remove defeated/retreated armies from location
        if (army1Defeated || ShouldArmyRetreat(battle.initiator))
        {
            RemoveArmyFromLocation(army1);

            // If army is completely defeated, remove it from the game
            if (army1Defeated)
            {
                RemoveDefeatedArmy(army1);
            }
        }

        if (army2Defeated || ShouldArmyRetreat(battle.defender))
        {
            RemoveArmyFromLocation(army2);

            // If army is completely defeated, remove it from the game
            if (army2Defeated)
            {
                RemoveDefeatedArmy(army2);
            }
        }
        // Check if any waiting armies can now fight
        CheckForBattles(location);

        // Close UI if this was the viewed battle
        if (battle == currentViewedBattle)
        {
            if (battleUI != null)
                battleUI.HideBattlePanel();
            currentViewedBattle = null;

            var playerArmy = ArmyManager.Instance.GetPlayerArmy();
            if (army1 == playerArmy || army2 == playerArmy)
            {
                // Player battle ended - re-enable UI
                isPlayerInBattle = false;
            }

            // RESUME TIME when battle ends
            if (GameTimeManager.Instance != null)
            {
                GameTimeManager.Instance.SetPlayerBattleState(false);
                GameTimeManager.Instance.Resume();
            }
        }
    }
    private void CloseUIForBattle()
    {
        // Close PlayerArmyUI main panel and sub-panels
        if (playerArmyUI != null)
        {
            if (playerArmyUI.mainPanel != null)
                playerArmyUI.mainPanel.SetActive(false);

            if (playerArmyUI.allTroopsPanel != null)
                playerArmyUI.allTroopsPanel.SetActive(false);
        }

        // Close EnemyArmyUI panels
        if (enemyArmyUI != null)
        {
            if (enemyArmyUI.quickInfoPanel != null)
                enemyArmyUI.quickInfoPanel.SetActive(false);

            if (enemyArmyUI.detailedInfoPanel != null)
                enemyArmyUI.detailedInfoPanel.SetActive(false);

            // Clear selected army so it doesn't interfere
            enemyArmyUI.HideQuickInfoFromExternalClick();
        }

        // Close HexGridInteraction cell info panel
        if (hexGridInteraction != null)
        {
            if (hexGridInteraction.cellInfoPanel != null)
                hexGridInteraction.cellInfoPanel.SetActive(false);
        }
    }
    public bool CanOpenUI()
    {
        return !isPlayerInBattle;
    }

    private void RemoveDefeatedArmy(Army defeatedArmy)
    {
        // Don't remove player army
        if (defeatedArmy == ArmyManager.Instance.GetPlayerArmy())
        {
            Debug.Log("Player army defeated but not removed from game");
            return;
        }

        // Remove enemy army from the game
        if (EnemyArmyManager.Instance != null)
        {
            EnemyArmyManager.Instance.RemoveEnemyArmy(defeatedArmy);
            Debug.Log($"Enemy army {defeatedArmy.armyName} has been completely defeated and removed from the game!");
        }

        // Unregister from time manager
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.UnregisterTimeDependent(defeatedArmy);
        }
    }

    private void ShowBattleUI(Battle battle)
    {
        currentViewedBattle = battle;
        if (battleUI != null)
        {
            battleUI.ShowBattle(battle);
        }
    }

    public void OnHourUpdate(DateTime newTime) { }
    public void OnDayUpdate(DateTime newTime) { }
    public void OnPause() { }
    public void OnResume() { }

    public void SelectTacticForCurrentBattle(BattleArmy army, BattleTactic tactic)
    {
        if (currentViewedBattle != null && currentViewedBattle.isActive)
        {
            army.currentTactic = tactic;
            army.hasSelectedTactic = true;
            Debug.Log($"{army.originalArmy.armyName} selected tactic: {tactic}");

            // Check if both armies have selected tactics (or if it's AI turn)
            bool bothSelected = currentViewedBattle.initiator.hasSelectedTactic &&
                               currentViewedBattle.defender.hasSelectedTactic;

            if (bothSelected)
            {
                // RESUME TIME for 30 minutes when both have selected
                if (GameTimeManager.Instance != null)
                {
                    GameTimeManager.Instance.Resume();
                }
            }
        }
    }

    public Battle GetCurrentBattle()
    {
        return currentViewedBattle;
    }

    public List<Battle> GetAllBattles()
    {
        return new List<Battle>(activeBattles);
    }
}