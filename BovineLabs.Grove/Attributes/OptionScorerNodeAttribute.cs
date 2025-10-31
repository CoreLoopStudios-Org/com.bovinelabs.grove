// <copyright file="OptionScorerNodeAttribute.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove
{
    using System;
    using JetBrains.Annotations;

    [MeansImplicitUse]
    [AttributeUsage(AttributeTargets.Method)]
    public class OptionScorerNodeAttribute : Attribute, IAttributeWithType
    {
        public OptionScorerNodeAttribute(int type, [UsedImplicitly] Type optionType)
        {
            this.Type = type;
        }

        public int Type { get; }
    }
}
