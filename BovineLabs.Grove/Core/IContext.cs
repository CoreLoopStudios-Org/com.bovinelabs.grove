// <copyright file="IContext.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Core
{
    using BovineLabs.Core.Iterators;
    using Unity.Entities;

    /// <summary>
    /// The context that is passed through to each node on the graph. This is user implemented.
    /// IContext provides the interface for managing entity state, lifecycle events, and custom behavior
    /// within the Grove framework. Implementations must be unmanaged value types.
    /// </summary>
    /// <typeparam name="T">The concrete implementation type of the context.</typeparam>
    public interface IContext<T> : IContextGenerator<T>
        where T : unmanaged, IContext<T>
    {
        /// <summary> Gets the state map for a specific index. This is optional to implement. </summary>
        /// <param name="index">The index of the state map to retrieve.</param>
        /// <returns>A dynamic hash map containing state data indexed by short keys.</returns>
        DynamicUntypedHashMap<short> GetState(int index)
        {
            throw new System.NotImplementedException();
        }

        /// <summary>
        /// Called when the context is created. Use this method to initialize resources, components, and other state required by the context.
        /// </summary>
        /// <param name="state">Reference to the system state.</param>
        void Create(ref SystemState state)
        {
        }

        /// <summary> Called each frame/tick when the context is updated. Use this method to perform per-frame processing for the context. </summary>
        /// <param name="state">Reference to the system state.</param>
        void Update(ref SystemState state)
        {
        }

        /// <summary>
        /// Called when chunk processing begins.
        /// Use this method to cache chunk-specific data or prepare for processing entities within a chunk.
        /// </summary>
        /// <param name="chunk">The archetype chunk being processed.</param>
        /// <param name="batchIndex">The index of the batch containing this chunk.</param>
        void SetChunk(in ArchetypeChunk chunk, int batchIndex)
        {
        }

        // Feature currently not working
        /*[MethodImpl(MethodImplOptions.AggressiveInlining)]
        /// <summary>
        /// Retrieves custom data for graph processing.
        /// </summary>
        /// <typeparam name="TData">The type of data to retrieve.</typeparam>
        /// <param name="header">Reference to the data header that contains metadata about the data request.</param>
        /// <param name="entityContext">The entity context for which the data is being retrieved.</param>
        /// <param name="context">Reference to the current context instance.</param>
        /// <returns>The requested data instance.</returns>
        TData CustomData<TData>(ref DataHeader header, in EntityContext entityContext, ref T context)
            where TData : unmanaged
        {
            return this.DataGenerated<TData>(ref header, entityContext, ref context);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        /// <summary>
        /// Performs custom execution logic for a graph node.
        /// </summary>
        /// <param name="header">Reference to the execution header that contains metadata about the execution.</param>
        /// <param name="entityContext">The entity context for which execution is being performed.</param>
        /// <param name="context">Reference to the current context instance.</param>
        void CustomExecution(ref ExecutionHeader header, in EntityContext entityContext, ref T context)
        {
            this.ExecutionGenerated(ref header, entityContext, ref context);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        /// <summary>
        /// Evaluates a custom option within a graph node.
        /// </summary>
        /// <typeparam name="TOption">The type of the option being evaluated.</typeparam>
        /// <param name="header">Reference to the option header that contains metadata about the option.</param>
        /// <param name="entityContext">The entity context for which the option is being evaluated.</param>
        /// <param name="context">Reference to the current context instance.</param>
        /// <param name="option">Reference to the option data.</param>
        /// <returns>A float value representing the evaluation result, typically used for weighting or decision making.</returns>
        float CustomOption<TOption>(ref OptionHeader header, in EntityContext entityContext, ref T context, ref TOption option)
            where TOption : unmanaged
        {
            return this.OptionGenerated(ref header, entityContext, ref context, ref option);
        }*/
    }

    /// <summary>
    /// Auto-generates the boilerplate for setting up and maintaining data.
    /// This interface is implemented by source generation to provide the necessary infrastructure.
    /// </summary>
    /// <typeparam name="T">The concrete implementation type of the context.</typeparam>
    public interface IContextGenerator<T>
        where T : unmanaged, IContext<T>
    {
        /// <summary>
        /// Called during context creation to initialize source-generated resources.
        /// This method is implemented by source generation and should not be manually implemented.
        /// </summary>
        /// <param name="state">Reference to the system state.</param>
        void CreateGenerated(ref SystemState state)
        {
        }

        /// <summary>
        /// Called during context update to refresh source-generated resources.
        /// This method is implemented by source generation and should not be manually implemented.
        /// </summary>
        /// <param name="state">Reference to the system state.</param>
        void UpdateGenerated(ref SystemState state)
        {
        }

        /// <summary>
        /// Called when a new chunk is being processed by the source-generated code.
        /// This method is implemented by source generation and should not be manually implemented.
        /// </summary>
        /// <param name="chunk">The archetype chunk being processed.</param>
        /// <param name="batchIndex">The index of the batch containing this chunk.</param>
        void SetChunkGenerated(in ArchetypeChunk chunk, int batchIndex)
        {
        }

        /// <summary> Source-generated method for retrieving data required by graph nodes. </summary>
        /// <typeparam name="TData">The type of data to retrieve.</typeparam>
        /// <param name="header">Reference to the data header containing request metadata.</param>
        /// <param name="entityContext">The entity context for which data is being retrieved.</param>
        /// <param name="context">Reference to the current context instance.</param>
        /// <returns>The requested data instance.</returns>
        TData DataGenerated<TData>(ref DataHeader header, in EntityContext entityContext, ref T context)
            where TData : unmanaged
        {
            return default;
        }

        /// <summary> Source-generated method for executing custom logic within graph nodes. </summary>
        /// <param name="header">Reference to the execution header containing execution metadata.</param>
        /// <param name="entityContext">The entity context for which execution is being performed.</param>
        /// <param name="context">Reference to the current context instance.</param>
        void ExecutionGenerated(ref ExecutionHeader header, in EntityContext entityContext, ref T context)
        {
        }

        /// <summary> Source-generated method for evaluating options within graph nodes. </summary>
        /// <typeparam name="TOption">The type of option being evaluated.</typeparam>
        /// <param name="header">Reference to the option header containing option metadata.</param>
        /// <param name="entityContext">The entity context for which the option is being evaluated.</param>
        /// <param name="context">Reference to the current context instance.</param>
        /// <param name="option">Reference to the option data.</param>
        /// <returns>A float value representing the evaluation result, typically for weighting or decision making.</returns>
        float OptionGenerated<TOption>(ref OptionHeader header, in EntityContext entityContext, ref T context, ref TOption option)
            where TOption : unmanaged
        {
            return 0;
        }

#if BL_DEBUG || UNITY_EDITOR
        /// <summary> Source-generated debug method for inspecting data operations in development builds and editor. </summary>
        /// <param name="header">Reference to the data header containing debug information.</param>
        /// <param name="entityContext">The entity context being debugged.</param>
        /// <param name="context">Reference to the current context instance.</param>
        void DebugDataGenerated(ref DataHeader header, in EntityContext entityContext, ref T context)
        {
        }

        /// <summary> Source-generated debug method for inspecting execution operations in development builds and editor. </summary>
        /// <param name="header">Reference to the execution header containing debug information.</param>
        /// <param name="entityContext">The entity context being debugged.</param>
        /// <param name="context">Reference to the current context instance.</param>
        void DebugExecutionGenerated(ref ExecutionHeader header, in EntityContext entityContext, ref T context)
        {
        }
#endif
    }
}
