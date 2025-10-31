// <copyright file="GraphBaker.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring
{
    using System.Collections.Generic;
    using System.Net;
    using BovineLabs.Grove.Authoring.Nodes;
    using BovineLabs.Grove.Authoring.Nodes.Graph;
    using Unity.Entities;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Pool;

    public static class GraphBaker
    {
        public static Dictionary<GraphVariantNode, int> CreateVariants(List<Variant> data)
        {
            var variants = new Dictionary<GraphVariantNode, int>();

            foreach (var variant in data)
            {
                if (variant.Node == null)
                {
                    continue;
                }

                variants.Add(variant.Node, variant.Value);
            }

            return variants;
        }

        public static Dictionary<BaseNode, List<SerializedValue>> CreateInstanceValues(List<Instance> data)
        {
            var dict = new Dictionary<BaseNode, List<SerializedValue>>();
            foreach (var d in data)
            {
                if (d.Node == null)
                {
                    continue;
                }

                if (!dict.TryGetValue(d.Node, out var list))
                {
                    list = dict[d.Node] = new List<SerializedValue>();
                }

                list.Add(d.Serialized);
            }

            return dict;
        }

        public static void Bake<TA>(IBaker baker, Entity entity, List<GraphBakingData<TA>.Data> graphs)
            where TA : GraphAsset
        {
            using var pooledObject = HashSetPool<Object>.Get(out var visited);
            foreach (var data in graphs)
            {
                AddDependencies(baker, data.Graph, data.InstanceValues, visited);
            }

            baker.AddComponentObject(entity, new GraphBakingData<TA> { Values = graphs });
        }

        public static void Bake<TA>(
            IBaker baker, Entity entity, TA graph, Dictionary<GraphVariantNode, int> variants, Dictionary<BaseNode, List<SerializedValue>> instanceValues)
            where TA : GraphAsset
        {
            using var pooledObject = HashSetPool<Object>.Get(out var visited);
            AddDependencies(baker, graph, instanceValues, visited);
            var list = new List<GraphBakingData<TA>.Data> { new(graph, variants, instanceValues) };
            baker.AddComponentObject(entity, new GraphBakingData<TA> { Values = list });
        }

        public static void AddDependencies<TA>(IBaker baker, TA graph, Dictionary<BaseNode, List<SerializedValue>> instanceValues, HashSet<Object> visited)
            where TA : GraphAsset
        {
            if (graph == null)
            {
                return;
            }

            AddGraphDependencies(baker, graph, visited);
            AddInstanceDependencies<TA>(baker, instanceValues, visited);
        }

        public static void AddGraphDependencies<TS>(IBaker baker, TS graph, HashSet<Object> visited)
            where TS : GraphAsset
        {
            if (graph == null)
            {
                return;
            }

            if (!visited.Add(graph))
            {
                return;
            }

            var assetPath = AssetDatabase.GetAssetPath(graph);

            foreach (var subAsset in AssetDatabase.LoadAllAssetRepresentationsAtPath(assetPath))
            {
                if (subAsset == null)
                {
                    continue;
                }

                // Node could have been visited from somewhere else
                if (!visited.Add(subAsset))
                {
                    continue;
                }

                baker.DependsOn(subAsset);

                if (subAsset is not BaseNode baseNode)
                {
                    continue;
                }

                baseNode.AddDependencies(baker, visited);
            }
        }

        private static void AddInstanceDependencies<TA>(IBaker baker, Dictionary<BaseNode, List<SerializedValue>> instanceValues, HashSet<Object> visited)
            where TA : GraphAsset
        {
            foreach (var graphNode in instanceValues)
            {
                foreach (var instance in graphNode.Value)
                {
                    foreach (var node in instance.Nodes)
                    {
                        if ((SerializedPropertyType)node.PropertyType != SerializedPropertyType.ObjectReference)
                        {
                            continue;
                        }

                        if (GlobalObjectId.TryParse(node.Value, out var globalId))
                        {
                            var asset = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalId);

                            // Node could have been visited from somewhere else
                            if (!visited.Add(asset))
                            {
                                continue;
                            }

                            baker.DependsOn(asset);

                            if (asset is BaseNode baseNode)
                            {
                                baseNode.AddDependencies(baker, visited);
                            }
                            else if (asset is TA graph)
                            {
                                AddGraphDependencies(baker, graph, visited);
                            }
                        }
                    }
                }
            }
        }
    }
}