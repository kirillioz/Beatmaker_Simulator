using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public static class AudioFileLoader
{
    public static string GetFileUri(string path)
    {
        return new Uri(Path.GetFullPath(path)).AbsoluteUri;
    }

    public static IEnumerator LoadAudioClip(string path, Action<AudioClip> onSuccess, Action onFinished = null)
    {
        using UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip(GetFileUri(path), AudioType.UNKNOWN);
        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            AudioClip clip = DownloadHandlerAudioClip.GetContent(req);
            onSuccess?.Invoke(clip);
        }
        else
        {
            Debug.LogError($"[AudioFileLoader] Ошибка загрузки сэмпла: {path} | {req.error}");
        }
        onFinished?.Invoke();
    }
}
