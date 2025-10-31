// <copyright file="ComponentContainer.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Utility
{
    using System;
    using System.Diagnostics;
    using BovineLabs.Core.Extensions;
    using BovineLabs.Core.Internal;
    using Unity.Burst.CompilerServices;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;

    public unsafe struct ComponentContainer<T>
        where T : unmanaged, IComponentData
    {
        private ComponentTypeHandle<T> handle;
        private ArchetypeChunk chunkCache;

        [NativeDisableUnsafePtrRestriction]
        private T* ptr;

        private bool write;

        public ComponentContainer(ref SystemState state, bool isReadOnly)
        {
            this.handle = state.GetComponentTypeHandle<T>(isReadOnly);
            this.chunkCache = default;
            this.ptr = null;
            this.Length = 0;
            this.write = false;
        }

        public int Length { get; private set; }

        public bool Exists => this.Length != 0;

        public RefRW<T> GetRW(int index)
        {
            this.AssertIndexInRange(index);

            if (Hint.Unlikely(!this.write))
            {
                this.write = true;
                this.ptr = this.chunkCache.GetComponentDataPtrRW(ref this.handle);
            }

#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return new RefRW<T>((byte*)(this.ptr + index), this.handle.GetSafety());
#else
            return new RefRW<T>((byte*)(this.ptr + index));
#endif
        }

        public RefRO<T> GetRO(int index)
        {
            this.AssertIndexInRange(index);

#if ENABLE_UNITY_COLLECTIONS_CHECKS
            return RefROInternal<T>.Create(this.ptr + index, this.handle.GetSafety());
#else
            return RefROInternal<T>.Create(this.ptr + index);
#endif
        }

        public void Update(ref SystemState state)
        {
            this.handle.Update(ref state);
        }

        public void SetChunk(in ArchetypeChunk chunk)
        {
            this.chunkCache = chunk;
            this.ptr = chunk.GetComponentDataPtrRO(ref this.handle);
            this.Length = this.ptr == null ? 0 : chunk.Count;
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
