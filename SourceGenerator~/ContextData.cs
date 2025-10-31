// <copyright file="ContextData.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator
{
    using System.Collections.Generic;
    using BovineLabs.ContextGenerator.FieldData;
    using Microsoft.CodeAnalysis;

    public class ContextData
    {
        public ContextData(INamedTypeSymbol typeSymbol, IReadOnlyCollection<string> namespaces,  IReadOnlyCollection<FieldDataBase> fields)
        {
            this.TypeSymbol = typeSymbol;
            this.Namespaces = namespaces;
            this.Fields = fields;
        }

        public INamedTypeSymbol TypeSymbol { get; }

        public IReadOnlyCollection<string> Namespaces { get; }

        public IReadOnlyCollection<FieldDataBase> Fields { get; }
    }
}
