using Reman.ServiceOverhaul;

int checks = 0;
void Equal<T>(T expected, T actual, string scenario)
{
    checks++;
    if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception($"{scenario}: expected {expected}, got {actual}");
}
void Near(float expected, float actual, string scenario)
{
    checks++;
    if (Math.Abs(expected - actual) > .00001f) throw new Exception($"{scenario}: expected {expected}, got {actual}");
}
foreach (var kind in Rules.Kinds)
{
    Equal(kind, Rules.Kind(kind), kind + " ordinary");
    Equal(kind, Rules.Kind("Holy " + kind), kind + " holy");
    Equal(kind, Rules.Kind("Hallowed " + kind), kind + " hallowed");
}
Equal<string>(null, Rules.Kind("Ruined Academy"), "ruin must not grant Academy benefits");
Equal<string>(null, Rules.Kind("Biome Black Market"), "black market is not a service Market");
Equal<string>(null, Rules.Kind(null), "missing model");
Equal(true, Rules.IsComplexFood("[Food Processed] Biscuits"), "actual game food identifier");
Equal(true, Rules.IsComplexFood("[Food Processed] Porridge"), "actual game porridge identifier");
Equal(true, Rules.IsComplexFood("[food processed] jerky"), "case-insensitive identifier");
Equal(false, Rules.IsComplexFood("[Food Raw] Meat"), "raw food excluded");
Equal(false, Rules.IsComplexFood("[Needs] Coats"), "clothing excluded");
for (int slots = 1; slots <= 8; slots++)
{
    Equal(false, Rules.FullyStaffed(true, false, slots - 1, slots), "one worker short");
    Equal(true, Rules.FullyStaffed(true, false, slots, slots), "fully staffed");
    Equal(false, Rules.FullyStaffed(false, false, slots, slots), "unfinished building");
    Equal(false, Rules.FullyStaffed(true, true, slots, slots), "sleeping building");
}
Equal(false, Rules.FullyStaffed(true, false, 0, 0), "zero capacity");
Near(.11f, Rules.AcademyCrit(2, 1), "two dangerous and one forbidden event = eleven percentage points");
Near(0, Rules.AcademyCrit(0, 0), "no completed events");
foreach (var sample in new[] { (0, 0), (19, 0), (20, 1), (39, 1), (40, 2), (101, 5) })
    Equal(sample.Item2, Rules.MonasteryResolve(sample.Item1), "purged cyst threshold " + sample.Item1);
foreach (var sample in new[] { (0, 0), (1, 0), (2, 1), (3, 2), (4, 2), (8, 2) })
    Equal(sample.Item2, Rules.FoodTier(sample.Item1), "fulfilled food tier " + sample.Item1);
Near(0, Rules.IntervalBonus(false, false, 3), "unstaffed buildings");
Near(.75f, Rules.IntervalBonus(true, false, 0), "Bath House gives 175% baseline interval");
Near(.5f, Rules.IntervalBonus(false, true, 2), "two foods gives 150% interval");
Near(1f, Rules.IntervalBonus(false, true, 3), "three foods gives 200% interval");
Near(1.75f, Rules.IntervalBonus(true, true, 3), "different building interval bonuses add to 275% baseline");
// Repeated and Hallowed copies contribute one boolean activation per canonical type.
var activeKinds = new[] { "Market", "Holy Market", "Hallowed Market", "Market" }.Select(Rules.Kind).ToHashSet();
Equal(1, activeKinds.Count, "normal and Hallowed duplicates share one bonus");
foreach (var kind in new[] { "Clan Hall", "Guild House", "Temple" })
    Equal<string>(null, Rules.Description(kind), "no additional bonus for " + kind);
foreach (var sample in new[] { (0, 0, 0), (19, 0, 19), (20, 1, 0), (47, 2, 7) })
    Equal($"Expected gain: +{sample.Item2} Global Resolve. Progress: {sample.Item3}/20 cysts toward the next +1.", Rules.MonasteryProgress(sample.Item1), "tooltip progress at " + sample.Item1);
Console.WriteLine($"PASS: {checks} acceptance checks.");
