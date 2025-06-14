using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;

namespace ArmySystem
{
    public enum BattleTactic
    {
        // Offensive tactics
        SkirmishFocus,      // Skirmishers attack, others hold
        InfantryAssault,    // Infantry attack, cavalry supports, skirmishers harass
        CavalryCharge,      // Cavalry charges, infantry follows, skirmishers support
        AllOutAttack,       // Everyone attacks

        // Defensive tactics
        DefensiveLine,      // All units defend, skirmishers behind infantry
        SkirmishAndRetreat, // Skirmishers harass while others prepare retreat
        ShieldWall,         // Infantry defend strongly, others support

        // Specialized tactics
        HammerAndAnvil,     // Infantry holds, cavalry flanks, skirmishers suppress
        FeintedRetreat,     // Fake retreat to lure enemy, then counter

        // Retreat tactics
        OrderedRetreat,     // Organized retreat, skirmishers cover
        FullRetreat,        // Everyone retreats

        // Default
        Hold                // All units hold position
    }


    public enum CombatState
    {
        None,
        InCombat,
        Retreating,
        Fled,
        Defeated
    }
    public static class TacticComposition
    {
        public struct TroopBehavior
        {
            public float attackIntensity;  // 0 = hold, 0.5 = cautious, 1.0 = full attack
            public bool isDefending;
            public bool isRetreating;
            public bool isSkirmishing;    // For infantry trying to fight at range
            public float damageModifier;   // Incoming damage multiplier
            public float attackModifier;   // Outgoing damage multiplier

            public TroopBehavior(float attack, bool defend, bool retreat, bool skirmish, float damageMod, float attackMod)
            {
                attackIntensity = attack;
                isDefending = defend;
                isRetreating = retreat;
                isSkirmishing = skirmish;
                damageModifier = damageMod;
                attackModifier = attackMod;
            }
        }

        public struct TacticData
        {
            public TroopBehavior infantry;
            public TroopBehavior cavalry;
            public TroopBehavior skirmisher;
            public string description;
        }

