// <copyright file="Scorer.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Core
{
    using System;
    using System.Runtime.CompilerServices;
    using UnityEngine;

    [Serializable]
    public struct Scorer
    {
        public static readonly Scorer Default = new(1);

        [SerializeField]
        private float value;

        [SerializeField]
        private bool invert;

        public Scorer(float value, bool invert = false)
        {
            this.value = value;
            this.invert = invert;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly float Success()
        {
            return this.invert ? 0 : this.value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly float Fail()
        {
            return this.invert ? this.value : 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public readonly float Score(bool result)
        {
            return result ? this.Success() : this.Fail();
        }
    }
}
