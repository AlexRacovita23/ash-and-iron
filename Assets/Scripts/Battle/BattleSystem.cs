using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;

namespace ArmySystem
{
    public enum BattleTactic
    {
        // Category-based tactics
        InfantryAttack,
        CavalryCharge,
        SkirmisherVolley,
        DefendAll,
        DefendInfantry,
        DefendCavalry,
        DefendSkirmishers,
        RetreatAll,
        RetreatInfantry,
        RetreatCavalry,
        RetreatSkirmishers,
        // Special tactics
        Hold // Do nothing, maintain current orders
    }

    public enum CombatState
    {
        None,
        InCombat,
        Retreating,
        Fled,
        Defeated
    }

    public class BattleTroop
    {
        public Troop originalTroop;
        public float battleMorale;
        public CombatState combatState = CombatState.InCombat;
        public int retreatTurnsRemaining = 0;
        public bool isEngaged = false; // Currently in melee
        public bool isSkirmishing = false; // Currently at range

        public BattleTroop(Troop troop)
        {
            originalTroop = troop;
            battleMorale = troop.morale;
        }
    }

    public class BattleUnit
    {
        public Unit originalUnit;
        public List<BattleTroop> battleTroops = new List<BattleTroop>();
        public TroopCategory category;

        public BattleUnit(Unit unit)
        {
            originalUnit = unit;
            category = unit.troopType.GetCategory();
            
            foreach (var troop in unit.troops.Where(t => t.status == TroopStatus.Active))
            {
                battleTroops.Add(new BattleTroop(troop));
            }
        }

        public int GetActiveTroopCount()
        {
            return battleTroops.Count(t => t.combatState == CombatState.InCombat);
        }
    }

    public class BattleArmy
    {
        public Army originalArmy;
        public List<BattleUnit> battleUnits = new List<BattleUnit>();
        public BattleTactic currentTactic = BattleTactic.Hold;
        public bool hasSelectedTactic = false;
        public bool isRetreating = false;
        public int armyRetreatTurns = 0;

        public BattleArmy(Army army)
        {
            originalArmy = army;
            
            foreach (var unit in army.units)
            {
                if (unit.troopType.GetCategory() != TroopCategory.NonCombat)
                {
                    battleUnits.Add(new BattleUnit(unit));
                }
            }
        }

        public float GetAverageBattleMorale()
        {
            var allTroops = battleUnits.SelectMany(u => u.battleTroops)
                .Where(t => t.combatState == CombatState.InCombat);
            
            if (!allTroops.Any()) return 0f;
            return allTroops.Average(t => t.battleMorale);
        }

        public int GetActiveTroopCount()
        {
            return battleUnits.Sum(u => u.GetActiveTroopCount());
        }

        public List<BattleTroop> GetTroopsByCategory(TroopCategory category)
        {
            return battleUnits.Where(u => u.category == category)
                .SelectMany(u => u.battleTroops)
                .Where(t => t.combatState == CombatState.InCombat)
                .ToList();
        }
    }

    public class Battle
    {
        public DateTime battleStartTime;
        public int currentPhase = 0;
        public bool isActive = true;
        public BattleArmy initiator;
        public BattleArmy defender;
        public HexCell battleLocation;

        // Battle log for UI
        public List<string> battleLog = new List<string>();

        public Battle(Army initiatingArmy, Army defendingArmy, HexCell location)
        {
            initiator = new BattleArmy(initiatingArmy);
            defender = new BattleArmy(defendingArmy);
            battleLocation = location;
            
            if (GameTimeManager.Instance != null)
            {
                battleStartTime = GameTimeManager.Instance.CurrentGameTime;
            }

            AddToLog($"Battle initiated between {initiatingArmy.armyName} and {defendingArmy.armyName}!");
        }

