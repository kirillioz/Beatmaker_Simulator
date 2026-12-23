using System;
using UnityEngine;

public class TrackSampleLoader : MonoBehaviour
{
    private Coroutine _loadAudioCoroutine;

    public void LoadSample(
        BrowserNode node,
        TrackAudioPlayer audioPlayer,
        TrackControlsUI controlsUI,
        Action<AudioClip> onLoaded = null)
    {
        if (node == null || audioPlayer == null)
            return;

        CancelLoading();

        _loadAudioCoroutine = StartCoroutine(
            AudioFileLoader.LoadAudioClip(node.FullPath, clip =>
            {
                if (clip == null)
                    return;

                audioPlayer.SetClip(clip, node.Name, isOwnedInstance: true);
                if (controlsUI != null)
                    controlsUI.SetSampleName(node.Name);
                onLoaded?.Invoke(clip);
            }, () => _loadAudioCoroutine = null)
        );
    }

    /// <summary>
    /// Останавливает незавершённую загрузку текущего сэмпла.
    /// </summary>
    public void CancelLoading()
    {
        if (_loadAudioCoroutine == null)
            return;

        StopCoroutine(_loadAudioCoroutine);
        _loadAudioCoroutine = null;
    }

    private void OnDisable()
    {
        CancelLoading();
    }
}
