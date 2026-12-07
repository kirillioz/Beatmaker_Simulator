using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public static class AudioFileLoader
{
    public static IEnumerator LoadAudioClip(string path, Action<AudioClip> onSuccess)
    {
        using UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip("file://" + path, AudioType.UNKNOWN);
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
    }
}