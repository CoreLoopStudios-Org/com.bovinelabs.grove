// <copyright file="SharedContainerFieldData.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator.FieldData
{
    using System.Linq;
    using BovineLabs.ContextGenerator.Extensions;
    using CodeGenHelpers;
    using Microsoft.CodeAnalysis;

    public class SharedContainerFieldData : GenericFieldDataBase
    {
        private readonly string containerType;

        public SharedContainerFieldData(IFieldSymbol fieldSymbol, INamedTypeSymbol typeSymbol)
            : base(fieldSymbol, typeSymbol)
        {
            var type = typeSymbol.ConstructedFrom.ToFullName();
            var typeArgSymbol = typeSymbol.TypeArguments.Single();
            this.containerType = type.Replace("<T>", $"<{typeArgSymbol.ToFullName()}>");
        }

        public override void Create(ICodeWriter cw)
        {
            cw.AppendLine($"this.{this.FieldSymbol.Name} = new {this.containerType}(ref state);");
        }

        public override void Update(ICodeWriter cw)
        {
            cw.AppendLine($"this.{this.FieldSymbol.Name}.Update(ref state);");
        }

        public override void SetChunk(ICodeWriter cw)
        {
            cw.AppendLine($"this.{this.FieldSymbol.Name}.SetChunk(chunk);");
        }
    }
}