        public static Dictionary<BattleTactic, TacticData> tacticCompositions = new Dictionary<BattleTactic, TacticData>
    {
        { BattleTactic.SkirmishFocus, new TacticData {
            infantry = new TroopBehavior(0f, false, false, false, 1f, 1f),      // Hold
            cavalry = new TroopBehavior(0f, false, false, false, 1f, 1f),       // Hold
            skirmisher = new TroopBehavior(1f, false, false, true, 1f, 1f),     // Full attack
            description = "Skirmishers engage while main forces hold"
        }},

        { BattleTactic.InfantryAssault, new TacticData {
            infantry = new TroopBehavior(1f, false, false, false, 1f, 1f),      // Full attack
            cavalry = new TroopBehavior(0.3f, false, false, false, 1f, 1f),     // Light support
            skirmisher = new TroopBehavior(0.5f, false, false, true, 1f, 1f),   // Harass
            description = "Infantry leads assault with support"
        }},

        { BattleTactic.CavalryCharge, new TacticData {
            infantry = new TroopBehavior(0.5f, false, false, false, 1f, 1f),    // Follow up
            cavalry = new TroopBehavior(1f, false, false, false, 1f, 1.2f),     // Full charge with bonus
            skirmisher = new TroopBehavior(0.3f, false, false, true, 1f, 1f),   // Light support
            description = "Cavalry charges with infantry following"
        }},

        { BattleTactic.AllOutAttack, new TacticData {
            infantry = new TroopBehavior(1f, false, false, false, 1.2f, 1f),    // Full attack, takes more damage
            cavalry = new TroopBehavior(1f, false, false, false, 1.2f, 1f),     // Full attack, takes more damage
            skirmisher = new TroopBehavior(1f, false, false, true, 1.2f, 1f),   // Full attack, takes more damage
            description = "All forces attack aggressively"
        }},

        { BattleTactic.DefensiveLine, new TacticData {
            infantry = new TroopBehavior(0f, true, false, false, 0.6f, 0.8f),   // Defend, reduced damage
            cavalry = new TroopBehavior(0f, true, false, false, 0.7f, 0.8f),    // Defend
            skirmisher = new TroopBehavior(0.3f, true, false, true, 0.8f, 0.8f),// Light harass from safety
            description = "Form defensive positions"
        }},

        { BattleTactic.SkirmishAndRetreat, new TacticData {
            infantry = new TroopBehavior(0f, false, true, false, 1f, 0.5f),     // Preparing retreat
            cavalry = new TroopBehavior(0f, false, true, false, 1f, 0.5f),      // Preparing retreat
            skirmisher = new TroopBehavior(0.7f, false, false, true, 1f, 1f),   // Cover retreat
            description = "Skirmishers cover while army prepares retreat"
        }},

        { BattleTactic.ShieldWall, new TacticData {
            infantry = new TroopBehavior(0.2f, true, false, false, 0.4f, 0.7f), // Strong defense
            cavalry = new TroopBehavior(0f, true, false, false, 0.8f, 0.8f),    // Support defense
            skirmisher = new TroopBehavior(0.5f, false, false, true, 1f, 1f),   // Harass from behind
            description = "Infantry forms shield wall"
        }},

        { BattleTactic.HammerAndAnvil, new TacticData {
            infantry = new TroopBehavior(0.3f, true, false, false, 0.7f, 0.9f), // Hold the line
            cavalry = new TroopBehavior(0.8f, false, false, false, 1f, 1.1f),   // Flank attack
            skirmisher = new TroopBehavior(0.6f, false, false, true, 1f, 1f),   // Suppress
            description = "Infantry holds while cavalry flanks"
        }},

        { BattleTactic.FeintedRetreat, new TacticData {
            infantry = new TroopBehavior(0.4f, false, false, true, 0.8f, 0.9f), // Skirmish retreat
            cavalry = new TroopBehavior(0f, false, false, false, 1f, 1f),       // Wait for counter
            skirmisher = new TroopBehavior(0.8f, false, false, true, 1f, 1f),   // Harass pursuers
            description = "Feint retreat to draw enemy in"
        }},

        { BattleTactic.OrderedRetreat, new TacticData {
            infantry = new TroopBehavior(0f, false, true, false, 0.8f, 0.5f),   // Retreat
            cavalry = new TroopBehavior(0f, false, true, false, 0.8f, 0.5f),    // Retreat
            skirmisher = new TroopBehavior(0.5f, false, true, true, 1f, 0.8f),  // Cover retreat
            description = "Organized withdrawal with skirmisher cover"
        }},

        { BattleTactic.FullRetreat, new TacticData {
            infantry = new TroopBehavior(0f, false, true, false, 1.2f, 0.3f),   // Full retreat
            cavalry = new TroopBehavior(0f, false, true, false, 1.2f, 0.3f),    // Full retreat
            skirmisher = new TroopBehavior(0f, false, true, true, 1.2f, 0.3f),  // Full retreat
            description = "All forces retreat immediately"
        }},

        { BattleTactic.Hold, new TacticData {
            infantry = new TroopBehavior(0f, false, false, false, 1f, 1f),      // Hold
            cavalry = new TroopBehavior(0f, false, false, false, 1f, 1f),       // Hold
            skirmisher = new TroopBehavior(0f, false, false, false, 1f, 1f),    // Hold
            description = "All forces hold position"
        }}
    };
    }

    public class BattleTroop
    {
        public Troop originalTroop;
        public float battleMorale;
        public CombatState combatState = CombatState.InCombat;
        public int retreatTurnsRemaining = 0;
        public bool isEngaged = false;
        public bool isSkirmishing = false;

        // Current behavior modifiers
        public float currentDamageModifier = 1f;
        public float currentAttackModifier = 1f;
        public bool isDefending = false;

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
        // Add these fields to track tactic history
        private Dictionary<BattleArmy, List<(int phase, BattleTactic tactic)>> tacticHistory =
            new Dictionary<BattleArmy, List<(int, BattleTactic)>>();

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

            // Initialize tactic history
            tacticHistory[initiator] = new List<(int, BattleTactic)>();
            tacticHistory[defender] = new List<(int, BattleTactic)>();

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

            // Record tactics for this phase BEFORE executing them
            if (initiator.hasSelectedTactic)
            {
                tacticHistory[initiator].Add((currentPhase, initiator.currentTactic));
            }
            if (defender.hasSelectedTactic)
            {
                tacticHistory[defender].Add((currentPhase, defender.currentTactic));
            }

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
            initiator.currentTactic = BattleTactic.Hold; // Reset to default
            defender.currentTactic = BattleTactic.Hold; // Reset to default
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
            var tacticData = TacticComposition.tacticCompositions[attacker.currentTactic];

            AddToLog($"{attacker.originalArmy.armyName} executes {attacker.currentTactic}: {tacticData.description}");

            // Execute infantry behavior
            var infantry = attacker.GetTroopsByCategory(TroopCategory.Infantry);
            if (infantry.Count > 0)
            {
                ExecuteTroopBehavior(attacker, defender, TroopCategory.Infantry, tacticData.infantry);
            }

