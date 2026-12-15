using System.Text.Json;
using PostIt.Wpf.Models;

namespace PostIt.Wpf.Services;

internal static class StudyPlanExpansion
{
    public const int Version = 3;
    private const int ProtectedTopicCount = 6;
    private const int LastProtectedDay = 3;

    public static bool TryApply(StudyPlan plan, out string? conflict)
    {
        conflict = null;
        if (plan.CurriculumVersion >= Version)
        {
            return false;
        }

        var allRecords = plan.Topics.Concat(plan.ArchivedTopics).ToList();
        if (plan.TotalDays is < LastProtectedDay or > DefaultStudyPlan.DayCount ||
            plan.Topics.Any(topic => topic.DayNumber < 1 || topic.DayNumber > plan.TotalDays) ||
            allRecords.Any(topic => topic.Id == Guid.Empty || string.IsNullOrWhiteSpace(topic.Title)) ||
            allRecords.Select(topic => topic.Id).Distinct().Count() != allRecords.Count)
        {
            conflict = "The curriculum update needs a valid schedule and a unique ID for every saved card.";
            return false;
        }

        var byTitle = plan.Topics.ToLookup(topic => topic.Title, StringComparer.OrdinalIgnoreCase);
        var occupiedIds = allRecords.Select(topic => topic.Id).ToHashSet();
        var matches = new List<(StudyTopic Card, string? SeedHint)>();
        for (var index = 0; index < SeniorCurriculum.Lessons.Count; index++)
        {
            var lesson = SeniorCurriculum.Lessons[index];
            var candidates = byTitle[lesson.Topic].ToList();
            if (index < ProtectedTopicCount)
            {
                if (candidates is not [var protectedCard] || protectedCard.Title != lesson.Topic ||
                    protectedCard.DayNumber != lesson.Day || protectedCard.EstimatedMinutes != lesson.EstimatedMinutes)
                {
                    conflict = $"The Days 1–3 schedule differs from the protected curriculum. “{lesson.Topic}” must already be on Day {lesson.Day} for the update to proceed.";
                    return false;
                }

                matches.Add((protectedCard, null));
                continue;
            }

            var stableId = SeniorCurriculum.StableId(index);
            if (candidates is [var match] && match.Title == lesson.Topic &&
                (match.Id == stableId || (LegacyStudyCatalog.TryIdentify(match, out _, out var titleMatches) && titleMatches)))
            {
                LegacyStudyCatalog.TryIdentify(match, out var seedHint, out _);
                matches.Add((match, match.Id == stableId ? lesson.StudyHint : seedHint));
            }
            else if (candidates.Count == 0 && !occupiedIds.Contains(stableId))
            {
                matches.Add((SeniorCurriculum.CreateTopic(index), lesson.StudyHint));
            }
            else
            {
                conflict = $"A saved card could not be matched safely to “{lesson.Topic}”.";
                return false;
            }
        }

        var curriculum = matches.Select(match => match.Card).ToList();
        var reused = curriculum.Select(topic => topic.Id).ToHashSet();
        var remaining = plan.Topics.Where(topic => !reused.Contains(topic.Id)).ToList();
        var archived = remaining.Where(topic => LegacyStudyCatalog.TryIdentify(topic, out _, out _)).ToList();
        if (curriculum.Skip(ProtectedTopicCount).Any(topic => topic.DayNumber <= LastProtectedDay) ||
            archived.Any(topic => topic.DayNumber <= LastProtectedDay))
        {
            conflict = "Applying the new curriculum would change an additional predefined card on Days 1–3.";
            return false;
        }

        if (archived.Any(topic => byTitle[topic.Title].Skip(1).Any()))
        {
            conflict = "Two saved cards share the name of an obsolete topic. PostIt cannot safely tell which card to archive.";
            return false;
        }

        var archivedIds = archived.Select(topic => topic.Id).ToHashSet();
        if (HasSessionConflict(plan, archivedIds))
        {
            conflict = "The saved selection or active study session needs its existing curriculum.";
            return false;
        }

        for (var index = ProtectedTopicCount; index < matches.Count; index++)
        {
            var (card, seedHint) = matches[index];
            var lesson = SeniorCurriculum.Lessons[index];
            card.DayNumber = lesson.Day;
            card.EstimatedMinutes = lesson.EstimatedMinutes;
            if (card.Notes == seedHint)
            {
                card.Notes = lesson.StudyHint;
            }
        }

        plan.ArchivedTopics.AddRange(archived);
        plan.CurriculumTopicIds = curriculum.Select(topic => topic.Id).ToList();
        plan.Topics = curriculum.Concat(remaining.Where(topic => !archivedIds.Contains(topic.Id))).ToList();
        plan.TotalDays = DefaultStudyPlan.DayCount;
        plan.CurriculumVersion = Version;
        return true;
    }

    private static bool HasSessionConflict(StudyPlan plan, HashSet<Guid> archivedIds)
    {
        if (plan.ExtraData is not { } extra)
        {
            return false;
        }

        return (extra.TryGetValue("activeStudySession", out var session) && session.ValueKind != JsonValueKind.Null) ||
            (extra.TryGetValue("selectedTopicId", out var selection) && selection.ValueKind == JsonValueKind.String &&
                selection.TryGetGuid(out var selectedId) && archivedIds.Contains(selectedId));
    }
}
