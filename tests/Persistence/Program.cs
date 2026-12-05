using VehiclePreSelection;


var root = UnityEngine.Application.persistentDataPath;
void Check(bool result, string name) { if (!result) throw new Exception(name); }
try
{
    var data = PersistedRouteSelectionStore.Load();
    var route = PersistedRouteSelectionStore.FindOrCreate(data, "Bus");
    route.primary.Add("BusPrefab");
    PersistedRouteSelectionStore.FindOrCreateColorPreference(data, "transport:bus").enabled = true;
    PersistedRouteSelectionStore.Save(data);
    var first = PersistedRouteSelectionStore.Load();
    Check(ReferenceEquals(first, PersistedRouteSelectionStore.Load()), "unchanged load must reuse cache");
    Check(first.routes[0].primary[0] == "BusPrefab", "round trip");
    Check(first.colors[0].enabled, "color preference round trip");
    File.WriteAllText(PersistedRouteSelectionStore.PathValue, "{\"routes\":[],\"colors\":[]}");
    File.SetLastWriteTimeUtc(PersistedRouteSelectionStore.PathValue, DateTime.UtcNow.AddSeconds(3));
    Check(PersistedRouteSelectionStore.Load().routes.Count == 0, "external change invalidates cache");
    PersistedRouteSelectionStore.Save(data);
    File.Delete(PersistedRouteSelectionStore.PathValue);
    Check(PersistedRouteSelectionStore.Load().routes.Count == 0, "deletion invalidates cache");
    PersistedRouteSelectionStore.Save(data);
    var before = File.ReadAllBytes(PersistedRouteSelectionStore.PathValue);
    // Deny file replacement: the original must survive a failed save.
    using (var locked = new FileStream(PersistedRouteSelectionStore.PathValue, FileMode.Open, FileAccess.Read, FileShare.None))
    {
        bool failed = false;
        try { PersistedRouteSelectionStore.Save(new PersistedRouteSelectionStore.PersistedSelectionFile()); }
        catch (IOException) { failed = true; }
        Check(failed, "locked destination must reject replacement");
    }
    Check(before.SequenceEqual(File.ReadAllBytes(PersistedRouteSelectionStore.PathValue)), "failed save preserves original");
    Check(Directory.GetFiles(Path.GetDirectoryName(PersistedRouteSelectionStore.PathValue), "*.tmp").Length == 0, "temporary files cleaned");
    Console.WriteLine("PASS persistence cache, invalidation, round-trip and failed atomic save");
}
finally { if (Directory.Exists(root)) Directory.Delete(root, true); }

namespace UnityEngine
{
    public static class Application
    {
        public static string persistentDataPath = Path.Combine(Path.GetTempPath(), "VehiclePreSelection-tests-" + Guid.NewGuid().ToString("N"));
    }
}
namespace VehiclePreSelection
{
    internal static class Mod
    {
        internal static void LogException(Exception e, string message) => throw new Exception(message, e);
    }
}
