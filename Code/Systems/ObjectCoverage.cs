using System;
using Colossal.Collections;
using Colossal.Mathematics;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using Game.Zones;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Transform = Game.Objects.Transform;

namespace SafeDezone.Systems
{
    /// <summary>
    /// Finner hvilke celler i en soneblokk som faktisk dekkes av en bygning eller et
    /// annet sone-okkuperende objekt.
    ///
    /// Vi kan ikke bruke <c>CellFlags.Occupied</c> alene. Spillet setter flagget også
    /// på celler som ikke er dekket av noe: <c>CellOverlapJobs.CellReduction</c> sprer
    /// det bakover fra opptatte celler og til strimler som er for smale til en tomt, og
    /// <c>SetOccupiedWithHeight</c> setter det under hevede objekter. Derfor gjentar vi
    /// geometrien fra <c>CellOccupyJobs.ObjectIterator</c> (1.7.0f1), uten spredningen.
    /// </summary>
    public sealed class ObjectCoverage : IDisposable
    {
        private const BoundsMask RequiredMask = BoundsMask.OccupyZone | BoundsMask.NotOverridden;

        private struct Footprint
        {
            public bool m_Circular;
            public Quad2 m_Quad;
            public Circle2 m_Circle;
        }

        private struct Collector : INativeQuadTreeIterator<Entity, QuadTreeBoundsXZ>, IUnsafeQuadTreeIterator<Entity, QuadTreeBoundsXZ>
        {
            public Bounds2 m_Bounds;
            public NativeList<Entity> m_Objects;

            public bool Intersect(QuadTreeBoundsXZ bounds)
            {
                return (bounds.m_Mask & RequiredMask) == RequiredMask && MathUtils.Intersect(bounds.m_Bounds.xz, m_Bounds);
            }

            public void Iterate(QuadTreeBoundsXZ bounds, Entity item)
            {
                if (Intersect(bounds))
                {
                    m_Objects.Add(item);
                }
            }
        }

        private readonly Game.Objects.SearchSystem m_SearchSystem;
        private ComponentLookup<CollisionVolumeData> m_CollisionVolumes;
        private NativeList<Entity> m_Objects;
        private NativeList<Footprint> m_Footprints;
        private NativeQuadTree<Entity, QuadTreeBoundsXZ> m_Tree;

        public ObjectCoverage(SystemBase system)
        {
            m_SearchSystem = system.World.GetOrCreateSystemManaged<Game.Objects.SearchSystem>();
            m_CollisionVolumes = system.GetComponentLookup<CollisionVolumeData>(true);
            m_Objects = new NativeList<Entity>(64, Allocator.Persistent);
            m_Footprints = new NativeList<Footprint>(64, Allocator.Persistent);
        }

        /// <summary>Kalles én gang per frame før <see cref="Compute"/>.</summary>
        public void Begin(SystemBase system)
        {
            m_CollisionVolumes.Update(system);
            m_Tree = m_SearchSystem.GetStaticSearchTree(true, out JobHandle dependencies);
            // Vi leser på hovedtråden og er ferdige før vi returnerer, så vi trenger
            // ikke registrere oss som leser. Vi må bare vente på jobbene som skriver.
            dependencies.Complete();
        }

        /// <summary>
        /// Fyller <paramref name="covered"/> (lengde = antall celler i blokken) med om
        /// hver celle dekkes av et sone-okkuperende objekt.
        /// </summary>
        public void Compute(EntityManager entityManager, Block block, NativeArray<Cell> cells, NativeArray<bool> covered)
        {
            for (int i = 0; i < covered.Length; i++)
            {
                covered[i] = false;
            }

            m_Objects.Clear();
            m_Footprints.Clear();

            var collector = new Collector
            {
                m_Bounds = ZoneUtils.CalculateBounds(block),
                m_Objects = m_Objects,
            };
            m_Tree.Iterate(ref collector);

            for (int i = 0; i < m_Objects.Length; i++)
            {
                AddFootprints(entityManager, m_Objects[i]);
            }

            if (m_Footprints.Length == 0)
            {
                return;
            }

            // Samme hjørnerekkefølge som CellOccupyJobs bruker når den deler blokken:
            // x går a→b (og d→c), z går a→d (og b→c).
            var fullArea = new ValidArea { m_Area = new int4(0, block.m_Size.x, 0, block.m_Size.y) };
            Quad2 q = ZoneUtils.CalculateCorners(block, fullArea);
            float2 inv = 1f / (float2)block.m_Size;

            for (int z = 0; z < block.m_Size.y; z++)
            {
                for (int x = 0; x < block.m_Size.x; x++)
                {
                    int index = z * block.m_Size.x + x;
                    if (index >= cells.Length || (cells[index].m_State & CellFlags.Blocked) != 0)
                    {
                        continue;
                    }

                    float u0 = x * inv.x, u1 = (x + 1) * inv.x;
                    float v0 = z * inv.y, v1 = (z + 1) * inv.y;
                    var cellQuad = new Quad2(
                        Corner(q, u0, v0),
                        Corner(q, u1, v0),
                        Corner(q, u1, v1),
                        Corner(q, u0, v1));
                    cellQuad = MathUtils.Expand(cellQuad, -0.01f);

                    for (int f = 0; f < m_Footprints.Length; f++)
                    {
                        Footprint fp = m_Footprints[f];
                        bool hit = fp.m_Circular
                            ? MathUtils.Intersect(cellQuad, fp.m_Circle)
                            : MathUtils.Intersect(cellQuad, fp.m_Quad);
                        if (hit)
                        {
                            covered[index] = true;
                            break;
                        }
                    }
                }
            }
        }

