using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.Memory;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.Interop;
using KamiToolKit.Core.Primitives;
using KamiToolKit.Internal.Classes;

namespace KamiToolKit.Core.Extensions;

/// <summary>
/// Extension methods for AtkUldManager's.
/// </summary>
public static unsafe class AtkUldManagerExtensions {
    extension(ref AtkUldManager manager) {

        /// <summary>
        /// Adds node and all children nodes to this UldManager's Object List
        /// </summary>
        [OverloadResolutionPriority(1)]
        public void AddNodeToObjectList(NodeBase node) {
            if (!manager.ResourceFlags.HasFlag(AtkUldManagerResourceFlag.Initialized)) return;

            manager.AddNodeToObjectList(node.ResNode);

            foreach (var child in NodeBase.GetLocalChildren(node)) {
                manager.AddNodeToObjectList(child.ResNode);
            }

            manager.UpdateDrawNodeList();
        }

        /// <summary>
        /// Adds just this node to the UldManagers Object List.
        /// </summary>
        [OverloadResolutionPriority(0)]
        public void AddNodeToObjectList(AtkResNode* newNode) {
            if (!manager.ResourceFlags.HasFlag(AtkUldManagerResourceFlag.Initialized)) return;
            if (newNode is null) return;

            // If the node is already in the object list, skip.
            if (manager.IsNodeInObjectList(newNode)) return;

            var oldSize = manager.Objects->NodeCount;
            var newSize = oldSize + 1;

            var newBuffer = (AtkResNode**)IMemorySpace.GetUISpace()->Realloc<nint>(manager.Objects->NodeList, newSize);
            newBuffer[newSize - 1] = newNode;

            manager.Objects->NodeList = newBuffer;
            manager.Objects->NodeCount = newSize;
        }

        /// <summary>
        /// Removes node and all children nodes from this UldManager's Object List
        /// </summary>
        public void RemoveNodeFromObjectList(NodeBase node) {
            if (!manager.ResourceFlags.HasFlag(AtkUldManagerResourceFlag.Initialized)) return;

            var nodesToRemove = new HashSet<nint>();
            if (node.ResNode is not null) {
                nodesToRemove.Add((nint)node.ResNode);
            }

            foreach (var child in NodeBase.GetLocalChildren(node)) {
                if (child.ResNode is not null) {
                    nodesToRemove.Add((nint)child.ResNode);
                }
            }

            manager.RemoveNodesFromObjectList(nodesToRemove);
        }

        /// <summary>
        /// Removes a group of nodes from this UldManager's object list and optionally refreshes the draw list once.
        /// </summary>
        public void RemoveNodesFromObjectList(HashSet<nint> nodesToRemove, bool updateDrawNodeList = true) {
            if (!manager.ResourceFlags.HasFlag(AtkUldManagerResourceFlag.Initialized)) return;

            var objects = manager.Objects;
            var oldSize = objects->NodeCount;
            var newSize = 0;

            for (var readIndex = 0; readIndex < oldSize; readIndex++) {
                var node = objects->NodeList[readIndex];
                if (nodesToRemove.Contains((nint)node)) continue;

                objects->NodeList[newSize] = node;
                newSize++;
            }

            if (newSize == oldSize) return;

            objects->NodeCount = newSize;

            if (!updateDrawNodeList) return;
            manager.UpdateDrawNodeList();
        }

        /// <summary>
        /// Removes just this node from the UldManagers Object List.
        /// </summary>
        public void RemoveNodeFromObjectList(AtkResNode* node) {
            if (!manager.ResourceFlags.HasFlag(AtkUldManagerResourceFlag.Initialized)) return;
            if (node is null) return;

            var objects = manager.Objects;
            var oldSize = objects->NodeCount;
            var newSize = 0;

            for (var readIndex = 0; readIndex < oldSize; readIndex++) {
                var currentNode = objects->NodeList[readIndex];
                if (currentNode == node) continue;

                objects->NodeList[newSize] = currentNode;
                newSize++;
            }

            if (newSize == oldSize) return;

            objects->NodeCount = newSize;
        }

        /// <summary>
        /// Debug helper for printing a UldManagers entire object list.
        /// </summary>
        public void PrintObjectList() {
            IPluginLog.Get().Debug("Beginning NodeList");

            foreach (var index in Enumerable.Range(0, manager.Objects->NodeCount)) {
                var nodePointer = manager.Objects->NodeList[index];
                IPluginLog.Get().Debug($"[{index}]: {(nint)nodePointer:X}");
            }
        }

        /// <summary>
        /// Helper to search for a node by id, helpful for AtkLists as the GetNodeById doesn't return duplicated nodes.
        /// </summary>
        public T* SearchNodeById<T>(uint nodeId) where T : unmanaged {
            foreach (var node in manager.Nodes) {
                if (node.Value is not null) {
                    if (node.Value->NodeId == nodeId)
                        return (T*)node.Value;
                }
            }

            return null;
        }

        /// <summary>
        /// Default typed SearchNodeById helper.
        /// </summary>
        public AtkResNode* SearchNodeById(uint nodeId)
            => manager.SearchNodeById<AtkResNode>(nodeId);

        private bool IsNodeInObjectList(AtkResNode* node) {
            foreach (var objectNode in manager.ObjectNodeSpan) {
                if (objectNode.Value == node) return true;
            }

            return false;
        }

        private Span<Pointer<AtkResNode>> ObjectNodeSpan
            => new(manager.Objects->NodeList, manager.Objects->NodeCount);
    }
}
