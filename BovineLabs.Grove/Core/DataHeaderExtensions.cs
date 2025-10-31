// <copyright file="DataHeaderExtensions.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Core
{
    using System.Runtime.CompilerServices;
    using BovineLabs.Grove;
    using BovineLabs.Grove.Qualifiers;
    using BovineLabs.Grove.Scalar;
    using Unity.Collections.LowLevel.Unsafe;

    public static unsafe class DataHeaderExtensions
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static TData Calculate<T, TData>(this ref DataHeader<TData> header, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
            where TData : unmanaged
        {
            return UnsafeUtility.As<DataHeader<TData>, DataHeader>(ref header).Calculate<T, TData>(entityContext, ref context);
        }

#if BL_DEBUG || UNITY_EDITOR
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Debug<T>(this ref DataHeader header, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
        {
            context.DebugDataGenerated(ref header, in entityContext, ref context);
        }
#endif

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static TData Calculate<T, TData>(this ref DataHeader header, in EntityContext entityContext, ref T context)
            where T : unmanaged, IContext<T>
            where TData : unmanaged
        {
            return (DataType)header.Type switch
            {
                DataType.Default => default,
                DataType.ScalarConstant => ScalarConstant.Calculate(ref Data<ScalarConstantData<TData>>(ref header)),
                DataType.ScalarAdd => As(ScalarAdd.Calculate(ref Data<ScalarAddData>(ref header), in entityContext, ref context)),
                DataType.ScalarMultiply => As(ScalarMultiply.Calculate(ref Data<ScalarMultiplyData>(ref header), in entityContext, ref context)),
                DataType.QualifierAllOrNothing => As(QualifierAllOrNothing.Calculate(ref Data<QualifierAllOrNothingData>(ref header), in entityContext,
                    ref context)),
                DataType.QualifierMinimumOrNothing => As(QualifierMinimumOrNothing.Calculate(ref Data<QualifierMinimumOrNothingData>(ref header),
                    in entityContext, ref context)),
                DataType.QualifierSumAllAboveThreshold => As(QualifierSumAllAboveThreshold.Calculate(ref Data<QualifierSumAllAboveThresholdData>(ref header),
                    in entityContext, ref context)),
                DataType.QualifierSumAll => As(QualifierSumAll.Calculate(ref Data<QualifierSumAllData>(ref header), in entityContext, ref context)),
                DataType.QualifierSumWhileAboveThreshold => As(
                    QualifierSumWhileAboveThreshold.Calculate(ref Data<QualifierSumWhileAboveThresholdData>(ref header), in entityContext, ref context)),
                _ => context.DataGenerated<TData>(ref header, in entityContext, ref context),
            };

            static TData As<TFrom>(TFrom from)
                where TFrom : unmanaged
            {
                return *(TData*)&from;
            }

            static ref TD Data<TD>(ref DataHeader header)
                where TD : unmanaged
            {
                return ref UnsafeUtility.AsRef<TD>((byte*)UnsafeUtility.AddressOf(ref header) + sizeof(DataHeader<TData>));
            }
        }
    }
}
