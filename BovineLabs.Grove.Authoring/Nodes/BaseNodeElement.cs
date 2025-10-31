// <copyright file="BaseNodeElement.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using BovineLabs.Grove.Authoring.Views;
    using BovineLabs.Grove.Core;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;
    using UnityEditor.Experimental.GraphView;
    using UnityEngine.UIElements;

    public abstract class BaseNodeElement : Node, INodeElement
    {
        protected BaseNodeElement(BaseNode data)
        {
            this.Data = data;
        }

        /// <inheritdoc/>
        public GraphViewBase GraphView { get; set; }

        /// <inheritdoc/>
        public VisualElement InputContainer => this.inputContainer;

        /// <inheritdoc/>
        public VisualElement OutputContainer => this.outputContainer;

        /// <inheritdoc/>
        public bool Visible
        {
            get => this.visible;
            set => this.visible = value;
        }

        /// <inheritdoc/>
        public BaseNode Data { get; }

        /// <inheritdoc/>
        public override void Select(VisualElement selectionContainer, bool additive)
        {
            base.Select(selectionContainer, additive);
            this.GraphView.Select(this);
        }

        /// <inheritdoc/>
        public abstract void Create(ref BlobBuilder builder, ref BlobPtr<Header> ptr, GraphBuildState state);

        public void DefineNode(GraphViewBase view)
        {
            this.GraphView = view;

            this.ClearPorts();
            this.OnDefineNode();

            if (this.InputContainer.childCount == 0)
            {
                this.InputContainer.parent.Q<VisualElement>("divider").RemoveFromHierarchy();
                this.InputContainer.RemoveFromHierarchy();
            }
            else if (this.OutputContainer.childCount == 0)
            {
                this.OutputContainer.parent.Q<VisualElement>("divider").RemoveFromHierarchy();
                this.OutputContainer.RemoveFromHierarchy();
            }
        }

        /// <inheritdoc/>
        public virtual void OnInputPortAdded()
        {
        }

        /// <inheritdoc/>
        public virtual void OnInputPortRemoved()
        {
        }

        /// <inheritdoc/>
        public virtual void OnOutputPortAdded()
        {
        }

        /// <inheritdoc/>
        public virtual void OnOutputPortRemoved()
        {
        }

        /// <inheritdoc/>
        public virtual void RefreshSerializedData()
        {
        }

        protected virtual void OnDefineNode()
        {
        }
    }

    public abstract class BaseNodeElement<TNode> : BaseNodeElement
        where TNode : unmanaged, INode
    {
        protected BaseNodeElement(BaseNode data)
            : base(data)
        {
        }

        public override void Create(ref BlobBuilder builder, ref BlobPtr<Header> ptr, GraphBuildState state)
        {
            this.Create(ref builder, ref UnsafeUtility.As<BlobPtr<Header>, BlobPtr<TNode>>(ref ptr), state);
        }

        protected abstract void Create(ref BlobBuilder builder, ref BlobPtr<TNode> ptr, GraphBuildState state);

        /// <summary> Allocates and writes the header. </summary>
        /// <param name="builder"> The builder. </param>
        /// <param name="ptr"> The blob. </param>
        /// <param name="type"> The unqiue node type key. </param>
        /// <typeparam name="T"> The type of node. </typeparam>
        /// <returns> A reference to the node data. </returns>
        protected static ref BlobData<TNode, T> Allocate<T>(ref BlobBuilder builder, ref BlobPtr<TNode> ptr, int type)
            where T : unmanaged
        {
            return ref NodeUtil.Allocate<TNode, T>(ref builder, ref ptr, type);
        }
    }
}
