// <copyright file="TypeSymbolExtensions.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator.Extensions
{
    using Microsoft.CodeAnalysis;

    public static class TypeSymbolExtensions
    {
        public static string GetFullTypeName(this ITypeSymbol typeSymbol)
        {
            var fullName = typeSymbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
            return fullName;
        }
    }
}
