// <copyright file="SharedComponentContainer.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Utility
{
    using Unity.Entities;

    public struct SharedComponentContainer<T>
        where T : unmanaged, ISharedComponentData
    {
        private SharedComponentTypeHandle<T> handle; // TODO VIRTUAL

        private ArchetypeChunk chunkCache;

        public SharedComponentContainer(ref SystemState state)
        {
            this.handle = state.GetSharedComponentTypeHandle<T>();
            this.chunkCache = default;
            this.Value = default;
        }

        public bool Exists => this.chunkCache.Has(this.handle);

        public T Value { get; private set; }

        public void Update(ref SystemState state)
        {
            this.handle.Update(ref state);
        }

        public void SetChunk(in ArchetypeChunk chunk)
        {
            this.chunkCache = chunk;
            this.Value = this.chunkCache.Has(this.handle) ? chunk.GetSharedComponent(this.handle) : default;
        }
    }
}
