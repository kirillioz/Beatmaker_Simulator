using System.Collections.Generic;
using UnityEngine;

public static class TrackCloningService
{
    public static bool Delete(
        TrackRow track,
        List<TrackRow> tracksList,
        TrackFactory factory,
        PatternManager patternManager)
    {
        if (track == null || tracksList == null || patternManager == null)
            return false;

        int deletedIndex = tracksList.IndexOf(track);
        if (deletedIndex < 0) return false;

        // Сначала удаляем данные во всех паттернах.
        // Если структура данных не согласована, визуальную дорожку не трогаем.
        if (!patternManager.DeleteTrackAt(deletedIndex))
        {
            Debug.LogError(
                $"Не удалось удалить дорожку с индексом {deletedIndex}: " +
                "структура паттернов не согласована."
            );
            return false;
        }

        tracksList.RemoveAt(deletedIndex);

        if (factory != null)
        {
            factory.RecycleTrack(track);
        }
        else
        {
            Object.Destroy(track.gameObject);
        }

        return true;
    }

    public static TrackRow Clone(
        TrackRow sourceTrack,
        List<TrackRow> tracksList,
        TrackFactory factory,
        PatternManager patternManager)
    {
        if (sourceTrack == null ||
            tracksList == null ||
            factory == null ||
            patternManager == null)
        {
            return null;
        }

        // Считываем статус до создания клона.
        RootNoteDetectionState sourceRootNoteStatus = sourceTrack.RootNoteStatus;

        // Защита на уровне логики: UI-блокировку можно обойти другим вызовом.
        if (sourceRootNoteStatus == RootNoteDetectionState.Detecting)
        {
            Debug.LogWarning(
                "Нельзя клонировать дорожку во время определения Root Note.",
                sourceTrack
            );
            return null;
        }

        int sourceIndex = tracksList.IndexOf(sourceTrack);
        if (sourceIndex < 0)
            return null;

        int targetIndex = sourceIndex + 1;

        TrackRow clonedTrack = factory.CreateTrack(
            sourceTrack.transform.GetSiblingIndex() + 1
        );

        if (clonedTrack == null)
            return null;

        // Сначала убеждаемся, что место можно вставить во все паттерны.
        if (!patternManager.InsertTrackAt(targetIndex))
        {
            factory.RecycleTrack(clonedTrack);
            Debug.LogError(
                $"Не удалось клонировать дорожку в индекс {targetIndex}: " +
                "структура паттернов не согласована."
            );
            return null;
        }

        tracksList.Insert(targetIndex, clonedTrack);

        if (sourceTrack.CurrentClip != null)
        {
            clonedTrack.SetupFromExistingClip(
                sourceTrack.CurrentClip,
                $"{sourceTrack.CurrentSampleName} (Clone)"
            );
        }

        // Копируем пользовательские настройки, включая текущую и найденную ноты.
        clonedTrack.ApplySettings(sourceTrack.Settings);

        // Переносим завершённый статус анализа без повторного анализа клипа.
        clonedTrack.RestoreRootNoteDetectionResult(sourceRootNoteStatus);

        return clonedTrack;
    }
}
