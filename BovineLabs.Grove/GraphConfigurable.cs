// <copyright file="GraphConfigurable.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

#if BL_DEBUG || UNITY_EDITOR
namespace BovineLabs.Grove
{
    using BovineLabs.Core.ConfigVars;
    using Unity.Burst;

    [Configurable]
    public static class GraphConfigurable
    {
        [ConfigVar("graph.debug-enabled", false, "Enable graph debugging.")]
        public static readonly SharedStatic<bool> DebugEnabled = SharedStatic<bool>.GetOrCreate<bool, DebugEnabledKey>();

        [ConfigVar("graph.debug-selected", false, "Only debug the selected entity in the entity hierarchy.")]
        public static readonly SharedStatic<bool> DebugSelected = SharedStatic<bool>.GetOrCreate<bool, DebugSelectedKey>();

        public struct DebugEnabledKey
        {
        }

        public struct DebugSelectedKey
        {
        }
    }
}
#endif
