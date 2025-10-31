// <copyright file="ExecutionHeaderExtensions.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Core
{
    using System.Runtime.CompilerServices;
    using BovineLabs.Grove;
    using BovineLabs.Grove.Executions;
    using BovineLabs.Grove.Selectors;
    using BovineLabs.Grove.States;
    using Unity.Collections.LowLevel.Unsafe;

    public static unsafe class ExecutionHeaderExtensions
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Execute<T>(this ref ExecutionHeader header, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            switch ((ExecutionType)header.Type)
            {
                case ExecutionType.Default:
                    break;
                case ExecutionType.Composite:
                    Composite.Execute(ref Data<CompositeData>(ref header), in entityContext, ref context);
                    break;
                case ExecutionType.GraphLink:
                    GraphLink.Execute(ref Data<GraphLinkData>(ref header), in entityContext, ref context);
                    break;
                case ExecutionType.SelectorFirstScoreWins:
                    SelectorFirstScoreWins.Execute(ref Data<SelectorFirstScoreWinsData>(ref header), in entityContext, ref context);
                    break;
                case ExecutionType.SelectorHighestScoreWins:
                    SelectorHighestScoreWins.Execute(ref Data<SelectorHighestScoreWinsData>(ref header), in entityContext, ref context);
                    break;
                case ExecutionType.SelectorWeightedRandomScoreWins:
                    SelectorWeightedRandomScoreWins.Execute(ref Data<SelectorWeightedRandomScoreWinsData>(ref header), in entityContext, ref context);
                    break;
                case ExecutionType.SelectorExecuteAllScore:
                    SelectorExecuteAllScore.Execute(ref Data<SelectorExecuteAllScoreData>(ref header), in entityContext, ref context);
                    break;
                case ExecutionType.StateSelect:
                    StateSelect.Execute(ref Data<StateSelectData>(ref header), in entityContext, ref context);
                    break;
                case ExecutionType.StateSet:
                    StateSet.Execute(ref Data<StateSetData>(ref header), in entityContext, ref context);
                    break;
                case ExecutionType.StateIf:
                    StateIf.Execute(ref Data<StateIfData>(ref header), in entityContext, ref context);
                    break;
                // case ExecutionType.StateSwitch:
                //     StateSwitch.Execute(ref Data<StateSwitchData>(ref header), in entityContext, ref context);
                //     break;
                default:
                    context.ExecutionGenerated(ref header, in entityContext, ref context);
                    break;
            }

            return;

            static ref TD Data<TD>(ref ExecutionHeader header)
                where TD : unmanaged
            {
                return ref UnsafeUtility.AsRef<TD>((byte*)UnsafeUtility.AddressOf(ref header) + sizeof(ExecutionHeader));
            }
        }

#if BL_DEBUG || UNITY_EDITOR
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Debug<T>(this ref ExecutionHeader header, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            context.DebugExecutionGenerated(ref header, in entityContext, ref context);
        }
#endif
    }
}