            // Execute cavalry behavior
            var cavalry = attacker.GetTroopsByCategory(TroopCategory.Cavalry);
            if (cavalry.Count > 0)
            {
                ExecuteTroopBehavior(attacker, defender, TroopCategory.Cavalry, tacticData.cavalry);
            }

            // Execute skirmisher behavior
            var skirmishers = attacker.GetTroopsByCategory(TroopCategory.Skirmisher);
            if (skirmishers.Count > 0)
            {
                ExecuteTroopBehavior(attacker, defender, TroopCategory.Skirmisher, tacticData.skirmisher);
            }
        }

        private void ExecuteTroopBehavior(BattleArmy attacker, BattleArmy defender, TroopCategory category, TacticComposition.TroopBehavior behavior)
        {
            var troops = attacker.GetTroopsByCategory(category);
            if (troops.Count == 0) return;

            // Handle retreat
            if (behavior.isRetreating)
            {
                foreach (var troop in troops)
                {
                    troop.combatState = CombatState.Retreating;
                    troop.retreatTurnsRemaining = 2;
                }
                return;
            }

            // Apply defensive modifiers
            foreach (var troop in troops)
            {
                troop.currentDamageModifier = behavior.damageModifier;
                troop.currentAttackModifier = behavior.attackModifier;
                troop.isDefending = behavior.isDefending;
            }

            // Handle attacks based on intensity
            if (behavior.attackIntensity > 0)
            {
                // Get targets
                var targets = GetTargetsForCategory(defender, category, behavior.isSkirmishing);

                int attackingTroops = Mathf.CeilToInt(troops.Count * behavior.attackIntensity);

                for (int i = 0; i < attackingTroops && i < troops.Count; i++)
                {
                    if (targets.Count == 0) break;

                    var attackerTroop = troops[i];
                    var target = targets[UnityEngine.Random.Range(0, targets.Count)];

                    // Apply behavior modifiers
                    float damageMultiplier = behavior.attackModifier;

                    // Special case: Infantry skirmishing takes more damage from cavalry charges
                    if (category == TroopCategory.Infantry && behavior.isSkirmishing)
                    {
                        var defenderTactic = TacticComposition.tacticCompositions[defender.currentTactic];
                        if (defenderTactic.cavalry.attackIntensity > 0.8f) // Cavalry charging
                        {
                            attackerTroop.currentDamageModifier *= 1.5f; // Take extra damage
                        }
                    }

                    DealDamage(attackerTroop, target, false, damageMultiplier);

                    // Counter-attack based on range
                    if (behavior.isSkirmishing)
                    {
                        // Only other skirmishers can counter at range
                        if (target.originalTroop.troopType.GetCategory() == TroopCategory.Skirmisher)
                        {
                            DealDamage(target, attackerTroop, true);
                        }
                    }
                    else
                    {
                        // Melee counter-attack - check combatState instead of isRetreating
                        if (target.combatState == CombatState.InCombat)
                        {
                            DealDamage(target, attackerTroop, true);
                        }
                    }
                }
            }
        }
        private List<BattleTroop> GetTargetsForCategory(BattleArmy defender, TroopCategory attackerCategory, bool isSkirmishing)
        {
            var allTargets = defender.battleUnits
                .SelectMany(u => u.battleTroops)
                .Where(t => t.combatState == CombatState.InCombat)
                .ToList();

            // Cavalry prefers to target skirmishers and retreating units
            if (attackerCategory == TroopCategory.Cavalry)
            {
                var preferredTargets = allTargets
                    .Where(t => t.originalTroop.troopType.GetCategory() == TroopCategory.Skirmisher ||
                               t.combatState == CombatState.Retreating)
                    .ToList();

                return preferredTargets.Count > 0 ? preferredTargets : allTargets;
            }

            return allTargets;
        }

        // Add method to get tactic history
        public List<(int phase, BattleTactic tactic)> GetTacticHistory(BattleArmy army)
        {
            if (tacticHistory.ContainsKey(army))
            {
                return new List<(int, BattleTactic)>(tacticHistory[army]);
            }
            return new List<(int, BattleTactic)>();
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

        private void DealDamage(BattleTroop attacker, BattleTroop defender, bool isCounter, float additionalMultiplier = 1f)
        {
            if (attacker.combatState != CombatState.InCombat || defender.combatState == CombatState.Fled)
                return;

            var att = attacker.originalTroop;
            var def = defender.originalTroop;

            // Apply all modifiers
            float damageMultiplier = additionalMultiplier * attacker.currentAttackModifier;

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

            // Apply defender's damage modifier
            totalDamage *= defender.currentDamageModifier;

            // Apply damage
            def.TakeDamage(totalDamage, true);

            // Reduce battle morale
            defender.battleMorale -= totalDamage * 0.1f;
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