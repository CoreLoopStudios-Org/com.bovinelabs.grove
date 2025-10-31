// <copyright file="OptionScorerNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System;
    using BovineLabs.Grove.Core;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;
    using UnityEditor.Experimental.GraphView;

    public abstract class OptionScorerNode : NamedNode
    {
    }

    public abstract class OptionScorerNodeElement<TType> : NamedNodeElement<OptionHeader>
        where TType : unmanaged
    {
        private readonly OptionScorerNode data;

        protected OptionScorerNodeElement(OptionScorerNode data)
            : base(data)
        {
            this.data = data;
        }

        protected Type OptionType { get; } = typeof(TType);

        public void CreateNode(ref BlobBuilder builder, ref BlobPtr<OptionHeader> ptr, GraphBuildState state)
        {
            var instanceChanges = state.ApplyInstanceValues(this.data);
            try
            {
                this.Create(ref builder, ref ptr, state);
            }
            finally
            {
                // Don't let user exceptions override actual data
                state.RevertInstanceValues(this.data, instanceChanges);
            }
        }

        protected override void OnDefineNode()
        {
            this.AddOutputPort("Output", "Output", Port.Capacity.Multi, this.OptionType);
        }
    }

    [Serializable]
    public abstract class OptionScorerNodeElement<TOption, TType> : OptionScorerNodeElement<TType>
        where TOption : unmanaged
        where TType : unmanaged
    {
        private readonly OptionScorerNode node;

        protected OptionScorerNodeElement(OptionScorerNode data)
            : base(data)
        {
            this.node = data;
        }

        protected sealed override unsafe void Create(ref BlobBuilder builder, ref BlobPtr<OptionHeader> ptr, GraphBuildState state)
        {
            if (state.TryGetNode(this.node, out var intPtr))
            {
                builder.SetPointer(ref ptr, ref UnsafeUtility.AsRef<OptionHeader>(intPtr.ToPointer()));
                return;
            }

            ref var option = ref Allocate<TOption>(ref builder, ref ptr, this.node.GetNodeType());
            state.AddNode(this.node, ref option.Header);
            this.Init(ref builder, ref option.Value, state);
        }

        protected abstract void Init(ref BlobBuilder builder, ref TOption option, GraphBuildState state);
    }
}
