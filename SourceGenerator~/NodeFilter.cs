// <copyright file="NodeFilter.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using BovineLabs.ContextGenerator.Extensions;
    using CodeGenHelpers;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    public static class NodeFilter
    {
        private const string ExecuteNodeAttribute = "ExecuteNodeAttribute";
        private const string DataNodeAttribute = "DataNodeAttribute";
        private const string OptionScorerNodeAttribute = "OptionScorerNodeAttribute";
        private const string ExecuteNodeDebugAttribute = "ExecuteNodeDebugAttribute";
        private const string DataNodeDebugAttribute = "DataNodeDebugAttribute";

        public static bool IsNodeSyntaxTargetForGeneration(SyntaxNode syntaxNode, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                if (syntaxNode is not MethodDeclarationSyntax methodDeclarationSyntax)
                {
                    return false;
                }

                var attr = methodDeclarationSyntax.GetAnyAttribute(ExecuteNodeAttribute, DataNodeAttribute, OptionScorerNodeAttribute,
                    ExecuteNodeDebugAttribute, DataNodeDebugAttribute);
                if (attr == null)
                {
                    return false;
                }

                int min = 1;
                int max = 3;
                if (attr == OptionScorerNodeAttribute)
                {
                    min++;
                    max++;
                }

                var paramCount = methodDeclarationSyntax.ParameterList.Parameters.Count;

                // We support 3 max, 1 custom data, 1 entity context, 1 context
                // Min 1 otherwise node can't do anything
                // For option we also pass in score data so it's +1
                if (paramCount > max || paramCount < min)
                {
                    return false;
                }

                var isPublic = false;
                var isStatic = false;

                foreach (var m in methodDeclarationSyntax.Modifiers)
                {
                    switch (m.ToString())
                    {
                        case "static":
                            isStatic = true;
                            break;
                        case "public":
                        case "internal":
                            isPublic = true;
                            break;
                    }
                }

                var modifiers = isPublic && isStatic;
                if (!modifiers)
                {
                    return false;
                }

                if (methodDeclarationSyntax.TypeParameterList != null && methodDeclarationSyntax.TypeParameterList.Parameters.Count != 1)
                {
                    return false;
                }

                if (methodDeclarationSyntax.IsInGenericClass())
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

        public static NodeData GetSemanticTargetForGeneration(
            GeneratorSyntaxContext ctx, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var methodDeclarationSyntax = (MethodDeclarationSyntax)ctx.Node;

                var containingType = methodDeclarationSyntax.GetContainingTypeFullName();
                GetTypeAndArguments(methodDeclarationSyntax, out var nodeType, out var id, out var optionType);

                var parameters = new List<MethodParam>();

                bool hasEntityContext = false;
                bool hasContext = false;
                bool hasData = false;
                bool hasOption = false;

                foreach (var p in methodDeclarationSyntax.ParameterList.Parameters)
                {
                    var isGenericParam = ctx.SemanticModel.IsGenericParameter(p);
                    if (isGenericParam)
                    {
                        // SourceGenHelpers.Log($"{id} has generic param");
                        return null;
                    }

                    ITypeSymbol type = ctx.SemanticModel.GetParameterType(p);

                    string value;
                    string contextType = string.Empty;

                    if (type.Name == "EntityContext")
                    {
                        if (hasEntityContext)
                        {
                            SourceGenHelpers.Log($"{id} hasEntityContext");
                            return null;
                        }

                        hasEntityContext = true;

                        var hasRef = p.Modifiers.Any(m => m.ToString() == "ref");
                        if (hasRef)
                        {
                            SourceGenHelpers.Log($"{id} has ref");
                            // Can not be by ref
                            return null;
                        }

                        value = "entityContext";
                    }
                    else if (ctx.SemanticModel.ParameterHasConstraint(p, "IContext", out bool isTypeParameterLocal))
                    {
                        if (hasContext)
                        {
                            SourceGenHelpers.Log($"{id} hasContext");
                            return null;
                        }

                        hasContext = true;

                        var hasRef = p.Modifiers.Any(m => m.ToString() == "ref");
                        if (!hasRef)
                        {
                            SourceGenHelpers.Log($"{id} missing ref");
                            // Must pass context by ref
                            return null;
                        }

                        if (!isTypeParameterLocal)
                        {
                            var contextTypeSymbol = ctx.SemanticModel.GetInterfaceImplementation(p, "IContext");
                            if (contextTypeSymbol != null)
                            {
                                contextType = contextTypeSymbol.Name;
                            }
                        }

                        value = "ref context";
                    }
                    else if (nodeType == NodeType.Option && type.Name == optionType)
                    {
                        if (hasOption)
                        {
                            SourceGenHelpers.Log($"{id} hasOption");
                            return null;
                        }

                        hasOption = true;

                        var hasRef = p.Modifiers.Any(m => m.ToString() == "ref");
                        if (hasRef)
                        {
                            SourceGenHelpers.Log($"{id} has ref");
                            // Can not be by ref
                            return null;
                        }


                        value = $"OptionUtility.As<TOption, {optionType}>(ref option)";
                    }
                    else
                    {
                        if (hasData)
                        {
                            SourceGenHelpers.Log($"{id} hasData");
                            return null;
                        }

                        hasData = true;

                        value = $"Data<{type.ToFullName()}>(ref header)";

                        var hasRef = p.Modifiers.Any(m => m.ToString() == "ref");
                        if (hasRef)
                        {
                            value = $"ref {value}";
                        }
                    }

                    parameters.Add(new MethodParam(value, contextType));
                }

                var namespaces = ctx.SemanticModel.GetAccessibleNamespaces(methodDeclarationSyntax);

                return new NodeData(methodDeclarationSyntax, nodeType, id, containingType, namespaces, parameters);
            }
            catch (Exception ex)
            {
                SourceGenHelpers.Log($"GetSemanticTargetForGeneration Exception: {ex}\n{ex.StackTrace}");
            }

            return null;
        }

        private static void GetTypeAndArguments(MethodDeclarationSyntax method, out NodeType nodeType, out string id, out string option)
        {
            var attr = GetNodeAttributeAndType(method, out nodeType);

            if (nodeType == NodeType.Option)
            {
                if (attr.ArgumentList is { Arguments: { Count: 2 } })
                {
                    id = attr.ArgumentList.Arguments[0].ToString();
                    var optionType = attr.ArgumentList.Arguments[1].ToString();

                    const string pattern = @"typeof\(([^)]+)\)";

                    var match = Regex.Match(optionType, pattern);
                    if (match.Success)
                    {
                        // The captured group contains the text inside the parentheses
                        option = match.Groups[1].Value;
                        return;
                    }
                }
            }
            else
            {
                if (attr.ArgumentList is { Arguments: { Count: 1 } })
                {
                    id = attr.ArgumentList.Arguments[0].ToString();
                    option = null;
                    return;
                }
            }

            throw new InvalidOperationException();
        }

        private static AttributeSyntax GetNodeAttributeAndType(MethodDeclarationSyntax method, out NodeType nodeType)
        {
            var attr = method.GetAttribute(ExecuteNodeAttribute);
            if (attr != null)
            {
                nodeType = NodeType.Execution;
                return attr;
            }

            attr = method.GetAttribute(DataNodeAttribute);
            if (attr != null)
            {
                nodeType = NodeType.Data;
                return attr;
            }

            attr = method.GetAttribute(OptionScorerNodeAttribute);
            if (attr != null)
            {
                nodeType = NodeType.Option;
                return attr;
            }

            attr = method.GetAttribute(ExecuteNodeDebugAttribute);
            if (attr != null)
            {
                nodeType = NodeType.ExecutionDebug;
                return attr;
            }

            attr = method.GetAttribute(DataNodeDebugAttribute);
            if (attr != null)
            {
                nodeType = NodeType.DataDebug;
                return attr;
            }

            throw new InvalidOperationException();
        }
    }
}