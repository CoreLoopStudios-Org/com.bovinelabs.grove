// <copyright file="ScorerValue.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Core
{
    using System;
    using Unity.Mathematics;
    using UnityEngine;

    [Serializable]
    public struct ScorerValue
    {
        [SerializeField]
        private ScorerType type;

        [SerializeField]
        private float scoreMin;

        [SerializeField]
        private float scoreMax;

        [SerializeField]
        private float min;

        [SerializeField]
        private float max;

        [SerializeField]
        private float m;

        [SerializeField]
        private float b;

        [SerializeField]
        private float c;

        public enum ScorerType : byte
        {
            Raw,
            Remap,
            Linear,
            Quadratic,
        }

        public readonly float Score(float f)
        {
            switch (this.type)
            {
                case ScorerType.Remap:
                {
                    var normalized = math.remap(this.min, this.max, this.scoreMin, this.scoreMax, f);
                    return math.clamp(normalized, this.scoreMin, this.scoreMax);
                }

                case ScorerType.Linear:
                {
                    var result = (this.m * f) + this.c;
                    var normalized = math.remap(this.min, this.max, this.scoreMin, this.scoreMax, result);
                    return math.clamp(normalized, this.scoreMin, this.scoreMax);
                }

                case ScorerType.Quadratic:
                {
                    var result = (this.m * f * f) + (this.b * f) + this.c;
                    var quadNormalized = math.remap(this.min, this.max, this.scoreMin, this.scoreMax, result);
                    return math.clamp(quadNormalized, this.scoreMin, this.scoreMax);
                }

                case ScorerType.Raw:

                default:
                    return f;
            }
        }
    }
}
