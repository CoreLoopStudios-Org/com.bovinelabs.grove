// <copyright file="QualifierSumWhileAboveThresholdNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Qualifiers
{
    using BovineLabs.Grove.Qualifiers;
    using BovineLabs.Grove;
    using Unity.Entities;

    [Node((int)DataType.QualifierSumWhileAboveThreshold, typeof(IDefaultQualifierNode))]
    public sealed class QualifierSumWhileAboveThresholdNode : QualifierNode
    {
        /// <inheritdoc/>
        protected override INodeElement CreateElement()
        {
            return new QualifierSumWhileAboveThresholdNodeElement(this);
        }
    }

    public class QualifierSumWhileAboveThresholdNodeElement : QualifierThresholdNodeElement<QualifierSumWhileAboveThresholdData>
    {
        public QualifierSumWhileAboveThresholdNodeElement(QualifierSumWhileAboveThresholdNode data)
            : base(data)
        {
        }

        protected override void Init(ref BlobBuilder builder, ref QualifierSumWhileAboveThresholdData data, GraphBuildState state)
        {
            this.AllocateScorers(ref builder, ref data.Scorers, state);
            this.AllocateThreshold(ref builder, ref data.Threshold, state);
        }
    }
}
