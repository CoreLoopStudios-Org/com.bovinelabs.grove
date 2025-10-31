// <copyright file="ValueRef.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Variables
{
    using System;
    using BovineLabs.Core.Editor.Extensions;
    using Unity.Entities;
    using Unity.Entities.Content;
    using UnityEngine;

    [Serializable]
    public struct ValueRef<T>
        where T : unmanaged
    {
        [SerializeField]
        public bool UseVariable;

        [SerializeField]
        public T ConstantValue;

        [SerializeField]
        public WeakObjectReference<Variable<T>> Variable;

        public T Value => this.GetVariableValue();

        private Variable<T> VariableAsset => this.Variable.GetEditorObject();

        public static implicit operator ValueRef<T>(T value)
        {
            return new ValueRef<T> { ConstantValue = value };
        }

        public static implicit operator T(ValueRef<T> value)
        {
            return value.GetVariableValue();
        }

        public void AddDependency(IBaker baker)
        {
            if (this.UseVariable)
            {
                baker.DependsOn(this.VariableAsset);
            }
        }

        private T GetVariableValue()
        {
            if (this.UseVariable)
            {
                var v = this.VariableAsset;

                if (v != null)
                {
                    return v.Value;
                }

                Debug.LogWarning("Marked to use variable but is null, falling back to ConstantValue");
            }

            return this.ConstantValue;
        }
    }
}
