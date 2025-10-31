// <copyright file="SemanticModelExtensions.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator.Extensions
{
    using System.Collections.Generic;
    using System.Linq;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    public static class SemanticModelExtensions
    {
        public static IReadOnlyCollection<string> GetAccessibleNamespaces(this SemanticModel semanticModel, SyntaxNode syntaxNode)
        {
            var namespaces = new HashSet<string>();
            var root = syntaxNode.SyntaxTree.GetRoot();

            // Get all using directives in the syntax tree
            var usingDirectives = root.DescendantNodes().OfType<UsingDirectiveSyntax>();

            foreach (var usingDirective in usingDirectives)
            {
                if (usingDirective.Alias != null)
                {
                    // For alias directives, get the alias name and the target's full name.
                    var aliasName = usingDirective.Alias.Name.Identifier.ValueText;
                    var targetSymbol = semanticModel.GetSymbolInfo(usingDirective.Name).Symbol;
                    if (targetSymbol != null)
                    {
                        var targetName = targetSymbol.ToDisplayString();
                        namespaces.Add($"{aliasName} = {targetName}");
                    }
                }
                else
                {
                    // Normal using directive: just get the namespace or type.
                    var symbol = semanticModel.GetSymbolInfo(usingDirective.Name).Symbol;
                    if (symbol != null)
                    {
                        namespaces.Add(symbol.ToDisplayString());
                    }
                }
            }

            // Add namespaces for all containing types and namespaces
            AddContainingNamespaces(syntaxNode, semanticModel, namespaces);

            return namespaces;
        }

        public static bool ParameterHasConstraint(this SemanticModel semanticModel, ParameterSyntax parameterSyntax, string interfaceType, out bool isTypeParameter)
        {
            // Get the type information for the parameter's type syntax
            var typeInfo = semanticModel.GetTypeInfo(parameterSyntax.Type!);
            var typeSymbol = typeInfo.Type;

            isTypeParameter = false;

            if (typeSymbol == null)
            {
                // The type could not be resolved
                return false;
            }

            // Check if the type is a type parameter (e.g., T in generic methods or classes)
            if (typeSymbol is ITypeParameterSymbol typeParameterSymbol)
            {
                isTypeParameter = true;

                // Iterate over the constraint types of the type parameter
                foreach (var constraintType in typeParameterSymbol.ConstraintTypes)
                {
                    if (constraintType is INamedTypeSymbol constraintNamedTypeSymbol)
                    {
                        if (constraintNamedTypeSymbol.Name.StartsWith(interfaceType))
                        {
                            return true;
                        }

                        if (ImplementsInterface(constraintNamedTypeSymbol, interfaceType))
                        {
                            return true;
                        }
                    }
                }
            }
            else
            {
                // The parameter type is not a type parameter (it's a concrete type)
                // You might want to check if it implements IContext directly
                if (typeSymbol is INamedTypeSymbol namedTypeSymbol)
                {
                    if (ImplementsInterface(namedTypeSymbol, interfaceType))
                    {
                        return true;
                    }
                }
            }

            return false; // The parameter does not have an IContext constraint
        }

        public static ITypeSymbol GetInterfaceImplementation(this SemanticModel semanticModel, ParameterSyntax parameterSyntax, string interfaceType)
        {
            // Get the type information for the parameter's type syntax
            var typeInfo = semanticModel.GetTypeInfo(parameterSyntax.Type!);
            var typeSymbol = typeInfo.Type;

            if (typeSymbol == null)
            {
                return null; // Type could not be resolved
            }

            foreach (var implementedInterface in typeSymbol.AllInterfaces)
            {
                if (!implementedInterface.Name.StartsWith(interfaceType))
                {
                    continue;
                }

                // Ensure the interface has exactly one generic type parameter
                if (implementedInterface.TypeArguments.Length != 1)
                {
                    return null;
                }

                // Get the type argument of the generic interface
                var genericArgument = implementedInterface.TypeArguments[0];

                // Return the display string of the generic argument type
                return genericArgument;
            }

            return null; // No matching interface found
        }

        // Helper method to check if a type symbol implements interface
        private static bool ImplementsInterface(INamedTypeSymbol typeSymbol, string interfaceType)
        {
            foreach (var implementedInterface in typeSymbol.AllInterfaces)
            {
                if (implementedInterface.Name.StartsWith(interfaceType))
                {
                    return true;
                }
            }

            return false;
        }

        private static void AddContainingNamespaces(SyntaxNode node, SemanticModel semanticModel, HashSet<string> namespaces)
        {
            while (node != null)
            {
                if (node is NamespaceDeclarationSyntax namespaceDeclaration)
                {
                    var name = semanticModel.GetDeclaredSymbol(namespaceDeclaration)?.ToDisplayString();
                    if (name != null)
                    {
                        namespaces.Add(name);
                    }
                }
                else if (node is TypeDeclarationSyntax typeDeclaration)
                {
                    var symbol = semanticModel.GetDeclaredSymbol(typeDeclaration);
                    while (symbol?.ContainingNamespace != null && !symbol.ContainingNamespace.IsGlobalNamespace)
                    {
                        namespaces.Add(symbol.ContainingNamespace.ToDisplayString());
                        symbol = symbol.ContainingNamespace;
                    }
                }

                node = node.Parent;
            }
        }
    }
}
