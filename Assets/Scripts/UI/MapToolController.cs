using System;
using System.Collections.Generic;


namespace WFC.UI {
    public sealed class MapToolController {
        readonly Dictionary<MapToolId, IMapTool> _tools = new();

        public IMapTool Active { get; private set; }

        public event Action<MapToolId> ActiveToolChanged;

        public void Register(IMapTool tool) => _tools[tool.Id] = tool;

        public void Select(MapToolId id) {
            if (!_tools.TryGetValue(id, out IMapTool next) || next == Active) return;

            Active?.Deactivate();
            Active = next;
            Active.Activate();

            ActiveToolChanged?.Invoke(id);
        }

        public void Dispatch(in PointerSample pointer) => Active?.OnPointer(pointer);

        public void Cancel() => Active?.Cancel();
    }
}