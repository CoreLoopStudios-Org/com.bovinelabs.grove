// <copyright file="MethodParam.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator
{
    public readonly struct MethodParam
    {
        public MethodParam(string value, string contextType)
        {
            this.Value = value;
            this.ContextType = contextType;
        }

        public string Value { get; }

        public string ContextType { get; }
    }
}
