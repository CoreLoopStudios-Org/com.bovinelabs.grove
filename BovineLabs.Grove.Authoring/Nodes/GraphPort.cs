// <copyright file="GraphPort.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System;
    using UnityEditor.Experimental.GraphView;
    using UnityEngine.UIElements;

    public class GraphPort : Port
    {
        private bool hidden;

        protected GraphPort(Orientation portOrientation, Direction portDirection, Capacity portCapacity, Type type)
            : base(portOrientation, portDirection, portCapacity, type)
        {
        }

        public string ID { get; set; }

        public static GraphPort Create<TEdge>(DefaultEdgeConnectorListener listener, Orientation orientation, Direction direction, Capacity capacity, Type type)
            where TEdge : Edge, new()
        {
            var ele = new GraphPort(orientation, direction, capacity, type)
            {
                m_EdgeConnector = new EdgeConnector<TEdge>(listener),
            };

            ele.AddManipulator(ele.edgeConnector);
            return ele;
        }

        public void HidePort()
        {
            this.Q<VisualElement>(name: "connector").style.visibility = Visibility.Hidden;
        }
    }
}
