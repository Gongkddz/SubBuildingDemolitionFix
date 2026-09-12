using System.Collections.Generic;
using Colossal.Logging;
using Game;
using Game.Buildings;
using Game.Common;
using Game.Objects;
using Game.Tools;
using SubBuildingDemolitionFix.Common;
using Unity.Collections;
using Unity.Entities;
using UnityEngine.Scripting;

namespace SubBuildingDemolitionFix.Systems
{
    /// <summary>
    /// System that monitors entities flagged with <see cref="Deleted"/> and cascades deletion
    /// recursively down to all installed upgrades, sub-objects, and attached sub-buildings.
    /// This acts as a universal safety net ensuring no orphaned elements survive deletions
    /// from any source (disasters, collapse, info panel, external mods, etc.).
    /// </summary>
    public partial class SubBuildingDemolitionSystem : GameSystemBase
    {
        private ModificationEndBarrier m_Barrier;
        private EntityQuery m_DeletedQuery;
        private HashSet<Entity> m_CollectedCache;

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_Barrier = World.GetOrCreateSystemManaged<ModificationEndBarrier>();
            m_CollectedCache = new HashSet<Entity>();

            m_DeletedQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new ComponentType[]
                {
                    ComponentType.ReadOnly<Deleted>()
                },
                Any = new ComponentType[]
                {
                    ComponentType.ReadOnly<InstalledUpgrade>(),
                    ComponentType.ReadOnly<Game.Objects.SubObject>(),
                    ComponentType.ReadOnly<Attachment>()
                },
                None = new ComponentType[]
                {
                    ComponentType.ReadOnly<Temp>()
                }
            });

            RequireForUpdate(m_DeletedQuery);
        }

        [Preserve]
        protected override void OnUpdate()
        {
            NativeArray<Entity> deletedEntities = m_DeletedQuery.ToEntityArray(Allocator.Temp);
            try
            {
                if (deletedEntities.Length == 0)
                    return;

                m_CollectedCache.Clear();
                EntityManager em = EntityManager;

                for (int i = 0; i < deletedEntities.Length; i++)
                {
                    Entity deletedEntity = deletedEntities[i];
                    DemolitionUtils.CollectDescendants(deletedEntity, em, m_CollectedCache);
                }

                if (m_CollectedCache.Count > 0)
                {
                    EntityCommandBuffer ecb = m_Barrier.CreateCommandBuffer();
                    DemolitionUtils.MarkDeleted(m_CollectedCache, ecb, em, Mod.log);
                }
            }
            finally
            {
                deletedEntities.Dispose();
            }
        }

        [Preserve]
        public SubBuildingDemolitionSystem()
        {
        }
    }
}
