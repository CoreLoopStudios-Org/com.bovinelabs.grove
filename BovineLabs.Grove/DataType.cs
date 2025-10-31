// <copyright file="DataType.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove
{
    using BovineLabs.Grove.Qualifiers;
    using BovineLabs.Grove.Scalar;

    internal enum DataType
    {
        /// <summary> Default always returns 0. </summary>
        Default = 0,

        /// <summary> <see cref="ScalarConstantData{T}" />. </summary>
        ScalarConstant = -1,

        /// <summary> <see cref="ScalarAddData" />. </summary>
        ScalarAdd = -2,

        /// <summary> <see cref="ScalarMultiplyData" />. </summary>
        ScalarMultiply = -3,

        /// <summary> <see cref="QualifierAllOrNothingData" />. </summary>
        QualifierAllOrNothing = -5,

        /// <summary> <see cref="QualifierMinimumOrNothingData" />. </summary>
        QualifierMinimumOrNothing = -6,

        /// <summary> <see cref="QualifierSumAllAboveThresholdData" />. </summary>
        QualifierSumAllAboveThreshold = -7,

        /// <summary> <see cref="QualifierSumAllData" />. </summary>
        QualifierSumAll = -8,

        /// <summary> <see cref="QualifierSumWhileAboveThresholdData" />. </summary>
        QualifierSumWhileAboveThreshold = -9,
    }
}
