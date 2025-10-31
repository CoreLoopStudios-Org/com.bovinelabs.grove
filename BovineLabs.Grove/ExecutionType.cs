// <copyright file="ExecutionType.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove
{
    using BovineLabs.Grove.Executions;
    using BovineLabs.Grove.Selectors;
    using BovineLabs.Grove.States;

    /// <summary> The selector types. </summary>
    internal enum ExecutionType
    {
        /// <summary> Default does nothing. </summary>
        Default = 0,

        /// <summary> <see cref="CompositeData" />. </summary>
        Composite = -1,

        /// <summary> <see cref="GraphLinkData" />. </summary>
        GraphLink = -2,

        /// <summary> <see cref="SelectorHighestScoreWinsData" />. </summary>
        SelectorHighestScoreWins = -3,

        /// <summary> <see cref="SelectorFirstScoreWinsData" />. </summary>
        SelectorFirstScoreWins = -4,

        /// <summary> <see cref="SelectorWeightedRandomScoreWinsData" />. </summary>
        SelectorWeightedRandomScoreWins = -5,

        /// <summary> <see cref="SelectorExecuteAllScoreData" />. </summary>
        SelectorExecuteAllScore = -6,

        /// <summary> <see cref="StateSelectData" />. </summary>
        StateSelect = -7,

        /// <summary> <see cref="StateSetData" />. </summary>
        StateSet = -8,

        /// <summary> <see cref="StateIfData" />. </summary>
        StateIf = -9,

        // /// <summary> <see cref="StateSwitchData" />. </summary>
        // StateSwitch = -10,
    }
}
