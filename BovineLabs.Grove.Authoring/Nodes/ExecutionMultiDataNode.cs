// <copyright file="ExecutionMultiDataNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System.Collections.Generic;
    using BovineLabs.Core.Extensions;

    public abstract class ExecutionMultiDataNode<TData> : ExecutionMultiNode
        where TData : unmanaged
    {
        public List<TData> Data = new();
    }

    public abstract class ExecutionMultiDataNodeElement<TExecution, TData> : ExecutionMultiNodeElement<TExecution>
        where TExecution : unmanaged
        where TData : unmanaged
    {
        private readonly ExecutionMultiDataNode<TData> data;

        protected ExecutionMultiDataNodeElement(ExecutionMultiDataNode<TData> data)
            : base(data)
        {
            this.data = data;
        }

        protected override void OnPortAdded()
        {
            this.data.Data.Resize(this.data.ExecutionCount, default);
        }

        protected override void OnPortRemoved()
        {
            this.data.Data.Resize(this.data.ExecutionCount, default);
        }
    }
}
