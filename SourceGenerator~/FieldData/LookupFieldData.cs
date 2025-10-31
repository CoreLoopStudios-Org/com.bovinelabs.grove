// <copyright file="LookupFieldData.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator.FieldData
{
    using CodeGenHelpers;
    using Microsoft.CodeAnalysis;

    public abstract class LookupFieldData : GenericFieldDataBase
    {
        protected readonly bool IsReadonly;

        protected LookupFieldData(IFieldSymbol fieldSymbol, INamedTypeSymbol typeSymbol, bool isReadonly)
            : base(fieldSymbol, typeSymbol)
        {
            this.IsReadonly = isReadonly;
        }

        public override void Update(ICodeWriter cw)
        {
            cw.AppendLine($"this.{this.FieldSymbol.Name}.Update(ref state);");
        }
    }
}
