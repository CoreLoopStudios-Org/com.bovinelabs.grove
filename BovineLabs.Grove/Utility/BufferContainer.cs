// <copyright file="BufferContainer.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Utility
{
    using System;
    using System.Diagnostics;
    using BovineLabs.Core.Extensions;
    using Unity.Burst.CompilerServices;
    using Unity.Collections;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;

    public struct BufferContainer<T>
        where T : unmanaged, IBufferElementData
    {
        private BufferTypeHandle<T> handle;
        private ArchetypeChunk chunkCache;

        [NativeDisableParallelForRestriction]
        [NativeDisableUnsafePtrRestriction] // TODO can we avoid this?
        private BufferAccessor<T> accessor;

        private bool write;

        public BufferContainer(ref SystemState state, bool isReadOnly)
        {
            this.handle = state.GetBufferTypeHandle<T>(isReadOnly);
            this.chunkCache = default;
            this.accessor = default;
            this.write = false;
        }

        public int Length => this.accessor.Length;

        public bool Exists => this.accessor.Length != 0;

        public DynamicBuffer<T> GetRW(int index)
        {
            this.AssertIndexInRange(index);

            if (Hint.Unlikely(!this.write))
            {
                this.write = true;
                this.accessor = this.chunkCache.GetBufferAccessor(ref this.handle);
            }

            return this.accessor[index];
        }

        public DynamicBuffer<T> GetRO(int index)
        {
            this.AssertIndexInRange(index);

            return this.accessor[index];
        }

        public void Update(ref SystemState state)
        {
            this.handle.Update(ref state);
        }

        public void SetChunk(in ArchetypeChunk chunk)
        {
            this.chunkCache = chunk;
            this.accessor = chunk.GetBufferAccessorRO(ref this.handle);
            this.write = false;
        }

        [Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        private void AssertIndexInRange(int index)
        {
            if (index < 0 || index >= this.Length)
            {
                throw new InvalidOperationException($"index {index} out of range of length {this.Length} for {this.handle.ToFixedString()}.");
            }
        }
    }
}
