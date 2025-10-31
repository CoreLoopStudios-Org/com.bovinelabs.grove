// <copyright file="EntityStorageInfoLookupFieldData.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator.FieldData
{
    using CodeGenHelpers;
    using Microsoft.CodeAnalysis;

    public class EntityStorageInfoLookupFieldData : FieldDataBase
    {
        public EntityStorageInfoLookupFieldData(IFieldSymbol fieldSymbol)
            : base(fieldSymbol)
        {
        }

        public override void Create(ICodeWriter cw)
        {
            cw.AppendLine($"this.{this.FieldSymbol.Name} = state.GetEntityStorageInfoLookup();");
        }

        public override void Update(ICodeWriter cw)
        {
            cw.AppendLine($"this.{this.FieldSymbol.Name}.Update(ref state);");
        }
    }
}