        public void ProcessBattlePhase()
        {
            currentPhase++;
            AddToLog($"\n--- Battle Phase {currentPhase} ---");

            // Process retreating armies first
            ProcessRetreats();

            // Check if battle should end
            if (CheckBattleEnd())
            {
                EndBattle();
                return;
            }

            // Execute tactics - 3 exchanges per phase
            for (int exchange = 0; exchange < 3; exchange++)
            {
                ExecuteTacticExchange();
                
                // Update morale after each exchange
                UpdateBattleMorale();
                
                // Check for routing troops
                CheckRoutingTroops();
            }

            // Reset tactic selection for next phase
            initiator.hasSelectedTactic = false;
            defender.hasSelectedTactic = false;
        }

        private void ExecuteTacticExchange()
        {
            // Execute initiator's tactic
            ExecuteTactic(initiator, defender);
            
            // Execute defender's tactic
            ExecuteTactic(defender, initiator);
        }

        private void ExecuteTactic(BattleArmy attacker, BattleArmy defender)
        {
            switch (attacker.currentTactic)
            {
                case BattleTactic.InfantryAttack:
                    ExecuteCategoryAttack(attacker, defender, TroopCategory.Infantry);
                    break;
                    
                case BattleTactic.CavalryCharge:
                    ExecuteCavalryCharge(attacker, defender);
                    break;
                    
                case BattleTactic.SkirmisherVolley:
                    ExecuteSkirmisherVolley(attacker, defender);
                    break;
                    
                case BattleTactic.DefendAll:
                case BattleTactic.DefendInfantry:
                case BattleTactic.DefendCavalry:
                case BattleTactic.DefendSkirmishers:
                    // Defensive stance - troops defend but don't attack
                    SetDefensiveStance(attacker, attacker.currentTactic);
                    break;
                    
                case BattleTactic.RetreatAll:
                case BattleTactic.RetreatInfantry:
                case BattleTactic.RetreatCavalry:
                case BattleTactic.RetreatSkirmishers:
                    InitiateRetreat(attacker, attacker.currentTactic);
                    break;
                    
                case BattleTactic.Hold:
                    // Continue previous orders
                    break;
            }
        }

        private void ExecuteCategoryAttack(BattleArmy attacker, BattleArmy defender, TroopCategory category)
        {
            var attackingTroops = attacker.GetTroopsByCategory(category);
            if (attackingTroops.Count == 0) return;

            // Infantry engage closest enemies
            var targetTroops = defender.battleUnits
                .SelectMany(u => u.battleTroops)
                .Where(t => t.combatState == CombatState.InCombat)
                .ToList();

            if (targetTroops.Count == 0) return;

            AddToLog($"{attacker.originalArmy.armyName}'s {category} attack!");

            foreach (var attTroop in attackingTroops)
            {
                if (targetTroops.Count == 0) break;
                
                var target = targetTroops[UnityEngine.Random.Range(0, targetTroops.Count)];
                DealDamage(attTroop, target, false);
                
                // Counter-attack if in melee
                if (target.combatState == CombatState.InCombat && !target.isSkirmishing)
                {
                    DealDamage(target, attTroop, true);
                }
            }
        }

        private void ExecuteCavalryCharge(BattleArmy attacker, BattleArmy defender)
        {
            var cavalry = attacker.GetTroopsByCategory(TroopCategory.Cavalry);
            if (cavalry.Count == 0) return;

            AddToLog($"{attacker.originalArmy.armyName}'s cavalry charges!");

            // Cavalry targets priority: Skirmishers > Infantry > Cavalry
            var skirmishers = defender.GetTroopsByCategory(TroopCategory.Skirmisher);
            var infantry = defender.GetTroopsByCategory(TroopCategory.Infantry);
            var enemyCavalry = defender.GetTroopsByCategory(TroopCategory.Cavalry);

            List<BattleTroop> targets = new List<BattleTroop>();
            targets.AddRange(skirmishers);
            targets.AddRange(infantry);
            targets.AddRange(enemyCavalry);

            foreach (var cavTroop in cavalry)
            {
                if (targets.Count == 0) break;
                
                var target = targets[UnityEngine.Random.Range(0, targets.Count)];
                
                // Cavalry gets bonus vs skirmishers and retreating units
                bool isChargeBonus = target.originalTroop.troopType.GetCategory() == TroopCategory.Skirmisher ||
                                   target.combatState == CombatState.Retreating;
                
                DealDamage(cavTroop, target, false, isChargeBonus ? 1.5f : 1f);
                
                // Reduced counter-attack from skirmishers
                if (target.combatState == CombatState.InCombat)
                {
                    float counterMultiplier = target.originalTroop.troopType.GetCategory() == TroopCategory.Skirmisher ? 0.3f : 1f;
                    DealDamage(target, cavTroop, true, counterMultiplier);
                }
            }
        }

