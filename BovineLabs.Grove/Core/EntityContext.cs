// <copyright file="EntityContext.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Core
{
    using BovineLabs.Grove.Utility;
    using Unity.Entities;

    /// <summary> Provides contextual information about an entity being processed in a system. </summary>
    public struct EntityContext
    {
        /// <summary> Gets the Entity reference. </summary>
        /// <remarks> Represents the entity being currently processed. </remarks>
        public Entity Entity { get; internal set; }

        /// <summary> Gets the index of the entity within its chunk. </summary>
        /// <remarks> This is used for accessing <see cref="ComponentContainer{T}"/> and <see cref="BufferContainer{T}"/>. </remarks>
        public int EntityIndexInChunk { get; internal set; }

        /// <summary> Gets the elapsed time since the start of the World. </summary>
        public double ElapsedTime { get; internal set; }

        /// <summary> Gets the time in seconds since the last frame or update. </summary>
        public float DeltaTime { get; internal set; }
    }
}
