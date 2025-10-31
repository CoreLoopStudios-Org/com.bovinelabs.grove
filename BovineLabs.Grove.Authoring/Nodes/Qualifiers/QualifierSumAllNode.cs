// <copyright file="QualifierSumAllNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Qualifiers
{
    using BovineLabs.Grove.Qualifiers;
    using BovineLabs.Grove;
    using Unity.Entities;

    [Node((int)DataType.QualifierSumAll, typeof(IDefaultQualifierNode))]
    public sealed class QualifierSumAllNode : QualifierNode
    {
        /// <inheritdoc/>
        protected override INodeElement CreateElement()
        {
            return new QualifierSumAllNodeElement(this);
        }
    }

    public class QualifierSumAllNodeElement : QualifierNodeElement<QualifierSumAllData>
    {
        public QualifierSumAllNodeElement(QualifierSumAllNode data)
            : base(data)
        {
        }

        protected override void Init(ref BlobBuilder builder, ref QualifierSumAllData data, GraphBuildState state)
        {
            this.AllocateScorers(ref builder, ref data.Scorers, state);
        }
    }
}
