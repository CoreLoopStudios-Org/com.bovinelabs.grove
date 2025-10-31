// <copyright file="SelectorFirstScoreWinsNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Selectors
{
    using BovineLabs.Grove.Selectors;
    using BovineLabs.Grove;
    using Unity.Entities;

    [Node((int)ExecutionType.SelectorFirstScoreWins, typeof(IDefaultSelectorNode))]
    public sealed class SelectorFirstScoreWinsNode : SelectorNode
    {
        /// <inheritdoc/>
        protected override INodeElement CreateElement()
        {
            return new SelectorFirstScoreWinsNodeElement(this);
        }
    }

    public sealed class SelectorFirstScoreWinsNodeElement : SelectorNodeElement<SelectorFirstScoreWinsData>
    {
        public SelectorFirstScoreWinsNodeElement(SelectorFirstScoreWinsNode data)
            : base(data)
        {
        }

        protected override void Init(ref BlobBuilder builder, ref SelectorFirstScoreWinsData execution, GraphBuildState state)
        {
            this.AllocateLinks(ref builder, ref execution.Qualifiers, ref execution.Actions, state);
        }
    }
}
