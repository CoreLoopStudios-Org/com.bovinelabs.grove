// <copyright file="DefaultEdgeConnectorListener.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System.Collections.Generic;
    using UnityEditor.Experimental.GraphView;
    using UnityEngine;

    public class DefaultEdgeConnectorListener : IEdgeConnectorListener
    {
        private readonly GraphView graphView;
        private readonly GraphViewChange graphViewChange;
        private readonly List<Edge> edgesToCreate;
        private readonly List<GraphElement> edgesToDelete;

        public DefaultEdgeConnectorListener(GraphView graphView)
        {
            this.graphView = graphView;
            this.edgesToCreate = new List<Edge>();
            this.edgesToDelete = new List<GraphElement>();
            this.graphViewChange.edgesToCreate = this.edgesToCreate;
        }

        public void OnDropOutsidePort(Edge edge, Vector2 position)
        {
            // TODO need to implement this
        }

        public void OnDrop(GraphView view, Edge edge)
        {
            this.edgesToCreate.Clear();
            this.edgesToCreate.Add(edge);
            this.edgesToDelete.Clear();
            if (edge.input.capacity == Port.Capacity.Single)
            {
                foreach (var connection in edge.input.connections)
                {
                    if (connection != edge)
                    {
                        this.edgesToDelete.Add(connection);
                    }
                }
            }

            if (edge.output.capacity == Port.Capacity.Single)
            {
                foreach (var connection in edge.output.connections)
                {
                    if (connection != edge)
                    {
                        this.edgesToDelete.Add(connection);
                    }
                }
            }

            if (this.edgesToDelete.Count > 0)
            {
                view.DeleteElements(this.edgesToDelete);
            }

            var etc = this.edgesToCreate;
            if (view.graphViewChanged != null)
            {
                etc = view.graphViewChanged(this.graphViewChange).edgesToCreate;
            }

            foreach (var edge1 in etc)
            {
                view.AddElement(edge1);
                edge.input.Connect(edge1);
                edge.output.Connect(edge1);
            }
        }
    }
}
