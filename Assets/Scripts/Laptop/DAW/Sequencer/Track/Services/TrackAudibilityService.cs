using System.Collections.Generic;

public static class TrackAudibilityService
{
    public static void UpdateAudibility(IReadOnlyList<TrackRow> tracks)
    {
        if (tracks == null) return;

        // 1. Проверяем, активен ли Solo хотя бы на одной дорожке
        bool hasAnySolo = false;
        for (int i = 0; i < tracks.Count; i++)
        {
            var track = tracks[i];
            if (track != null && track.IsSolo)
            {
                hasAnySolo = true;
                break;
            }
        }

        // 2. Рассчитываем слышимость
        for (int i = 0; i < tracks.Count; i++)
        {
            var track = tracks[i];
            if (track == null) continue;

            bool isAudible = hasAnySolo
                ? track.IsSolo
                : !track.IsMuted;

            track.SetAudibleState(isAudible);
        }
    }
}