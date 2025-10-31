// <copyright file="SelectorHighestScoreWinsNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Selectors
{
    using BovineLabs.Grove.Selectors;
    using BovineLabs.Grove;
    using Unity.Entities;

    [Node((int)ExecutionType.SelectorHighestScoreWins, typeof(IDefaultSelectorNode))]
    public sealed class SelectorHighestScoreWinsNode : SelectorNode
    {
        /// <inheritdoc/>
        protected override INodeElement CreateElement()
        {
            return new SelectorHighestScoreWinsNodeElement(this);
        }
    }

    public sealed class SelectorHighestScoreWinsNodeElement : SelectorNodeElement<SelectorHighestScoreWinsData>
    {
        public SelectorHighestScoreWinsNodeElement(SelectorHighestScoreWinsNode data)
            : base(data)
        {
        }

        protected override void Init(ref BlobBuilder builder, ref SelectorHighestScoreWinsData execution, GraphBuildState state)
        {
            this.AllocateLinks(ref builder, ref execution.Qualifiers, ref execution.Actions, state);
        }
    }
}
