// <copyright file="BufferLookupFieldData.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator.FieldData
{
    using CodeGenHelpers;
    using Microsoft.CodeAnalysis;

    public class BufferLookupFieldData : LookupFieldData
    {
        public BufferLookupFieldData(IFieldSymbol fieldSymbol, INamedTypeSymbol typeSymbol, bool isReadonly)
            : base(fieldSymbol, typeSymbol, isReadonly)
        {
        }

        public override void Create(ICodeWriter cw)
        {
            cw.AppendLine($"this.{this.FieldSymbol.Name} = state.GetBufferLookup<{this.TypeArgumentName}>({this.IsReadonly.ToString().ToLower()});");
        }
    }
}
