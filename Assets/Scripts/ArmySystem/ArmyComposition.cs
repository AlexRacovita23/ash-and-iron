using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ArmySystem
{
    public enum SupplyLevel
    {
        halfRations = 0,    // 0.6x food requirement
        reducedRations = 1,         // 0.8x food requirement  
        normalRations = 2,      // 1.0x food requirement
        extraRations = 3 // 1.2x food requirement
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
        public Faction faction = Faction.NeutralKingdom; // Army's faction
        [System.NonSerialized] // Don't serialize HexCell reference
        public HexCell currentLocation;
        [System.NonSerialized] // Fix potential serialization issues
        public List<Unit> units = new List<Unit>();

        // Horse management
        public int excessHorses = 0;

        // Army-wide modifiers
        public float armyMedicModifier = 1f; // 0 = no medics, 0.8 = poor medics, 1 = average medics, 1.2 = good medics
        public float armyCampQuality = 1f; // 0.8 = poor camp, 1 = average camp, 1.2 = good camp
        public float fatigueChange = 5f; // 5/100 fatigue per hour

        public float totalFood = 1000f; // Army's food pool
        public SupplyLevel currentSupplyLevel = SupplyLevel.normalRations; //Used for food consumption, combat effectiveness, morale and health regen
        public SupplyLevel pendingSupplyLevel = SupplyLevel.normalRations;
        public DateTime supplyChangeDate;
        public bool isSupplyChangeInProgress = false;
        public int daysUntilSupplyChange = 0;

        public MovementState movementState = MovementState.Stationary;
        public static event System.Action<Army> OnMovementStateChanged;

        // Battle history for morale calculations
        public int recentWins = 0;
        public int recentLosses = 0;
        [System.NonSerialized] // Don't serialize queue
        private Queue<BattleResult> battleHistory = new Queue<BattleResult>();
        private const int BATTLE_HISTORY_DAYS = 30;

        // LOOKS FINE, NEED TO TEST
        public void Initialize(string name, HexCell startingLocation, int startingHorses, float startingFood, Faction initFaction)
        {
            armyName = name;
            currentLocation = startingLocation;
            armyID = UnityEngine.Random.Range(1000, 9999);
            excessHorses = startingHorses;
            totalFood = startingFood;
            faction = initFaction;
            if (GameTimeManager.Instance != null)
            {
                GameTimeManager.Instance.RegisterTimeDependent(this);
            }
        }

        // LOOKS FINE, NEED TO TEST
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

        // LOOKS FINE, NEED TO TEST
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

        // LOOKS FINE, NEED TO TEST
        public float GetSupplyMultiplier()
        {
            switch (currentSupplyLevel)
            {
                case SupplyLevel.halfRations: return 0.6f;
                case SupplyLevel.reducedRations: return 0.8f;
                case SupplyLevel.normalRations: return 1.0f;
                case SupplyLevel.extraRations: return 1.2f;
                default: return 1.0f;
            }
        }
        public float GetPendingSupplyMultiplier()
        {
            switch (pendingSupplyLevel)
            {
                case SupplyLevel.halfRations: return 0.6f;
                case SupplyLevel.reducedRations: return 0.8f;
                case SupplyLevel.normalRations: return 1.0f;
                case SupplyLevel.extraRations: return 1.2f;
                default: return 1.0f;
            }
        }

        // LOOKS FINE, NEED TO TEST
        private void DistributeFood()
        {
            float supplyMultiplier = GetPendingSupplyMultiplier();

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
                        float hungerReduction = (remainingFood / neededFood) * 20f;
                        troop.hunger = Mathf.Max(0, troop.hunger - hungerReduction);
                        remainingFood = 0;
                    }
                    else
                    {
                        // No food left
                        troop.lastFoodReceived = 0;
                        troop.hunger = Mathf.Min(100, troop.hunger + 20f); // Increase hunger significantly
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

        // LOOKS FINE, NEED TO TEST
        public void SetMovementState(MovementState newState)
        {
            if (movementState != newState)
            {
                movementState = newState;
                Debug.Log($"Army {armyName} movement state changed to: {movementState}");
                // Trigger event to notify UI immediately
                OnMovementStateChanged?.Invoke(this);
            }
        }

        // LOOKS FINE, NEED TO TEST
        private void ProcessHourlyFatigueUpdate()
        {
            if (GameTimeManager.Instance == null) return;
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
        }
        private void ProcessHourlyMoraleUpdate()
        {
            if (GameTimeManager.Instance == null) return;
            foreach (var unit in units)
            {
                foreach (var troop in unit.troops.Where(t => t.status == TroopStatus.Active))
                {
                    troop.UpdateMorale(this);
                }
            }
        }

        // LOOKS FINE, NEED TO TEST
        public void AddUnit(TroopType type, int count)
        {
            Unit unit = new Unit();
            unit.Initialize(type, count, this);
            units.Add(unit);

            // Redistribute horses after adding new units
            RedistributeHorses();
        }

        // LOOKS FINE, NEED TO TEST
        public void AddFood(float amount)
        {
            totalFood += amount;
        }

        // LOOKS FINE, NEED TO TEST
        public void AddHorses(int horseCount)
        {
            excessHorses += horseCount;
            RedistributeHorses();
        }

        // LOOKS FINE, NEED TO TEST
        public void RemoveHorses(int horseCount)
        {
            excessHorses = Mathf.Max(0, excessHorses - horseCount);
            RedistributeHorses();
        }

        // LOOKS FINE, NEED TO TEST
        public void RedistributeHorses()
        {
            // First, clear all current horse allocations
            units.SelectMany(unit => unit.troops)
                .Where(troop => troop.requiredHorses == 0)
                .ToList()
                .ForEach(troop => troop.hasHorse = false);

            var availableHorsesToDistribute = excessHorses;

            // Allocate excess horses to slowest troops without horses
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
                }
            }
        }

        // LOOKS FINE, CAN KEEP IF I WANT HORSES TO BE RECEIVED DIFFERENTLY
        //private int GetHorsePriority(TroopType type)
        //{
        //    switch (type)
        //    {
        //        case TroopType.Knights: return 100;
        //        case TroopType.MenAtArms: return 90;
        //        case TroopType.LightCavalry: return 80;
        //        case TroopType.Siege: return 70; // Need horses for equipment transport
        //        default: return 0;
        //    }
        //}

        // LOOKS FINE
        public int GetTotalTroopCount()
        {
            return units.Sum(u => u.GetAliveCount());
        }

        // LOOKS FINE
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

        // LOOKS FINE
        public void OnTimeUpdate(DateTime newTime) //Every 15 minutes
        {
            // Clean up empty units
            units.RemoveAll(u => u.GetAliveCount() == 0);

            // Redistribute horses if troops died/deserted
            RedistributeHorses();
        }
        // LOOKS FINE
        public void OnHourUpdate(DateTime newTime)
        {
            // Process hourly fatigue updates
            ProcessHourlyFatigueUpdate();
            ProcessHourlyMoraleUpdate();
        }

        // LOOKS FINE, NEED TO TEST
        public void OnDayUpdate(DateTime newTime)
        {
            // Daily food distribution
            DistributeFood();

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

            Debug.Log($"Army {armyName}: Daily update processed at {newTime:yyyy-MM-dd}");
        }

        public void OnPause() { }
        public void OnResume() { }

        // LOOKS FINE
        public void RecordBattleResult(bool victory, int friendlyCasualties, int enemyCasualties)
        {
            var result = new BattleResult
            {
                victory = victory,
                date = GameTimeManager.Instance.CurrentGameTime,
                friendlyCasualties = friendlyCasualties,
                enemyCasualties = enemyCasualties,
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

        private struct BattleResult
        {
            public bool victory;
            public DateTime date;
            public int friendlyCasualties;
            public int enemyCasualties;
        }
    }

    [System.Serializable]
    public class Unit
    {
        public string unitName;
        public TroopType troopType;
        [System.NonSerialized]
        public List<Troop> troops = new List<Troop>();
        [System.NonSerialized]
        public Army parentArmy;

        // Unit-specific properties
        public float unitCohesion = 0.8f; // How well the unit fights together
        public bool hasVeteranLeader = false;

        private float baseMovementSpeed = 1;

        //LOOKS FINE FOR NOW, I WANT MIXED UNITS LATER ON
        public void Initialize(TroopType type, int count, Army parentArmy)
        {
            this.parentArmy = parentArmy;
            troopType = type;
            unitName = GetUnitName(type);
            // Create individual troops
            for (int i = 0; i < count; i++)
            {
                Troop newTroop = new Troop();
                newTroop.Initialize(type);
                newTroop.parentUnit = this;
                troops.Add(newTroop);
            }
        }

        //LOOKS FINE FOR NOW, I WANT MIXED UNITS LATER ON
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

        //LOOKS FINE
        public int GetAliveCount()
        {
            return troops.Count(t => t.status == TroopStatus.Active);
        }

        //LOOKS FINE
        public int GetWoundedCount()
        {
            return troops.Count(t => t.isWounded && t.status == TroopStatus.Active);
        }

        //LOOKS FINE
        public float GetMovementSpeed()
        {
            if (troops.Count == 0) return baseMovementSpeed;

            // Get average movement speed of all troops in the unit
            var activeTroops = troops.Where(t => t.status == TroopStatus.Active).ToList();
            if (activeTroops.Count == 0) return baseMovementSpeed;

            return activeTroops.Average(t => t.GetMovementSpeed());
        }

        //LOOKS FINE
        public float GetAverageMorale()
        {
            var activeTroops = troops.Where(t => t.status == TroopStatus.Active).ToList();
            if (activeTroops.Count == 0) return 0;
            return activeTroops.Average(t => t.morale);
        }

        //LOOKS FINE
        public float GetAverageFatigue()
        {
            var activeTroops = troops.Where(t => t.status == TroopStatus.Active).ToList();
            if (activeTroops.Count == 0) return 0;
            return activeTroops.Average(t => t.fatigue);
        }

        //LOOKS FINE
        public float GetAverageHunger()
        {
            var activeTroops = troops.Where(t => t.status == TroopStatus.Active).ToList();
            if (activeTroops.Count == 0) return 0;
            return activeTroops.Average(t => t.hunger);
        }

        //LOOKS FINE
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

        //LOOKS FINE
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
        public float woundSeverity = 0f; //Takes values from the 3 constants below
        const float mildWound = 0.2f;
        const float wound = 0.4f;
        const float grievousWound = 0.6f;

        // Health modifiers
        public float dailyHealthRegen = 10f;
        public float diseaseModifier = 1f;
        public float starvingHealthDamage = 5f; // Damage per day when starving

        // Death mechanics
        public int deathSavesFailures = 0;
        private const int MAX_DEATH_SAVES = 3;
        private const float BASE_DEATH_CHANCE = 0.2f;

        // Morale System
        public float morale = 50f;
        public float maxMorale = 100f;
        public float baseMorale = 50f; // Base morale for all troops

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
        public bool isStarving = false;

        public float lastFoodReceived = 0f; // Track how much food this troop received

        // Experience and rank
        public float experience = 0f;
        public byte rank = 0; // 0-5, affects combat effectiveness
        [System.NonSerialized] // Don't serialize array
        private readonly float[] rankThresholds = { 0, 100, 300, 600, 1000, 1500 };

        // Combat stats (base values)
        private float baseDefense;
        private float baseSoftAttack;
        private float baseHardAttack;
        private float baseMovementSpeed;

        // Effective stats (modified by horses and other factors)
        public float armor;
        public float defense;
        public float softAttack;
        public float hardAttack;

        // Personal traits (for storytelling)
        public string personalTrait;
        public int battlesParticipated = 0;
        public int enemiesKilled = 0;

        //LOOKS FINE
        public void Initialize(TroopType type)
        {
            troopType = type;
            status = TroopStatus.Active;
            GenerateName();
            SetCombatStats(type);
            SetHorseRequirements(type);
            if (requiredHorses > 0)
            {
                hasHorse = true; // Assign horse if required
            }
            else
            {
                hasHorse = false; // Infantry troops do not have horses by default
            }
            // 80% chance to have no trait
            if (UnityEngine.Random.value > 0.8f)
            {
                AssignRandomTrait();
            }
            float expectedFood = GetBaseFoodRequirement();
            lastFoodReceived = expectedFood;
            RecalculateStats();
        }

        //LOOKS FINE
        public float GetBaseFoodRequirement()
        {
            switch (troopType)
            {
                case TroopType.Knights: return 20f;
                case TroopType.MenAtArms: return 15f;
                case TroopType.LightCavalry: return 10f;
                case TroopType.Mercenaries: return 10f;
                case TroopType.Siege: return 20f;
                case TroopType.Crossbowmen: return 5f;
                case TroopType.Pikemen: return 5f;
                case TroopType.Archers: return 5f;
                case TroopType.Spearmen: return 5f;
                case TroopType.PeasantLevy: return 5f;
                default: return 5f;
            }
        }

        //LOOKS FINE
        private void GenerateName()
        {
            string[] firstNames = { "William", "Robert", "Richard", "John", "Thomas", "Henry", "Geoffrey", "Hugh", "Ralph", "Walter" };
            string[] lastNames = { "Smith", "Cooper", "Fletcher", "Baker", "Miller", "Carpenter", "Mason", "Thatcher", "Shepherd", "Porter" };

            troopName = firstNames[UnityEngine.Random.Range(0, firstNames.Length)] + " " +
                       lastNames[UnityEngine.Random.Range(0, lastNames.Length)];
        }

        //LOOKS FINE, NEED TO TEST
        private void SetCombatStats(TroopType type)
        {
            switch (type)
            {
                case TroopType.PeasantLevy:
                    armor = 5f; baseDefense = 2f; baseSoftAttack = 15f; baseHardAttack = 5f; baseMovementSpeed = 1.0f;
                    break;
                case TroopType.Spearmen:
                    armor = 20f; baseDefense = 5f; baseSoftAttack = 20f; baseHardAttack = 15f; baseMovementSpeed = 0.8f;
                    break;
                case TroopType.Pikemen:
                    armor = 25f; baseDefense = 8f; baseSoftAttack = 25f; baseHardAttack = 20f; baseMovementSpeed = 0.7f;
                    break;
                case TroopType.Archers:
                    armor = 10f; baseDefense = 3f; baseSoftAttack = 30f; baseHardAttack = 10f; baseMovementSpeed = 0.9f;
                    break;
                case TroopType.Crossbowmen:
                    armor = 15f; baseDefense = 4f; baseSoftAttack = 25f; baseHardAttack = 25f; baseMovementSpeed = 0.9f;
                    break;
                case TroopType.LightCavalry:
                    armor = 30f; baseDefense = 6f; baseSoftAttack = 35f; baseHardAttack = 20f; baseMovementSpeed = 1.4f;
                    break;
                case TroopType.MenAtArms:
                    armor = 60f; baseDefense = 10f; baseSoftAttack = 40f; baseHardAttack = 35f; baseMovementSpeed = 0.9f;
                    break;
                case TroopType.Knights:
                    armor = 80f; baseDefense = 15f; baseSoftAttack = 50f; baseHardAttack = 45f; baseMovementSpeed = 1.2f;
                    break;
                case TroopType.Mercenaries:
                    armor = 40f; baseDefense = 7f; baseSoftAttack = 35f; baseHardAttack = 30f; baseMovementSpeed = 0.9f;
                    break;
                case TroopType.Siege:
                    armor = 10f; baseDefense = 2f; baseSoftAttack = 5f; baseHardAttack = 60f; baseMovementSpeed = 0.5f;
                    break;
            }
        }

        //LOOKS FINE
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

        //LOOKS FINE
        private void AssignRandomTrait()
        {
            string[] traits = { "Brave", "Craven", "Cautious", "Lucky", "Unlucky", "Stalwart", "Veteran"};
            personalTrait = traits[UnityEngine.Random.Range(0, traits.Length)];

            // Apply trait effects
            switch (personalTrait)
            {
                case "Brave":
                    maxMorale += 10f;
                    baseMorale += 10f;
                    break;
                case "Craven":
                    maxMorale -= 10f;
                    baseMorale -= 5f;
                    break;
                case "Cautious":
                    baseDefense += 2f;
                    break;
                case "Lucky":
                    // Handled in death/desertion rolls, increases chances of success by 30%
                    break;
                case "Unlucky":
                    // Handled in death/desertion rolls, reduces chances of success by 30%
                    break;
                case "Stalwart":
                    // Handled in health updates, reduces wounds by 20%
                    break;
                case "Veteran":
                    rank = 3; // Veteran troops start at rank 3
                    experience = 300f; // Set initial experience for veteran status
                    break;
            }
        }

        //LOOKS FINE, NEED TO TEST
        public void RecalculateStats()
        {
            // Start with base stats
            defense = baseDefense;
            softAttack = baseSoftAttack;
            hardAttack = baseHardAttack;

            // Apply rank bonuses
            float rankMultiplier = 1f + (rank * 0.1f);
            defense *= rankMultiplier;
            softAttack *= rankMultiplier;
            hardAttack *= rankMultiplier;

            // Apply supply level modifier
            if (parentUnit?.parentArmy != null)
            {
                float supplyModifier = parentUnit.parentArmy.GetSupplyMultiplier();
                defense *= supplyModifier;
                softAttack *= supplyModifier;
                hardAttack *= supplyModifier;
            }
        }

        //LOOKS FINE
        public float GetBaseMovementSpeed()
        {
            return baseMovementSpeed;
        }

        //LOOKS FINE, NEED TO TEST
        public float GetMovementSpeed()
        {
            float effectiveSpeed = baseMovementSpeed;

            if (requiredHorses == 0 && hasHorse)
            {
                // Infantry with horses get speed bonus
                effectiveSpeed *= (1f + horseMovementBonus);
            }

            // Adjust speed based on wounded troops
            if (isWounded)
            {
                effectiveSpeed *= 0.8f;
            }

            // Fatigue penalty
            if (fatigue > 70)
            {
                effectiveSpeed *= 0.8f;
            }
            return effectiveSpeed;
        }

        //LOOKS FINE, NEED TO TEST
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

        //LOOKS FINE, NEED TO TEST
        public void ProcessDailyUpdate(Army parentArmy)
        {
            UpdateHunger(parentArmy);
            UpdateHealth(parentArmy);
            CheckRankUp();
        }

        //LOOKS FINE, NEED TO TEST
        private void UpdateHealth(Army parentArmy)
        {
            if (status != TroopStatus.Active) return;

            // Calculate health change
            float supplyHealthRegen = parentArmy.GetSupplyMultiplier();
            float healthDamage = 0f;
            float healthLoss = 0, healthGain = 0;
            if (isWounded)
            {
                // Apply wound severity to health damage
                if (woundSeverity >= grievousWound)
                {
                    healthDamage = 10f; // Grievous wounds cause significant damage
                }
                else if (woundSeverity >= wound)
                {
                    healthDamage = 5f; // Regular wounds cause moderate damage
                }
                else if (woundSeverity >= mildWound)
                {
                    healthDamage = 2f; // Mild wounds cause minor damage
                }
            }

            if (isStarving)
            {
                healthGain = 0f; // No health gain when starving
                healthLoss = (healthDamage + starvingHealthDamage) * diseaseModifier;
            }
            else
            {
                healthGain = dailyHealthRegen * parentArmy.armyMedicModifier * parentArmy.armyCampQuality * supplyHealthRegen;
                healthLoss = healthDamage * diseaseModifier;
            }
            if(personalTrait == "Stalwart")
            {
                healthLoss *= 0.8f; // Stalwart trait reduces health loss from wounds
            }

            health += healthGain - healthLoss;
            health = Mathf.Clamp(health, 10f, maxHealth);

            // Check for wounds
            if (isWounded && health > 50f)
            {
                isWounded = false;
                woundSeverity = 0f;
            }

            // Death saves if health is critical
            if (health <= 20f && healthLoss > 0)
            {
                CheckDeathSave();
            }
        }

        //LOOKS FINE, NEED TO TEST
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

        //LOOKS FINE, NEED TO TEST
        public void UpdateMorale(Army parentArmy)
        {
            //Ignore morale if soldier is dead or deserted
            if (status != TroopStatus.Active) return;

            float expectedFood = GetBaseFoodRequirement() * parentArmy.GetPendingSupplyMultiplier();
            float foodRatio = expectedFood > 0 ? lastFoodReceived / expectedFood : 1f;

            if (foodRatio >= 1f)
                moraleFoodModifier = 5f; // Well-fed bonus
            else if (foodRatio >= 0.8f)
                moraleFoodModifier = 0f; // No change
            else if (foodRatio >= 0.5f)
                moraleFoodModifier = -10f; // Poorly fed
            else
                moraleFoodModifier = -30f; // Starving

            moraleCampModifier = (parentArmy.armyCampQuality - 1f) * 50f; // armyCampQuality values: 0.8 = poor camp, 1 = average camp, 1.2 = good camp, so morale changes have values between -10 and +10
            moraleHealthModifier = (health / maxHealth - 0.5f) * 20f; // More than half health = positive modifier, less than half = negative modifier. Can take values between -10 and +10, -10 not really possible because of 0 health
            moraleFatigueModifier = -(fatigue / maxFatigue - 0.5f) * 20f; // Can take values between -10 and +10, 10 for no fatigue, -10 for maximum fatigue

            // Battle history modifier
            // If there are more losses than wins, a morale debuff is added, otherwise, a buff is added.
            // Both buffs and debuffs follow the formula battleDiff * 5f, where battleDiff is the difference between recent wins and losses.
            moraleBattleModifier = (parentArmy.recentWins - parentArmy.recentLosses) * 5f;

            // Apply daily morale change
            float totalModifier = moraleFoodModifier + moraleCampModifier +
                                moraleHealthModifier + moraleFatigueModifier + moraleBattleModifier;

            morale = baseMorale + totalModifier; // Ensure base morale is always added
            morale = Mathf.Clamp(morale, 10f, maxMorale);

            // Desertion checks if morale is critical
            if (morale <= 20f)
            {
                CheckDesertionSave();
            }
        }

        //LOOKS FINE, NEED TO TEST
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

        //LOOKS FINE, NEED TO TEST
        private void UpdateHunger(Army parentArmy)
        {
            if (hunger > 40f)
            {
                isStarving = true;
            }
        }

        //LOOKS FINE
        private void CheckRankUp()
        {
            if (rank < 5 && experience >= rankThresholds[rank + 1])
            {
                rank++;
                // Rank up bonus
                maxHealth += 5f;
                // Recalculate stats with new rank
                RecalculateStats();

                Debug.Log($"{troopName} promoted to rank {rank}!");
            }
        }

        //LOOKS FINE, NEED TO TEST
        public void TakeDamage(float damage, bool inBattle = true)
        {
            health -= damage;

            if (health <= 50f && !isWounded)
            {
                isWounded = true;
                int woundType = UnityEngine.Random.Range(0, 3);
                switch (woundType)
                {
                    case 0:
                        woundSeverity = mildWound;
                        break;
                    case 1:
                        woundSeverity = wound;
                        break;
                    case 2:
                        woundSeverity = grievousWound;
                        break;
                }
            }

            // Immediate death check for massive damage
            if (health <= 0)
            {
                status = TroopStatus.Dead;
            }
        }

        //LOOKS FINE, NEED TO TEST
        public float CalculateCombatEffectiveness()
        {
            float effectiveness = 1f;

            // Wound factor
            if (isWounded)
            {
                effectiveness *= 1f - woundSeverity; // 30-80% reduction based on wound severity
            }
            // Morale factor
            if (morale < 30)
                effectiveness *= 0.8f;
            else if (morale > 70)
                effectiveness *= 1.2f;

            // Fatigue factor
            effectiveness *= 1f - (fatigue / maxFatigue) * 0.2f; // The multiplier ranges between 0.8 and 1.0

            effectiveness *= 1f - (hunger / maxHunger) * 0.2f; // The multiplier ranges between 0.8 and 1.0

            // Rank bonus
            effectiveness *= 1f + (rank * 0.1f); // 10% per rank

            // Unit cohesion
            if (parentUnit != null)
                effectiveness *= parentUnit.unitCohesion; // This also ranges between 0.8 and 1.2
            return effectiveness;
        }
    }
}