using System.Collections.Generic;


namespace WFC.Core {
    public struct SemanticEdge {
        public readonly int ChildID;
        public readonly float Weight;

        public SemanticEdge(int childId, float weight) {
            ChildID = childId;
            Weight  = weight;
        }
    }

    public class SemanticNode {
        public readonly int ID;
        public readonly int TerrainId;

        /// <summary>
        /// Where on the regional noise (0..1) this node prefers to appear, or NaN for no preference. A path uses the
        /// centre of the deepest node on it that has one.
        /// </summary>
        public float BiomeCenter = float.NaN;

        public readonly List<SemanticEdge> Children = new();

        public SemanticNode(int id, int terrainId = -1) {
            ID        = id;
            TerrainId = terrainId;
        }
    }
}