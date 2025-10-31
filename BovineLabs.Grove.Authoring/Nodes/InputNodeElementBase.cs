// <copyright file="InputNodeElementBase.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System.Linq;
    using BovineLabs.Grove.Core;
    using Unity.Entities;

    public abstract class InputNodeElementBase : BaseNodeElement<ExecutionHeader>
    {
        private GraphPort output;

        public InputNodeElementBase(BaseNode data)
            : base(data)
        {
        }

        internal bool TryCreate(ref BlobBuilder builder, ref BlobPtr<ExecutionHeader> execution, GraphBuildState state)
        {
            if (this.output == null)
            {
                return false;
            }

            if (this.GetOutputConnections(this.output).FirstOrDefault() is not ExecutionNodeElement connection)
            {
                return false;
            }

            connection.CreateNode(ref builder, ref execution, state);
            return true;
        }

        protected override void Create(ref BlobBuilder builder, ref BlobPtr<ExecutionHeader> execution, GraphBuildState state)
        {
            this.TryCreate(ref builder, ref execution, state);
        }

        protected override void OnDefineNode()
        {
            base.OnDefineNode();

            this.output = this.AddOutputExecutionPort("Action", "Action");
        }
    }
}
