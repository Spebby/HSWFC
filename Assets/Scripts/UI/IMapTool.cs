namespace WFC.UI {
    public enum MapToolId {
        Paint,
        Rectangle,
        Lasso
    }

    public interface IMapTool {
        MapToolId Id { get; }

        /// <summary>Whether the ViewMode should show the single-cell hover highlight.</summary>
        bool ShowsHover { get; }

        void Activate();
        void Deactivate();
        void OnPointer(in PointerSample pointer);

        /// <summary>Escape / abort whatever the tool is in the middle of.</summary>
        void Cancel();
    }
}