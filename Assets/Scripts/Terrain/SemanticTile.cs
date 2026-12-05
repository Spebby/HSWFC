using System.Collections.Generic;
using UnityEngine;


namespace WFC.Terrain {
    /// <summary>
    /// Editor-facing description of one semantic graph node: either a leaf (backed by a TerrainDef)
    /// or a meta-tile. Gives tools and UI one thing to paint with and one place to get sprite/colour from.
    /// </summary>
    public sealed class SemanticTile {
        public int NodeId { get; }
        public string Name { get; }
        public bool IsLeaf { get; }
        public bool IsRoot { get; }

        /// <summary>Leaf nodes only.</summary>
        public TerrainDef Terrain { get; }

        /// <summary>First available base sprite of the terrain, or null (meta-tiles, or sprite-less terrains).</summary>
        public Sprite Sprite { get; }

        /// <summary>Always usable: preview colour override, terrain debug colour, or a stable per-node hue.</summary>
        public Color Color { get; }

        SemanticTile(int nodeId, string name, bool isLeaf, bool isRoot, TerrainDef terrain, Sprite sprite,
                     Color color) {
            NodeId  = nodeId;
            Name    = name;
            IsLeaf  = isLeaf;
            IsRoot  = isRoot;
            Terrain = terrain;
            Sprite  = sprite;
            Color   = color;
        }

        public static List<SemanticTile> FromGraph(SemanticGraphAsset graph) {
            List<SemanticTile> tiles = new();
            if (!graph) return tiles;

            for (int id = 0; id < graph.nodes.Count; id++) {
                SemanticGraphAsset.Node node = graph.nodes[id];
                if (node == null) continue;

                bool       isLeaf  = node.children.Count == 0;
                TerrainDef terrain = isLeaf ? node.terrain : null;

                tiles.Add(new SemanticTile(
                              id, NameOf(node, terrain, id), isLeaf, id == graph.rootId,
                              terrain, FirstSprite(terrain), ColorOf(graph, id)));
            }

            return tiles;
        }

        public static bool IsValidNode(SemanticGraphAsset graph, int nodeId) =>
            graph && nodeId >= 0 && nodeId < graph.nodes.Count && graph.nodes[nodeId] != null;

        /// <summary>Single source of truth for node colours (also used by the Logic ViewMode).</summary>
        public static Color ColorOf(SemanticGraphAsset graph, int nodeId) {
            SemanticGraphAsset.Node node = IsValidNode(graph, nodeId) ? graph.nodes[nodeId] : null;

            if (node is { overridePreviewColor: true }) {
                Color color = node.previewColor;
                color.a = 1f;
                return color;
            }

            if (graph && nodeId == graph.rootId) return new Color(0.36f, 0.39f, 0.43f);
            if (node != null && node.children.Count == 0 && node.terrain) return node.terrain.debugColor;

            return Color.HSVToRGB(Mathf.Repeat(nodeId * 0.618034f, 1f), 0.68f, 0.84f);
        }

        static string NameOf(SemanticGraphAsset.Node node, TerrainDef terrain, int id) {
            if (!string.IsNullOrEmpty(node.name)) return node.name;
            if (terrain) return terrain.name.Replace("Terrain_", "");
            return $"Node {id}";
        }

        static Sprite FirstSprite(TerrainDef terrain) {
            if (!terrain || terrain.baseVariants == null) return null;

            foreach (Sprite sprite in terrain.baseVariants) {
                if (sprite != null) return sprite;
            }

            return null;
        }
    }
}