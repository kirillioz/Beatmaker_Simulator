using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks runtime AudioClip references shared by multiple TrackAudioPlayer instances.
/// A clip marked as owned is destroyed only after its last registered user releases it.
/// All calls must be made from Unity's main thread.
/// </summary>
public static class AudioClipReferenceRegistry
{
    private sealed class Entry
    {
        public AudioClip Clip;
        public int ReferenceCount;
        public bool DestroyWhenUnused;
    }

    private static readonly Dictionary<int, Entry> Entries = new Dictionary<int, Entry>();

    public static void Acquire(AudioClip clip, bool destroyWhenUnused)
    {
        if (clip == null) return;

        int instanceId = clip.GetInstanceID();

        if (!Entries.TryGetValue(instanceId, out Entry entry) || entry.Clip == null)
        {
            entry = new Entry
            {
                Clip = clip,
                ReferenceCount = 0,
                DestroyWhenUnused = false
            };
            Entries[instanceId] = entry;
        }

        entry.ReferenceCount++;
        entry.DestroyWhenUnused |= destroyWhenUnused;
    }

    public static void MarkDestroyWhenUnused(AudioClip clip)
    {
        if (clip == null) return;

        int instanceId = clip.GetInstanceID();

        if (Entries.TryGetValue(instanceId, out Entry entry) && entry.Clip == clip)
        {
            entry.DestroyWhenUnused = true;
            return;
        }

        // Защита на случай, если клип оказался установлен до регистрации.
        Acquire(clip, destroyWhenUnused: true);
    }

    public static void Release(AudioClip clip)
    {
        if (clip == null) return;

        int instanceId = clip.GetInstanceID();

        if (!Entries.TryGetValue(instanceId, out Entry entry) || entry.Clip != clip)
        {
            Debug.LogWarning(
                $"[AudioClipReferenceRegistry] Попытка освободить незарегистрированный AudioClip '{clip.name}'."
            );
            return;
        }

        entry.ReferenceCount--;

        if (entry.ReferenceCount > 0)
            return;

        Entries.Remove(instanceId);

        if (entry.DestroyWhenUnused && entry.Clip != null)
            Object.Destroy(entry.Clip);
    }
}
