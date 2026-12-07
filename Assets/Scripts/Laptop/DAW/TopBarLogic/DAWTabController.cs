using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DAWTabController : MonoBehaviour
{
    public enum DAWTabType
    {
        Sequencer,
        Sampler,
        Mixer
    }

    [System.Serializable]
    public class tabData
    {
        public DAWTabType tabType;
        public Image buttonImage;
        public GameObject tabContent;
        public Sprite activeSprite;
        public Sprite unactiveSprite;
    }

    [SerializeField] private tabData[] _tabs;

    [Header("Транспорт (PAT / SONG)")]
    [SerializeField] private DAWTransportModeToggle _transportMode;

    private void Start()
    {
        SwitchTab(DAWTabType.Sequencer);
    }

    // когда одна строчка в методе, можно так записать
    public void SelectSequencer() => SwitchTab(DAWTabType.Sequencer);
    public void SelectSampler() => SwitchTab(DAWTabType.Sampler);
    public void SelectMixer() => SwitchTab(DAWTabType.Mixer);

    public void SwitchTab(DAWTabType targetType)
    {
        for (int i = 0; i < _tabs.Length; i++)
        {
            bool isActive = _tabs[i].tabType == targetType;
            if (_tabs[i].tabContent != null) _tabs[i].tabContent.SetActive(isActive);
            if (_tabs[i].buttonImage != null) _tabs[i].buttonImage.sprite = isActive ? _tabs[i].activeSprite : _tabs[i].unactiveSprite;
        }

        if (_transportMode != null)
        {
            _transportMode.UpdateScreens(targetType == DAWTabType.Sequencer);
        }
    }
}
