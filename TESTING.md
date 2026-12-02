# Playtest checklist

Use a disposable settlement/profile. These are pending manual checks, not claims of completed validation.

- [ ] Each normal service building shows the intended effect name, green frame and description.
- [ ] One worker short disables the new bonus; full staffing enables it.
- [ ] Removing a worker, sleeping or demolishing the last eligible building removes its bonus.
- [ ] A second eligible copy does not double the bonus; removing the first copy keeps it active.
- [ ] Holy Market shares the Market bonus; Holy Guild House and Holy Temple retain their original bonuses.
- [ ] Academy counts existing dangerous/forbidden completed events separately; caches and other nonmatching events do not count.
- [ ] Academy speeds up glade-event work and adds the expected crit chance.
- [ ] Bath House and its Hallowed version retain Good Health at full staffing and remove only Regular Baths (slower leaving), including in an existing save. Verify Good Health returns when loading a save made with the earlier preview.
- [ ] Clothing Resolve and time between breaks change as expected.
- [ ] Feast Hall and Tea Doctor correctly handle 0, 1, 2, 3 and 4 fulfilled food needs and losing a fulfilled need.
- [ ] Forum improves wood and rolled tree byproducts, as well as fuel recipes and mined coal.
- [ ] Market improves each farm type, Greenhouse and Clay Pit.
- [ ] Monastery crosses the 19/20 and 39/40 burned-cyst thresholds and counts earlier cysts.
- [ ] Tavern affects newcomer travel, newly generated newcomer goods and the villager hostility contribution.
- [ ] Save, exit and reload: every bonus is unchanged, with no duplicate or permanently retained effects.
- [ ] Check BepInEx/LogOutput.log for exceptions during loading, staffing changes, production and reload.

Record game version, DLC, other mods, building staffing and before/after values with each result. Test with only this mod and BepInEx when isolating conflicts.

For an API-enabled test profile, the developer console's `debug.construction true` command makes construction free and instant. `building.unlock "Academy"` unlocks a named building in the current settlement. Use the exact model names (`Holy Market`, etc.) for upgraded copies. `debug.construction false` turns free construction off. Avoid the broad `debug` command, which changes meta progression as well.

- [ ] Hover new normal/Hallowed service effects: Monastery shows earned Resolve and remainder toward 20 cysts; Academy shows retroactive crit and event counts; Feast Hall/Tea Doctor show separate 2-food and 3+-food counts. Reopen after progress changes and verify updates. Previews show expected gains even when inactive; menus without a loaded settlement omit counters.
