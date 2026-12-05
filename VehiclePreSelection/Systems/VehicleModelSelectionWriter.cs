using System.Collections.Generic;
using Game.Routes;
using Unity.Entities;

namespace VehiclePreSelection
{
    internal static class VehicleModelSelectionWriter
    {
        internal static DynamicBuffer<VehicleModel> EnsureBuffer(EntityManager entityManager, Entity routeEntity)
        {
            if (!entityManager.HasBuffer<VehicleModel>(routeEntity))
            {
                return entityManager.AddBuffer<VehicleModel>(routeEntity);
            }

            return entityManager.GetBuffer<VehicleModel>(routeEntity);
        }

        internal static void WriteSelections(
            DynamicBuffer<VehicleModel> buffer,
            IReadOnlyList<Entity> primaryPrefabs,
            IReadOnlyList<Entity> secondaryPrefabs,
            bool includeSecondary)
        {
            buffer.Clear();

            for (var i = 0; i < primaryPrefabs.Count; i++)
            {
                buffer.Add(new VehicleModel
                {
                    m_PrimaryPrefab = primaryPrefabs[i],
                    m_SecondaryPrefab = Entity.Null
                });
            }

            if (!includeSecondary)
            {
                return;
            }

            for (var i = 0; i < secondaryPrefabs.Count; i++)
            {
                buffer.Add(new VehicleModel
                {
                    m_PrimaryPrefab = Entity.Null,
                    m_SecondaryPrefab = secondaryPrefabs[i]
                });
            }
        }

        internal static bool BufferMatchesSelections(
            DynamicBuffer<VehicleModel> buffer,
            IReadOnlyList<Entity> primaryPrefabs,
            IReadOnlyList<Entity> secondaryPrefabs,
            bool includeSecondary)
        {
            int expectedLength = primaryPrefabs.Count + (includeSecondary ? secondaryPrefabs.Count : 0);

            // WriteSelections produces this order. The common per-frame check is
            // linear and allocates nothing; retain multiset semantics for buffers
            // reordered by the game's own selector.
            bool orderedMatch = buffer.Length == expectedLength;
            for (int i = 0; i < primaryPrefabs.Count && orderedMatch; i++)
                orderedMatch = buffer[i].m_PrimaryPrefab == primaryPrefabs[i]
                    && buffer[i].m_SecondaryPrefab == Entity.Null;
            for (int i = 0; includeSecondary && i < secondaryPrefabs.Count && orderedMatch; i++)
                orderedMatch = buffer[primaryPrefabs.Count + i].m_PrimaryPrefab == Entity.Null
                    && buffer[primaryPrefabs.Count + i].m_SecondaryPrefab == secondaryPrefabs[i];
            if (orderedMatch) return true;

            var primaryCount = 0;
            var secondaryCount = 0;

            for (var i = 0; i < buffer.Length; i++)
            {
                var vehicleModel = buffer[i];
                if (vehicleModel.m_PrimaryPrefab != Entity.Null)
                {
                    if (Count(primaryPrefabs, vehicleModel.m_PrimaryPrefab)
                        != Count(buffer, vehicleModel.m_PrimaryPrefab, true))
                    {
                        return false;
                    }

                    primaryCount++;
                }

                if (vehicleModel.m_SecondaryPrefab != Entity.Null)
                {
                    if (!includeSecondary || Count(secondaryPrefabs, vehicleModel.m_SecondaryPrefab)
                        != Count(buffer, vehicleModel.m_SecondaryPrefab, false))
                    {
                        return false;
                    }

                    secondaryCount++;
                }
            }

            return primaryCount == primaryPrefabs.Count
                && (!includeSecondary || secondaryCount == secondaryPrefabs.Count);
        }

        private static int Count(IReadOnlyList<Entity> list, Entity entity)
        {
            int count = 0;
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] == entity)
                {
                    count++;
                }
            }

            return count;
        }

        private static int Count(DynamicBuffer<VehicleModel> buffer, Entity entity, bool primary)
        {
            int count = 0;
            for (int i = 0; i < buffer.Length; i++)
                if ((primary ? buffer[i].m_PrimaryPrefab : buffer[i].m_SecondaryPrefab) == entity) count++;
            return count;
        }
    }
}
