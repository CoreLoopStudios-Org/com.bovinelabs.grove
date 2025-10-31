// <copyright file="IBaseNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using BovineLabs.Grove.Authoring.Views;
    using BovineLabs.Grove.Core;
    using Unity.Entities;
    using UnityEngine;
    using UnityEngine.UIElements;

    public interface INodeElement
    {
        GraphViewBase GraphView { get; set; }

        /// <summary> Gets input container used for input ports. </summary>
        VisualElement InputContainer { get; }

        /// <summary> Gets outputs container, used for output ports. </summary>
        VisualElement OutputContainer { get; }

        BaseNode Data { get; }

        bool Visible { get; set; }

        void DefineNode(GraphViewBase view);

        void OnInputPortAdded();

        void OnInputPortRemoved();

        void OnOutputPortAdded();

        void OnOutputPortRemoved();

        void RefreshSerializedData();

        void Create(ref BlobBuilder builder, ref BlobPtr<Header> ptr, GraphBuildState state);

        Rect GetPosition();

        void SetPosition(Rect rect);
    }
}
