// <copyright file="QualifierAllOrNothingNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Qualifiers
{
    using BovineLabs.Grove.Qualifiers;
    using BovineLabs.Grove;
    using Unity.Entities;

    [Node((int)DataType.QualifierAllOrNothing, typeof(IDefaultQualifierNode))]
    public sealed class QualifierAllOrNothingNode : QualifierNode
    {
        /// <inheritdoc/>
        protected override INodeElement CreateElement()
        {
            return new QualifierAllOrNothingNodeElement(this);
        }
    }

    public sealed class QualifierAllOrNothingNodeElement : QualifierThresholdNodeElement<QualifierAllOrNothingData>
    {
        public QualifierAllOrNothingNodeElement(QualifierAllOrNothingNode data)
            : base(data)
        {
        }

        protected override void Init(ref BlobBuilder builder, ref QualifierAllOrNothingData data, GraphBuildState state)
        {
            this.AllocateScorers(ref builder, ref data.Scorers, state);
            this.AllocateThreshold(ref builder, ref data.Threshold, state);
        }
    }
}
