// <copyright file="Variable.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Variables
{
    using UnityEngine;

    public abstract class Variable<T> : ScriptableObject
        where T : unmanaged
    {
        [SerializeField]
        public T Value;
    }
}
