namespace BovineLabs.ContextGenerator
{
    using System;
    using System.Collections.Generic;
    using System.Collections.Immutable;
    using System.Linq;
    using BovineLabs.ContextGenerator.FieldData;
    using CodeGenHelpers;
    using Microsoft.CodeAnalysis;

    [Generator]
    public class ContextGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            try
            {
                var contextProvider = context.SyntaxProvider
                    .CreateSyntaxProvider(predicate: ContextFilter.IsContextSyntaxTargetForGeneration, transform: ContextFilter.GetSemanticTargetForGeneration);

                var nodeProvider = context.SyntaxProvider
                    .CreateSyntaxProvider(predicate: NodeFilter.IsNodeSyntaxTargetForGeneration, transform: NodeFilter.GetSemanticTargetForGeneration)
                    .Where(c => c != null)
                    .Collect();

                var combined = contextProvider.Combine(nodeProvider);

                context.RegisterSourceOutput(combined, (productionContext, sourceProviderTuple) =>
                {
                    var (ctx, nodes) = sourceProviderTuple;
                    var nodeMap = BuildNodeMap(ctx, nodes);

                    var builder = ProcessStruct(ctx, nodeMap);
                    if (builder == null)
                    {
                        return;
                    }

                    productionContext.AddSource(builder);
                });
            }
            catch (Exception ex)
            {
                SourceGenHelpers.Log($"Exception occured: {ex}");
            }
        }

        private static Dictionary<NodeType, List<NodeData>> BuildNodeMap(ContextData ctx, ImmutableArray<NodeData> nodes)
        {
            var nodeMap = new Dictionary<NodeType, List<NodeData>>
            {
                { NodeType.Execution, new List<NodeData>() },
                { NodeType.Data, new List<NodeData>() },
                { NodeType.Option, new List<NodeData>() },
                { NodeType.ExecutionDebug, new List<NodeData>() },
                { NodeType.DataDebug, new List<NodeData>() },
            };

            var contextType = ctx.TypeSymbol.Name;

            foreach (var node in nodes)
            {
                bool matchContext = true;

                foreach (var p in node.Parameters)
                {
                    if (string.IsNullOrEmpty(p.ContextType))
                    {
                        continue;
                    }

                    if (p.ContextType == contextType)
                    {
                        continue;
                    }

                    matchContext = false;
                }

                if (!matchContext)
                {
                    continue;
                }

                nodeMap[node.Type].Add(node);
            }

            return nodeMap;
        }

        private static ClassBuilder ProcessStruct(ContextData contextData, Dictionary<NodeType, List<NodeData>> nodes)
        {
            try
            {
                var context = contextData.TypeSymbol.Name;

                var builder = CodeBuilder
                    .Create(contextData.TypeSymbol)
                    .DisableWarning("CS1522") // Empty switch statement
                    .DisableWarning("CS8321") // Unused local function
                    .AddNamespaceImport("Unity.Entities")
                    .AddNamespaceImport("Unity.Collections.LowLevel.Unsafe");

                // Add all namespaces from the context
                foreach (var namespaces in contextData.Namespaces)
                {
                     builder.AddNamespaceImport(namespaces);
                }

                // Add all namespaces from nodes
                foreach (var node in nodes.SelectMany(n => n.Value))
                {
                    foreach(var namespaces in node.Namespaces)
                    {
                        builder.AddNamespaceImport(namespaces);
                    }
                }

                GenerateCreateGeneratedMethod(builder, contextData.Fields);
                GenerateUpdateGeneratedMethod(builder, contextData.Fields);
                GenerateSetChunkGeneratedMethod(builder, contextData.Fields);

                GenerateDataGenerated(builder, context, nodes);
                GenerateExecutionGenerated(builder, context, nodes);
                GenerateOptionGenerated(builder, context, nodes);
                GenerateDebugDataGenerated(builder, context, nodes);
                GenerateDebugExecutionGenerated(builder, context, nodes);

                return builder;
            }
            catch (Exception ex)
            {
                SourceGenHelpers.Log(ex.ToString());
                return null;
            }
        }

        private static void GenerateCreateGeneratedMethod(ClassBuilder builder, IReadOnlyCollection<FieldDataBase> fields)
        {
            builder
                .AddMethod("CreateGenerated", Accessibility.Public)
                .AddParameter("ref SystemState", "state")
                .WithBody(w =>
                {
                    foreach (var fieldSymbol in fields)
                    {
                        fieldSymbol.Create(w);
                    }
                });
        }

        private static void GenerateUpdateGeneratedMethod(ClassBuilder builder, IReadOnlyCollection<FieldDataBase> fields)
        {
            builder
                .AddMethod("UpdateGenerated", Accessibility.Public)
                .AddParameter("ref SystemState", "state")
                .WithBody(w =>
                {
                    foreach (var f in fields)
                    {
                        f.Update(w);
                    }
                });
        }

        private static void GenerateSetChunkGeneratedMethod(ClassBuilder builder, IReadOnlyCollection<FieldDataBase> fields)
        {
            builder
                .AddMethod("SetChunkGenerated", Accessibility.Public)
                .AddParameter("in ArchetypeChunk", "chunk")
                .AddParameter("int", "batchIndex")
                .WithBody(w =>
                {
                    foreach (var f in fields)
                    {
                        f.SetChunk(w);
                    }
                });
        }

        private static void GenerateDataGenerated(ClassBuilder builder, string context, Dictionary<NodeType, List<NodeData>> nodes)
        {
            builder
                .AddMethod("DataGenerated", Accessibility.Public)
                .WithReturnType("TData")
                .AddGeneric("TData", genericBuilder => genericBuilder.Unmanaged())
                .AddParameter("ref DataHeader", "header")
                .AddParameter("in EntityContext", "entityContext")
                .AddParameter($"ref {context}", "context")
                .WithBody(w =>
                {
                    var s = w.SwitchExpression("header.Type");

                    foreach (var n in nodes[NodeType.Data])
                    {
                        var expression = $"As({n.ContainingType}.{n.Name}({string.Join(", ", n.Parameters.Select(p => p.Value))}))";
                        s = s.AddCase(n.Id).WithExpression(expression);
                    }

                    s.AddCase("_").WithExpression("default").Close();

                    w.ExpressionBlock("static unsafe TData As<TFrom>(TFrom from) where TFrom : unmanaged").WithBody(writer =>
                    {
                        writer.AppendLine("return *(TData*)&from;");
                    });

                    AddDataConversion(w, "DataHeader");
                });
        }

        private static void GenerateExecutionGenerated(
            ClassBuilder builder, string context, Dictionary<NodeType, List<NodeData>> nodes)
        {
            builder
                .AddMethod("ExecutionGenerated", Accessibility.Public)
                .AddParameter("ref ExecutionHeader", "header")
                .AddParameter("in EntityContext", "entityContext")
                .AddParameter($"ref {context}", "context")
                .WithBody(w =>
                {
                    var s = w.Switch("header.Type");

                    foreach (var n in nodes[NodeType.Execution])
                    {
                        s = s.AddCase(n.Id).WithContent(writer =>
                        {
                            var execute = $"{n.ContainingType}.{n.Name}({string.Join(", ", n.Parameters.Select(p => p.Value))});";
                            writer.AppendLine(execute);
                        });
                    }

                    s.Close();

                    AddDataConversion(w, "ExecutionHeader");
                });
        }

        private static void GenerateOptionGenerated(ClassBuilder builder, string context, Dictionary<NodeType, List<NodeData>> nodes)
        {

            builder
                .AddMethod("OptionGenerated", Accessibility.Public)
                .AddGeneric("TOption", genericBuilder => genericBuilder.AddConstraint("unmanaged"))
                .WithReturnType("float")
                .AddParameter("ref OptionHeader", "header")
                .AddParameter("in EntityContext", "entityContext")
                .AddParameter($"ref {context}", "context")
                .AddParameter("ref TOption", "option")
                .WithBody(w =>
                {
                    var s = w.SwitchExpression("header.Type");

                    foreach (var n in nodes[NodeType.Option])
                    {
                        var expression = $"{n.ContainingType}.{n.Name}({string.Join(", ", n.Parameters.Select(p => p.Value))})";
                        s.AddCase(n.Id).WithExpression(expression);
                    }

                    s.AddCase("_").WithExpression("0").Close();

                    AddDataConversion(w, "OptionHeader");
                });
        }

        private static void GenerateDebugDataGenerated(ClassBuilder builder, string context, Dictionary<NodeType, List<NodeData>> nodes)
        {

            builder
                .AddMethod("DebugDataGenerated", Accessibility.Public)
                .SetConditionalIf("BL_DEBUG || UNITY_EDITOR")
                .AddParameter("ref DataHeader", "header")
                .AddParameter("in EntityContext", "entityContext")
                .AddParameter($"ref {context}", "context")
                .WithBody(w =>
                {
                    var s = w.Switch("header.Type");

                    foreach (var n in nodes[NodeType.DataDebug])
                    {
                        s = s.AddCase(n.Id).WithContent(writer =>
                        {
                            var execute = $"{n.ContainingType}.{n.Name}({string.Join(", ", n.Parameters.Select(p => p.Value))});";
                            writer.AppendLine(execute);
                        });
                    }

                    s.Close();

                    AddDataConversion(w, "DataHeader");
                });
        }

        private static void GenerateDebugExecutionGenerated(ClassBuilder builder, string context, Dictionary<NodeType, List<NodeData>> nodes)
        {

            builder
                .AddMethod("DebugExecutionGenerated", Accessibility.Public)
                .SetConditionalIf("BL_DEBUG || UNITY_EDITOR")
                .AddParameter("ref ExecutionHeader", "header")
                .AddParameter("in EntityContext", "entityContext")
                .AddParameter($"ref {context}", "context")
                .WithBody(w =>
                {
                    var s = w.Switch($"header.Type");

                    foreach (var n in nodes[NodeType.ExecutionDebug])
                    {
                        s = s.AddCase(n.Id).WithContent(writer =>
                        {
                            var execute = $"{n.ContainingType}.{n.Name}({string.Join(", ", n.Parameters.Select(p => p.Value))});";
                            writer.AppendLine(execute);
                        });
                    }

                    s.Close();

                    AddDataConversion(w, "ExecutionHeader");
                });
        }

        private static void AddDataConversion(ICodeWriter w, string header)
        {
            w.ExpressionBlock($"static unsafe ref TD Data<TD>(ref {header} header) where TD : unmanaged").WithBody(writer =>
            {
                writer.AppendLine($"return ref UnsafeUtility.AsRef<TD>((byte*)UnsafeUtility.AddressOf(ref header) + sizeof({header}));");
            });
        }
    }
}
