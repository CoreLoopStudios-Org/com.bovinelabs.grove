// // <copyright file="StateSwitch.cs" company="BovineLabs">
// //     Copyright (c) BovineLabs. All rights reserved.
// // </copyright>
//
// namespace BovineLabs.Grove.States
// {
//     using BovineLabs.Core.Collections;
//     using BovineLabs.Grove.Core;
//     using Unity.Entities;
//
//     public struct StateSwitchData
//     {
//         internal BlobHashMap<int, BlobPtr<ExecutionHeader>> Executions;
//         internal short CurrentStateKey;
//     }
//
//     public static class StateSwitch
//     {
//         [ExecuteNode((int)ExecutionType.StateSwitch)]
//         public static void Execute<T>(ref StateSwitchData data, in EntityContext entityContext, ref T context)
//             where T : unmanaged, IContext<T>
//         {
//             var graphState = context.GetState(entityContext.EntityIndexInChunk);
//
//             if (!graphState.TryGetValue(data.CurrentStateKey, out int state))
//             {
//                 return;
//             }
//
//             if (!data.Executions.TryGetValue(state, out var execution))
//             {
//                 return;
//             }
//
//             execution.Ref.Value.Execute(entityContext, ref context);
//         }
//     }
// }
