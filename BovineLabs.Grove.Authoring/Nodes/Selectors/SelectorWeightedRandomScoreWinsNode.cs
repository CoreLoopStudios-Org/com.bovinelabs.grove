// <copyright file="SelectorWeightedRandomScoreWinsNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Selectors
{
    using BovineLabs.Grove;
    using BovineLabs.Grove.Selectors;
    using Unity.Entities;

    [Node((int)ExecutionType.SelectorWeightedRandomScoreWins, typeof(IDefaultSelectorNode))]
    public sealed class SelectorWeightedRandomScoreWinsNode : SelectorNode
    {
        /// <inheritdoc/>
        protected override INodeElement CreateElement()
        {
            return new SelectorWeightedRandomScoreWinsNodeElement(this);
        }
    }

    public sealed class SelectorWeightedRandomScoreWinsNodeElement : SelectorNodeElement<SelectorWeightedRandomScoreWinsData>
    {
        public SelectorWeightedRandomScoreWinsNodeElement(SelectorWeightedRandomScoreWinsNode data)
            : base(data)
        {
        }

        protected override void Init(ref BlobBuilder builder, ref SelectorWeightedRandomScoreWinsData execution, GraphBuildState state)
        {
            this.AllocateLinks(ref builder, ref execution.Qualifiers, ref execution.Actions, state);
        }
    }
}
