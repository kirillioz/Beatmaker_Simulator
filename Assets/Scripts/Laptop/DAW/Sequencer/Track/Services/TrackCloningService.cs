using System.Collections.Generic;
using UnityEngine;

public static class TrackCloningService
{
    public static void Delete(TrackRow track, List<TrackRow> tracksList, TrackFactory factory)
    {
        if (track == null || !tracksList.Contains(track)) return;

        int deletedIndex = track.TrackIndex;
        tracksList.Remove(track);

        // Вместо Destroy отдаем обратно в пул
        if (factory != null)
        {
            factory.RecycleTrack(track);
        }
        else
        {
            Object.Destroy(track.gameObject);
        }

        PatternManager.Instance?.CurrentPattern?.DeleteTrack(deletedIndex);
    }

    public static TrackRow Clone(
        TrackRow sourceTrack,
        List<TrackRow> tracksList,
        TrackFactory factory)
    {
        if (sourceTrack == null || factory == null) return null;

        int sourceIndex = tracksList.IndexOf(sourceTrack);
        int targetIndex = sourceIndex + 1;

        // Создаем из пула
        TrackRow clonedTrack = factory.CreateTrack(sourceTrack.transform.GetSiblingIndex() + 1);
        if (clonedTrack == null) return null;

        tracksList.Insert(targetIndex, clonedTrack);

        PatternManager.Instance?.CurrentPattern?.InsertTrack(targetIndex);

        if (sourceTrack.CurrentClip != null)
        {
            clonedTrack.SetupFromExistingClip(sourceTrack.CurrentClip, $"{sourceTrack.CurrentClip.name} (Clone)");
        }
        clonedTrack.ApplySettings(sourceTrack.Settings);

        return clonedTrack;
    }
}