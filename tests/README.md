# Offline regression checks

Run these commands from the repository root:

```powershell
dotnet run --project tests/Persistence -c Release
dotnet run --project tests/Selections -c Release
```

Both projects link production source and use small managed stand-ins for Unity.
Persistence tests use a unique temporary folder, never the player's settings.
They cover cached loads, external edits, file deletion, JSON round trips, and a
locked destination that must retain its previous content after a failed save.

Selection tests cover reordered and duplicated vehicle choices. The normal
writer order is checked in linear time with no managed allocations; the test
checks 10,000 iterations. No in-game FPS improvement has been measured.