        private static float2 Corner(Quad2 q, float u, float v)
        {
            return math.lerp(math.lerp(q.a, q.b, u), math.lerp(q.d, q.c, u), v);
        }

        /// <summary>Speiler <c>CellOccupyJobs.ObjectIterator.Iterate</c> for de tilfellene som setter <c>Occupied</c>.</summary>
        private void AddFootprints(EntityManager em, Entity obj)
        {
            bool elevated = false;
            if (em.HasComponent<Elevation>(obj))
            {
                float elevation = em.GetComponentData<Elevation>(obj).m_Elevation;
                if (elevation < 0f)
                {
                    return;
                }

                elevated = elevation > 0f;
            }

            if (!em.HasComponent<PrefabRef>(obj) || !em.HasComponent<Transform>(obj))
            {
                return;
            }

            Entity prefab = em.GetComponentData<PrefabRef>(obj).m_Prefab;
            if (!em.HasComponent<ObjectGeometryData>(prefab))
            {
                return;
            }

            Transform transform = em.GetComponentData<Transform>(obj);
            ObjectGeometryData geometry = em.GetComponentData<ObjectGeometryData>(prefab);
            if ((geometry.m_Flags & GeometryFlags.HasCollisionVolume) != 0
                && em.HasComponent<CollisionVolumeData>(prefab)
                && (em.GetComponentData<CollisionVolumeData>(prefab).m_Flags & CollisionVolumeFlags.OccupyZone) != 0)
            {
                geometry = ObjectUtils.GetCollisionGeometry(prefab, geometry, ref m_CollisionVolumes);
            }

            elevated &= (geometry.m_Flags & GeometryFlags.BaseCollision) == 0;

            // Hevede deler setter bare høydegrense i vanilla, ikke Occupied.
            if (ObjectUtils.GetStandingLegCount(geometry, out int legCount))
            {
                if (elevated)
                {
                    return;
                }

                for (int i = 0; i < legCount; i++)
                {
                    float3 legPosition = ObjectUtils.GetStandingLegPosition(geometry, transform, i);
                    if ((geometry.m_Flags & GeometryFlags.CircularLeg) != 0)
                    {
                        float radius = math.max(geometry.m_LegSize - 0.16f, 0f).x * 0.5f;
                        m_Footprints.Add(new Footprint { m_Circular = true, m_Circle = new Circle2(radius, legPosition.xz) });
                    }
                    else
                    {
                        var legBounds = new Bounds3(geometry.m_LegSize * -0.5f + 0.08f, geometry.m_LegSize * 0.5f - 0.08f);
                        legBounds = FixInverted(legBounds);
                        Quad3 legQuad = ObjectUtils.CalculateBaseCorners(legPosition, transform.m_Rotation, legBounds);
                        m_Footprints.Add(new Footprint { m_Quad = legQuad.xz });
                    }
                }

                // Hoveddelen står på beina og regnes som hevet.
                return;
            }

            if (elevated)
            {
                return;
            }

            if ((geometry.m_Flags & GeometryFlags.Circular) != 0)
            {
                float radius = math.max(geometry.m_Size - 0.16f, 0f).x * 0.5f;
                m_Footprints.Add(new Footprint { m_Circular = true, m_Circle = new Circle2(radius, transform.m_Position.xz) });
                return;
            }

            Bounds3 bounds = FixInverted(MathUtils.Expand(geometry.m_Bounds, -0.08f));
            Quad3 quad = ObjectUtils.CalculateBaseCorners(transform.m_Position, transform.m_Rotation, bounds);
            m_Footprints.Add(new Footprint { m_Quad = quad.xz });
        }

        private static Bounds3 FixInverted(Bounds3 bounds)
        {
            float3 center = MathUtils.Center(bounds);
            bool3 inverted = bounds.min > bounds.max;
            bounds.min = math.select(bounds.min, center, inverted);
            bounds.max = math.select(bounds.max, center, inverted);
            return bounds;
        }

        public void Dispose()
        {
            if (m_Objects.IsCreated)
            {
                m_Objects.Dispose();
            }

            if (m_Footprints.IsCreated)
            {
                m_Footprints.Dispose();
            }
        }
    }
}
