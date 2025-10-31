// <copyright file="StateSetNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.States
{
    using System;
    using System.Collections.Generic;
    using BovineLabs.Grove;
    using BovineLabs.Grove.States;
    using Unity.Entities;

    [Node((int)ExecutionType.StateSet, typeof(IDefaultStateNode))]
    public abstract class StateSetNode<TAsset> : ExecutionNode, ILinkedGraphs<TAsset>
        where TAsset : GraphAsset
    {
        public abstract short CurrentStateKey { get; }

        public abstract int GetState();

        /// <inheritdoc/>
        IEnumerable<TAsset> ILinkedGraphs<TAsset>.LinkedGraphs { get; } = Array.Empty<TAsset>();

        /// <inheritdoc/>
        protected sealed override INodeElement CreateElement()
        {
            return new StateSetNodeElement<TAsset>(this);
        }
    }

    public sealed class StateSetNodeElement<TAsset> : ExecutionNodeElement<StateSetData>
        where TAsset : GraphAsset
    {
        private readonly StateSetNode<TAsset> data;

        public StateSetNodeElement(StateSetNode<TAsset> data)
            : base(data)
        {
            this.data = data;
        }

        /// <inheritdoc/>
        protected override void Init(ref BlobBuilder builder, ref StateSetData execution, GraphBuildState state)
        {
            execution.CurrentStateKey = this.data.CurrentStateKey;
            execution.Value = this.data.GetState();
        }
    }
}
