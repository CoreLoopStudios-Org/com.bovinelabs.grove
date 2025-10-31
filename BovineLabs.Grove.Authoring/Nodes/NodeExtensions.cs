// <copyright file="NodeExtensions.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Authoring.Nodes
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using BovineLabs.Grove.Core;
    using Unity.Entities;
    using UnityEditor.Experimental.GraphView;
    using UnityEngine.UIElements;

    public struct BlobData<THeader, TValue>
        where THeader : unmanaged, INode
        where TValue : unmanaged
    {
        public THeader Header;
        public TValue Value;
    }

    public static class NodeExtensions
    {
        public static List<GraphPort> InputPorts(this INodeElement node) => node.InputContainer.Query<GraphPort>().ToList().Where(p => !string.IsNullOrWhiteSpace(p.ID)).ToList();

        public static List<GraphPort> OutputPorts(this INodeElement node) => node.OutputContainer.Query<GraphPort>().ToList().Where(p => !string.IsNullOrWhiteSpace(p.ID)).ToList();

        public static GraphPort InstantiatePort(this INodeElement node, Direction direction, Port.Capacity capacity, Type type, string portName, string id)
        {
            var port = (GraphPort)node.InstantiatePort(Orientation.Horizontal, direction, capacity, type);
            port.portName = portName;
            port.ID = id;

            return port;
        }

        public static Port InstantiatePort(this INodeElement node, Orientation orientation, Direction direction, Port.Capacity capacity, Type type)
        {
            return GraphPort.Create<Edge>(node.GraphView.Listener, orientation, direction, capacity, type);
        }

        public static GraphPort AddInputPort(this INodeElement node, string portName, string portId, Port.Capacity capacity, Type type, int index = -1)
        {
            var port = node.InstantiatePort(Direction.Input, capacity, type, portName, portId);
            if (index < 0)
            {
                node.InputContainer.Add(port);
            }
            else
            {
                node.InputContainer.Insert(index, port);
            }

            node.OnInputPortAdded();
            return port;
        }

        public static GraphPort AddInputDataPort<T>(this INodeElement node, string portName, string portId, bool multi = false, int index = -1)
            where T : unmanaged
        {
            return node.AddInputPort(portName, portId, multi ? Port.Capacity.Multi : Port.Capacity.Single, typeof(T), index);
        }

        public static GraphPort AddInputExecutionPort(this INodeElement node, string portName, string portId, int index = -1)
        {
            return node.AddInputPort(portName, portId, Port.Capacity.Multi, typeof(ExecutionPort), index);
        }

        public static GraphPort AddInputHiddenPort(this INodeElement node, int index = -1)
        {
            return node.AddInputTextPort(string.Empty, index);
        }

        public static GraphPort AddInputTextPort(this INodeElement node, string text, int index = -1)
        {
            var port = node.AddInputPort(text, string.Empty, Port.Capacity.Single, typeof(HiddenPort), index);
            port.HidePort();
            return port;
        }

        public static GraphPort AddOutputPort(this INodeElement node, string portName, string portId, Port.Capacity capacity, Type type, int index = -1)
        {
            var port = node.InstantiatePort(Direction.Output, capacity, type, portName, portId);
            if (index < 0)
            {
                node.OutputContainer.Add(port);
            }
            else
            {
                node.OutputContainer.Insert(index, port);
            }

            node.OnOutputPortAdded();

            return port;
        }

        public static GraphPort AddOutputDataPort<T>(this INodeElement node, string portName, string portId, int index = -1)
            where T : unmanaged
        {
            return node.AddOutputPort(portName, portId, Port.Capacity.Multi, typeof(T), index);
        }

        public static GraphPort AddOutputExecutionPort(this INodeElement node, string portName, string portId, bool multi = false, int index = -1)
        {
            return node.AddOutputPort(portName, portId, multi ? Port.Capacity.Multi : Port.Capacity.Single, typeof(ExecutionPort), index);
        }

        public static GraphPort AddOutputHiddenPort(this INodeElement node, int index = -1)
        {
            return node.AddOutputTextPort(string.Empty, index);
        }

        public static GraphPort AddOutputTextPort(this INodeElement node, string text, int index = -1)
        {
            var port = node.AddOutputPort(text, string.Empty, Port.Capacity.Single, typeof(HiddenPort), index);
            port.HidePort();
            return port;
        }

        public static void SetVisibility(this INodeElement node, bool visibility)
        {
            if (node.Visible == visibility)
            {
                return;
            }

            node.Visible = visibility;

            foreach (var p in node.InputPorts())
            {
                foreach (var e in p.connections)
                {
                    e.visible = false;
                }
            }

            foreach (var p in node.OutputPorts())
            {
                foreach (var e in p.connections)
                {
                    e.visible = false;
                }
            }
        }

        public static void RemovePort(this INodeElement node, GraphPort port)
        {
            var portParent = port.parent;

            node.GraphView.DeleteElements(port.connections);
            node.GraphView.DeleteElements(new[] { port });

            if (portParent == node.InputContainer)
            {
                node.OnInputPortRemoved();
            }
            else if (portParent == node.OutputContainer)
            {
                node.OnOutputPortRemoved();
            }
        }

        public static IEnumerable<INodeElement> GetOutputConnections(this INodeElement node)
        {
            return node.OutputPorts().SelectMany(node.GetOutputConnections);
        }

        public static IEnumerable<INodeElement> GetOutputConnections(this INodeElement node, Port port)
        {
            return port
                .connections
                .Where(p => p.input.portType == port.portType) // In case user changes data type but has an existing link
                .Where(p => p.input.node != null)
                .Select(c => (INodeElement)c.input.node);
        }

        public static void AllocateExecutions(this INodeElement node, ref BlobBuilder builder, ref BlobArray<BlobPtr<ExecutionHeader>> executions, GraphBuildState state, string startsWith)
        {
            var action = node.OutputPorts().Where(p => p.ID.StartsWith(startsWith)).Select(p => NodeUtil.GetOutputExecutionNodes(p).ToArray()).ToArray();
            NodeUtil.AllocateExecutions(ref builder, ref executions, state, action);
        }

        public static void ClearPorts(this INodeElement node)
        {
            node.GraphView.DeleteElements(node.InputPorts());
            node.GraphView.DeleteElements(node.OutputPorts());
        }
    }
}