        private void ExecuteSkirmisherVolley(BattleArmy attacker, BattleArmy defender)
        {
            var skirmishers = attacker.GetTroopsByCategory(TroopCategory.Skirmisher);
            if (skirmishers.Count == 0) return;

            AddToLog($"{attacker.originalArmy.armyName}'s skirmishers loose volleys!");

            var targets = defender.battleUnits
                .SelectMany(u => u.battleTroops)
                .Where(t => t.combatState == CombatState.InCombat)
                .ToList();

            foreach (var skirmisher in skirmishers)
            {
                if (targets.Count == 0) break;
                
                var target = targets[UnityEngine.Random.Range(0, targets.Count)];
                skirmisher.isSkirmishing = true;
                
                DealDamage(skirmisher, target, false);
                
                // No counter-attack from infantry at range
                if (target.originalTroop.troopType.GetCategory() == TroopCategory.Skirmisher)
                {
                    DealDamage(target, skirmisher, true);
                }
            }
        }

        private void DealDamage(BattleTroop attacker, BattleTroop defender, bool isCounter, float damageMultiplier = 1f)
        {
            if (attacker.combatState != CombatState.InCombat || defender.combatState == CombatState.Fled)
                return;

            var att = attacker.originalTroop;
            var def = defender.originalTroop;

            // Apply retreat penalty
            if (attacker.combatState == CombatState.Retreating)
                damageMultiplier *= 0.5f;

            // Calculate damage
            float armorPercent = def.armor / 100f;
            float softDamage = att.softAttack * att.CalculateCombatEffectiveness() * damageMultiplier;
            float hardDamage = att.hardAttack * att.CalculateCombatEffectiveness() * damageMultiplier;

            // Apply armor reduction
            softDamage *= (1f - armorPercent);
            hardDamage *= (1f - armorPercent * 0.5f);

            // Apply defense reduction
            softDamage = Mathf.Max(5f, softDamage - def.defense);
            hardDamage = Mathf.Max(5f, hardDamage - def.defense);

            float totalDamage = softDamage + hardDamage;

            // Apply damage
            def.TakeDamage(totalDamage, true);

            // Reduce battle morale
            defender.battleMorale -= totalDamage * 0.1f; // 10% of damage reduces morale
        }

        private void SetDefensiveStance(BattleArmy army, BattleTactic tactic)
        {
            TroopCategory? category = null;
            
            switch (tactic)
            {
                case BattleTactic.DefendInfantry:
                    category = TroopCategory.Infantry;
                    break;
                case BattleTactic.DefendCavalry:
                    category = TroopCategory.Cavalry;
                    break;
                case BattleTactic.DefendSkirmishers:
                    category = TroopCategory.Skirmisher;
                    break;
            }

            string message = category.HasValue ? 
                $"{army.originalArmy.armyName}'s {category} take defensive positions!" :
                $"{army.originalArmy.armyName} takes defensive positions!";
                
            AddToLog(message);
        }

