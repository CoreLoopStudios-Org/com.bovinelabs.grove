// <copyright file="QualifierThresholdNodeElement.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System.Linq;
    using BovineLabs.Grove.Core;
    using Unity.Entities;
    using UnityEditor.Experimental.GraphView;

    public abstract class QualifierThresholdNodeElement<TQualifier> : QualifierNodeElement<TQualifier>
        where TQualifier : unmanaged
    {
        private Port thresholdPort;

        protected QualifierThresholdNodeElement(QualifierNode data)
            : base(data)
        {
        }

        protected override void OnDefineNode()
        {
            base.OnDefineNode();

            this.thresholdPort = this.AddInputDataPort<float>("Threshold", "Threshold");
        }

        public override void OnInputPortAdded()
        {
            this.thresholdPort?.BringToFront();

            base.OnInputPortAdded();
        }

        protected void AllocateThreshold(ref BlobBuilder builder, ref BlobPtr<DataHeader<float>> thresholdBlob, GraphBuildState state)
        {
            var threshold = this.InputPorts().First(p => p.portName == "Threshold");
            NodeUtil.AllocateDataNode(ref builder, ref thresholdBlob, state, threshold);
        }
    }
}
