using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;
using System.IO;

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
        Defeated,
        Wounded,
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
            skirmisher = new TroopBehavior(0.8f, false, false, false, 1f, 1f),   // Harass pursuers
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

        // Track kills made during this battle
        public int killsThisBattle = 0;

        public BattleTroop(Troop troop)
        {
            originalTroop = troop;
            battleMorale = troop.morale;
            killsThisBattle = 0;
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

            foreach (var troop in unit.troops.Where(t => t.status == TroopStatus.Active && !t.isWounded))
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
            return battleUnits.Sum(u => u.battleTroops.Count(t => t.combatState == CombatState.InCombat));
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
        // Track tactic history
        private Dictionary<BattleArmy, List<(int phase, BattleTactic tactic)>> tacticHistory =
            new Dictionary<BattleArmy, List<(int, BattleTactic)>>();

        // Track participating troops for battle participation tracking
        private HashSet<Troop> participatingTroops = new HashSet<Troop>();

        // Track kills for experience rewards
        private const float KILL_EXPERIENCE_BONUS = 50f;
        private const float PHASE_SURVIVAL_EXPERIENCE = 5f;
        private const float BATTLE_SURVIVAL_EXPERIENCE = 25f;
        private const float VICTORY_EXPERIENCE_BONUS = 15f;

        public DateTime battleStartTime;
        public int currentPhase = 0;
        public bool isActive = true;
        public BattleArmy initiator;
        public BattleArmy defender;
        public HexCell battleLocation;
        
        // Too lazy to actually change where logs are added so I have this counter
        public int logCounter = 0;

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

            // Track all participating troops
            TrackParticipatingTroops(initiator);
            TrackParticipatingTroops(defender);

            if (GameTimeManager.Instance != null)
            {
                battleStartTime = GameTimeManager.Instance.CurrentGameTime;
            }

            AddToLog($"Battle initiated between {initiatingArmy.armyName} and {defendingArmy.armyName}!");

            // Log wounded troops not participating
            int initiatorWounded = initiatingArmy.units.Sum(u => u.GetWoundedCount());
            int defenderWounded = defendingArmy.units.Sum(u => u.GetWoundedCount());

            if (initiatorWounded > 0)
            {
                AddToLog($"{initiatingArmy.armyName} has {initiatorWounded} wounded troops unable to fight.");
            }
            if (defenderWounded > 0)
            {
                AddToLog($"{defendingArmy.armyName} has {defenderWounded} wounded troops unable to fight.");
            }
        }

        private void TrackParticipatingTroops(BattleArmy army)
        {
            foreach (var unit in army.battleUnits)
            {
                foreach (var battleTroop in unit.battleTroops)
                {
                    if (battleTroop.originalTroop.status == TroopStatus.Active && !battleTroop.originalTroop.isWounded)
                    {
                        participatingTroops.Add(battleTroop.originalTroop);
                        // Increment battles participated counter at battle start
                        battleTroop.originalTroop.battlesParticipated++;
                    }
                }
            }
        }

        public void ProcessBattlePhase()
        {
            currentPhase++;
            logCounter = 0; // Reset log counter for new phase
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
                logCounter++;

                ExecuteTacticExchange();

                // Update morale after each exchange
                UpdateBattleMorale();

                // Check for routing troops
                CheckRoutingTroops();

                //Remove wounded troops
                RemoveWoundedTroops();
            }

            // Give experience to surviving troops each phase
            AwardPhaseExperience();

            // Reset tactic selection for next phase
            initiator.hasSelectedTactic = false;
            defender.hasSelectedTactic = false;
            initiator.currentTactic = BattleTactic.Hold; // Reset to default
            defender.currentTactic = BattleTactic.Hold; // Reset to default

            var playerArmy = ArmyManager.Instance.GetPlayerArmy();
            bool playerIsInitiator = (initiator.originalArmy == playerArmy);

            if (!playerIsInitiator)
            {
                // Enemy initiated the battle, so enemy (initiator) should select first for next phase
                if (BattleManager.Instance != null)
                {
                    // Get the BattleUI to trigger AI selection
                    var battleUI = BattleManager.Instance.battleUI;
                    if (battleUI != null)
                    {
                        battleUI.SelectAITacticForNextPhase();
                    }
                }
            }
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

            if(logCounter == 1)
            {
                AddToLog($"{attacker.originalArmy.armyName} executes {attacker.currentTactic}: {tacticData.description}");
            }

            // Execute skirmisher behavior
            var skirmishers = attacker.GetTroopsByCategory(TroopCategory.Skirmisher);
            if (skirmishers.Count > 0)
            {
                ExecuteTroopBehavior(attacker, defender, TroopCategory.Skirmisher, tacticData.skirmisher);
            }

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
                troop.retreatTurnsRemaining = 0;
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

                    bool killedTarget = DealDamage(attackerTroop, target, false, damageMultiplier);

                    // Award kill experience if target was killed
                    if (killedTarget)
                    {
                        AwardKillExperience(attackerTroop);
                    }

                    // Counter-attack based on range
                    if (behavior.isSkirmishing)
                    {
                        // Only other skirmishers can counter at range
                        if (target.originalTroop.troopType.GetCategory() == TroopCategory.Skirmisher &&
                            target.combatState == CombatState.InCombat)
                        {
                            bool killedAttacker = DealDamage(target, attackerTroop, true);

                            // Award kill experience for counter-attack kill
                            if (killedAttacker)
                            {
                                AwardKillExperience(target);
                            }
                        }
                    }
                    else
                    {
                        // Melee counter-attack
                        if (target.combatState == CombatState.InCombat)
                        {
                            bool killedAttacker = DealDamage(target, attackerTroop, true);

                            // Award kill experience for counter-attack kill
                            if (killedAttacker)
                            {
                                AwardKillExperience(target);
                            }
                        }
                    }
                }
            }
        }

        private void AwardKillExperience(BattleTroop killer)
        {
            // Award experience for the kill
            killer.originalTroop.experience += KILL_EXPERIENCE_BONUS;

            // Increment kill counter
            killer.originalTroop.enemiesKilled++;
            killer.killsThisBattle++;

            Debug.Log($"{killer.originalTroop.troopName} killed an enemy! Total kills: {killer.originalTroop.enemiesKilled}, XP gained: {KILL_EXPERIENCE_BONUS}");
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

        private void AwardPhaseExperience()
        {
            // Award experience to all troops that survived this phase
            AwardPhaseExperienceToArmy(initiator);
            AwardPhaseExperienceToArmy(defender);
        }

        private void AwardPhaseExperienceToArmy(BattleArmy army)
        {
            foreach (var unit in army.battleUnits)
            {
                foreach (var battleTroop in unit.battleTroops)
                {
                    if (battleTroop.combatState == CombatState.InCombat &&
                        battleTroop.originalTroop.status == TroopStatus.Active)
                    {
                        battleTroop.originalTroop.experience += PHASE_SURVIVAL_EXPERIENCE;
                    }
                }
            }
        }

        private bool DealDamage(BattleTroop attacker, BattleTroop defender, bool isCounter, float additionalMultiplier = 1f)
        {
            if (attacker.combatState != CombatState.InCombat || defender.combatState == CombatState.Fled)
                return false;

            var att = attacker.originalTroop;
            var def = defender.originalTroop;

            // Store pre-damage health to check if this attack killed the target
            float preAttackHealth = def.health;
            bool wasAlive = (def.status == TroopStatus.Active);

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

            // Check if this attack killed the target
            bool killedTarget = wasAlive && (def.status == TroopStatus.Dead || def.health <= 0);

            return killedTarget;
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

        private void RemoveWoundedTroops()
        {
            RemoveWoundedFromArmy(initiator);
            RemoveWoundedFromArmy(defender);
        }

        private void RemoveWoundedFromArmy(BattleArmy army)
        {
            foreach (var battleUnit in army.battleUnits)
            {
                var troopsToRemove = new List<BattleTroop>();

                foreach (var battleTroop in battleUnit.battleTroops)
                {
                    var troop = battleTroop.originalTroop;

                    // Check if troop became wounded during this exchange
                    if (troop.isWounded && battleTroop.combatState == CombatState.InCombat)
                    {
                        battleTroop.combatState = CombatState.Wounded;
                        troopsToRemove.Add(battleTroop);

                        AddToLog($"{troop.troopName} from {battleUnit.originalUnit.unitName} is wounded and removed from combat!");
                    }
                    // Also remove dead troops
                    else if (troop.status == TroopStatus.Dead && battleTroop.combatState == CombatState.InCombat)
                    {
                        battleTroop.combatState = CombatState.Defeated;
                        troopsToRemove.Add(battleTroop);

                        AddToLog($"{troop.troopName} from {battleUnit.originalUnit.unitName} has fallen in battle!");
                    }
                }

                // Remove wounded/dead troops from battle
                foreach (var troopToRemove in troopsToRemove)
                {
                    battleUnit.battleTroops.Remove(troopToRemove);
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

            BattleArmy winner = null;
            BattleArmy loser = null;

            if (army1Won && !army2Won)
            {
                AddToLog($"\n{initiator.originalArmy.armyName} is victorious!");
                initiator.originalArmy.RecordBattleResult(true, 0, 0); // TODO: Calculate casualties
                defender.originalArmy.RecordBattleResult(false, 0, 0);
                winner = initiator;
                loser = defender;
            }
            else if (army2Won && !army1Won)
            {
                AddToLog($"\n{defender.originalArmy.armyName} is victorious!");
                defender.originalArmy.RecordBattleResult(true, 0, 0);
                initiator.originalArmy.RecordBattleResult(false, 0, 0);
                winner = defender;
                loser = initiator;
            }
            else
            {
                AddToLog($"\nBoth armies retreat from the battlefield!");
                // Both armies get a loss recorded
                initiator.originalArmy.RecordBattleResult(false, 0, 0);
                defender.originalArmy.RecordBattleResult(false, 0, 0);
            }

            // Award final battle experience
            AwardBattleSurvivalExperience(initiator, winner == initiator);
            AwardBattleSurvivalExperience(defender, winner == defender);

            // Apply battle results
            ApplyBattleResults();

            var playerArmy = ArmyManager.Instance?.GetPlayerArmy();
            if (playerArmy != null)
            {
                // Check if player army was completely wiped out in battle
                var aliveTroops = playerArmy.units.SelectMany(u => u.troops)
                    .Where(t => t.status == TroopStatus.Active);

                if (!aliveTroops.Any())
                {
                    // Delay the defeat trigger slightly to allow battle UI to close
                    GameStateManager.Instance?.Invoke(nameof(GameStateManager.TriggerDefeat), 1f);
                }
            }
        }

        private void AwardBattleSurvivalExperience(BattleArmy army, bool isWinner)
        {
            foreach (var unit in army.battleUnits)
            {
                foreach (var battleTroop in unit.battleTroops)
                {
                    var troop = battleTroop.originalTroop;

                    // Only award to troops that are still alive and participated
                    if (troop.status == TroopStatus.Active && participatingTroops.Contains(troop))
                    {
                        // Base survival experience
                        float survivalXP = BATTLE_SURVIVAL_EXPERIENCE;

                        // Victory bonus
                        if (isWinner)
                        {
                            survivalXP += VICTORY_EXPERIENCE_BONUS;
                        }

                        // Bonus for individual performance (kills)
                        if (battleTroop.killsThisBattle > 0)
                        {
                            survivalXP += battleTroop.killsThisBattle * 5f; // 5 XP bonus per kill
                        }

                        troop.experience += survivalXP;

                        // Log significant achievements
                        if (battleTroop.killsThisBattle > 0)
                        {
                            Debug.Log($"{troop.troopName} survived battle with {battleTroop.killsThisBattle} kills, gained {survivalXP} XP (total: {troop.experience})");
                        }
                    }
                }
            }

            // Log army-wide results
            int survivors = army.battleUnits.SelectMany(u => u.battleTroops)
                .Count(bt => bt.originalTroop.status == TroopStatus.Active);
            int totalKills = army.battleUnits.SelectMany(u => u.battleTroops)
                .Sum(bt => bt.killsThisBattle);

            string resultText = isWinner ? "Victory!" : "Defeat";
            AddToLog($"{army.originalArmy.armyName} - {resultText} {survivors} survivors, {totalKills} enemy kills");
        }

        private void ApplyBattleResults()
        {
            // Update original armies with casualties and fled troops
            ApplyArmyResults(initiator);
            ApplyArmyResults(defender);
            var playerArmy = ArmyManager.Instance?.GetPlayerArmy();
            bool isInitiatorPlayerArmy = (initiator.originalArmy == playerArmy);
            bool isDefenderPlayerArmy = (defender.originalArmy == playerArmy);


            // Handle retreating armies - move them 2 hexes away
            if (ShouldArmyRetreat(initiator) && isInitiatorPlayerArmy)
            {
                MoveArmyAfterRetreat(initiator.originalArmy);
            }
            if (ShouldArmyRetreat(defender) && isDefenderPlayerArmy)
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
            var playerArmy = ArmyManager.Instance?.GetPlayerArmy();
            bool isPlayerArmy = (battleArmy.originalArmy == playerArmy);

            foreach (var battleUnit in battleArmy.battleUnits)
            {
                var originalUnit = battleUnit.originalUnit;

                // Remove fled and dead troops
                foreach (var battleTroop in battleUnit.battleTroops)
                {
                    if (battleTroop.combatState == CombatState.Fled)
                    {
                        // Only mark enemy troops as deserted, player troops that flee just return
                        if (!isPlayerArmy)
                        {
                            battleTroop.originalTroop.status = TroopStatus.Deserted;
                        }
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
 
                    var playerPathfinding = ArmyManager.Instance.playerCharacter?.GetComponent<HexPathfindingController>();
                    if (playerPathfinding != null)
                    {
                        // Create a path to the retreat location
                        List<HexCell> retreatPath = playerPathfinding.FindPath(battleLocation, newLocation);

                        if (retreatPath != null && retreatPath.Count > 0)
                        {
                        playerPathfinding.movementPath.Clear();
                        foreach (var cell in retreatPath)
                        {
                            playerPathfinding.movementPath.Enqueue(cell);
                        }

                        // Start movement to retreat location
                        playerPathfinding.StartMovementTo(playerPathfinding.movementPath.Dequeue());
                            AddToLog($"{army.armyName} retreats to {newLocation.coordinates}");
                            Debug.Log($"Player army starting retreat movement to {newLocation.coordinates}");
                        }
                        else
                        {
                            AddToLog($"{army.armyName} attempts to retreat but no path found");
                            Debug.LogWarning($"No retreat path found for player army to {newLocation.coordinates}");
                        }
                    }
            }
            else
            {
                AddToLog($"{army.armyName} attempts to retreat but no valid locations found");
                Debug.LogWarning($"No valid retreat locations found for {army.armyName}");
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