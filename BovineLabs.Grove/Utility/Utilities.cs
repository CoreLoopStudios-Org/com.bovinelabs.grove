// <copyright file="Utilities.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Utility
{
    using Unity.Mathematics;

    public static class Utilities
    {
        public static bool IsOperatorTrue(CompareOperator op, float value, float comparison)
        {
            return op switch
            {
                CompareOperator.Equals => math.abs(value - comparison) < math.EPSILON,
                CompareOperator.LessThanEquals => value <= comparison,
                CompareOperator.LessThan => value < comparison,
                CompareOperator.GreaterThanEquals => value >= comparison,
                CompareOperator.GreaterThan => value > comparison,
                _ => false,
            };
        }

        public static bool IsOperatorTrue(CompareOperator op, int value, int comparison)
        {
            return op switch
            {
                CompareOperator.Equals => value == comparison,
                CompareOperator.LessThanEquals => value <= comparison,
                CompareOperator.LessThan => value < comparison,
                CompareOperator.GreaterThanEquals => value >= comparison,
                CompareOperator.GreaterThan => value > comparison,
                _ => false,
            };
        }
    }
}
