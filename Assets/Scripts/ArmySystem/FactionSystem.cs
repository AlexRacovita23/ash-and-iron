using UnityEngine;
using System.Collections.Generic;

namespace ArmySystem
{
    public enum Faction
    {
        PlayerKingdom,
        EnemyKingdom,
        NeutralKingdom
    }

    public static class FactionRelations
    {
        // Define which factions are at war
        private static Dictionary<(Faction, Faction), bool> warRelations = new Dictionary<(Faction, Faction), bool>
        {
            // Player is at war with Enemy
            { (Faction.PlayerKingdom, Faction.EnemyKingdom), true },
            { (Faction.EnemyKingdom, Faction.PlayerKingdom), true },
            
            // All other combinations are at peace
            { (Faction.PlayerKingdom, Faction.NeutralKingdom), false },
            { (Faction.NeutralKingdom, Faction.PlayerKingdom), false },
            { (Faction.EnemyKingdom, Faction.NeutralKingdom), false },
            { (Faction.NeutralKingdom, Faction.EnemyKingdom), false }
        };

        public static bool AreFactionsAtWar(Faction faction1, Faction faction2)
        {
            if (faction1 == faction2) return false;

            var key = (faction1, faction2);
            if (warRelations.ContainsKey(key))
                return warRelations[key];

            // Check reverse order
            key = (faction2, faction1);
            if (warRelations.ContainsKey(key))
                return warRelations[key];

            return false;
        }

        public static void SetWarStatus(Faction faction1, Faction faction2, bool atWar)
        {
            warRelations[(faction1, faction2)] = atWar;
            warRelations[(faction2, faction1)] = atWar;
        }
    }

    // Extension to categorize troop types
    public enum TroopCategory
    {
        Infantry,
        Cavalry,
        Skirmisher,
        NonCombat // For siege units
    }

    public static class TroopTypeExtensions
    {
        public static TroopCategory GetCategory(this TroopType troopType)
        {
            switch (troopType)
            {
                case TroopType.PeasantLevy:
                case TroopType.Spearmen:
                case TroopType.Pikemen:
                case TroopType.MenAtArms:
                case TroopType.Mercenaries:
                    return TroopCategory.Infantry;

                case TroopType.Knights:
                case TroopType.LightCavalry:
                    return TroopCategory.Cavalry;

                case TroopType.Archers:
                case TroopType.Crossbowmen:
                    return TroopCategory.Skirmisher;

                case TroopType.Siege:
                    return TroopCategory.NonCombat;

                default:
                    return TroopCategory.Infantry;
            }
        }
    }
}