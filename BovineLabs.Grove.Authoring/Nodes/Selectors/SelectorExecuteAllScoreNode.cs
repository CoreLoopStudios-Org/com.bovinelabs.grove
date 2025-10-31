// <copyright file="SelectorExecuteAllScoreNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Selectors
{
    using BovineLabs.Grove.Selectors;
    using BovineLabs.Grove;
    using Unity.Entities;

    [Node((int)ExecutionType.SelectorExecuteAllScore, typeof(IDefaultSelectorNode))]
    public sealed class SelectorExecuteAllScoreNode : SelectorNode
    {
        /// <inheritdoc/>
        protected override INodeElement CreateElement()
        {
            return new SelectorExecuteAllScoreNodeElement(this);
        }
    }

    public sealed class SelectorExecuteAllScoreNodeElement : SelectorNodeElement<SelectorExecuteAllScoreData>
    {
        public SelectorExecuteAllScoreNodeElement(SelectorExecuteAllScoreNode data)
            : base(data)
        {
        }

        protected override void Init(ref BlobBuilder builder, ref SelectorExecuteAllScoreData execution, GraphBuildState state)
        {
            this.AllocateLinks(ref builder, ref execution.Qualifiers, ref execution.Actions, state);
        }
    }
}


