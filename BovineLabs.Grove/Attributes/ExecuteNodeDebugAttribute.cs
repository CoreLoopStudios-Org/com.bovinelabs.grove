// <copyright file="ExecuteNodeDebugAttribute.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove
{
    using System;
    using JetBrains.Annotations;

    [MeansImplicitUse]
    public class ExecuteNodeDebugAttribute : Attribute
    {
        public ExecuteNodeDebugAttribute(int type)
        {
            this.Type = type;
        }

        public int Type { get; }
    }
}