        private void InitiateRetreat(BattleArmy army, BattleTactic tactic)
        {
            List<BattleTroop> retreatingTroops = new List<BattleTroop>();

            switch (tactic)
            {
                case BattleTactic.RetreatAll:
                    army.isRetreating = true;
                    army.armyRetreatTurns = 2;
                    retreatingTroops = army.battleUnits.SelectMany(u => u.battleTroops).ToList();
                    AddToLog($"{army.originalArmy.armyName} begins full retreat!");
                    break;
                    
                case BattleTactic.RetreatInfantry:
                    retreatingTroops = army.GetTroopsByCategory(TroopCategory.Infantry);
                    AddToLog($"{army.originalArmy.armyName}'s infantry begins retreat!");
                    break;
                    
                case BattleTactic.RetreatCavalry:
                    retreatingTroops = army.GetTroopsByCategory(TroopCategory.Cavalry);
                    AddToLog($"{army.originalArmy.armyName}'s cavalry begins retreat!");
                    break;
                    
                case BattleTactic.RetreatSkirmishers:
                    retreatingTroops = army.GetTroopsByCategory(TroopCategory.Skirmisher);
                    AddToLog($"{army.originalArmy.armyName}'s skirmishers begins retreat!");
                    break;
            }

            foreach (var troop in retreatingTroops)
            {
                troop.combatState = CombatState.Retreating;
                troop.retreatTurnsRemaining = 2;
            }
        }

        private void ProcessRetreats()
        {
            ProcessArmyRetreats(initiator);
            ProcessArmyRetreats(defender);
        }

        private void ProcessArmyRetreats(BattleArmy army)
        {
            if (army.isRetreating)
            {
                army.armyRetreatTurns--;
                if (army.armyRetreatTurns <= 0)
                {
                    // Army successfully retreated
                    foreach (var unit in army.battleUnits)
                    {
                        foreach (var troop in unit.battleTroops)
                        {
                            if (troop.combatState == CombatState.Retreating)
                            {
                                troop.combatState = CombatState.Fled;
                            }
                        }
                    }
                }
            }

            // Process individual troop retreats
            foreach (var unit in army.battleUnits)
            {
                foreach (var troop in unit.battleTroops)
                {
                    if (troop.combatState == CombatState.Retreating)
                    {
                        troop.retreatTurnsRemaining--;
                        if (troop.retreatTurnsRemaining <= 0)
                        {
                            troop.combatState = CombatState.Fled;
                        }
                    }
                }
            }
        }

        private void UpdateBattleMorale()
        {
            UpdateArmyMorale(initiator);
            UpdateArmyMorale(defender);
        }

        private void UpdateArmyMorale(BattleArmy army)
        {
            // Apply morale penalties for casualties and retreating units
            int totalTroops = army.battleUnits.Sum(u => u.battleTroops.Count);
            int activeTroops = army.GetActiveTroopCount();
            float casualtyRatio = 1f - (activeTroops / (float)totalTroops);

            foreach (var unit in army.battleUnits)
            {
                foreach (var troop in unit.battleTroops)
                {
                    if (troop.combatState == CombatState.InCombat)
                    {
                        // Morale penalty for casualties
                        troop.battleMorale -= casualtyRatio * 5f;
                        
                        // Morale penalty if army is retreating
                        if (army.isRetreating)
                        {
                            troop.battleMorale -= 5f;
                        }
                    }
                }
            }
        }

        private void CheckRoutingTroops()
        {
            CheckArmyRouting(initiator);
            CheckArmyRouting(defender);
        }

        private void CheckArmyRouting(BattleArmy army)
        {
            foreach (var unit in army.battleUnits)
            {
                foreach (var troop in unit.battleTroops)
                {
                    if (troop.combatState == CombatState.InCombat && troop.battleMorale <= 20f)
                    {
                        troop.combatState = CombatState.Fled;
                        AddToLog($"{troop.originalTroop.troopName} flees in terror!");
                    }
                }
            }
        }

        private bool CheckBattleEnd()
        {
            bool army1Defeated = initiator.GetActiveTroopCount() == 0 || initiator.GetAverageBattleMorale() <= 20f;
            bool army2Defeated = defender.GetActiveTroopCount() == 0 || defender.GetAverageBattleMorale() <= 20f;

            return army1Defeated || army2Defeated || (initiator.isRetreating && defender.armyRetreatTurns <= 0) || 
                   (initiator.isRetreating && defender.armyRetreatTurns <= 0);
        }

