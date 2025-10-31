// <copyright file="BaseNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System;
    using System.Collections.Generic;
    using System.Reflection;
    using Unity.Entities;
    using UnityEngine;
    using UnityEngine.Serialization;
    using Object = UnityEngine.Object;

    public struct ExecutionPort
    {
    }

    public struct HiddenPort
    {
    }

    public abstract class BaseNode : ScriptableObject
    {
        [HideInInspector]
        [FormerlySerializedAs("WorldBounds")]
        public Rect Bounds;

        [Multiline]
        [HideInstance]
        public string Description;

        public INodeElement CreateElement(Rect rect)
        {
            this.Bounds = rect;
            return this.CreateElement();
        }

        public virtual void AddDependencies(IBaker baker, HashSet<Object> visited)
        {
        }

        public int GetNodeType()
        {
            return GetNodeAttribute(this.GetType()).NodeType;
        }

        public static NodeAttribute GetNodeAttribute(Type type)
        {
            var attribute = type.GetCustomAttribute<NodeAttribute>();
            if (attribute == null)
            {
                throw new InvalidOperationException($"Missing {nameof(NodeAttribute)} on {type}");
            }

            return attribute;
        }

        protected abstract INodeElement CreateElement();
    }
}