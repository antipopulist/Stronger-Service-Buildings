using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using Eremite.Buildings;
using Eremite.Characters;
using Eremite.Characters.Villagers;
using Eremite.Controller;
using Eremite.Model;
using Eremite.Model.Effects;
using Eremite.Model.State;
using Eremite.Services;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Reman.ServiceOverhaul
{
    [BepInPlugin(Id, "Stronger Service Buildings", "1.0.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Id = "reman.serviceoverhaul";
        internal static ManualLogSource Log;
        private float nextRefresh;
        private bool showStatus;
        private void Awake()
        {
            Log = Logger;
            new Harmony(Id).PatchAll(typeof(Plugin).Assembly);
            Logger.LogInfo("Stronger Service Buildings 1.0.0 loaded. F9 shows staffing and bonus status.");
        }
        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame) showStatus = !showStatus;
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .25f;
            if (Runtime.Ready) Runtime.Reconcile();
        }
        private void OnGUI()
        {
            if (!showStatus) return;
            var rows = Rules.Kinds.Select(k => k + ": " + (Runtime.Active(k) ? "ACTIVE" : "requires full staffing")).ToArray();
            GUI.Box(new Rect(16, 130, 460, 365), "Stronger Service Buildings — F9 to close");
            GUI.Label(new Rect(30, 158, 430, 330), string.Join("\n", rows) +
                $"\n\nAcademy: +{Runtime.AcademyBonus() * 100:0.##}% global crit\nMonastery: +{Runtime.MonasteryBonus()} Global Resolve\nOne bonus per type; normal and Hallowed copies share it.");
        }
    }

    internal static class Runtime
    {
        internal static Settings Settings => MainController.Instance?.Settings;
        internal static IGameServices Game => GameController.IsGameActive ? GameController.Instance?.GameServices : null;
        internal static bool Ready => Game?.Loaded == true;
        internal static bool Configured;
        internal static readonly Dictionary<EffectModel, string> Markers = new Dictionary<EffectModel, string>();
        private static readonly Dictionary<string, EffectModel> removedBathEffects = new Dictionary<string, EffectModel>();
        private static readonly HashSet<InstitutionModel> configured = new HashSet<InstitutionModel>();
        internal static readonly HashSet<string> FoodNeeds = new HashSet<string>();
        internal static readonly HashSet<string> ComplexGoods = new HashSet<string>();
        internal static readonly HashSet<ResolveEffectModel> ClothingEffects = new HashSet<ResolveEffectModel>();
        private static IGameServices migratedGame;
        private static bool? previousTavern;
        private static int cachedFrame = -1;
        private static readonly HashSet<string> active = new HashSet<string>();

        internal static void Invalidate() { cachedFrame = -1; }
        internal static bool Active(string kind)
        {
            if (!Ready || !Configured) return false;
            if (cachedFrame != Time.frameCount)
            {
                active.Clear();
                foreach (var b in Game.BuildingsService.Institutions.Values)
                {
                    var k = Rules.Kind(b.model.Name);
                    if (k != null && Rules.FullyStaffed(b.IsFinished(), b.state.isSleeping, b.CountWorkers(), b.model.WorkplacesCount)) active.Add(k);
                }
                cachedFrame = Time.frameCount;
            }
            return active.Contains(kind);
        }
        internal static void Configure(Settings settings)
        {
            FoodNeeds.Clear(); ComplexGoods.Clear(); ClothingEffects.Clear();
            foreach (var need in settings.Needs)
            {
                var good = need.referenceGood;
                if (good != null && Rules.IsComplexFood(good.Name))
                { FoodNeeds.Add(need.Name); ComplexGoods.Add(good.Name); }
                if (need.Name == "Clothes" || need.Name == "Boots" || need.category?.Name == "Clothing") ClothingEffects.Add(need.effect);
            }
            foreach (var good in settings.Goods)
                if (Rules.IsComplexFood(good.Name)) ComplexGoods.Add(good.Name);
            foreach (var effect in settings.resolveEffects)
                if (effect.Name == "SE Storm Clothes - Resolve Status") ClothingEffects.Add(effect);
            if (FoodNeeds.Count == 0 || ClothingEffects.Count == 0) throw new InvalidOperationException("Need classification failed; check the game version.");
            foreach (var kind in Rules.Kinds)
                if (!settings.Institutions.Any(m => Rules.Kind(m.Name) == kind)) throw new InvalidOperationException("Missing institution: " + kind);
            var availableIcons = Resources.FindObjectsOfTypeAll<Sprite>()
                .GroupBy(sprite => sprite.name).ToDictionary(group => group.Key, group => group.First());
            var sharedMarkers = new Dictionary<string, EffectModel>();
            foreach (var entry in Markers) sharedMarkers[entry.Value] = entry.Key;
            foreach (var model in settings.Institutions)
            {
                var kind = Rules.Kind(model.Name);
                if (kind == null || !configured.Add(model)) continue;
                var original = model.activeEffects;
                Plugin.Log.LogInfo($"Model {model.Name}: {model.WorkplacesCount} workers; original effects: {string.Join(", ", original.Select(e => e.Name))}");
                var effects = original.Select(e => new InstitutionEffectModel { effect = e.effect, minWorkers = model.WorkplacesCount }).ToList();
                if (kind == "Bath House")
                {
                    foreach (var old in effects.Where(e => e.Name == "Institution Slower Leaving").ToArray())
                    { removedBathEffects[old.Name] = old.effect; effects.Remove(old); }
                }
                if (Rules.Description(kind) != null)
                {
                    if (!sharedMarkers.TryGetValue(kind, out var marker))
                    {
                        var effect = ScriptableObject.CreateInstance<CompositeEffectModel>();
                        effect.name = IdFor(kind);
                        effect.isPerk = false;
                        effect.SetIsPositive(true);
                        effect.frameColorByPositive = true;
                        effect.rewards = new EffectModel[0];
                        effect.blockedBy = new EffectModel[0];
                        effect.usabilityTags = new ModelTag[0];
                        string iconName = Rules.EffectIconName(kind);
                        if (iconName != null && availableIcons.TryGetValue(iconName, out var selectedIcon))
                        {
                            effect.overrideIcon = selectedIcon;
                            Plugin.Log.LogInfo($"Effect icon for {kind}: {iconName}");
                        }
                        else
                        {
                            effect.overrideIcon = model.icon;
                            Plugin.Log.LogWarning($"Effect icon {iconName} unavailable; using {model.Name}'s building icon.");
                        }
                        effect.label = original.LastOrDefault()?.effect.label;
                        effect.rarity = original.LastOrDefault()?.effect.rarity ?? default;
                        effect.forceHideOnHUD = true;
                        marker = effect;
                        Markers[marker] = kind;
                        sharedMarkers[kind] = marker;
                    }
                    effects.Add(new InstitutionEffectModel { effect = marker, minWorkers = model.WorkplacesCount });
                }
                model.activeEffects = effects.ToArray();
            }
            Plugin.Log.LogInfo($"Configured {configured.Count} service models, {FoodNeeds.Count} food needs, {ComplexGoods.Count} complex foods, {ClothingEffects.Count} clothing Resolve effects.");
            Configured = true;
        }
        private static string IdFor(string kind) => Plugin.Id + ".display." + kind.Replace(" ", "");
        internal static string TooltipProgress(string kind)
        {
            if (!Ready || !Configured) return null;
            if (kind == "Monastery")
                return Rules.MonasteryProgress(Game.StateService.Stats.cystsBurned);
            if (kind == "Academy")
            {
                CountCompletedEvents(out var dangerous, out var forbidden);
                return $"Expected gain: +{3 * dangerous + 5 * forbidden}% global double-production chance. Completed events: {dangerous} dangerous, {forbidden} forbidden.";
            }
            if (kind == "Feast Hall" || kind == "Tea Doctor")
            {
                int two = 0, three = 0;
                foreach (var race in Game.VillagersService.Races.Values)
                    foreach (var villager in race)
                    {
                        int tier = Rules.FoodTier(FoodCount(villager));
                        if (tier == 1) two++;
                        else if (tier == 2) three++;
                    }
                return $"Qualifying villagers: {two} with 2 complex foods; {three} with 3+.";
            }
            return null;
        }
        private static void CountCompletedEvents(out int dangerous, out int forbidden)
        {
            dangerous = 0; forbidden = 0;
            foreach (var record in Game.StateService.Stats.relicsResolved)
            {
                if (!record.isGladeEvent) continue;
                var model = Settings.GetRelic(record.model);
                if (model.dangerLevel == DangerLevel.Dangerous) dangerous++;
                else if (model.dangerLevel == DangerLevel.Forbidden) forbidden++;
            }
        }
        internal static int FoodCount(Villager v) => v?.state?.needsfulfilled == null ? 0 : v.state.needsfulfilled.Count(FoodNeeds.Contains);
        internal static float AcademyBonus()
        {
            if (!Active("Academy")) return 0;
            CountCompletedEvents(out var dangerous, out var forbidden);
            return Rules.AcademyCrit(dangerous, forbidden);
        }
        internal static int MonasteryBonus() => Active("Monastery") ? Rules.MonasteryResolve(Game.StateService.Stats.cystsBurned) : 0;
        internal static int PersonalResolve(Villager v) => Active("Feast Hall") ? 3 * Rules.FoodTier(FoodCount(v)) : 0;
        internal static float RaceResolve(string race)
        {
            if (!Ready || !Game.VillagersService.Races.TryGetValue(race, out var villagers) || villagers.Count == 0) return 0;
            return MonasteryBonus() + villagers.Average(v => (float)PersonalResolve(v));
        }
        internal static float YieldBonus(Building building, string goodName)
        {
            if (building == null || !Ready) return 0;
            float result = 0;
            bool woodcutter = building is Camp; // Camp is the woodcutting building class.
            if (Active("Forum"))
            {
                if (woodcutter) result += 1f;
                else if (Settings.GetGood(goodName).canBeBurned) result += .5f;
            }
            if (Active("Feast Hall") && ComplexGoods.Contains(goodName)) result += .5f;
            if (Active("Market") && (building.BuildingModel is FarmModel || building.ModelName == "Greenhouse Workshop" || building.ModelName == "Clay Pit Workshop")) result += 1f;
            return result;
        }
        internal static void Reconcile()
        {
            if (!Configured) return;
            Invalidate();
            var game = Game;
            if (migratedGame != game)
            {
                // Remove only the original Bath House effects actually recorded as active.
                // Their original Remove methods reverse their saved numeric contributions.
                foreach (var pair in removedBathEffects)
                    if (game.StateService.BuildingsEffects.activeInstitutionsEffects.Contains(pair.Key))
                    {
                        pair.Value.Remove(EffectContextType.Building, "Bath House", 0);
                        game.StateService.BuildingsEffects.activeInstitutionsEffects.Remove(pair.Key);
                        Plugin.Log.LogInfo("Removed saved Bath House effect: " + pair.Key);
                    }
                migratedGame = game;
                previousTavern = null;
            }
            // Handles loaded settlements, sleeping buildings, staffing and demolition.
            foreach (var b in game.BuildingsService.Institutions.Values)
                if (Rules.Kind(b.model.Name) != null)
                { game.InstitutionsService.WorkerLeft(b); game.InstitutionsService.WorkerJoined(b); }
            bool tavern = Active("Tavern");
            if (previousTavern != tavern)
            {
                var hostility = game.HostilityService;
                hostility.SetSource(HostilitySource.Villager, hostility.GetSourceAmount(HostilitySource.Villager));
                previousTavern = tavern;
            }
        }
    }

    [HarmonyPatch(typeof(Settings), nameof(Settings.SetUpContent))]
    internal static class ConfigurePatch
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix(Settings __instance)
        {
            var originals = __instance.Institutions.ToDictionary(m => m, m => m.activeEffects);
            try { Runtime.Configure(__instance); }
            catch (Exception e)
            {
                Runtime.Configured = false;
                foreach (var pair in originals) pair.Key.activeEffects = pair.Value;
                Plugin.Log.LogError("Service overhaul disabled; original service models restored. " + e);
            }
        }
    }
    [HarmonyPatch(typeof(InstitutionsService), "ShouldBeActiveFor")]
    internal static class StaffingPatch
    {
        private static bool Prefix(Institution institution, ref bool __result)
        {
            if (!Runtime.Configured || Rules.Kind(institution.model.Name) == null) return true;
            __result = Rules.FullyStaffed(institution.IsFinished(), institution.state.isSleeping, institution.CountWorkers(), institution.model.WorkplacesCount);
            return false;
        }
    }
    // The new effect rows are presentation only. Do not add their identifiers to saves.
    [HarmonyPatch]
    internal static class DisplayEffectPersistencePatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        { yield return AccessTools.Method(typeof(InstitutionsService), "Apply"); yield return AccessTools.Method(typeof(InstitutionsService), "Remove"); }
        private static bool Prefix(InstitutionEffectModel effect) => !Runtime.Markers.ContainsKey(effect.effect);
    }
    [HarmonyPatch(typeof(EffectModel), "get_DisplayName")]
    internal static class DisplayNamePatch
    {
        private static bool Prefix(EffectModel __instance, ref string __result)
        { if (!Runtime.Markers.TryGetValue(__instance, out var kind)) return true; __result = Rules.EffectName(kind); return false; }
    }
    [HarmonyPatch(typeof(CompositeEffectModel), nameof(CompositeEffectModel.GetTooltipFootnote))]
    internal static class TooltipProgressPatch
    {
        private static bool Prefix(CompositeEffectModel __instance, ref string __result)
        {
            if (!Runtime.Markers.TryGetValue(__instance, out var kind)) return true;
            __result = Runtime.TooltipProgress(kind);
            return false;
        }
    }
    [HarmonyPatch(typeof(EffectModel), "get_Description")]
    internal static class DescriptionPatch
    {
        private static bool Prefix(EffectModel __instance, ref string __result)
        {
            if (!Runtime.Markers.TryGetValue(__instance, out var kind)) return true;
            __result = Rules.Description(kind);
            return false;
        }
    }
    [HarmonyPatch]
    internal static class StaffingInvalidationPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        { yield return AccessTools.Method(typeof(InstitutionsService), "WorkerJoined"); yield return AccessTools.Method(typeof(InstitutionsService), "WorkerLeft"); }
        private static void Prefix() => Runtime.Invalidate();
    }
    [HarmonyPatch(typeof(Villager), nameof(Villager.GetNeedsInterval))]
    internal static class BreakIntervalPatch
    {
        private static void Postfix(Villager __instance, ref float __result) => __result *= 1f + Rules.IntervalBonus(Runtime.Active("Bath House"), Runtime.Active("Feast Hall"), Runtime.FoodCount(__instance));
    }
    [HarmonyPatch(typeof(ProductionCalculator), nameof(ProductionCalculator.GetExtraProductionChance))]
    internal static class CritPatch
    {
        private static void Postfix(Actor actor, ref float __result)
        {
            if (actor == null || !actor.CanCritProduction) return;
            __result += Runtime.AcademyBonus();
            if (actor is Villager v && Runtime.Active("Tea Doctor")) __result += .15f * Rules.FoodTier(Runtime.FoodCount(v));
        }
    }
    // Carry the actual output good into the factor calculation, including mine byproducts.
    [HarmonyPatch]
    internal static class ProductionContextPatch
    {
        [ThreadStatic] internal static string OutputGood;
        private static IEnumerable<MethodBase> TargetMethods() => AccessTools.GetDeclaredMethods(typeof(ProductionCalculator)).Where(m => m.Name == "GetResult");
        private static void Prefix(Good baseProduction, out string __state) { __state = OutputGood; OutputGood = baseProduction.name; }
        private static void Finalizer(string __state) { OutputGood = __state; }
    }
    [HarmonyPatch(typeof(ProductionCalculator), "GetProductionFactor")]
    internal static class YieldPatch
    {
        private static void Postfix(Building building, RecipeModel recipe, ref float __result)
        {
            string good = ProductionContextPatch.OutputGood ?? recipe?.GetProducedGood();
            if (good != null) __result += Runtime.YieldBonus(building, good);
        }
    }
    [HarmonyPatch(typeof(EffectsService), nameof(EffectsService.GetRelicWorkingTime))]
    internal static class EventSpeedPatch
    {
        private static void Postfix(Relic relic, ref float __result) { if (relic.model.isGladeEvent && Runtime.Active("Academy")) __result /= 1.4f; }
    }
    [HarmonyPatch(typeof(EffectsService), nameof(EffectsService.GetNewcomersIntervalRate))]
    internal static class NewcomerSpeedPatch
    {
        private static void Postfix(ref float __result) { if (Runtime.Active("Tavern")) __result *= 1.5f; }
    }
    [HarmonyPatch(typeof(EffectsService), nameof(EffectsService.GetNewcomersGoodsRate))]
    internal static class NewcomerGoodsPatch
    {
        private static void Postfix(ref float __result) { if (Runtime.Active("Tavern")) __result *= 2f; }
    }
    [HarmonyPatch]
    internal static class HostilityPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() => AccessTools.GetDeclaredMethods(typeof(HostilityMonitor)).Where(m => (m.Name == "GetPointsFor" && m.GetParameters().Length == 3) || m.Name == "GetPointsForEachSource");
        private static void Postfix(HostilitySource source, ref int __result)
        { if (source == HostilitySource.Villager && Runtime.Active("Tavern")) __result = Mathf.RoundToInt(-.5f * __result); }
    }
    [HarmonyPatch(typeof(Villager), nameof(Villager.GetResolveImpact), new Type[] { typeof(ResolveEffectModel) })]
    internal static class ClothingResolvePatch
    {
        private static void Postfix(ResolveEffectModel effect, ref int __result)
        { if (__result > 0 && Runtime.Active("Bath House") && Runtime.ClothingEffects.Contains(effect)) __result *= 2; }
    }
    [HarmonyPatch(typeof(Villager), nameof(Villager.GetResolveImpact), new Type[0])]
    internal static class VillagerTotalResolvePatch
    {
        private static void Postfix(Villager __instance, ref int __result)
        {
            __result += Runtime.PersonalResolve(__instance) + Runtime.MonasteryBonus();
            if (Runtime.Active("Bath House"))
                foreach (var e in Runtime.ClothingEffects)
                    if (__instance.state.resolveEffects.TryGetValue(e.Name, out var value)) __result += Math.Max(0, value.Resolve);
        }
    }
    [HarmonyPatch(typeof(ResolveService), nameof(ResolveService.CalculateTargetResolve))]
    internal static class RaceResolvePatch
    {
        private static void Postfix(RaceModel model, ref float __result) => __result += Runtime.RaceResolve(model.Name);
    }
    [HarmonyPatch(typeof(ResolveService), nameof(ResolveService.GetRawResolveChangeFor))]
    internal static class ResolvePreviewPatch
    {
        private static void Postfix(string race, bool positive, ref float __result) { if (positive) __result += Runtime.RaceResolve(race); }
    }
}

