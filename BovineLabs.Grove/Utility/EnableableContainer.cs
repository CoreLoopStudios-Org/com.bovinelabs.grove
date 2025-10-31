// <copyright file="EnableableContainer.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Utility
{
    using System;
    using System.Diagnostics;
    using BovineLabs.Core.Extensions;
    using BovineLabs.Core.Internal;
    using BovineLabs.Core.Utility;
    using Unity.Burst.CompilerServices;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Entities;

    public unsafe struct EnableableContainer<T>
        where T : unmanaged, IComponentData, IEnableableComponent
    {
        private ComponentTypeHandle<T> handle;
        private ArchetypeChunk chunkCache;

        // pointer to the bit
        [NativeDisableUnsafePtrRestriction]
        private ulong* ptr;

        // pointer to chunk disabled count
        [NativeDisableUnsafePtrRestriction]
        private int* ptrChunkDisabledCount;

        private bool write;

        public EnableableContainer(ref SystemState state, bool isReadOnly)
        {
            this.handle = state.GetComponentTypeHandle<T>(isReadOnly);
            this.chunkCache = default;
            this.ptr = default;
            this.ptrChunkDisabledCount = default;
            this.Length = default;
            this.write = false;
        }

        public int Length { get; private set; }

        public bool Exists => this.Length != 0;

        public EnabledRefRW<T> GetRW(int index)
        {
            this.AssertIndexInRange(index);

            if (Hint.Unlikely(!this.write))
            {
                this.write = true;
                var enableMask = this.chunkCache.GetEnabledMask(ref this.handle);
                this.ptr = enableMask.GetPtr();
                this.ptrChunkDisabledCount = enableMask.GetDisableCount();
            }

#if ENABLE_UNITY_COLLECTIONS_CHECKS
            var mask = EnableMaskCreator.Create(new SafeBitRef(this.ptr, 0, this.handle.GetSafety()), this.ptrChunkDisabledCount);
#else
            var mask = EnableMaskCreator.Create(new SafeBitRef(this.ptr, 0), this.ptrChunkDisabledCount);
#endif
            return mask.GetEnabledRefRW<T>(index);
        }

        public EnabledRefRO<T> GetRO(int index)
        {
            this.AssertIndexInRange(index);

#if ENABLE_UNITY_COLLECTIONS_CHECKS
            var mask = EnableMaskCreator.Create(new SafeBitRef(this.ptr, 0, this.handle.GetSafety()), null);
#else
            var mask = EnableMaskCreator.Create(new SafeBitRef(this.ptr, 0), null);
#endif
            return mask.GetEnabledRefRO<T>(index);
        }

        public void Update(ref SystemState state)
        {
            this.handle.Update(ref state);
        }

        public void SetChunk(in ArchetypeChunk chunk)
        {
            this.chunkCache = chunk;
            this.ptr = chunk.GetEnabledMaskRO(ref this.handle).GetPtr();
            this.ptrChunkDisabledCount = null;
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
