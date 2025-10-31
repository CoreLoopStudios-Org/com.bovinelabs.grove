// <copyright file="GenericFieldDataBase.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator.FieldData
{
    using System.Linq;
    using BovineLabs.ContextGenerator.Extensions;
    using Microsoft.CodeAnalysis;

    public abstract class GenericFieldDataBase : FieldDataBase
    {
        protected GenericFieldDataBase(IFieldSymbol fieldSymbol, INamedTypeSymbol typeSymbol)
            : base(fieldSymbol)
        {
            this.TypeArgumentName = typeSymbol.TypeArguments.Single().ToFullName();
        }

        protected string TypeArgumentName { get;  }
    }
}
