// <copyright file="QualifierSumAllAboveThresholdNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Qualifiers
{
    using BovineLabs.Grove.Qualifiers;
    using BovineLabs.Grove;
    using Unity.Entities;

    [Node((int)DataType.QualifierSumAllAboveThreshold, typeof(IDefaultQualifierNode))]
    public sealed class QualifierSumAllAboveThresholdNode : QualifierNode
    {
        /// <inheritdoc/>
        protected override INodeElement CreateElement()
        {
            return new QualifierSumAllAboveThresholdNodeElement(this);
        }
    }

    public class QualifierSumAllAboveThresholdNodeElement : QualifierThresholdNodeElement<QualifierSumAllAboveThresholdData>
    {
        public QualifierSumAllAboveThresholdNodeElement(QualifierSumAllAboveThresholdNode data)
            : base(data)
        {
        }

        protected override void Init(ref BlobBuilder builder, ref QualifierSumAllAboveThresholdData data, GraphBuildState state)
        {
            this.AllocateScorers(ref builder, ref data.Scorers, state);
            this.AllocateThreshold(ref builder, ref data.Threshold, state);
        }
    }
}
