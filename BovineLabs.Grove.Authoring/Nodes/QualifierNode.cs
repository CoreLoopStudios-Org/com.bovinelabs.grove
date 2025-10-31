// <copyright file="QualifierNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System.Collections.Generic;
    using System.Linq;
    using BovineLabs.Grove.Core;
    using Unity.Entities;
    using UnityEngine;
    using UnityEngine.UIElements;

    public abstract class QualifierNode : DataNode<float>
    {
        [HideInInspector]
        public int ScorerCount = 1;

        public override string[] DefaultPrefixRemoval { get; } = { "Qualifier" };
    }

    public abstract class QualifierNodeElement<TQualifier> : DataNodeElement<TQualifier, float>
        where TQualifier : unmanaged
    {
        private readonly QualifierNode data;
        private readonly List<GraphPort> ports = new();

        protected QualifierNodeElement(QualifierNode data)
            : base(data)
        {
            this.data = data;
        }

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            evt.menu.AppendAction("Add Port", this.AddPort);
            evt.menu.AppendAction("Remove Port", this.RemovePort, this.RemovePortStatus);
            evt.menu.AppendSeparator();

            base.BuildContextualMenu(evt);
        }

        protected override void OnDefineNode()
        {
            base.OnDefineNode();

            for (var i = 0; i < this.data.ScorerCount; i++)
            {
                this.ports.Add(this.AddInputDataPort<float>("Score", $"Score{i}"));
            }
        }

        protected void AllocateScorers(ref BlobBuilder builder, ref BlobArray<BlobPtr<DataHeader<float>>> scorers, GraphBuildState state)
        {
            var score = this.InputPorts().Where(p => p.portName == "Score").ToArray();
            var scorerBlob = builder.Allocate(ref scorers, score.Length);

            for (var index = 0; index < score.Length; index++)
            {
                NodeUtil.AllocateDataNode(ref builder, ref scorerBlob[index], state, score[index]);
            }
        }

        private void AddPort(DropdownMenuAction dropdownMenuAction)
        {
            this.data.ScorerCount++;
            this.ports.Add(this.AddInputDataPort<float>("Score", $"Score{this.data.ScorerCount - 1}"));
        }

        private void RemovePort(DropdownMenuAction dropdownMenuAction)
        {
            if (this.data.ScorerCount <= 1)
            {
                return;
            }

            this.data.ScorerCount--;

            var portToRemove = this.ports[^1];
            this.ports.RemoveAt(this.ports.Count - 1);

            this.RemovePort(portToRemove);
        }

        private DropdownMenuAction.Status RemovePortStatus(DropdownMenuAction arg)
        {
            return this.data.ScorerCount > 1 ? DropdownMenuAction.Status.Normal : DropdownMenuAction.Status.Disabled;
        }
    }
}
