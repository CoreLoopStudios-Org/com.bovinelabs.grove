// <copyright file="SyntaxNodeExtensions.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator.Extensions
{
    using System.Collections.Generic;
    using System.Linq;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    public static class SyntaxNodeExtensions
    {
        public static TypeDeclarationSyntax GetContainingType(this SyntaxNode node)
        {
            var parent = node.Parent;
            while (parent != null && parent is not TypeDeclarationSyntax)
            {
                parent = parent.Parent;
            }
            return parent as TypeDeclarationSyntax;
        }

        public static bool IsGenericParameter(this SemanticModel semanticModel, ParameterSyntax parameterSyntax)
        {
            // Get the type information for the parameter
            var typeInfo = semanticModel.GetTypeInfo(parameterSyntax.Type!);
            var typeSymbol = typeInfo.Type as INamedTypeSymbol;

            // Check if the type symbol is generic
            return typeSymbol != null && typeSymbol.IsGenericType;
        }

        public static List<ITypeSymbol> GetGenericTypeArguments(this SemanticModel semanticModel, ParameterSyntax parameterSyntax)
        {
            // Get the type information for the parameter
            var typeInfo = semanticModel.GetTypeInfo(parameterSyntax.Type!);
            var typeSymbol = typeInfo.Type as INamedTypeSymbol;

            // If the type symbol is generic, return its type arguments
            return typeSymbol?.TypeArguments.ToList();
        }

        public static bool IsOpenGenericParameter(this SemanticModel semanticModel, ParameterSyntax parameterSyntax)
        {
            // Get the type information for the parameter
            var typeInfo = semanticModel.GetTypeInfo(parameterSyntax.Type!);
            var typeSymbol = typeInfo.Type as INamedTypeSymbol;

            // If the type symbol is not generic, return false
            if (typeSymbol is not { IsGenericType: true })
            {
                return false;
            }

            // Check if any of the type arguments are type parameters
            foreach (ITypeSymbol typeArgument in typeSymbol.TypeArguments)
            {
                if (typeArgument.Kind == SymbolKind.TypeParameter)
                {
                    return true; // It is an open generic parameter
                }
            }

            return false; // It is a closed generic parameter
        }

        public static ITypeSymbol GetParameterType(this SemanticModel semanticModel, ParameterSyntax parameterSyntax)
        {
            // Get the type information for the parameter
            var typeInfo = semanticModel.GetTypeInfo(parameterSyntax.Type!);
            return typeInfo.Type;
        }

    }
}
