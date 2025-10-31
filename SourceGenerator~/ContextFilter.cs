// <copyright file="ContextFilter.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using BovineLabs.ContextGenerator.Extensions;
    using BovineLabs.ContextGenerator.FieldData;
    using CodeGenHelpers;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    public static class ContextFilter
    {
        public static bool IsContextSyntaxTargetForGeneration(SyntaxNode syntaxNode, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                // Is Struct
                if (syntaxNode is not StructDeclarationSyntax structDeclarationSyntax)
                    return false;

                // Has Base List
                if (structDeclarationSyntax.BaseList == null)
                {
                    return false;
                }

                // Has IContext identifier
                var hasContext = false;
                foreach (var baseType in structDeclarationSyntax.BaseList.Types)
                {
                    if (baseType.Type is GenericNameSyntax identifier && identifier.Identifier.ValueText.StartsWith("IContext"))
                    {
                        hasContext = true;

                        break;
                    }
                }

                if (!hasContext)
                {
                    return false;
                }

                // Has Partial keyword
                var hasPartial = false;
                foreach (var m in structDeclarationSyntax.Modifiers)
                {
                    if (m.IsKind(SyntaxKind.PartialKeyword))
                    {
                        hasPartial = true;

                        break;
                    }
                }

                if (!hasPartial)
                {
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                SourceGenHelpers.Log($"Exception occured: {ex}");
                return false;
            }
        }

        public static ContextData GetSemanticTargetForGeneration(GeneratorSyntaxContext ctx, CancellationToken cancellationToken)
        {
            var structDeclarationSyntax = (StructDeclarationSyntax)ctx.Node;
            var namespaces = ctx.SemanticModel.GetAccessibleNamespaces(structDeclarationSyntax);

            var fields = GetFields(ctx.SemanticModel, structDeclarationSyntax);
            var typeSymbol = ctx.SemanticModel.GetDeclaredSymbol(structDeclarationSyntax);

            return new ContextData(typeSymbol, namespaces, fields);
        }

        private static List<FieldDataBase> GetFields(SemanticModel semanticModel, StructDeclarationSyntax structDeclaration)
        {
            var fieldData = new List<FieldDataBase>();

            // Iterate over all members of the struct
            foreach (var member in structDeclaration.Members)
            {
                // Check if the member is a field declaration
                if (member is not FieldDeclarationSyntax fieldDeclaration)
                {
                    continue;
                }

                var isReadOnly = HasReadOnlyAttribute(fieldDeclaration);

                foreach (var variable in fieldDeclaration.Declaration.Variables)
                {
                    if (semanticModel.GetDeclaredSymbol(variable) is not IFieldSymbol fieldSymbol)
                    {
                        continue;
                    }

                    if (fieldSymbol.Type is INamedTypeSymbol fieldType)
                    {
                        var typeName = fieldType.ConstructedFrom.ToDisplayString();

                        switch (typeName)
                        {
                            case "BovineLabs.Grove.Utility.ComponentContainer<T>":
                            case "BovineLabs.Grove.Utility.BufferContainer<T>":
                            case "BovineLabs.Grove.Utility.EnableableContainer<T>":
                                fieldData.Add(new ContainerFieldData(fieldSymbol, fieldType, isReadOnly));
                                break;

                            case "BovineLabs.Grove.Utility.SharedComponentContainer<T>":
                                fieldData.Add(new SharedContainerFieldData(fieldSymbol, fieldType));
                                break;

                            case "Unity.Entities.ComponentLookup<T>":
                                fieldData.Add(new ComponentLookupFieldData(fieldSymbol, fieldType, isReadOnly));
                                break;

                            case "Unity.Entities.BufferLookup<T>":
                                fieldData.Add(new BufferLookupFieldData(fieldSymbol, fieldType, isReadOnly));
                                break;

                            case "Unity.Entities.EntityStorageInfoLookup":
                                fieldData.Add(new EntityStorageInfoLookupFieldData(fieldSymbol));
                                break;

                            default:
                                continue;
                        }
                    }
                }
            }

            return fieldData;
        }

        private static bool HasReadOnlyAttribute(FieldDeclarationSyntax fieldDeclaration)
        {
            // Iterate over all attributes of the field
            foreach (var attributeList in fieldDeclaration.AttributeLists)
            {
                foreach (var attribute in attributeList.Attributes)
                {
                    var attributeName = attribute.Name.ToString();

                    // Check if the attribute is ReadOnly or ReadOnlyAttribute
                    if (attributeName is "ReadOnly" or "ReadOnlyAttribute")
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
