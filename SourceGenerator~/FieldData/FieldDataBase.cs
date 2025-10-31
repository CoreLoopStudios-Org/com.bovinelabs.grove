// <copyright file="FieldData.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator.FieldData
{
    using CodeGenHelpers;
    using Microsoft.CodeAnalysis;

    public abstract class FieldDataBase
    {
        protected readonly IFieldSymbol FieldSymbol;

        protected FieldDataBase(IFieldSymbol fieldSymbol)
        {
            this.FieldSymbol = fieldSymbol;
        }

        public abstract void Create(ICodeWriter cw);
        public abstract void Update(ICodeWriter cw);

        public virtual void SetChunk(ICodeWriter cw) { }
    }
}
