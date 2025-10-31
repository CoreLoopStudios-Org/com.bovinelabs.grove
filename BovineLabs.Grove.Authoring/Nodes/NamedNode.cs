// <copyright file="NamedNode.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System;
    using BovineLabs.Core.Extensions;
    using BovineLabs.Grove.Core;
    using UnityEngine;
#if UNITY_LOCALIZATION
    using UnityEngine.Localization;
#endif

    public interface INamed
    {
        string Name { get; }

        string[] DefaultPrefixRemoval { get; }
    }

    public static class NameUtility
    {
        public static string GetDefaultName(BaseNode node)
        {
            var n = node.GetType().Name;

            if (node is INamed named)
            {
                foreach (var prefix in named.DefaultPrefixRemoval)
                {
                    if (string.IsNullOrEmpty(prefix))
                    {
                        continue;
                    }

                    var prefixIndex = n.IndexOf(prefix, StringComparison.Ordinal);
                    if (prefixIndex == 0)
                    {
                        n = n.Substring(prefix.Length, n.Length - prefix.Length);
                        break;
                    }
                }
            }

            var nodeIndex = n.IndexOf("Node", StringComparison.Ordinal);
            if (nodeIndex != -1)
            {
                n = n[..nodeIndex];
            }

            n = n.ToSentence();

            return n;
        }
    }

    [Serializable]
    public abstract class NamedNode : BaseNode, INamed
    {
        [HideInstance]
        [SerializeField]
        private string nodeName = string.Empty;

#if UNITY_LOCALIZATION
        [HideInstance]
        [SerializeField]
        private LocalizedString localizedName = new();

        /// <inheritdoc/>
        public string Name => this.UseLocalizedString && !this.localizedName.IsEmpty ? this.LocalizedName.GetLocalizedString() : this.nodeName;

        public LocalizedString LocalizedName => this.localizedName;

        public virtual bool UseLocalizedString => false;
#else
        /// <inheritdoc/>
        public string Name => this.nodeName;
#endif

        public virtual string[] DefaultPrefixRemoval { get; } = Array.Empty<string>();
    }

    public abstract class NamedNodeElement<TNode> : BaseNodeElement<TNode>
        where TNode : unmanaged, INode
    {
        private readonly NamedNode data;

        protected NamedNodeElement(NamedNode data)
            : base(data)
        {
            this.data = data;
            this.Name = data.Name;
        }

        public string Name
        {
            get => this.title;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    this.title = this.AllowEmptyName ? string.Empty : this.GetDefaultName(this.data);
                }
                else
                {
                    this.title = value;
                }
            }
        }

        protected virtual bool AllowEmptyName { get; } = false;

        public override void RefreshSerializedData()
        {
            base.RefreshSerializedData();
            this.Name = this.data.Name;
        }

        protected virtual string GetDefaultName(NamedNode node)
        {
            return NameUtility.GetDefaultName(node);
        }
    }
}