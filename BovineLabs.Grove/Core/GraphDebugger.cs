// // <copyright file="GraphDebugger.cs" company="BovineLabs">
// //     Copyright (c) BovineLabs. All rights reserved.
// // </copyright>
//
// #if UNITY_EDITOR && !BL_GRAPH_DISABLE_DEBUGGER
// namespace BovineLabs.Grove.Core
// {
//     using System.Diagnostics.CodeAnalysis;
//     using System.Runtime.InteropServices;
//     using BovineLabs.Core.Collections;
//     using JetBrains.Annotations;
//     using Unity.Collections.LowLevel.Unsafe;
//     using Unity.Entities;
//
//     public unsafe struct GraphDebugger
//     {
//         [NativeDisableUnsafePtrRestriction]
//         private readonly NativeThreadStream.Writer* eventStream;
//
//         /// <summary>
//         /// Initializes a new instance of the <see cref="GraphDebugger" /> struct.
//         /// </summary>
//         /// <param name="eventStream"> The event stream to write to. </param>
//         internal GraphDebugger(NativeThreadStream.Writer* eventStream)
//         {
//             this.eventStream = eventStream;
//         }
//
//         internal void WriteStart(Entity entity, int key)
//         {
//             if (this.eventStream != null)
//             {
//                 this.eventStream->Write(DebugType.Start);
//                 this.eventStream->Write(entity);
//                 this.eventStream->Write(key);
//             }
//         }
//
//         internal void WriteNode(ushort guid)
//         {
//             if (this.eventStream != null)
//             {
//                 this.eventStream->Write(DebugType.Node);
//                 this.eventStream->Write(guid);
//             }
//         }
//
//         internal enum DebugType : byte
//         {
//             Start,
//             Node,
//         }
//
//         [StructLayout(LayoutKind.Sequential)]
//         [SuppressMessage("ReSharper", "SA1649", Justification = "Intentional")]
//         internal struct Start
//         {
//             [UsedImplicitly]
//             private readonly DebugType nodeType;
//             private readonly Entity entity;
//             private readonly int graphKey;
//
//             public Start(Entity entity, int graphKey)
//             {
//                 this.nodeType = DebugType.Start;
//                 this.entity = entity;
//                 this.graphKey = graphKey;
//             }
//
//             internal Entity Entity => this.entity;
//
//             internal int GraphKey => this.graphKey;
//         }
//
//         [StructLayout(LayoutKind.Sequential)]
//         internal struct Node
//         {
//             [UsedImplicitly]
//             private readonly DebugType nodeType;
//             private readonly ushort guid;
//
//             public Node(ushort guid)
//             {
//                 this.nodeType = DebugType.Node;
//                 this.guid = guid;
//             }
//
//             internal ushort Guid => this.guid;
//         }
//     }
// }
// #endif
