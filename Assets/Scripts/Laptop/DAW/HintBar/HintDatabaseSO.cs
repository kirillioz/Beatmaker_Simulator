using UnityEngine;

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

    public string GetHint(HintID targetID)
    {
        foreach (var entry in _hints)
        {
            if (entry.id == targetID)
            {
                return entry.description;
            }
        }

        return string.Empty;
    }
}
