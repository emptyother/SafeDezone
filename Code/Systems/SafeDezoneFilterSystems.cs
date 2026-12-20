using Game;
using Game.Common;
using Game.Tools;
using Game.Zones;
using Unity.Entities;
using UnityEngine.Scripting;

namespace SafeDezone.Systems
{
    /// <summary>
    /// Felles base for de to filtersystemene. Ren managed kode: ingen
    /// <c>SystemAPI</c>, <c>Entities.ForEach</c>, <c>IJobEntity</c> eller <c>[BurstCompile]</c>,
    /// slik at vi ikke trenger Entities-source-gen eller Burst for å kjøre.
    /// </summary>
    public abstract class SafeDezoneFilterSystemBase : GameSystemBase
    {
        private ToolSystem m_ToolSystem;
        private ZoneToolSystem m_ZoneToolSystem;
        private EntityQuery m_TempBlockQuery;
        private ObjectCoverage m_Coverage;

        /// <summary>Navn i loggen.</summary>
        protected abstract string PassName { get; }


        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            m_ToolSystem = World.GetOrCreateSystemManaged<ToolSystem>();
            m_ZoneToolSystem = World.GetOrCreateSystemManaged<ZoneToolSystem>();

            // Samme form som ZoneToolSystem.m_TempBlockQuery og ApplyZonesSystem.m_TempQuery.
            m_TempBlockQuery = GetEntityQuery(
                ComponentType.ReadOnly<Temp>(),
                ComponentType.ReadOnly<Block>(),
                ComponentType.ReadWrite<Cell>(),
                ComponentType.Exclude<Deleted>());
            RequireForUpdate(m_TempBlockQuery);
            m_Coverage = new ObjectCoverage(this);
        }

        [Preserve]
        protected override void OnDestroy()
        {
            m_Coverage?.Dispose();
            base.OnDestroy();
        }

        [Preserve]
        protected override void OnUpdate()
        {
            if (!SafeDezoneState.Enabled)
            {
                return;
            }

            // Bare når vanilla-soneverktøyet er aktivt. Andre verktøy (vei, bulldoser)
            // lager også Temp-blokker, og dem skal vi ikke røre.
            if (m_ToolSystem.activeTool != m_ZoneToolSystem)
            {
                return;
            }

            if (!SafeDezoneFilter.FlagsMatchGame())
            {
                return;
            }

            m_Coverage.Begin(this);
            int protectedCells = SafeDezoneFilter.Apply(EntityManager, m_TempBlockQuery, m_Coverage);
            if (protectedCells > 0 && Mod.VerboseLogging)
            {
                Mod.log.InfoFormat("{0}: beskyttet {1} bebygde celler", PassName, protectedCells);
            }
        }
    }

    /// <summary>
    /// Kjører i starten av Modification2, rett etter at ModificationBarrier1 har
    /// spilt av GenerateZonesSystem sine Temp-blokker. Gjør forhåndsvisningen riktig
    /// og dekker apply for Paint, FloodFill-drag og Marquee.
    /// </summary>
    public class SafeDezonePreviewSystem : SafeDezoneFilterSystemBase
    {
        protected override string PassName => "Preview";

        [Preserve]
        public SafeDezonePreviewSystem()
        {
        }
    }

    /// <summary>
    /// Kjører i ApplyTool-fasen rett før ApplyZonesSystem. Nødvendig fordi
    /// ZoneToolSystem.Cancel() ved første høyreklikk kjører SetZoneTypeJob, som
    /// setter sonen til None på ALLE celler i eksisterende Temp-blokker i samme
    /// frame som apply, altså etter at forhåndsvisningsfilteret har kjørt.
    /// </summary>
    public class SafeDezoneApplyGuardSystem : SafeDezoneFilterSystemBase
    {
        protected override string PassName => "ApplyGuard";

        [Preserve]
        public SafeDezoneApplyGuardSystem()
        {
        }
    }
}
