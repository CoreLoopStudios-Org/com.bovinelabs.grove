// <copyright file="ContainerFieldData.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator.FieldData
{
    using System.Linq;
    using BovineLabs.ContextGenerator.Extensions;
    using CodeGenHelpers;
    using Microsoft.CodeAnalysis;

    public class ContainerFieldData : GenericFieldDataBase
    {
        private readonly bool isReadonly;
        private readonly string containerType;

        public ContainerFieldData(IFieldSymbol fieldSymbol, INamedTypeSymbol typeSymbol, bool isReadonly)
            : base(fieldSymbol, typeSymbol)
        {
            this.isReadonly = isReadonly;
            var type = typeSymbol.ConstructedFrom.ToFullName();
            var typeArgSymbol = typeSymbol.TypeArguments.Single();
            this.containerType = type.Replace("<T>", $"<{typeArgSymbol.ToFullName()}>");
        }

        public override void Create(ICodeWriter cw)
        {
            cw.AppendLine($"this.{this.FieldSymbol.Name} = new {this.containerType}(ref state, {this.isReadonly.ToString().ToLower()});");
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
