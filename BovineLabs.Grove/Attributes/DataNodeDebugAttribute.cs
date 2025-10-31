// <copyright file="DataNodeDebugAttribute.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove
{
    using System;
    using JetBrains.Annotations;

    [MeansImplicitUse]
    public class DataNodeDebugAttribute : Attribute
    {
        public DataNodeDebugAttribute(int type)
        {
            this.Type = type;
        }

        public int Type { get; }
    }
}
