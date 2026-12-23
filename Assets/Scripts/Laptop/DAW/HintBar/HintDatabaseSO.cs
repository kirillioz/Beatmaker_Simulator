using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "HintDatabase", menuName = "DAW/Hint Database")]
public class HintDatabaseSO : ScriptableObject
{
    [System.Serializable]
    public struct HintEntry
    {
        public HintID id;
        [TextArea(2, 4)] public string description;
    }

    [SerializeField] private HintEntry[] _hints;
    private Dictionary<HintID, string> _lookup;

    public string GetHint(HintID targetID)
    {
        if (_lookup == null)
        {
            _lookup = new Dictionary<HintID, string>(_hints?.Length ?? 0);
            if (_hints != null)
                foreach (var entry in _hints)
                    _lookup[entry.id] = entry.description;
        }

        return _lookup.TryGetValue(targetID, out string text) ? text : string.Empty;
    }

    private void OnValidate() => _lookup = null;
}