        private void EndBattle()
        {
            isActive = false;
            
            // Determine outcome
            bool army1Won = initiator.GetActiveTroopCount() > 0 && initiator.GetAverageBattleMorale() > 20f;
            bool army2Won = defender.GetActiveTroopCount() > 0 && defender.GetAverageBattleMorale() > 20f;

            if (army1Won && !army2Won)
            {
                AddToLog($"\n{initiator.originalArmy.armyName} is victorious!");
                initiator.originalArmy.RecordBattleResult(true, 0, 0); // TODO: Calculate casualties
            }
            else if (army2Won && !army1Won)
            {
                AddToLog($"\n{defender.originalArmy.armyName} is victorious!");
                defender.originalArmy.RecordBattleResult(true, 0, 0);
            }
            else
            {
                AddToLog($"\nBoth armies retreat from the battlefield!");
            }

            // Apply battle results
            ApplyBattleResults();
        }

        private void ApplyBattleResults()
        {
            // Update original armies with casualties and fled troops
            ApplyArmyResults(initiator);
            ApplyArmyResults(defender);

            // Handle retreating armies - move them 2 hexes away
            if (ShouldArmyRetreat(initiator))
            {
                MoveArmyAfterRetreat(initiator.originalArmy);
            }
            if (ShouldArmyRetreat(defender))
            {
                MoveArmyAfterRetreat(defender.originalArmy);
            }
        }

        private bool ShouldArmyRetreat(BattleArmy battleArmy)
        {
            return battleArmy.isRetreating || battleArmy.GetAverageBattleMorale() <= 20f || 
                   battleArmy.GetActiveTroopCount() == 0;
        }

        private void ApplyArmyResults(BattleArmy battleArmy)
        {
            foreach (var battleUnit in battleArmy.battleUnits)
            {
                var originalUnit = battleUnit.originalUnit;
                
                // Remove fled and dead troops
                foreach (var battleTroop in battleUnit.battleTroops)
                {
                    if (battleTroop.combatState == CombatState.Fled)
                    {
                        battleTroop.originalTroop.status = TroopStatus.Deserted;
                    }
                    else if (battleTroop.originalTroop.health <= 0)
                    {
                        battleTroop.originalTroop.status = TroopStatus.Dead;
                    }
                }
            }
        }

        private void MoveArmyAfterRetreat(Army army)
        {
            if (battleLocation == null) return;

            // Get valid retreat locations (2 hexes away)
            var retreatLocations = GetRetreatLocations(battleLocation);
            
            if (retreatLocations.Count > 0)
            {
                var newLocation = retreatLocations[UnityEngine.Random.Range(0, retreatLocations.Count)];
                // This would need to be implemented in the actual movement system
                // For now, just log it
                AddToLog($"{army.armyName} retreats to {newLocation.coordinates}");
            }
        }

        private List<HexCell> GetRetreatLocations(HexCell center)
        {
            List<HexCell> validLocations = new List<HexCell>();
            
            // This is a simplified version - in practice, you'd use the hex grid
            // to find all cells exactly 2 hexes away
            Queue<(HexCell cell, int distance)> toCheck = new Queue<(HexCell, int)>();
            HashSet<HexCell> visited = new HashSet<HexCell>();
            
            toCheck.Enqueue((center, 0));
            visited.Add(center);
            
            while (toCheck.Count > 0)
            {
                var (cell, distance) = toCheck.Dequeue();
                
                if (distance == 2 && cell.isWalkable)
                {
                    validLocations.Add(cell);
                }
                else if (distance < 2)
                {
                    foreach (var neighbor in cell.GetWalkableNeighbors())
                    {
                        if (!visited.Contains(neighbor))
                        {
                            visited.Add(neighbor);
                            toCheck.Enqueue((neighbor, distance + 1));
                        }
                    }
                }
            }
            
            return validLocations;
        }

        private void AddToLog(string message)
        {
            battleLog.Add($"[{GameTimeManager.Instance?.CurrentGameTime:HH:mm}] {message}");
            Debug.Log($"Battle: {message}");
        }
    }
}