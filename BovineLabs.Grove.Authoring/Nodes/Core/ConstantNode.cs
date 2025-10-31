// <copyright file="ConstantNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.Core
{
    using BovineLabs.Grove.Scalar;
    using Unity.Entities;
    using UnityEngine.UIElements;

    // [Node((int)DataType.ScalarConstant, typeof(IDefaultStateNode))]
    // public sealed class ConstantFloatNode : ConstantNode<float>
    // {
    // }

    public abstract class ConstantNode<T> : DataNode<T>
        where T : unmanaged
    {
        public T Value;

        protected override INodeElement CreateElement()
        {
            return new ConstantNodeElement<T>(this);
        }
    }

    public sealed class ConstantNodeElement<T> : DataNodeElement<ScalarConstantData<T>, T>
        where T : unmanaged
    {
        private readonly ConstantNode<T> node;
        private readonly Label previewField;

        public ConstantNodeElement(ConstantNode<T> data)
            : base(data)
        {
            this.node = data;
            this.Q<VisualElement>("title").RemoveFromHierarchy();

            this.previewField = new Label
            {
                text = Format(data.Value),
                style = { alignSelf = Align.Center },
            };

            this.inputContainer.Insert(0, this.previewField);
            this.inputContainer.style.flexDirection = FlexDirection.Row;
        }

        public override void RefreshSerializedData()
        {
            base.RefreshSerializedData();
            this.previewField.text = Format(this.node.Value);
        }

        private static string Format(T value)
        {
            return value is float f ? f.ToString("F2") : value.ToString();
        }

        protected override void OnDefineNode()
        {
            this.AddOutputDataPort<T>(string.Empty, "Score");
        }

        protected override void Init(ref BlobBuilder builder, ref ScalarConstantData<T> data, GraphBuildState state)
        {
            data.ScoreValue = this.node.Value;
        }
    }
}
