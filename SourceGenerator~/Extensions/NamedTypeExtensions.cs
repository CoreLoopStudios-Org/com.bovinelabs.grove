// <copyright file="NamedTypeExtensions.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator.Extensions
{
    using Microsoft.CodeAnalysis;

    public static class NamedTypeExtensions
    {
        public static string GetTypeNameWithTypeParameters(this INamedTypeSymbol typeSymbol)
        {
            var format = new SymbolDisplayFormat(typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameOnly,
                genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters);

            return typeSymbol.ToDisplayString(format);
        }
    }
}
