// <copyright file="GraphAuthoring.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring
{
    using Unity.Entities;
    using UnityEngine;

    public abstract class GraphAuthoring<TG, TA> : GraphAuthoring<GraphInstance<TA>, TG, TA>
        where TG : unmanaged, IComponentData, IGraphReference
        where TA : GraphAsset
    {
    }

    public abstract class GraphAuthoring<TI, TG, TA> : MonoBehaviour
        where TI : GraphInstance<TA>, new()
        where TG : unmanaged, IComponentData, IGraphReference
        where TA : GraphAsset
    {
        [SerializeField]
        private TI graph = new();

        protected abstract class Baker<T> : Unity.Entities.Baker<T>
            where T : GraphAuthoring<TI, TG, TA>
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

                if (authoring.graph.Asset == null)
                {
                    Debug.LogWarning($"Missing Asset on {authoring.name}", authoring);
                    return;
                }

                this.AddComponent(entity, this.CreateElement(authoring.graph));
                var variants = GraphBaker.CreateVariants(authoring.graph.Variants);
                var instanceValues = GraphBaker.CreateInstanceValues(authoring.graph.InstanceValues);

                GraphBaker.Bake(this, entity, authoring.graph.Asset, variants, instanceValues);
            }

            /// <summary> Create a new component buffer. By default, returns new TG(). </summary>
            /// <param name="instance"> The instance for the element being created. </param>
            /// <returns> The new element. </returns>
            protected virtual TG CreateElement(TI instance)
            {
                return new TG();
            }
        }
    }
}
