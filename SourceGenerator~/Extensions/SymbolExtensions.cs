// <copyright file="SourceGenHelpers.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator.Extensions
{
    using Microsoft.CodeAnalysis;

    public static class Utility
    {
        static SymbolDisplayFormat QualifiedFormat { get; } =
            new(
                typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
                globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Included,
                genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
                miscellaneousOptions:
                SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers |
                SymbolDisplayMiscellaneousOptions.UseSpecialTypes);


        public static string ToFullName(this ISymbol symbol) => symbol.ToDisplayString(QualifiedFormat);
    }
}
