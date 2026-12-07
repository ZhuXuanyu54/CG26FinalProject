using System.Collections.Generic;
using UnityEngine;

namespace LightMaze.Gameplay
{
    public static class OpticalSceneRegistry
    {
        private static readonly List<MirrorSurface> MirrorsInternal = new List<MirrorSurface>();
        private static readonly List<PrismSurface> PrismsInternal = new List<PrismSurface>();
        private static readonly List<PortalGatePair> PortalsInternal = new List<PortalGatePair>();
        private static readonly List<ColorFilterSurface> ColorFiltersInternal = new List<ColorFilterSurface>();
        private static readonly List<AbsorberSurface> AbsorbersInternal = new List<AbsorberSurface>();
        private static readonly List<LightReceiver> ReceiversInternal = new List<LightReceiver>();
        private static readonly List<HazardCore> HazardsInternal = new List<HazardCore>();
        private static readonly List<BeamEmitter> EmittersInternal = new List<BeamEmitter>();
        private static readonly List<IInteractableOptical> InteractablesInternal = new List<IInteractableOptical>();

        public static IReadOnlyList<MirrorSurface> Mirrors => MirrorsInternal;
        public static IReadOnlyList<PrismSurface> Prisms => PrismsInternal;
        public static IReadOnlyList<PortalGatePair> Portals => PortalsInternal;
        public static IReadOnlyList<ColorFilterSurface> ColorFilters => ColorFiltersInternal;
        public static IReadOnlyList<AbsorberSurface> Absorbers => AbsorbersInternal;
        public static IReadOnlyList<LightReceiver> Receivers => ReceiversInternal;
        public static IReadOnlyList<HazardCore> Hazards => HazardsInternal;
        public static IReadOnlyList<BeamEmitter> Emitters => EmittersInternal;
        public static IReadOnlyList<IInteractableOptical> Interactables => InteractablesInternal;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry()
        {
            MirrorsInternal.Clear();
            PrismsInternal.Clear();
            PortalsInternal.Clear();
            ColorFiltersInternal.Clear();
            AbsorbersInternal.Clear();
            ReceiversInternal.Clear();
            HazardsInternal.Clear();
            EmittersInternal.Clear();
            InteractablesInternal.Clear();
        }

        internal static void Register(MirrorSurface item)
        {
            AddUnique(MirrorsInternal, item);
            AddUniqueInterface(InteractablesInternal, item);
        }

        internal static void Unregister(MirrorSurface item)
        {
            MirrorsInternal.Remove(item);
            InteractablesInternal.Remove(item);
        }

        internal static void Register(PrismSurface item)
        {
            AddUnique(PrismsInternal, item);
            AddUniqueInterface(InteractablesInternal, item);
        }

        internal static void Unregister(PrismSurface item)
        {
            PrismsInternal.Remove(item);
            InteractablesInternal.Remove(item);
        }

        internal static void Register(PortalGatePair item)
        {
            AddUnique(PortalsInternal, item);
        }

        internal static void Unregister(PortalGatePair item)
        {
            PortalsInternal.Remove(item);
        }

        internal static void Register(ColorFilterSurface item)
        {
            AddUnique(ColorFiltersInternal, item);
        }

        internal static void Unregister(ColorFilterSurface item)
        {
            ColorFiltersInternal.Remove(item);
        }

        internal static void Register(AbsorberSurface item)
        {
            AddUnique(AbsorbersInternal, item);
        }

        internal static void Unregister(AbsorberSurface item)
        {
            AbsorbersInternal.Remove(item);
        }

        internal static void Register(LightReceiver item)
        {
            AddUnique(ReceiversInternal, item);
        }

        internal static void Unregister(LightReceiver item)
        {
            ReceiversInternal.Remove(item);
        }

        internal static void Register(HazardCore item)
        {
            AddUnique(HazardsInternal, item);
        }

        internal static void Unregister(HazardCore item)
        {
            HazardsInternal.Remove(item);
        }

        internal static void Register(BeamEmitter item)
        {
            AddUnique(EmittersInternal, item);
        }

        internal static void Unregister(BeamEmitter item)
        {
            EmittersInternal.Remove(item);
        }

        internal static void Register(IInteractableOptical item)
        {
            AddUniqueInterface(InteractablesInternal, item);
        }

        internal static void Unregister(IInteractableOptical item)
        {
            InteractablesInternal.Remove(item);
        }

        private static void AddUnique<T>(List<T> list, T item) where T : Object
        {
            if (item != null && !list.Contains(item))
            {
                list.Add(item);
            }
        }

        private static void AddUniqueInterface(List<IInteractableOptical> list, IInteractableOptical item)
        {
            if (item != null && !list.Contains(item))
            {
                list.Add(item);
            }
        }
    }
}
