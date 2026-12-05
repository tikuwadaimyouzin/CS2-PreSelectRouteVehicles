using VehiclePreSelection;
using Unity.Entities;
using Game.Routes;

SelectionTests.Run();

internal static class SelectionTests
{
    internal static void Run()
    {
        var a = new Entity(1); var b = new Entity(2); var c = new Entity(3);
        var buffer = new DynamicBuffer<VehicleModel>();
        var primary = new[] { a, b }; var secondary = new[] { c };
        void Check(bool value, string name) { if (!value) throw new Exception(name); }
        VehicleModelSelectionWriter.WriteSelections(buffer, primary, secondary, true);
        Check(VehicleModelSelectionWriter.BufferMatchesSelections(buffer, primary, secondary, true), "canonical order");
        var first = buffer[0]; buffer[0] = buffer[1]; buffer[1] = first;
        Check(VehicleModelSelectionWriter.BufferMatchesSelections(buffer, primary, secondary, true), "reordered selection");
        buffer[0] = buffer[1];
        Check(!VehicleModelSelectionWriter.BufferMatchesSelections(buffer, primary, secondary, true), "duplicate must not hide missing prefab");
        VehicleModelSelectionWriter.WriteSelections(buffer, new[] { a, a }, secondary, true);
        Check(VehicleModelSelectionWriter.BufferMatchesSelections(buffer, new[] { a, a }, secondary, true), "intentional duplicates");
        Check(!VehicleModelSelectionWriter.BufferMatchesSelections(buffer, new[] { a }, secondary, true), "counts differ");
        Check(!VehicleModelSelectionWriter.BufferMatchesSelections(buffer, primary, secondary, false), "unexpected secondary");
        buffer.Clear();
        buffer.Add(new VehicleModel { m_PrimaryPrefab = a, m_SecondaryPrefab = c });
        buffer.Add(new VehicleModel { m_PrimaryPrefab = b });
        Check(VehicleModelSelectionWriter.BufferMatchesSelections(buffer, primary, secondary, true), "paired vanilla model entries");
        VehicleModelSelectionWriter.WriteSelections(buffer, primary, secondary, true);
        for (int i = 0; i < 100; i++) VehicleModelSelectionWriter.BufferMatchesSelections(buffer, primary, secondary, true);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10000; i++)
            if (!VehicleModelSelectionWriter.BufferMatchesSelections(buffer, primary, secondary, true)) throw new Exception("fast path");
        Check(GC.GetAllocatedBytesForCurrentThread() == before, "fast path must allocate no managed memory");
        Console.WriteLine("PASS selection multiplicities, ordering and allocation-free fast path (10000 iterations)");
    }
}

// Small managed stand-ins let the actual writer run without a Unity player.
namespace Unity.Entities
{
    public readonly record struct Entity(int Id) { public static Entity Null => default; }
    public sealed class DynamicBuffer<T>
    {
        private readonly List<T> items = new();
        public int Length => items.Count;
        public T this[int i] { get => items[i]; set => items[i] = value; }
        public void Add(T item) => items.Add(item);
        public void Clear() => items.Clear();
    }
    public struct EntityManager
    {
        public bool HasBuffer<T>(Entity entity) => throw new NotSupportedException();
        public DynamicBuffer<T> AddBuffer<T>(Entity entity) => throw new NotSupportedException();
        public DynamicBuffer<T> GetBuffer<T>(Entity entity) => throw new NotSupportedException();
    }
}
namespace Game.Routes
{
    public struct VehicleModel { public Entity m_PrimaryPrefab; public Entity m_SecondaryPrefab; }
}
