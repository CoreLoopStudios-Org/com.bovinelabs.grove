// <copyright file="StateEnterNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes.States
{
    using System.Diagnostics.CodeAnalysis;
    using BovineLabs.Grove.Authoring.Nodes;
    using BovineLabs.Grove;

    [Node((int)ExecutionType.Default, typeof(IDefaultStateNode))]
    public sealed class StateEnterNode : BaseNode
    {
        protected override INodeElement CreateElement()
        {
            return new StateEnterNodeElement(this);
        }
    }

    [SuppressMessage("StyleCop.CSharp.MaintainabilityRules", "SA1402:File may only contain a single type", Justification = "Convenience")]
    [SuppressMessage("StyleCop.CSharp.DocumentationRules", "SA1600:Elements should be documented", Justification = "Convenience")]
    public sealed class StateEnterNodeElement : InputNodeElementBase
    {
        public StateEnterNodeElement(StateEnterNode data)
            : base(data)
        {
            this.title = "State Enter";
        }
    }
}
