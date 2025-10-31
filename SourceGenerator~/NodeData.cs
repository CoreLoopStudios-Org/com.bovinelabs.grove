// <copyright file="NodeData.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.ContextGenerator
{
    using System.Collections.Generic;
    using Microsoft.CodeAnalysis.CSharp.Syntax;

    public enum NodeType
    {
        Execution,
        Data,
        Option,
        ExecutionDebug,
        DataDebug,
    }

    public class NodeData
    {
        public NodeData(
            MethodDeclarationSyntax methodSyntax, NodeType type, string id, string containingType, IReadOnlyCollection<string> namespaces,
            IReadOnlyCollection<MethodParam> parameters)
        {
            this.Type = type;
            this.Id = id;
            this.ContainingType = containingType;
            this.Namespaces = namespaces;
            this.Parameters = parameters;

            this.Name = methodSyntax.Identifier.ToString();
        }

        public NodeType Type { get; }

        public string Id { get; }

        public string ContainingType { get; }

        public IReadOnlyCollection<MethodParam> Parameters { get; }

        public IReadOnlyCollection<string> Namespaces { get; }

        public string Name { get; }
    }
}
