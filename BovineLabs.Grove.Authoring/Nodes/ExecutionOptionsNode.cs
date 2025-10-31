// <copyright file="ExecutionOptionsNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System;
    using System.Linq;
    using BovineLabs.Grove.Core;
    using Unity.Entities;
    using UnityEditor.Experimental.GraphView;

    public abstract class ExecutionOptionsNodeElement<TExecution, TType> : ExecutionNodeElement<TExecution>
        where TExecution : unmanaged
        where TType : unmanaged
    {
        private const string OptionScorerTitle = "Score";

        protected ExecutionOptionsNodeElement(ExecutionNode data)
            : base(data)
        {
        }

        protected Type OptionType { get; } = typeof(TType);

        protected override void OnDefineNode()
        {
            base.OnDefineNode();

            this.AddInputPort(OptionScorerTitle, "Data", Port.Capacity.Multi, this.OptionType);
        }

        protected void AllocateOptionScorers(ref BlobBuilder builder, ref BlobArray<BlobPtr<OptionHeader>> scorers, GraphBuildState state)
        {
            var score = this
                .InputPorts()
                .First(p => p.portName == OptionScorerTitle)
                .connections
                .Where(p => p.output.portType == this.OptionType && p.input.portType == this.OptionType)
                .Select(c => c.output.node as OptionScorerNodeElement<TType>)
                .Where(c => c != null)
                .ToArray();

            var qualifierBlob = builder.Allocate(ref scorers, score.Length);

            for (var index = 0; index < score.Length; index++)
            {
                score[index].CreateNode(ref builder, ref qualifierBlob[index], state);
            }
        }
    }
}
