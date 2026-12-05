using System.Collections.Generic;
using UnityEngine;

namespace WFC.Terrain {
    /// <summary>
    /// Designer-painted starting constraints: cell -> semantic node. A leaf pins the cell to that terrain;
    /// a meta-tile restricts it to that node's subtree. Painting the graph's root clears the constraint.
    /// </summary>
    public sealed class PaintedTerrain {
        TerrainGrid _grid;
        SemanticGraphAsset _graph;
        readonly Dictionary<Vector2Int, int> _paintedNodes = new();

        internal PaintedTerrain() { }

        // Called by the generator each time it (re)builds the grid.
        internal void Bind(TerrainGrid grid, SemanticGraphAsset graph) {
            this._grid  = grid;
            this._graph = graph;
        }

        public bool PaintNode(int x, int y, int nodeId) {
            // TODO: need to do some constraint checking here to make sure an invalid configuration is not painted

            if (_grid == null || !_grid.Contains(x, y)) return false;
            if (!SemanticTile.IsValidNode(_graph, nodeId)) return false;

            var cell = new Vector2Int(x, y);
            if (nodeId == _graph.rootId) _paintedNodes.Remove(cell); // root == unconstrained
            else _paintedNodes[cell] = nodeId;

            return true;
        }

        public void EraseTile(int x, int y) {
            _paintedNodes.Remove(new Vector2Int(x, y));
        }

        public void ClearPainting() {
            _paintedNodes.Clear();
        }

        public int Count => _paintedNodes.Count;

        public IEnumerable<KeyValuePair<Vector2Int, int>> Nodes => _paintedNodes;
    }
}