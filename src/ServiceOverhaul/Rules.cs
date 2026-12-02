using System;

namespace Reman.ServiceOverhaul
{
    internal static class Rules
    {
        internal static readonly string[] Kinds = { "Academy", "Bath House", "Clan Hall", "Feast Hall", "Forum", "Guild House", "Market", "Monastery", "Tavern", "Tea Doctor", "Temple" };
        internal static string Kind(string name)
        {
            if (name == null) return null;
            foreach (var prefix in new[] { "Hallowed ", "Holy " })
                if (name.StartsWith(prefix, StringComparison.Ordinal)) name = name.Substring(prefix.Length);
            foreach (var kind in Kinds) if (name == kind) return kind;
            return null;
        }
        internal static bool FullyStaffed(bool finished, bool sleeping, int workers, int capacity) => finished && !sleeping && capacity > 0 && workers >= capacity;
        internal static int FoodTier(int needs) => needs >= 3 ? 2 : needs == 2 ? 1 : 0;
        internal static bool IsComplexFood(string modelName) => modelName != null && modelName.StartsWith("[Food Processed] ", StringComparison.OrdinalIgnoreCase);
        internal static float IntervalBonus(bool bath, bool feast, int foodNeeds) => (bath ? .75f : 0f) + (feast ? .5f * FoodTier(foodNeeds) : 0f);
        internal static float AcademyCrit(int dangerous, int forbidden) => .03f * dangerous + .05f * forbidden;
        internal static int MonasteryResolve(int burned) => Math.Max(0, burned) / 20;
        internal static string EffectIconName(string kind)
        {
            switch (kind)
            {
                case "Academy": return "Icon_Cornerstone_ExplorationExpedition";
                case "Bath House": return "Icon_Need_Cleanliness";
                case "Feast Hall": return "Icon_Cornerstone_BedAndBReakfast";
                case "Forum": return "Icon_MetaReward_EverlastingFlame";
                case "Market": return "Icon_MetaReward_GatheringTechnique";
                case "Monastery": return "Icon_Cornerstone_FirekeepersPrayers";
                case "Tavern": return "Icon_MetaReward_StockedCaravan";
                case "Tea Doctor": return "Icon_Resource_Tea";
                default: return null;
            }
        }
        internal static string MonasteryProgress(int cysts)
        {
            cysts = System.Math.Max(0, cysts);
            return $"Expected gain: +{MonasteryResolve(cysts)} Global Resolve. Progress: {cysts % 20}/20 cysts toward the next +1.";
        }
        internal static string EffectName(string kind)
        {
            switch (kind)
            {
                case "Academy": return "Lessons of the Wilds";
                case "Bath House": return "Restorative Waters";
                case "Feast Hall": return "Bountiful Tables";
                case "Forum": return "Stoke the Flame";
                case "Market": return "Fruits of the Land";
                case "Monastery": return "Purifying Rites";
                case "Tavern": return "A Welcoming Hearth";
                case "Tea Doctor": return "Nourishing Remedies";
                default: return kind;
            }
        }
        internal static string Description(string kind)
        {
            switch (kind)
            {
                case "Academy": return "+3% global double-production chance per completed dangerous glade event; +5% per forbidden event (retroactive). Glade events are worked 40% faster.";
                case "Bath House": return "+75% time between breaks. Double Resolve from fulfilled clothing needs. Replaces Regular Baths.";
                case "Feast Hall": return "+50% yield to complex food recipes. Villagers with 2 / 3+ complex food needs fulfilled get +50% / +100% time between breaks and +3 / +6 Resolve.";
                case "Forum": return "+100% yield from Woodcutter's Camps. +50% yield to fuel production.";
                case "Market": return "+100% yield from fertile-soil buildings, including farms, Greenhouses and Clay Pits.";
                case "Monastery": return "+1 Global Resolve for every 20 blightrot cysts burned in this settlement (retroactive).";
                case "Tavern": return "Newcomers travel 50% faster and bring +100% goods. Villager hostility becomes a reduction equal to 50% of its usual value.";
                case "Tea Doctor": return "Villagers with 2 / 3+ complex food needs fulfilled gain an additional +15% / +30% double-production chance.";
                default: return null;
            }
        }
    }
}
