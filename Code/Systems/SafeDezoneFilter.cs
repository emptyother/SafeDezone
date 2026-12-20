using System;
using Game.Tools;
using Game.Zones;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace SafeDezone.Systems
{
    /// <summary>
    /// Selve filtreringen, delt av forhåndsvisnings- og apply-systemet.
    ///
    /// Vanilla-flyt (1.7.0f1):
    ///   ZoneToolSystem → CreationDefinition + Zoning
    ///   → GenerateZonesSystem (Modification1) lager Temp-kopier av berørte blokker,
    ///     setter ny sone og <c>CellFlags.Selected</c> på valgte celler
    ///   → ApplyZonesSystem (ApplyTool) kopierer sonen til originalblokken
    ///     for alle celler med <c>Selected</c>.
    ///
    /// Vi endrer bare Temp-blokkene: for celler som dekkes av en bygning eller et
    /// annet sone-okkuperende objekt (<see cref="ObjectCoverage"/>) og som er i ferd med å miste sonen, settes sonen tilbake og <c>Selected</c>
    /// fjernes. Da viser forhåndsvisningen at cellen beholdes, og ApplyZonesSystem
    /// hopper over den.
    /// </summary>
    public static class SafeDezoneFilter
    {
        private static bool? s_FlagsVerified;

        /// <summary>
        /// Sjekker at bitverdiene i <see cref="CellRule"/> fortsatt stemmer med spillets enum.
        /// Hvis en spilloppdatering har endret dem, slås filteret av i stedet for å gjøre feil.
        /// </summary>
        public static bool FlagsMatchGame()
        {
            if (s_FlagsVerified.HasValue)
            {
                return s_FlagsVerified.Value;
            }

            bool ok = (ushort)CellFlags.Selected == CellRule.SelectedFlag
                      && ZoneType.None.m_Index == CellRule.NoZone;
            if (!ok)
            {
                Mod.log.Error($"CellFlags-verdiene har endret seg (Selected={(ushort)CellFlags.Selected:X}). Safe Dezone er deaktivert til moden er oppdatert.");
            }

            s_FlagsVerified = ok;
            return ok;
        }

        /// <summary>
        /// Går gjennom alle Temp-blokker i <paramref name="tempBlocks"/> og beskytter opptatte celler.
        /// Kjøres på hovedtråden (ingen Burst, ingen source-gen).
        /// </summary>
        /// <returns>Antall celler som ble beskyttet.</returns>
        public static int Apply(EntityManager entityManager, EntityQuery tempBlocks, ObjectCoverage coverage)
        {
            // Jobber (GenerateZonesSystem via barrieren, eller ZoneToolSystem.SetZoneTypeJob)
            // kan fortsatt skrive til Cell-bufferne. Vent på dem før vi leser.
            tempBlocks.CompleteDependency();

            int protectedCells = 0;
            using (NativeArray<Entity> entities = tempBlocks.ToEntityArray(Allocator.Temp))
            {
                for (int e = 0; e < entities.Length; e++)
                {
                    Entity tempEntity = entities[e];
                    Temp temp = entityManager.GetComponentData<Temp>(tempEntity);

                    // Nye blokker (ingen original) og blokker som slettes er ikke dezoning.
                    if (temp.m_Original == Entity.Null || (temp.m_Flags & TempFlags.Delete) != 0)
                    {
                        continue;
                    }

                    if (!entityManager.HasBuffer<Cell>(temp.m_Original))
                    {
                        continue;
                    }

                    protectedCells += FilterBlock(entityManager, tempEntity, temp.m_Original, coverage);
                }
            }

            return protectedCells;
        }

        private static int FilterBlock(EntityManager entityManager, Entity tempEntity, Entity originalEntity, ObjectCoverage coverage)
        {
            // Kopier originalen først, så vi ikke holder to buffere av samme type samtidig.
            NativeArray<Cell> original = entityManager.GetBuffer<Cell>(originalEntity, true).ToNativeArray(Allocator.Temp);
            NativeArray<bool> covered = default;
            try
            {
                Block block = entityManager.GetComponentData<Block>(originalEntity);
                covered = new NativeArray<bool>(original.Length, Allocator.Temp);
                coverage.Compute(entityManager, block, original, covered);

                DynamicBuffer<Cell> preview = entityManager.GetBuffer<Cell>(tempEntity);
                int count = math.min(preview.Length, original.Length);
                int changed = 0;

                for (int i = 0; i < count; i++)
                {
                    Cell tempCell = preview[i];
                    Cell originalCell = original[i];

                    if (!CellRule.ShouldProtect(
                            (ushort)tempCell.m_State,
                            tempCell.m_Zone.m_Index,
                            originalCell.m_Zone.m_Index,
                            covered[i]))
                    {
                        continue;
                    }

                    tempCell.m_Zone = originalCell.m_Zone;
                    tempCell.m_State = (CellFlags)CellRule.ProtectedState((ushort)tempCell.m_State);
                    preview[i] = tempCell;
                    changed++;
                }

                return changed;
            }
            finally
            {
                if (covered.IsCreated)
                {
                    covered.Dispose();
                }

                original.Dispose();
            }
        }
    }
}
