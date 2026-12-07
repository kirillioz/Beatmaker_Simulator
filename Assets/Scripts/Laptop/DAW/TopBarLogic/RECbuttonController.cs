using UnityEngine;
using UnityEngine.UI;

public class RECbuttonController : MonoBehaviour
{
    [SerializeField] private Image _recButtonImage;
    [SerializeField] private Color _activeColor = Color.red;
    [SerializeField] private Color _inactiveColor = Color.grey;
    
    private bool _isRecording = false;

    private void Start()
    {
        _recButtonImage.color = _inactiveColor;
    }

    public void ToggleREC()
    {
        _isRecording = !_isRecording;
        _recButtonImage.color = _isRecording ? _activeColor : _inactiveColor;
    }
}
