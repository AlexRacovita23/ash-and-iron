using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ArmySystem
{
    // NEW: Add these enums for the new food system
    public enum SupplyLevel
    {
        Starving = 0,    // 0.6x food requirement
        Low = 1,         // 0.8x food requirement  
        Normal = 2,      // 1.0x food requirement
        WellSupplied = 3 // 1.2x food requirement
    }

    public enum MovementState
    {
        Stationary,
        Marching
    }

    [System.Serializable]
    public class Army : ITimeDependent
    {
        public int armyID;
        public string armyName;
        [System.NonSerialized] // Don't serialize HexCell reference
        public HexCell currentLocation;
        [System.NonSerialized] // Fix potential serialization issues
        public List<Unit> units = new List<Unit>();

        // Horse management
        public int totalHorses = 0;
        public int horsesInUse = 0;
        public int availableHorses => totalHorses - horsesInUse;

        // Army-wide modifiers
        public float armyMedicModifier = 1f;
        public float armyCampQuality = 1f;
        public float armySupplyStatus = 1f; // 0 = starving, 0.5 = low, 1 = normal, 1.5 = well-supplied

        // NEW: Food System
        public float totalFood = 1000f; // Army's food pool
        public SupplyLevel currentSupplyLevel = SupplyLevel.Normal;
        public SupplyLevel pendingSupplyLevel = SupplyLevel.Normal;
        public DateTime supplyChangeDate;
        public bool isSupplyChangeInProgress = false;
        public int daysUntilSupplyChange = 0;

        // NEW: Movement and Fatigue
        public MovementState movementState = MovementState.Stationary;

        // Battle history for morale calculations
        public int recentWins = 0;
        public int recentLosses = 0;
        [System.NonSerialized] // Don't serialize queue
        private Queue<BattleResult> battleHistory = new Queue<BattleResult>();
        private const int BATTLE_HISTORY_DAYS = 30;

        public void Initialize(string name, HexCell startingLocation, int startingHorses = 0, float startingFood = 1000f)
        {
            armyName = name;
            currentLocation = startingLocation;
            armyID = UnityEngine.Random.Range(1000, 9999);
            totalHorses = startingHorses;
            totalFood = startingFood; // NEW: Set starting food

            if (GameTimeManager.Instance != null)
            {
                GameTimeManager.Instance.RegisterTimeDependent(this);
            }
        }

        // NEW: Supply Management Methods
        public bool TryChangeSupplyLevel(SupplyLevel newLevel)
        {
            if (isSupplyChangeInProgress)
            {
                Debug.Log($"Cannot change supply level - change already in progress. {daysUntilSupplyChange} days remaining.");
                return false;
            }

            if (newLevel == currentSupplyLevel)
            {
                Debug.Log("Supply level is already at the requested level.");
                return false;
            }

            pendingSupplyLevel = newLevel;
            isSupplyChangeInProgress = true;
            daysUntilSupplyChange = 2;

            if (GameTimeManager.Instance != null)
            {
                supplyChangeDate = GameTimeManager.Instance.CurrentGameTime.AddDays(2);
            }

            Debug.Log($"Supply level change initiated. Will change from {currentSupplyLevel} to {pendingSupplyLevel} in 2 days.");
            return true;
        }

        private void ProcessSupplyChange()
        {
            if (isSupplyChangeInProgress && daysUntilSupplyChange <= 0)
            {
                currentSupplyLevel = pendingSupplyLevel;
                isSupplyChangeInProgress = false;
                daysUntilSupplyChange = 0;

                Debug.Log($"Supply level changed to {currentSupplyLevel}. Combat effectiveness will be updated.");

                // Update all troops' combat effectiveness
                foreach (var unit in units)
                {
                    foreach (var troop in unit.troops.Where(t => t.status == TroopStatus.Active))
                    {
                        troop.RecalculateStats();
                    }
                }
            }
        }

        public float GetSupplyMultiplier()
        {
            switch (currentSupplyLevel)
            {
                case SupplyLevel.Starving: return 0.6f;
                case SupplyLevel.Low: return 0.8f;
                case SupplyLevel.Normal: return 1.0f;
                case SupplyLevel.WellSupplied: return 1.2f;
                default: return 1.0f;
            }
        }

        public float GetCombatEffectivenessModifier()
        {
            switch (currentSupplyLevel)
            {
                case SupplyLevel.Starving: return 0.7f;    // 30% reduction
                case SupplyLevel.Low: return 0.85f;        // 15% reduction
                case SupplyLevel.Normal: return 1.0f;      // No change
                case SupplyLevel.WellSupplied: return 1.15f; // 15% bonus
                default: return 1.0f;
            }
        }

        // NEW: Daily Food Distribution
        private void DistributeFood()
        {
            float supplyMultiplier = GetSupplyMultiplier();

            // Get all troops sorted by priority (strongest first)
            var allTroops = units.SelectMany(u => u.troops)
                               .Where(t => t.status == TroopStatus.Active)
                               .OrderByDescending(t => GetTroopPriority(t.troopType))
                               .ThenByDescending(t => t.rank)
                               .ToList();

            float totalFoodNeeded = 0f;

            // Calculate total food needed for current supply level
            foreach (var troop in allTroops)
            {
                totalFoodNeeded += troop.GetBaseFoodRequirement() * supplyMultiplier;
            }

            Debug.Log($"Army {armyName}: Need {totalFoodNeeded:F1} food for {currentSupplyLevel} supply level. Have {totalFood:F1} food.");

            if (totalFood >= totalFoodNeeded)
            {
                // We have enough food - distribute normally
                totalFood -= totalFoodNeeded;

                foreach (var troop in allTroops)
                {
                    troop.lastFoodReceived = troop.GetBaseFoodRequirement() * supplyMultiplier;
                    troop.hunger = Mathf.Max(0, troop.hunger - 20f); // Well-fed troops lose hunger
                }
            }
            else
            {
                // Not enough food - distribute what we can, prioritizing high-value troops
                float remainingFood = totalFood;
                totalFood = 0;

                foreach (var troop in allTroops)
                {
                    float neededFood = troop.GetBaseFoodRequirement() * supplyMultiplier;

                    if (remainingFood >= neededFood)
                    {
                        // This troop gets full rations
                        remainingFood -= neededFood;
                        troop.lastFoodReceived = neededFood;
                        troop.hunger = Mathf.Max(0, troop.hunger - 20f);
                    }
                    else if (remainingFood > 0)
                    {
                        // Partial rations
                        troop.lastFoodReceived = remainingFood;
                        float hungerReduction = (remainingFood / neededFood) * 15f;
                        troop.hunger = Mathf.Max(0, troop.hunger - hungerReduction);
                        remainingFood = 0;
                    }
                    else
                    {
                        // No food left
                        troop.lastFoodReceived = 0;
                        troop.hunger += 15f; // Increase hunger significantly
                    }
                }

                Debug.Log($"Army {armyName}: Insufficient food! Some troops are going hungry.");
            }
        }

        private int GetTroopPriority(TroopType type)
        {
            switch (type)
            {
                case TroopType.Knights: return 100;
                case TroopType.MenAtArms: return 90;
                case TroopType.LightCavalry: return 80;
                case TroopType.Mercenaries: return 75;
                case TroopType.Siege: return 70;
                case TroopType.Crossbowmen: return 60;
                case TroopType.Pikemen: return 50;
                case TroopType.Archers: return 45;
                case TroopType.Spearmen: return 40;
                case TroopType.PeasantLevy: return 10;
                default: return 1;
            }
        }

        // NEW: Fatigue Management
        public void SetMovementState(MovementState newState)
        {
            if (movementState != newState)
            {
                movementState = newState;
                Debug.Log($"Army {armyName} movement state changed to: {movementState}");
            }
        }

        private void ProcessHourlyFatigueUpdate()
        {
            if (GameTimeManager.Instance == null) return;

                float fatigueChange = 5f; // 5/100 fatigue per hour
                foreach (var unit in units)
                {
                    foreach (var troop in unit.troops.Where(t => t.status == TroopStatus.Active))
                    {
                        if (movementState == MovementState.Marching)
                        {
                            // Gain fatigue while marching
                            troop.AddFatigue(fatigueChange);
                        }
                        else // Stationary
                        {
                            // Lose fatigue while stationary (recovery)
                            troop.fatigue = Mathf.Max(0, troop.fatigue - fatigueChange);
                        }
                    }
                }
                Debug.Log($"Army {armyName}: Hourly fatigue update. State: {movementState}");
        }

        public void AddUnit(TroopType type, int count)
        {
            Unit unit = new Unit();
            unit.Initialize(type, count, this);
            units.Add(unit);

            // Redistribute horses after adding new units
            RedistributeHorses();
        }

        public void AddFood(float amount) // NEW: Add food method
        {
            totalFood += amount;
            Debug.Log($"Added {amount} food to army {armyName}. Total food: {totalFood:F1}");
        }

        public void AddHorses(int horseCount)
        {
            totalHorses += horseCount;
            RedistributeHorses();
        }

        public void RemoveHorses(int horseCount)
        {
            totalHorses = Mathf.Max(0, totalHorses - horseCount);
            RedistributeHorses();
        }

        public void RedistributeHorses()
        {
            // First, clear all current horse allocations
            foreach (var unit in units)
            {
                foreach (var troop in unit.troops)
                {
                    troop.hasHorse = false;
                    troop.RecalculateStats();
                }
            }
            horsesInUse = 0;

            // Get all troops that need horses, sorted by priority
            var troopsNeedingHorses = GetTroopsNeedingHorses();
            var availableHorsesToDistribute = totalHorses;

            // Phase 1: Allocate horses to troops that require them (cavalry, knights, etc.)
            foreach (var troop in troopsNeedingHorses.Where(t => t.requiredHorses > 0))
            {
                if (availableHorsesToDistribute >= troop.requiredHorses)
                {
                    troop.hasHorse = true;
                    availableHorsesToDistribute -= troop.requiredHorses;
                    horsesInUse += troop.requiredHorses;
                    troop.RecalculateStats();
                }
            }

            // Phase 2: Allocate excess horses to slowest troops without horses
            var troopsWithoutHorses = units.SelectMany(u => u.troops)
                .Where(t => t.status == TroopStatus.Active && !t.hasHorse && t.requiredHorses == 0)
                .OrderBy(t => t.GetBaseMovementSpeed())
                .ToList();

            foreach (var troop in troopsWithoutHorses)
            {
                if (availableHorsesToDistribute > 0)
                {
                    troop.hasHorse = true;
                    availableHorsesToDistribute--;
                    horsesInUse++;
                    troop.RecalculateStats();
                }
            }

            Debug.Log($"Army {armyName}: {horsesInUse}/{totalHorses} horses allocated. {availableHorses} horses available.");
        }

        private List<Troop> GetTroopsNeedingHorses()
        {
            // Priority order: Knights > Men-at-Arms > Light Cavalry > Others
            var allTroops = units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active).ToList();

            return allTroops.OrderByDescending(t => GetHorsePriority(t.troopType))
                           .ThenByDescending(t => t.rank)
                           .ToList();
        }

        private int GetHorsePriority(TroopType type)
        {
            switch (type)
            {
                case TroopType.Knights: return 100;
                case TroopType.MenAtArms: return 90;
                case TroopType.LightCavalry: return 80;
                case TroopType.Siege: return 70; // Need horses for equipment transport
                default: return 0;
            }
        }

        public int GetTotalTroopCount()
        {
            return units.Sum(u => u.GetAliveCount());
        }

        public float GetAverageMovementSpeed()
        {
            if (units.Count == 0) return 1f;

            float totalWeight = 0f;
            float weightedSpeed = 0f;

            foreach (var unit in units)
            {
                int count = unit.GetAliveCount();
                totalWeight += count;
                weightedSpeed += unit.GetMovementSpeed() * count;
            }

            return totalWeight > 0 ? weightedSpeed / totalWeight : 1f;
        }

        public void OnTimeUpdate(DateTime newTime)
        {
            // Clean up empty units
            units.RemoveAll(u => u.GetAliveCount() == 0);

            // Redistribute horses if troops died/deserted
            RedistributeHorses();
        }
        public void OnHourUpdate(DateTime newTime)
        {
            // Process hourly fatigue updates
            ProcessHourlyFatigueUpdate();
        }
        public void OnDayUpdate(DateTime newTime)
        {
            // Process daily updates for all troops
            if (isSupplyChangeInProgress)
            {
                TimeSpan timeSinceChange = newTime - supplyChangeDate.AddDays(-2);
                daysUntilSupplyChange = 2 - (int)timeSinceChange.TotalDays;

                if (daysUntilSupplyChange <= 0)
                {
                    ProcessSupplyChange();
                }
            }
            foreach (var unit in units)
            {
                unit.ProcessDailyUpdate(this);
            }

            // Daily food distribution
            DistributeFood();

            Debug.Log($"Army {armyName}: Daily update processed at {newTime:yyyy-MM-dd}");
        }

        public void OnPause() { }
        public void OnResume() { }

        public void RecordBattleResult(bool victory, float casualties)
        {
            var result = new BattleResult
            {
                victory = victory,
                date = GameTimeManager.Instance.CurrentGameTime,
                casualtyRate = casualties
            };

            battleHistory.Enqueue(result);

            // Remove old battle results
            while (battleHistory.Count > 0 &&
                   (GameTimeManager.Instance.CurrentGameTime - battleHistory.Peek().date).TotalDays > BATTLE_HISTORY_DAYS)
            {
                battleHistory.Dequeue();
            }

            // Update recent wins/losses
            recentWins = battleHistory.Count(b => b.victory);
            recentLosses = battleHistory.Count(b => !b.victory);
        }

        public string GetHorseStatusReport()
        {
            var troopsWithHorses = units.SelectMany(u => u.troops).Count(t => t.hasHorse && t.status == TroopStatus.Active);
            var troopsNeedingHorses = units.SelectMany(u => u.troops).Count(t => t.requiredHorses > 0 && !t.hasHorse && t.status == TroopStatus.Active);

            return $"Horses: {horsesInUse}/{totalHorses} in use. {troopsWithHorses} mounted troops. {troopsNeedingHorses} troops lacking required horses.";
        }

        // NEW: Supply status report
        public string GetSupplyStatusReport()
        {
            string report = $"Supply Level: {currentSupplyLevel}";

            if (isSupplyChangeInProgress)
            {
                report += $" -> {pendingSupplyLevel} (in {daysUntilSupplyChange} days)";
            }

            report += $"\nFood: {totalFood:F1} units";
            report += $"\nMovement State: {movementState}";

            return report;
        }

        private struct BattleResult
        {
            public bool victory;
            public DateTime date;
            public float casualtyRate;
        }
    }

    [System.Serializable]
    public class Unit
    {
        public string unitName;
        public TroopType troopType;
        [System.NonSerialized] // Fix circular reference
        public List<Troop> troops = new List<Troop>();
        [System.NonSerialized] // NEW: Reference to parent army
        public Army parentArmy;

        // Unit-specific properties
        public float unitCohesion = 1f; // How well the unit fights together
        public bool hasVeteranLeader = false;

        // Formation stats
        private float baseMovementSpeed;

        public void Initialize(TroopType type, int count, Army parentArmy)
        {
            this.parentArmy = parentArmy; // NEW: Set parent army reference
            troopType = type;
            unitName = GetUnitName(type);
            SetFormationStats(type);

            // Create individual troops
            for (int i = 0; i < count; i++)
            {
                Troop newTroop = new Troop();
                newTroop.Initialize(type);
                newTroop.parentUnit = this;
                troops.Add(newTroop);
            }
        }

        private void SetFormationStats(TroopType type)
        {
            switch (type)
            {
                case TroopType.PeasantLevy:
                    baseMovementSpeed = 1.0f;
                    break;
                case TroopType.Spearmen:
                    baseMovementSpeed = 0.8f;
                    break;
                case TroopType.Pikemen:
                    baseMovementSpeed = 0.7f;
                    break;
                case TroopType.Archers:
                    baseMovementSpeed = 0.9f;
                    break;
                case TroopType.Crossbowmen:
                    baseMovementSpeed = 0.9f;
                    break;
                case TroopType.LightCavalry:
                    baseMovementSpeed = 1.4f;
                    break;
                case TroopType.MenAtArms:
                    baseMovementSpeed = 0.9f;
                    break;
                case TroopType.Knights:
                    baseMovementSpeed = 1.2f;
                    break;
                case TroopType.Mercenaries:
                    baseMovementSpeed = 0.9f;
                    break;
                case TroopType.Siege:
                    baseMovementSpeed = 0.5f;
                    break;
            }
        }

        private string GetUnitName(TroopType type)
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
                default: return "Unknown Unit";
            }
        }

        public int GetAliveCount()
        {
            return troops.Count(t => t.status == TroopStatus.Active);
        }

        public int GetWoundedCount()
        {
            return troops.Count(t => t.isWounded && t.status == TroopStatus.Active);
        }

        public float GetMovementSpeed()
        {
            if (troops.Count == 0) return baseMovementSpeed;

            // Get average movement speed of all troops in the unit
            var activeTroops = troops.Where(t => t.status == TroopStatus.Active).ToList();
            if (activeTroops.Count == 0) return baseMovementSpeed;

            return activeTroops.Average(t => t.GetMovementSpeed());
        }

        public float GetAverageMorale()
        {
            var activeTroops = troops.Where(t => t.status == TroopStatus.Active).ToList();
            if (activeTroops.Count == 0) return 0;
            return activeTroops.Average(t => t.morale);
        }

        // NEW: Helper methods for the enhanced system
        public float GetAverageFatigue()
        {
            var activeTroops = troops.Where(t => t.status == TroopStatus.Active).ToList();
            if (activeTroops.Count == 0) return 0;
            return activeTroops.Average(t => t.fatigue);
        }

        public float GetAverageHunger()
        {
            var activeTroops = troops.Where(t => t.status == TroopStatus.Active).ToList();
            if (activeTroops.Count == 0) return 0;
            return activeTroops.Average(t => t.hunger);
        }

        public void ProcessDailyUpdate(Army parentArmy)
        {
            foreach (var troop in troops.Where(t => t.status == TroopStatus.Active))
            {
                troop.ProcessDailyUpdate(parentArmy);
            }

            // Remove dead troops
            troops.RemoveAll(t => t.status == TroopStatus.Dead);

            // Update unit cohesion based on veterans
            UpdateUnitCohesion();
        }

        private void UpdateUnitCohesion()
        {
            if (troops.Count == 0) return;

            float veteranRatio = troops.Count(t => t.rank >= 3) / (float)troops.Count;
            unitCohesion = 0.8f + (veteranRatio * 0.4f); // Range: 0.8 to 1.2

            hasVeteranLeader = troops.Any(t => t.rank >= 4);
        }
    }

    public enum TroopType
    {
        PeasantLevy,
        Spearmen,
        Pikemen,
        Archers,
        Crossbowmen,
        LightCavalry,
        MenAtArms,
        Knights,
        Mercenaries,
        Siege
    }

    public enum TroopStatus
    {
        Active,
        Deserted,
        Dead
    }

    [System.Serializable]
    public class Troop
    {
        // Identity
        public string troopName;
        public TroopType troopType;
        public TroopStatus status = TroopStatus.Active;
        [System.NonSerialized] // Fix circular reference
        public Unit parentUnit;

        // Horse management
        public bool hasHorse = false;
        public int requiredHorses = 0; // Number of horses this troop type requires
        private float horseMovementBonus = 0.5f; // 50% speed boost for non-cavalry with horses
        private float horseFatigueReduction = 0.3f; // 30% less fatigue when mounted

        // Health System
        public float health = 100f;
        public float maxHealth = 100f;
        public bool isWounded = false;
        public float woundSeverity = 0f; // 0-1, affects dailyHealthDamage

        // Health modifiers
        public float dailyHealthRegen = 1f;
        public float regenModifier = 1f;
        public float medicModifier = 1f;
        public float dailyHealthDamage = 0f;
        public float diseaseModifier = 1f;
        public float woundsModifier = 1f;

        // Death mechanics
        public int deathSavesFailures = 0;
        private const int MAX_DEATH_SAVES = 3;
        private const float BASE_DEATH_CHANCE = 0.2f;

        // Morale System
        public float morale = 100f;
        public float maxMorale = 100f;
        public float baseDailyMorale = 0.5f;

        // Morale modifiers (these combine additively)
        public float moraleFoodModifier = 0f;
        public float moraleBattleModifier = 0f;
        public float moraleCampModifier = 0f;
        public float moraleHealthModifier = 0f;
        public float moraleFatigueModifier = 0f;

        // Desertion mechanics
        public int desertionSavesFailures = 0;
        private const int MAX_DESERTION_SAVES = 3;
        private const float BASE_DESERTION_CHANCE = 0.15f;

        // Other stats
        public float fatigue = 0f;
        public float maxFatigue = 100f;
        public float fatigueModifier = 1f;
        public float fatigueRegen = 5f;

        public float hunger = 0f;
        public float maxHunger = 100f;

        // NEW: Food system tracking
        public float lastFoodReceived = 0f; // Track how much food this troop received

        // Experience and rank
        public float experience = 0f;
        public byte rank = 0; // 0-5, affects combat effectiveness
        [System.NonSerialized] // Don't serialize array
        private readonly float[] rankThresholds = { 0, 100, 300, 600, 1000, 1500 };

        // Combat stats (base values)
        private float baseArmor;
        private float baseDefense;
        private float baseSoftAttack;
        private float baseHardAttack;
        private float baseMovementSpeed;

        // Effective stats (modified by horses and other factors)
        public float armor;
        public float defense;
        public float softAttack;
        public float hardAttack;
        public float initiative = 1f;

        // Personal traits (for storytelling)
        public string personalTrait; // "Brave", "Coward", "Lucky", etc.
        public int battlesParticipated = 0;
        public int enemiesKilled = 0;

        public void Initialize(TroopType type)
        {
            troopType = type;
            status = TroopStatus.Active;
            GenerateName();
            SetCombatStats(type);
            SetHorseRequirements(type);
            AssignRandomTrait();
            RecalculateStats();
        }

        // NEW: Food Requirement System
        public float GetBaseFoodRequirement()
        {
            switch (troopType)
            {
                case TroopType.Knights: return 12f;
                case TroopType.MenAtArms: return 10f;
                case TroopType.LightCavalry: return 9f;
                case TroopType.Mercenaries: return 8f;
                case TroopType.Siege: return 8f;
                case TroopType.Crossbowmen: return 7f;
                case TroopType.Pikemen: return 6f;
                case TroopType.Archers: return 6f;
                case TroopType.Spearmen: return 5f;
                case TroopType.PeasantLevy: return 4f;
                default: return 5f;
            }
        }

        private void GenerateName()
        {
            string[] firstNames = { "William", "Robert", "Richard", "John", "Thomas", "Henry", "Geoffrey", "Hugh", "Ralph", "Walter" };
            string[] lastNames = { "Smith", "Cooper", "Fletcher", "Baker", "Miller", "Carpenter", "Mason", "Thatcher", "Shepherd", "Porter" };

            troopName = firstNames[UnityEngine.Random.Range(0, firstNames.Length)] + " " +
                       lastNames[UnityEngine.Random.Range(0, lastNames.Length)];
        }

        private void SetCombatStats(TroopType type)
        {
            switch (type)
            {
                case TroopType.PeasantLevy:
                    baseArmor = 5f; baseDefense = 2f; baseSoftAttack = 15f; baseHardAttack = 5f; baseMovementSpeed = 1.0f;
                    break;
                case TroopType.Spearmen:
                    baseArmor = 20f; baseDefense = 5f; baseSoftAttack = 20f; baseHardAttack = 15f; baseMovementSpeed = 0.8f;
                    break;
                case TroopType.Pikemen:
                    baseArmor = 25f; baseDefense = 8f; baseSoftAttack = 25f; baseHardAttack = 20f; baseMovementSpeed = 0.7f;
                    break;
                case TroopType.Archers:
                    baseArmor = 10f; baseDefense = 3f; baseSoftAttack = 30f; baseHardAttack = 10f; baseMovementSpeed = 0.9f;
                    break;
                case TroopType.Crossbowmen:
                    baseArmor = 15f; baseDefense = 4f; baseSoftAttack = 25f; baseHardAttack = 25f; baseMovementSpeed = 0.9f;
                    break;
                case TroopType.LightCavalry:
                    baseArmor = 30f; baseDefense = 6f; baseSoftAttack = 35f; baseHardAttack = 20f; baseMovementSpeed = 1.4f;
                    break;
                case TroopType.MenAtArms:
                    baseArmor = 60f; baseDefense = 10f; baseSoftAttack = 40f; baseHardAttack = 35f; baseMovementSpeed = 0.9f;
                    break;
                case TroopType.Knights:
                    baseArmor = 80f; baseDefense = 15f; baseSoftAttack = 50f; baseHardAttack = 45f; baseMovementSpeed = 1.2f;
                    break;
                case TroopType.Mercenaries:
                    baseArmor = 40f; baseDefense = 7f; baseSoftAttack = 35f; baseHardAttack = 30f; baseMovementSpeed = 0.9f;
                    break;
                case TroopType.Siege:
                    baseArmor = 10f; baseDefense = 2f; baseSoftAttack = 5f; baseHardAttack = 60f; baseMovementSpeed = 0.5f;
                    break;
            }
        }

        private void SetHorseRequirements(TroopType type)
        {
            switch (type)
            {
                case TroopType.LightCavalry:
                case TroopType.MenAtArms:
                case TroopType.Knights:
                    requiredHorses = 1;
                    break;
                case TroopType.Siege:
                    requiredHorses = 4; // Need horses to pull siege equipment
                    break;
                default:
                    requiredHorses = 0;
                    break;
            }
        }

        private void AssignRandomTrait()
        {
            string[] traits = { "Brave", "Cautious", "Lucky", "Unlucky", "Stalwart", "Nervous", "Veteran", "Green" };
            personalTrait = traits[UnityEngine.Random.Range(0, traits.Length)];

            // Apply trait effects
            switch (personalTrait)
            {
                case "Brave":
                    maxMorale += 10f;
                    morale = maxMorale;
                    break;
                case "Cautious":
                    baseDefense += 2f;
                    break;
                case "Lucky":
                    // Handled in death/desertion rolls
                    break;
                case "Unlucky":
                    // Handled in death/desertion rolls
                    break;
                case "Stalwart":
                    woundsModifier *= 0.8f;
                    break;
                case "Nervous":
                    maxMorale -= 10f;
                    morale = Mathf.Min(morale, maxMorale);
                    break;
            }
        }

        public void RecalculateStats()
        {
            // Start with base stats
            armor = baseArmor;
            defense = baseDefense;
            softAttack = baseSoftAttack;
            hardAttack = baseHardAttack;

            // Apply horse modifiers
            if (requiredHorses > 0 && !hasHorse)
            {
                // Troops that require horses but don't have them suffer severe penalties
                armor *= 0.5f;
                defense *= 0.5f;
                softAttack *= 0.5f;
                hardAttack *= 0.5f;

                Debug.Log($"{troopName} ({troopType}) lacks required horses - combat stats halved!");
            }
            else if (requiredHorses == 0 && hasHorse)
            {
                // Infantry with horses get mobility bonus but no combat bonus
                // Combat stats remain the same, only movement is affected
            }

            // Apply rank bonuses
            float rankMultiplier = 1f + (rank * 0.1f);
            armor *= rankMultiplier;
            defense *= rankMultiplier;
            softAttack *= rankMultiplier;
            hardAttack *= rankMultiplier;

            // NEW: Apply supply level modifier
            if (parentUnit?.parentArmy != null)
            {
                float supplyModifier = parentUnit.parentArmy.GetCombatEffectivenessModifier();
                armor *= supplyModifier;
                defense *= supplyModifier;
                softAttack *= supplyModifier;
                hardAttack *= supplyModifier;
            }
        }

        public float GetBaseMovementSpeed()
        {
            return baseMovementSpeed;
        }

        public float GetMovementSpeed()
        {
            float effectiveSpeed = baseMovementSpeed;

            // Apply horse modifiers
            if (requiredHorses > 0 && !hasHorse)
            {
                // Cavalry without horses move at half speed
                effectiveSpeed *= 0.5f;
            }
            else if (requiredHorses == 0 && hasHorse)
            {
                // Infantry with horses get speed bonus
                effectiveSpeed *= (1f + horseMovementBonus);
            }

            // Adjust speed based on wounded troops
            if (isWounded)
            {
                effectiveSpeed *= 0.7f;
            }

            // Fatigue penalty
            float fatigueRatio = fatigue / maxFatigue;
            effectiveSpeed *= (1f - fatigueRatio * 0.3f);

            return effectiveSpeed;
        }

        public void AddFatigue(float amount)
        {
            float fatigueToAdd = amount;

            // Mounted troops get less fatigue
            if (hasHorse)
            {
                fatigueToAdd *= (1f - horseFatigueReduction);
            }

            fatigue = Mathf.Min(fatigue + fatigueToAdd, maxFatigue);
        }

        public void ProcessDailyUpdate(Army parentArmy)
        {
            UpdateHealth(parentArmy);
            UpdateMorale(parentArmy);
            UpdateFatigue();
            UpdateHunger(parentArmy);
            CheckRankUp();
        }

        private void UpdateHealth(Army parentArmy)
        {
            if (status != TroopStatus.Active) return;

            // Calculate health change
            float healthGain = dailyHealthRegen * regenModifier * medicModifier * parentArmy.armyMedicModifier;
            float healthLoss = dailyHealthDamage * diseaseModifier * woundsModifier;

            health += healthGain - healthLoss;
            health = Mathf.Clamp(health, 10f, maxHealth);

            // Check for wounds
            if (isWounded && health > 50f)
            {
                isWounded = false;
                dailyHealthDamage = 0f;
                woundSeverity = 0f;
            }

            // Death saves if health is critical
            if (health <= 20f && healthLoss > 0)
            {
                CheckDeathSave();
            }
        }

        private void CheckDeathSave()
        {
            float deathChance = BASE_DEATH_CHANCE + (deathSavesFailures * 0.15f);

            // Trait modifiers
            if (personalTrait == "Lucky") deathChance *= 0.7f;
            if (personalTrait == "Unlucky") deathChance *= 1.3f;

            if (UnityEngine.Random.value < deathChance)
            {
                status = TroopStatus.Dead;
                Debug.Log($"{troopName} died from wounds after {battlesParticipated} battles.");
            }
            else
            {
                deathSavesFailures++;
                if (deathSavesFailures >= MAX_DEATH_SAVES)
                {
                    status = TroopStatus.Dead;
                    Debug.Log($"{troopName} succumbed to wounds after failing too many death saves.");
                }
            }
        }

        private void UpdateMorale(Army parentArmy)
        {
            if (status != TroopStatus.Active) return;

            // Calculate morale modifiers - UPDATED for new food system
            // Use the new food system instead of old armySupplyStatus
            float expectedFood = GetBaseFoodRequirement() * parentArmy.GetSupplyMultiplier();
            float foodRatio = expectedFood > 0 ? lastFoodReceived / expectedFood : 1f;

            if (foodRatio >= 1f)
                moraleFoodModifier = 5f; // Well-fed bonus
            else if (foodRatio >= 0.8f)
                moraleFoodModifier = 0f; // No change
            else if (foodRatio >= 0.5f)
                moraleFoodModifier = -5f; // Poorly fed
            else
                moraleFoodModifier = -10f; // Starving

            moraleCampModifier = (parentArmy.armyCampQuality - 1f) * 5f; // -5 to +2.5
            moraleHealthModifier = (health / maxHealth - 0.5f) * 10f; // -5 to +5
            moraleFatigueModifier = -(fatigue / maxFatigue) * 10f; // 0 to -10

            // Horse morale modifier - troops without required horses have lower morale
            float horseMoraleModifier = 0f;
            if (requiredHorses > 0 && !hasHorse)
            {
                horseMoraleModifier = -5f; // Cavalry without horses are demoralized
            }

            // Battle history modifier
            if (parentArmy.recentWins > parentArmy.recentLosses)
                moraleBattleModifier = Mathf.Min(parentArmy.recentWins - parentArmy.recentLosses, 5) * 2f;
            else if (parentArmy.recentLosses > parentArmy.recentWins)
                moraleBattleModifier = -Mathf.Min(parentArmy.recentLosses - parentArmy.recentWins, 5) * 3f;

            // Apply daily morale change
            float totalModifier = moraleFoodModifier + moraleBattleModifier + moraleCampModifier +
                                moraleHealthModifier + moraleFatigueModifier + horseMoraleModifier;

            float moraleChange = baseDailyMorale * (1f + totalModifier / 10f);
            morale += moraleChange;
            morale = Mathf.Clamp(morale, 10f, maxMorale);

            // Desertion checks if morale is critical
            if (morale <= 20f && moraleChange < 0)
            {
                CheckDesertionSave();
            }
        }

        private void CheckDesertionSave()
        {
            float desertionChance = BASE_DESERTION_CHANCE + (desertionSavesFailures * 0.1f);

            // Trait modifiers
            if (personalTrait == "Brave") desertionChance *= 0.5f;
            if (personalTrait == "Nervous") desertionChance *= 1.5f;
            if (rank >= 3) desertionChance *= 0.7f; // Veterans less likely to desert

            if (UnityEngine.Random.value < desertionChance)
            {
                status = TroopStatus.Deserted;
                Debug.Log($"{troopName} deserted after {battlesParticipated} battles.");
            }
            else
            {
                desertionSavesFailures++;
                if (desertionSavesFailures >= MAX_DESERTION_SAVES)
                {
                    status = TroopStatus.Deserted;
                    Debug.Log($"{troopName} fled after failing too many morale checks.");
                }
            }
        }

        private void UpdateFatigue()
        {
            // MODIFIED: Natural fatigue recovery (faster when mounted and resting)
            // The new hourly system handles this in the Army class, but we keep some daily recovery
            float recoveryRate = fatigueRegen * fatigueModifier * 0.2f; // Reduced since hourly system handles most of it
            if (hasHorse)
            {
                recoveryRate *= 1.2f; // 20% faster recovery when mounted
            }

            fatigue -= recoveryRate;
            fatigue = Mathf.Clamp(fatigue, 0f, maxFatigue);
        }

        private void UpdateHunger(Army parentArmy)
        {
            // MODIFIED: Hunger is now managed by the army's food distribution system
            // But we still handle extreme hunger effects here
            if (hunger >= 80f)
            {
                dailyHealthDamage = Mathf.Max(dailyHealthDamage, 2f);
            }
            else if (hunger < 20f)
            {
                // Very well fed - bonus health recovery
                dailyHealthDamage = Mathf.Max(0, dailyHealthDamage - 1f);
            }
        }

        private void CheckRankUp()
        {
            if (rank < 5 && experience >= rankThresholds[rank + 1])
            {
                rank++;

                // Rank up bonuses
                maxHealth += 5f;
                maxMorale += 5f;

                // Recalculate stats with new rank
                RecalculateStats();

                Debug.Log($"{troopName} promoted to rank {rank}!");
            }
        }

        public void TakeDamage(float damage, bool inBattle = true)
        {
            health -= damage;

            if (health <= 50f && !isWounded)
            {
                isWounded = true;
                woundSeverity = UnityEngine.Random.Range(0.3f, 0.8f);
                dailyHealthDamage = woundSeverity * 5f;
            }

            if (inBattle)
            {
                // Battle experience
                experience += 5f;
                battlesParticipated++;

                // Morale damage from being hurt
                morale -= damage * 0.2f;
            }

            // Immediate death check for massive damage
            if (health <= 0)
            {
                status = TroopStatus.Dead;
            }
        }

        public float CalculateCombatEffectiveness()
        {
            float effectiveness = 1f;

            // Health factor
            effectiveness *= (health / maxHealth) * 0.7f + 0.3f; // Never below 30%

            // Morale factor
            effectiveness *= (morale / maxMorale) * 0.8f + 0.2f; // Never below 20%

            // Fatigue factor
            effectiveness *= 1f - (fatigue / maxFatigue) * 0.5f; // Up to 50% reduction

            // NEW: Hunger factor
            effectiveness *= 1f - (hunger / maxHunger) * 0.3f; // Up to 30% reduction

            // Rank bonus
            effectiveness *= 1f + (rank * 0.1f); // 10% per rank

            // Unit cohesion
            if (parentUnit != null)
                effectiveness *= parentUnit.unitCohesion;

            // Horse penalty for troops that require horses but don't have them
            if (requiredHorses > 0 && !hasHorse)
            {
                effectiveness *= 0.5f; // Major combat effectiveness penalty
            }

            return effectiveness;
        }

        public string GetStatusReport()
        {
            string horseStatus = "";
            if (requiredHorses > 0)
            {
                horseStatus = hasHorse ? " [Mounted]" : " [DISMOUNTED - Combat Reduced!]";
            }
            else if (hasHorse)
            {
                horseStatus = " [Horse Available - Speed Bonus]";
            }

            return $"{troopName} - {troopType} (Rank {rank}){horseStatus}\n" +
                   $"Health: {health:F0}/{maxHealth:F0} | Morale: {morale:F0}/{maxMorale:F0} | Fatigue: {fatigue:F0}/{maxFatigue:F0}\n" +
                   $"Hunger: {hunger:F0}/{maxHunger:F0} | Food Received: {lastFoodReceived:F1}/{GetBaseFoodRequirement():F1}\n" +
                   $"Combat: ATK {softAttack:F0}/{hardAttack:F0} | DEF {defense:F0} | ARM {armor:F0} | SPD {GetMovementSpeed():F1}\n" +
                   $"Status: {(isWounded ? "Wounded" : "Healthy")} | {personalTrait}";
        }
    }

    // Helper class for army management UI and testing - ENHANCED
    public static class ArmyHelper
    {
        public static Army CreateTestArmy(string name, HexCell location, int horses = 20, float food = 2000f)
        {
            Army army = new Army();
            army.Initialize(name, location, horses, food);

            // Add some test units
            army.AddUnit(TroopType.Knights, 5);           // Requires 5 horses
            army.AddUnit(TroopType.MenAtArms, 10);        // Requires 10 horses  
            army.AddUnit(TroopType.LightCavalry, 8);      // Requires 8 horses
            army.AddUnit(TroopType.Archers, 15);          // No horses required
            army.AddUnit(TroopType.Spearmen, 20);         // No horses required
            army.AddUnit(TroopType.PeasantLevy, 30);      // No horses required

            Debug.Log($"Created army '{name}' with {army.GetTotalTroopCount()} troops, {horses} horses, and {food} food");
            Debug.Log(army.GetHorseStatusReport());
            Debug.Log(army.GetSupplyStatusReport());

            return army;
        }

        public static void PrintArmyReport(Army army)
        {
            Debug.Log($"\n=== ARMY REPORT: {army.armyName} ===");
            Debug.Log($"Total Troops: {army.GetTotalTroopCount()}");
            Debug.Log($"Average Movement Speed: {army.GetAverageMovementSpeed():F2}");
            Debug.Log(army.GetHorseStatusReport());
            Debug.Log(army.GetSupplyStatusReport());

            // NEW: Calculate army averages
            var allTroops = army.units.SelectMany(u => u.troops).Where(t => t.status == TroopStatus.Active);
            if (allTroops.Any())
            {
                float avgFatigue = allTroops.Average(t => t.fatigue);
                float avgHunger = allTroops.Average(t => t.hunger);
                float avgMorale = allTroops.Average(t => t.morale);

                Debug.Log($"Army Averages - Fatigue: {avgFatigue:F1}, Hunger: {avgHunger:F1}, Morale: {avgMorale:F1}");
            }

            Debug.Log("\n--- UNIT BREAKDOWN ---");
            foreach (var unit in army.units)
            {
                Debug.Log($"{unit.unitName}: {unit.GetAliveCount()} troops, Speed: {unit.GetMovementSpeed():F2}");
                Debug.Log($"  Avg Fatigue: {unit.GetAverageFatigue():F1}, Avg Hunger: {unit.GetAverageHunger():F1}, Avg Morale: {unit.GetAverageMorale():F1}");

                // Show horse allocation for first few troops in each unit
                var sampleTroops = unit.troops.Where(t => t.status == TroopStatus.Active).Take(3);
                foreach (var troop in sampleTroops)
                {
                    string horseStatus = troop.hasHorse ? "[Mounted]" :
                                       (troop.requiredHorses > 0 ? "[DISMOUNTED]" : "[On Foot]");
                    Debug.Log($"  - {troop.troopName}: {horseStatus} Speed: {troop.GetMovementSpeed():F2}");
                }
            }
        }

        public static void TestHorseReallocation(Army army)
        {
            Debug.Log("\n=== TESTING HORSE REALLOCATION ===");
            PrintArmyReport(army);

            Debug.Log("\nRemoving 10 horses...");
            army.RemoveHorses(10);
            PrintArmyReport(army);

            Debug.Log("\nAdding 15 horses...");
            army.AddHorses(15);
            PrintArmyReport(army);

            Debug.Log("\nSimulating battle casualties (removing 5 knights)...");
            var knights = army.units.First(u => u.troopType == TroopType.Knights);
            for (int i = 0; i < 5 && knights.troops.Count > 0; i++)
            {
                knights.troops[0].status = TroopStatus.Dead;
                knights.troops.RemoveAt(0);
            }
            army.RedistributeHorses();
            PrintArmyReport(army);
        }

        // NEW: Test methods for the enhanced systems
        public static void TestSupplySystem(Army army)
        {
            Debug.Log("\n=== TESTING SUPPLY SYSTEM ===");
            PrintArmyReport(army);

            Debug.Log("\nTrying to change to Well Supplied...");
            army.TryChangeSupplyLevel(SupplyLevel.WellSupplied);
            PrintArmyReport(army);

            Debug.Log("\nSimulating 2 days...");
            if (GameTimeManager.Instance != null)
            {
                for (int i = 0; i < 2; i++)
                {
                    army.OnTimeUpdate(GameTimeManager.Instance.CurrentGameTime.AddDays(i + 1));
                }
            }
            PrintArmyReport(army);

            Debug.Log("\nTrying to change to Low Supply...");
            army.TryChangeSupplyLevel(SupplyLevel.Low);
            PrintArmyReport(army);
        }

        public static void TestMovementFatigue(Army army)
        {
            Debug.Log("\n=== TESTING MOVEMENT FATIGUE ===");
            PrintArmyReport(army);

            Debug.Log("\nSetting army to marching state...");
            army.SetMovementState(MovementState.Marching);

            Debug.Log("\nSimulating 4 hours of marching...");
            if (GameTimeManager.Instance != null)
            {
                for (int i = 1; i <= 4; i++)
                {
                    army.OnTimeUpdate(GameTimeManager.Instance.CurrentGameTime.AddHours(i));
                    Debug.Log($"After {i} hour(s) of marching:");
                    var avgFatigue = army.units.SelectMany(u => u.troops)
                                              .Where(t => t.status == TroopStatus.Active)
                                              .Average(t => t.fatigue);
                    Debug.Log($"  Average fatigue: {avgFatigue:F1}");
                }
            }

            Debug.Log("\nSetting army to stationary (rest)...");
            army.SetMovementState(MovementState.Stationary);

            Debug.Log("\nSimulating 4 hours of rest...");
            if (GameTimeManager.Instance != null)
            {
                for (int i = 5; i <= 8; i++)
                {
                    army.OnTimeUpdate(GameTimeManager.Instance.CurrentGameTime.AddHours(i));
                    Debug.Log($"After {i - 4} hour(s) of rest:");
                    var avgFatigue = army.units.SelectMany(u => u.troops)
                                              .Where(t => t.status == TroopStatus.Active)
                                              .Average(t => t.fatigue);
                    Debug.Log($"  Average fatigue: {avgFatigue:F1}");
                }
            }
        }
    }
}