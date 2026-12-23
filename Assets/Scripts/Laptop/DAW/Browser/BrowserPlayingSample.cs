using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class BrowserPlayingSample : MonoBehaviour
{
    [SerializeField] private AudioSource _audio;
    private Coroutine _loadCoroutine;
    private AudioClip _clip;
    public event Action<AudioClip> onClipLoaded;

    public void PlaySampleOnClick(string filePath)
    {
        if (_audio == null || string.IsNullOrEmpty(filePath)) return;
        if (_audio != null)
        {
            _audio.Stop();
        }

        if (_loadCoroutine != null)
        {
            StopCoroutine(_loadCoroutine);
            _loadCoroutine = null;
        }
        ReleaseClip();

        _loadCoroutine = StartCoroutine(LoadAudioRoutine(filePath));
    }

    private IEnumerator LoadAudioRoutine(string filePath)
    {
        string uri = AudioFileLoader.GetFileUri(filePath);
        using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.UNKNOWN))
        {
            yield return request.SendWebRequest();
            _loadCoroutine = null;

            if (request.result == UnityWebRequest.Result.Success)
            {
                _clip = DownloadHandlerAudioClip.GetContent(request);
                if (_audio == null)
                {
                    ReleaseClip();
                    yield break;
                }
                _audio.clip = _clip;
                _audio.Play();
                onClipLoaded?.Invoke(_clip);
            }
            else
            {
                Debug.Log($"[CSL ERROR] Ошибка чтения аудио: {request.error}");
            }
        }
    }

    private void OnDisable()
    {
        if (_loadCoroutine != null) StopCoroutine(_loadCoroutine);
        _loadCoroutine = null;
        ReleaseClip();
    }

    private void ReleaseClip()
    {
        if (_audio != null)
        {
            _audio.Stop();
            _audio.clip = null;
        }
        if (_clip != null) Destroy(_clip);
        _clip = null;
    }
}
