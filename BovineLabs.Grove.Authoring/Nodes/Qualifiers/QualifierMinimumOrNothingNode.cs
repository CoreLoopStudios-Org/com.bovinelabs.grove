// <copyright file="QualifierMinimumOrNothingNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Qualifiers
{
    using BovineLabs.Grove.Qualifiers;
    using BovineLabs.Grove;
    using Unity.Entities;

    [Node((int)DataType.QualifierMinimumOrNothing, typeof(IDefaultQualifierNode))]
    public sealed class QualifierMinimumOrNothingNode : QualifierNode
    {
        /// <inheritdoc/>
        protected override INodeElement CreateElement()
        {
            return new QualifierMinimumOrNothingNodeElement(this);
        }
    }

    public sealed class QualifierMinimumOrNothingNodeElement : QualifierThresholdNodeElement<QualifierMinimumOrNothingData>
    {
        public QualifierMinimumOrNothingNodeElement(QualifierMinimumOrNothingNode data)
            : base(data)
        {
        }

        protected override void Init(ref BlobBuilder builder, ref QualifierMinimumOrNothingData data, GraphBuildState state)
        {
            this.AllocateScorers(ref builder, ref data.Scorers, state);
            this.AllocateThreshold(ref builder, ref data.Threshold, state);
        }
    }
}
