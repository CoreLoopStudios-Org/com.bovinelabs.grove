// <copyright file="NodeTypes.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    /// <summary> Nodes that will be added to every graph. </summary>
    public interface IRequiredNode
    {
    }

    /// <summary> Combination of all the default nodes in the graph package. </summary>
    public interface IDefaultNode : ICoreNode, IDefaultSelectorNode, IDefaultQualifierNode, IDefaultStateNode, IDefaultMathNode, IRequiredNode
    {
    }

    /// <summary> Nodes that will be added to every graph. </summary>
    public interface ICoreNode
    {
    }

    public interface IDefaultSelectorNode
    {
    }

    public interface IDefaultQualifierNode
    {
    }

    public interface IDefaultStateNode
    {
    }

    public interface IDefaultMathNode
    {
    }
}
