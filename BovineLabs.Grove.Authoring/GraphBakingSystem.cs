// <copyright file="GraphBakingSystem.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring
{
    using System.Collections.Generic;
    using System.Linq;
    using BovineLabs.Core.Assertions;
    using BovineLabs.Core.Extensions;
    using BovineLabs.Grove.Authoring.Nodes;
    using BovineLabs.Grove.Authoring.Nodes.Graph;
    using BovineLabs.Grove.Authoring.Views;
    using Unity.Collections;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;
    using UnityEditor;
    using UnityEngine;
    using Hash128 = Unity.Entities.Hash128;

    [WorldSystemFilter(WorldSystemFilterFlags.BakingSystem)]
    public abstract partial class GraphBakingSystem<TC, TA> : SystemBase
        where TC : unmanaged, IGraphReference
        where TA : GraphAsset
    {
        private readonly Dictionary<TA, HashSet<GraphVariantNode>> cachedNodes = new();
        private readonly Dictionary<GraphAsset, GraphViewBase<GraphAsset>> cachedViews = new();

        private EntityQuery query;
        private EntityTypeHandle entityTypeHandle;
        private DynamicComponentTypeHandle graphHandle;

        private bool isDynamicBuffer;

        protected abstract string VersionKey { get; }

        private int Version
        {
            get => EditorPrefs.GetInt(this.VersionKey, 0);
            set => EditorPrefs.SetInt(this.VersionKey, value);
        }

        /// <inheritdoc />
        protected override void OnCreate()
        {
            this.query = new EntityQueryBuilder(Allocator.Temp)
                .WithAllRW<TC>()
                .WithAll<GraphBakingData<TA>>()
                .WithOptions(EntityQueryOptions.IncludePrefab | EntityQueryOptions.IncludeDisabledEntities)
                .Build(this);

            this.RequireForUpdate(this.query);

            var c = ComponentType.ReadWrite<TC>();
            this.isDynamicBuffer = c.IsBuffer;

            this.graphHandle = this.GetDynamicComponentTypeHandle(c);
            this.entityTypeHandle = this.GetEntityTypeHandle();
        }

        /// <inheritdoc />
        protected override void OnUpdate()
        {
            this.cachedNodes.Clear();
            this.cachedViews.Clear();

            this.Version++;

            this.entityTypeHandle.Update(this);
            this.graphHandle.Update(this);
            var blobAssetStore = this.World.GetExistingSystemManaged<BakingSystem>().BlobAssetStore;

            var chunks = this.query.ToArchetypeChunkArray(this.WorldUpdateAllocator);
            foreach (var chunk in chunks)
            {
                if (this.isDynamicBuffer)
                {
                    this.BakeBuffer(chunk, blobAssetStore);
                }
                else
                {
                    this.BakeComponent(chunk, blobAssetStore);
                }
            }
        }

        private void BakeComponent(ArchetypeChunk chunk, BlobAssetStore blobAssetStore)
        {
            var entities = chunk.GetNativeArray(this.entityTypeHandle);
            var components = chunk.GetDynamicComponentDataArrayReinterpret<TC>(ref this.graphHandle, UnsafeUtility.SizeOf<TC>());

            for (var chunkIndex = 0; chunkIndex < chunk.Count; chunkIndex++)
            {
                ref var element = ref components.ElementAt(chunkIndex);
                var datas = this.EntityManager.GetComponentObject<GraphBakingData<TA>>(entities[chunkIndex]);

                var data = datas.Values[0];
                if (!this.BakeGraph(data, ref element, blobAssetStore))
                {
                    Debug.LogWarning($"Ai graph couldn't be created at element for {entities[chunkIndex]}");
                }
            }
        }

        private void BakeBuffer(ArchetypeChunk chunk, BlobAssetStore blobAssetStore)
        {
            var entities = chunk.GetNativeArray(this.entityTypeHandle);
            var buffers = chunk.GetDynamicBufferAccessor(ref this.graphHandle);

            for (var chunkIndex = 0; chunkIndex < chunk.Count; chunkIndex++)
            {
                var buffer = buffers.GetBuffer<TC>(chunkIndex);
                var datas = this.EntityManager.GetComponentObject<GraphBakingData<TA>>(entities[chunkIndex]);

                Check.Assume(buffer.Length == datas.Values.Count);

                for (var i = buffer.Length - 1; i >= 0; i--)
                {
                    ref var element = ref buffer.ElementAt(i);
                    var data = datas.Values[i];
                    if (!this.BakeGraph(data, ref element, blobAssetStore))
                    {
                        Debug.LogWarning($"Ai graph couldn't be created at element {i} for {entities[chunkIndex]}, removing.");
                        buffer.RemoveAt(i);
                    }
                }
            }
        }

        private bool BakeGraph(GraphBakingData<TA>.Data data, ref TC element, BlobAssetStore blobAssetStore)
        {
            ref var blob = ref element.GraphRef;
            var variantHash = this.GetVariantHash(data.Graph, data.Variants);
            var instanceHash = this.GetInstanceHash(data.InstanceValues);

            var instanceID = data.Graph.GetInstanceID();
            var hash = new Hash128((uint)instanceID, (uint)variantHash, (uint)instanceHash, (uint)this.Version);
            if (blobAssetStore.TryGet(hash, out blob))
            {
                return true;
            }

            blob = data.Graph.Create(data.Variants, data.InstanceValues, this.cachedViews);

            if (!blob.IsCreated)
            {
                return false;
            }

            blobAssetStore.TryAdd(hash, ref blob);
            return true;
        }

        private int GetVariantHash(TA graph, Dictionary<GraphVariantNode, int> dataVariants)
        {
            if (!this.cachedNodes.TryGetValue(graph, out var nodes))
            {
                this.cachedNodes[graph] = nodes = new HashSet<GraphVariantNode>();

                var assetPath = AssetDatabase.GetAssetPath(graph);
                foreach (var subAsset in AssetDatabase.LoadAllAssetRepresentationsAtPath(assetPath))
                {
                    if (subAsset is not GraphVariantNode variantNode)
                    {
                        continue;
                    }

                    nodes.Add(variantNode);
                }
            }

            var hashCode = 0;

            foreach (var d in nodes)
            {
                if (!dataVariants.TryGetValue(d, out var variant))
                {
                    variant = d.Default;
                }

                hashCode = (hashCode * 397) ^ d.GetHashCode();
                hashCode = (hashCode * 397) ^ variant;
            }

            return hashCode;
        }

        private int GetInstanceHash(Dictionary<BaseNode, List<SerializedValue>> dataVariants)
        {
            var hashCode = 0;

            foreach (var nodeVariants in dataVariants.OrderBy(s => s.Key.GetInstanceID()))
            {
                unchecked
                {
                    hashCode = (hashCode * 397) ^ nodeVariants.Key.GetHashCode();
                }

                nodeVariants.Value.Sort();

                foreach (var v in nodeVariants.Value)
                {
                    unchecked
                    {
                        hashCode = (hashCode * 397) ^ v.GetHashCode();
                    }
                }
            }

            return hashCode;
        }
    }
}