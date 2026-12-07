using UnityEngine;
using TMPro;

public class AudioDSPDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _displayText;

    private void Start()
    {
        float frequency = AudioSettings.outputSampleRate / 1000f;
        AudioConfiguration config = AudioSettings.GetConfiguration();
        int bufferSize = config.dspBufferSize;

        string speedStatus = bufferSize <= 256f ? "[FAST]" : "[SLOW]";
        string audioQuality = frequency >= 44.1f ? "[HQ]" : "[LO-FI]";

        _displayText.text = $"DSP {frequency:F1} kHz {audioQuality}\nBUF: {bufferSize} smp {speedStatus}";
    }

}
