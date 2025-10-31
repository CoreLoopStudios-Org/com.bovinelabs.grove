// <copyright file="GraphEditorWindow.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Editor
{
    using System;
    using BovineLabs.Grove.Authoring;
    using BovineLabs.Grove.Authoring.Nodes;
    using BovineLabs.Grove.Authoring.Views;
    using BovineLabs.Grove.Core;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.UIElements;

    public abstract class GraphEditorWindow<T, TContext, TAsset> : EditorWindow, IGraphEditor<TAsset>
        where T : GraphEditorWindow<T, TContext, TAsset>
        where TContext : unmanaged, IContext<TContext>
        where TAsset : GraphAsset
    {
        private GraphViewBase<TAsset>? graphView;

        private VisualElement? graphParent;

        [SerializeField]
        private TAsset? asset;

        /// <summary> Gets the set of valid nodes for this graph window. Usually interfaces instead of individual nodes. </summary>
        protected abstract Type[] ValidNodes { get; }

        public void AddStyleSheet(StyleSheet styleSheet)
        {
            this.graphView?.styleSheets.Add(styleSheet);
        }

        protected static void ShowWindow(TAsset asset)
        {
            foreach (var w in Resources.FindObjectsOfTypeAll<T>())
            {
                if (w.asset == asset)
                {
                    w.Focus();
                    return;
                }
            }

            var window = CreateWindow<T>(asset.name, typeof(T), typeof(SceneView));
            window.Load(asset);
            window.OnWindowLoaded();
            window.Focus();
        }

        public void Load(TAsset assetToLoad)
        {
            if (this.graphView != null)
            {
                AssetDatabase.SaveAssetIfDirty(this.graphView.GraphAsset);
                this.graphView.RemoveFromHierarchy();
            }

            this.graphView = new GraphViewBase<TAsset>(this, assetToLoad, typeof(TContext), this.ValidNodes);
            this.graphView.StretchToParentSize();
            this.graphParent!.Add(this.graphView);

            this.asset = assetToLoad;
        }

        protected virtual void OnWindowLoaded()
        {
        }

        protected virtual void OnEnable()
        {
            Undo.undoRedoPerformed += this.OnUndo;

            this.graphParent = new VisualElement { style = { flexGrow = 1 } };
            this.rootVisualElement.Add(this.graphParent);

            if (this.asset != null && this.graphView == null)
            {
                this.Load(this.asset);
                this.OnWindowLoaded();
            }
        }

        protected virtual void OnDisable()
        {
            Undo.undoRedoPerformed -= this.OnUndo;

            if (EditorApplication.isUpdating)
            {
                return;
            }

            if (this.graphView != null)
            {
                AssetDatabase.SaveAssetIfDirty(this.graphView.GraphAsset);
            }
        }

        private void OnUndo()
        {
            this.graphView?.OnUndo();
        }
    }
}
