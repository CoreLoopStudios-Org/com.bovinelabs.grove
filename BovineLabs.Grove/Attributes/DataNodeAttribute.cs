// <copyright file="DataNodeAttribute.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove
{
    using System;
    using JetBrains.Annotations;

    [MeansImplicitUse]
    [AttributeUsage(AttributeTargets.Method)]
    public class DataNodeAttribute : Attribute, IAttributeWithType
    {
        public DataNodeAttribute(int type)
        {
            this.Type = type;
        }

        public int Type { get; }
    }
}
