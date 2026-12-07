using System;
using UnityEngine;

public class TrackSampleLoader : MonoBehaviour
{
    private Coroutine _loadAudioCoroutine;

    public void LoadSample(BrowserNode node, TrackAudioPlayer audioPlayer, TrackControlsUI controlsUI, Action<AudioClip> onLoaded = null)
    {
        if (node == null || audioPlayer == null) return;

        if (_loadAudioCoroutine != null)
        {
            StopCoroutine(_loadAudioCoroutine);
        }

        if (controlsUI != null)
        {
            controlsUI.SetSampleName(node.Name);
        }

        _loadAudioCoroutine = StartCoroutine(AudioFileLoader.LoadAudioClip(node.FullPath, clip =>
        {
            if (clip != null)
            {
                audioPlayer.SetClip(clip, node.Name, isOwnedInstance: true);
                onLoaded?.Invoke(clip);
            }
        }));
    }
}