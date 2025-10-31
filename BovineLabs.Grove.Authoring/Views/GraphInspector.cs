// <copyright file="GraphInspector.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Views
{
    using System;
    using BovineLabs.Grove.Authoring.Nodes;
    using UnityEngine;

    [Serializable]
    internal class GraphInspector : ScriptableObject
    {
        public BaseNode Data;

        public INodeElement Element { get; set; }

        public void Changed()
        {
            this.Element?.RefreshSerializedData();
        }
    }
}
