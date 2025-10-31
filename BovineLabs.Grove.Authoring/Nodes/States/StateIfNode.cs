// <copyright file="StateSetNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.States
{
    using System;
    using System.Collections.Generic;
    using BovineLabs.Grove.States;
    using Unity.Entities;
    using UnityEngine;

    [Node((int)ExecutionType.StateIf, typeof(IDefaultStateNode))]
    public abstract class StateIfNode<TAsset> : ExecutionNode, ILinkedGraphs<TAsset>
        where TAsset : GraphAsset
    {
        [Tooltip("If true, invert the check so it passes if not this state.")]
        public bool Inverted;

        public abstract short CurrentStateKey { get; }

        public abstract int ConditionalState { get; }

        /// <inheritdoc/>
        IEnumerable<TAsset> ILinkedGraphs<TAsset>.LinkedGraphs { get; } = Array.Empty<TAsset>();

        /// <inheritdoc/>
        protected sealed override INodeElement CreateElement()
        {
            return new StateIfNodeElement<TAsset>(this);
        }
    }

    public sealed class StateIfNodeElement<TAsset> : ExecutionNodeElement<StateIfData>
        where TAsset : GraphAsset
    {
        private readonly StateIfNode<TAsset> data;
        private GraphPort truePort;
        private GraphPort falsePort;

        public StateIfNodeElement(StateIfNode<TAsset> data)
            : base(data)
        {
            this.data = data;
        }


        protected override void OnDefineNode()
        {
            base.OnDefineNode();

            this.truePort = this.AddOutputExecutionPort("True", "True");
            this.falsePort = this.AddOutputExecutionPort("False", "False");
        }

        /// <inheritdoc/>
        protected override void Init(ref BlobBuilder builder, ref StateIfData execution, GraphBuildState state)
        {
            execution.CurrentStateKey = this.data.CurrentStateKey;
            execution.Value = this.data.ConditionalState;
            execution.Inverted = this.data.Inverted;

            NodeUtil.AllocateExecution(ref builder, ref execution.True, state, this.truePort);
            NodeUtil.AllocateExecution(ref builder, ref execution.False, state, this.falsePort);
        }
    }
}
