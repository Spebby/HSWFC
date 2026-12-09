using System;
using System.Collections.Generic;
using UnityEngine;
using WFC.Terrain;


namespace WFC.UI {
    /// <summary>polygon points + enclosed cells. Rendering lives in MapEditorView.</summary>
    public sealed class PolygonSelection {
        const float MIN_POINT_SPACING = 0.15f;

        readonly List<Vector2> _points = new();
        readonly HashSet<Vector2Int> _selectedCells = new();

        public IReadOnlyList<Vector2> Points => _points;
        public IReadOnlyCollection<Vector2Int> SelectedCells => _selectedCells;
        public bool IsSelecting { get; private set; }
        public bool HasSelection => _selectedCells.Count > 0;

        public event Action PointsChanged;
        public event Action SelectionChanged;

        public void Begin(Vector2 point) {
            Clear();
            IsSelecting = true;
            AddPoint(point);
        }

        public void SetPolygon(IReadOnlyList<Vector2> polygon) {
            Clear();
            IsSelecting = true;

            _points.AddRange(polygon);
            PointsChanged?.Invoke();
        }


        public void AddPoint(Vector2 point) {
            if (!IsSelecting) return;

            if (_points.Count > 0 &&
                Vector2.Distance(_points[_points.Count - 1], point) < MIN_POINT_SPACING)
                return;

            _points.Add(point);
            PointsChanged?.Invoke();
        }

        public void End(TerrainGrid grid) {
            if (!IsSelecting) return;

            IsSelecting = false;

            if (_points.Count < 3 || grid == null) {
                Clear();
                return;
            }

            CalculateSelectedCells(grid);

            PointsChanged?.Invoke(); // outline closes now
            SelectionChanged?.Invoke();
        }

        public void Clear() {
            bool hadContent = _points.Count > 0 || _selectedCells.Count > 0;

            IsSelecting = false;
            _points.Clear();
            _selectedCells.Clear();

            if (!hadContent) return;

            PointsChanged?.Invoke();
            SelectionChanged?.Invoke();
        }

        void CalculateSelectedCells(TerrainGrid grid) {
            _selectedCells.Clear();

            // Only test cells inside the polygon's bounding box.
            Vector2 min = _points[0], max = _points[0];
            foreach (Vector2 p in _points) {
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }

            int x0 = Mathf.Max(0, Mathf.FloorToInt(min.x));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(min.y));
            int x1 = Mathf.Min(grid.Width - 1, Mathf.CeilToInt(max.x));
            int y1 = Mathf.Min(grid.Height - 1, Mathf.CeilToInt(max.y));

            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) {
                    if (IsInsidePolygon(new Vector2(x, y)))
                        _selectedCells.Add(new Vector2Int(x, y));
                }
        }

        // Ray casting point-in-polygon.
        bool IsInsidePolygon(Vector2 point) {
            bool inside = false;

            for (int i = 0, j = _points.Count - 1; i < _points.Count; j = i++) {
                Vector2 a = _points[i];
                Vector2 b = _points[j];

                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x) {
                    inside = !inside;
                }
            }

            return inside;
        }
    }
}