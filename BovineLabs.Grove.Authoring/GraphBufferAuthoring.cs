// <copyright file="GraphBufferAuthoring.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring
{
    using System.Collections.Generic;
    using Unity.Entities;
    using UnityEngine;

    public abstract class GraphBufferAuthoring<TG, TA> : GraphBufferAuthoring<GraphInstance<TA>, TG, TA>
        where TG : unmanaged, IBufferElementData, IGraphReference
        where TA : GraphAsset
    {
    }

    public abstract class GraphBufferAuthoring<TI, TG, TA> : MonoBehaviour
        where TI : GraphInstance<TA>
        where TG : unmanaged, IBufferElementData, IGraphReference
        where TA : GraphAsset
    {
        [SerializeField]
        private List<TI> graph = new();

        protected abstract class Baker<T> : Unity.Entities.Baker<T>
            where T : GraphBufferAuthoring<TI, TG, TA>
        {
            /// <summary> Gets a value indicating whether this should be skipped on client. </summary>
            protected virtual bool SkipOnClient => false;

            public override void Bake(T authoring)
            {
                if (this.SkipOnClient && this.IsClient())
                {
                    return;
                }

                var entity = this.GetEntity(TransformUsageFlags.None);
                var buffer = this.AddBuffer<TG>(entity);

                var graphData = new List<GraphBakingData<TA>.Data>();

                foreach (var asset in authoring.graph)
                {
                    if (asset.Asset == null)
                    {
                        Debug.LogWarning($"Missing AIAsset on {authoring.name}");
                        continue;
                    }

                    var variants = GraphBaker.CreateVariants(asset.Variants);
                    var instanceValues = GraphBaker.CreateInstanceValues(asset.InstanceValues);
                    graphData.Add(new GraphBakingData<TA>.Data(asset.Asset, variants, instanceValues));
                    buffer.Add(this.CreateElement(asset));
                }

                GraphBaker.Bake(this, entity, graphData);
            }

            /// <summary> Create a new element for the buffer. By default, returns new TG(). </summary>
            /// <param name="instance"> The instance for the element being created. </param>
            /// <returns> The new element. </returns>
            protected virtual TG CreateElement(TI instance)
            {
                return new TG();
            }
        }
    }
}
