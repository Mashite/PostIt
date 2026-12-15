using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PostIt.Wpf.Models;
using PostIt.Wpf.Services;
using PostIt.Wpf.ViewModels;

internal static class Program
{
    private const string ExpectedCurriculumHash = "03042AB743F2EB8F0237ADF0C3E20954EB9FD4DAFEE163C0B7D7B1409138F307";

    [STAThread]
    private static void Main(string[] args)
    {
        var scratch = Directory.CreateTempSubdirectory("PostIt.Tests-");
        try
        {
            if (args is [var source])
            {
                VerifySnapshot(source, Path.Combine(scratch.FullName, "snapshot.json"));
                return;
            }

            TestFresh(Path.Combine(scratch.FullName, "fresh.json"));
            TestMigration(Path.Combine(scratch.FullName, "compatible.json"));
            TestConflicts(scratch.FullName);
            ReviewTests.Run(scratch.FullName);
            Console.WriteLine("All study plan and Quick Review checks passed.");
        }
        finally
        {
            scratch.Delete(recursive: true);
        }
    }

    private static void TestFresh(string path)
    {
        var plan = new JsonStudyPlanStore(path).Load();
        var fresh = DefaultStudyPlan.Create();
        var canonical = string.Join('\n', plan.Topics.Select(card => FormattableString.Invariant(
            $"{card.DayNumber}|{card.Title}|{card.EstimatedMinutes}|{card.Notes}")));
        Check(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical))) == ExpectedCurriculumHash,
            "Every title, estimate, hint, and day matches the supplied curriculum in order");
        Check(plan.TotalDays == 40 && plan.Topics.Count == 117 && plan.CurriculumTopicIds!.Count == 117 &&
            plan.Topics.GroupBy(card => card.DayNumber).Count() == 40 && plan.Topics.All(card => card.Status == TopicStatus.NotStarted),
            "Fresh installations have 117 predefined topics across 40 days");
        Check(plan.Topics.Select(card => card.Id).SequenceEqual(fresh.Topics.Select(card => card.Id)) &&
            plan.Topics.Select(card => card.Id).Distinct().Count() == 117 && plan.Topics.Select(card => card.Title).Distinct().Count() == 117,
            "New predefined IDs are repeatable and the curriculum has no duplicates");
        var before = File.ReadAllBytes(path);
        var vm = new MainViewModel(new JsonStudyPlanStore(path));
        Check(vm.Days[^1].Topics[^1].Title == "Full senior software engineer mock interview and final recap",
            "Day 40 ends with the final senior mock interview in the board");
        Check(vm.TotalCount == 117 && vm.RemainingCount == 117 && vm.EstimatedMinutes == 6270 &&
            vm.RemainingMinutes == 6270 && vm.ActualMinutes == 0 && vm.NextTopic?.Id == plan.Topics[0].Id,
            "Fresh dashboard calculates topic and duration totals and starts with the first curriculum topic");
        Check(File.ReadAllBytes(path).SequenceEqual(before) && FindBackups(path).Length == 0,
            "Reopening a fresh plan changes no data and creates no backup");
    }

    private static void TestMigration(string path)
    {
        var legacy = CompatibleLegacy();
        var protectedCards = legacy.Topics.Take(6).ToArray();
        protectedCards[0].Notes = "Private note for the first lesson";
        protectedCards[0].ExtraData = History();
        var reused = new StudyTopic
        {
            Title = "Generics, covariance, and contravariance", DayNumber = 9, EstimatedMinutes = 60,
            Notes = "Private generics detail", ColorIndex = 6, Status = TopicStatus.InProgress, ExtraData = History()
        };
        var retired = new StudyTopic
        {
            Title = "LOH, pinning, and GC pauses", DayNumber = 7, EstimatedMinutes = 45,
            Notes = "An earlier diagnostic investigation", ColorIndex = 4, Status = TopicStatus.Completed, ExtraData = History()
        };
        // A version 2 topic that is no longer in the curriculum. Its saved ID, not its edited title, identifies it.
        var retiredV2 = new StudyTopic
        {
            Id = VersionTwoId("ai-system-design"),
            Title = "My AI architecture review", DayNumber = 37, EstimatedMinutes = 90, Notes = "Private review",
            Status = TopicStatus.Completed, ExtraData = History()
        };
        var broker = new StudyTopic
        {
            Id = VersionTwoId("message-brokers"), Title = "RabbitMQ and Azure Service Bus", DayNumber = 21,
            EstimatedMinutes = 75, Notes = "Compare retries in our service"
        };
        var personal = new StudyTopic { Title = "My own Post-it", DayNumber = 3, Notes = "Private", ColorIndex = 5 };
        legacy.Topics.AddRange([reused, retired, retiredV2, broker, personal]);
        legacy.ExtraData = new Dictionary<string, JsonElement>
        {
            ["settings"] = JsonSerializer.SerializeToElement(new { Theme = "personal" }),
            ["selectedTopicId"] = JsonSerializer.SerializeToElement(reused.Id),
            ["currentStudyDay"] = JsonSerializer.SerializeToElement(3)
        };

        new JsonStudyPlanStore(path).Save(legacy);
        var before = File.ReadAllBytes(path);
        File.WriteAllText($"{path}.abandoned.tmp", "{ incomplete");
        new JsonStudyPlanStore(path).Load();
        Check(File.ReadAllBytes(path).SequenceEqual(before), "Normal startup leaves a compatible legacy plan intact");
        Parallel.For(0, 3, _ => new JsonStudyPlanStore(path, applyCurriculumUpdate: true).Load());
        var store = new JsonStudyPlanStore(path);
        var plan = store.Load();
        Check(FindBackups(path) is [var backup] && File.ReadAllBytes(backup).SequenceEqual(before),
            "Concurrent startup produces one byte-for-byte backup and ignores an interrupted temp file");
        var activeIds = plan.CurriculumTopicIds!;
        Check(plan.TotalDays == 40 && activeIds.Count == 117 && plan.Topics.Count == 118 && plan.ArchivedTopics.Count == 1,
            "Migration produces 117 predefined topics, preserves the separate card, and archives the obsolete version 2 record");
        Check(plan.Topics.Take(6).Select(Snapshot).SequenceEqual(protectedCards.Select(Snapshot)) &&
            Snapshot(plan.Topics.Single(card => card.Id == personal.Id)) == Snapshot(personal),
            "Protected topics and the independent Post-it retain every field and ID");
        var matched = plan.Topics.Single(card => card.Id == reused.Id);
        Check(matched.DayNumber == 4 && matched.EstimatedMinutes == reused.EstimatedMinutes &&
            matched.Notes == reused.Notes && matched.ColorIndex == reused.ColorIndex && matched.Status == reused.Status &&
            JsonSerializer.Serialize(matched.ExtraData) == JsonSerializer.Serialize(reused.ExtraData),
            "Rescheduling reuses IDs and preserves customized notes, actual time, and history");
        var revised = plan.Topics.Single(card => card.Id == retired.Id);
        Check(revised.DayNumber == 6 && revised.Notes == retired.Notes && revised.EstimatedMinutes == retired.EstimatedMinutes &&
            revised.Status == retired.Status && Snapshot(plan.ArchivedTopics[0]) == Snapshot(retiredV2),
            "Completed cards keep their records and archived cards retain every field");
        var brokerAfter = plan.Topics.Single(card => card.Id == broker.Id);
        Check(brokerAfter.DayNumber == 26 && brokerAfter.EstimatedMinutes == 45 && brokerAfter.Notes == broker.Notes,
            "A version 2 stable ID and customized notes survive a new planned day and estimate");
        Check(plan.StartDate == legacy.StartDate && JsonSerializer.Serialize(plan.ExtraData) == JsonSerializer.Serialize(legacy.ExtraData),
            "Plan date, preferences, selection, and current-day metadata survive");

        var vm = new MainViewModel(store);
        Check(vm.DayPickerSelection?.DayNumber == 3 && vm.CompletedCount == 7 && vm.InProgressCount == 1 &&
            vm.RemainingCount == 111 && vm.EstimatedMinutes == 6330 && vm.ActualMinutes == 51 &&
            vm.RemainingMinutes == 5910 && vm.ProgressPercent == 700.0 / 118 && vm.HasArchive,
            "Dashboard counts active progress and recorded minutes without counting archived topics");
        Check(vm.NextTopic?.Title == "OOP principles, abstract classes, and interfaces", "Next topic follows the curriculum and persisted completion");
        vm.DayPickerSelection = vm.Days[3];
        Check(vm.VisibleDays.Count == 1 && vm.VisibleDays[0].TopicCount == 3 &&
            vm.VisibleDays[0].Summary.Contains("165 min planned"), "Day navigation and daily totals work with three predefined topics");
        vm.ShowAllDaysCommand.Execute(null);
        vm.SearchText = personal.Title;
        Check(vm.VisibleDays is [{ DayNumber: 3 }], "Search finds preserved independent Post-its");

        var reusedCard = vm.Days.SelectMany(day => day.Topics).Single(card => card.Id == reused.Id);
        Check(new TopicEditorViewModel("Details", reusedCard, 4, 40).BuildStudyPrompt() == "My custom interview prompt",
            "A customized study prompt is reused exactly");
        var next = vm.NextTopic!;
        var prompt = new TopicEditorViewModel("Details", next, 4, 40).BuildStudyPrompt();
        Check(prompt.Contains(next.StudyHint!) && prompt.Contains("Wait for my answer") && prompt.Contains("cheat sheet"),
            "Generated prompts use the supplied hint and retain the interactive workflow");

        var migratedBytes = File.ReadAllBytes(path);
        new JsonStudyPlanStore(path).Load();
        Check(File.ReadAllBytes(path).SequenceEqual(migratedBytes), "Repeated startup does not alter the migrated plan");
        next.CycleStatusCommand.Execute(null);
        var reopened = new JsonStudyPlanStore(path).Load();
        Check(reopened.CurriculumTopicIds!.SequenceEqual(activeIds) && FindBackups(path).Length == 1 &&
            Snapshot(reopened.ArchivedTopics[0]) == Snapshot(retiredV2), "Normal editing and restart preserve membership and archived records");
        vm.MoveTopic(vm.Days[2].Topics.Single(card => card.Id == personal.Id), 40);
        Check(vm.Days[^1].Topics[^1].Title == "Full senior software engineer mock interview and final recap",
            "Moving an independent note to Day 40 keeps the final mock last");
    }

    private static void TestConflicts(string directory)
    {
        var wrongDay = CompatibleLegacy();
        wrongDay.Topics[3].DayNumber = 1;
        CheckDeferred(Path.Combine(directory, "wrong-day.json"), wrongDay, "Days 1–3");

        var conflict = CompatibleLegacy();
        conflict.Topics.Add(new StudyTopic { Title = "Concurrent collections and System.Threading.Channels", DayNumber = 3, EstimatedMinutes = 60 });
        CheckDeferred(Path.Combine(directory, "extra-protected.json"), conflict, "Days 1–3");

        var session = CompatibleLegacy();
        session.ExtraData = new Dictionary<string, JsonElement>
        {
            ["activeStudySession"] = JsonSerializer.SerializeToElement(new { day = 17, elapsed = 8 })
        };
        CheckDeferred(Path.Combine(directory, "session.json"), session, "active study session");

        var duplicate = CompatibleLegacy();
        duplicate.Topics.AddRange([
            new StudyTopic { Title = "Authentication vs authorization", DayNumber = 15, EstimatedMinutes = 75 },
            new StudyTopic { Title = "Authentication vs authorization", DayNumber = 16, EstimatedMinutes = 75 }
        ]);
        CheckDeferred(Path.Combine(directory, "duplicate.json"), duplicate, "could not be matched safely");

        var selection = CompatibleLegacy();
        var selected = new StudyTopic { Title = "When DDD is too much", DayNumber = 26, EstimatedMinutes = 30 };
        selection.Topics.Add(selected);
        selection.ExtraData = new Dictionary<string, JsonElement>
        {
            ["selectedTopicId"] = JsonSerializer.SerializeToElement(selected.Id)
        };
        CheckDeferred(Path.Combine(directory, "selection.json"), selection, "saved selection");
    }

    private static void VerifySnapshot(string source, string path)
    {
        File.Copy(source, path);
        var before = File.ReadAllBytes(path);
        var store = new JsonStudyPlanStore(path);
        var plan = store.Load();
        ReviewTests.VerifyBoard(store, Path.GetDirectoryName(path)!);
        Check(File.ReadAllBytes(path).SequenceEqual(before) && FindBackups(path).Length == 0,
            "The isolated snapshot remains byte-for-byte intact after Quick Review");
        Console.WriteLine($"{plan.TotalDays} days, {plan.Topics.Count} existing topics. {store.UpgradeNotice}");
    }

    private static void CheckDeferred(string path, StudyPlan plan, string expectedReason)
    {
        var store = new JsonStudyPlanStore(path, applyCurriculumUpdate: true);
        store.Save(plan);
        var before = File.ReadAllBytes(path);
        store.Load();
        Check(store.UpgradeNotice?.Contains(expectedReason) == true && File.ReadAllBytes(path).SequenceEqual(before) && FindBackups(path).Length == 0,
            $"A {Path.GetFileNameWithoutExtension(path)} conflict leaves the saved plan byte-for-byte intact");
    }

    private static StudyPlan CompatibleLegacy()
    {
        var complete = DefaultStudyPlan.Create();
        return new StudyPlan
        {
            CurriculumVersion = 2,
            StartDate = DateOnly.FromDateTime(DateTime.Today).AddDays(-2),
            TotalDays = 40,
            Topics = complete.Topics.Take(6).Select(card => new StudyTopic
            {
                Title = card.Title, DayNumber = card.DayNumber, EstimatedMinutes = card.EstimatedMinutes,
                Notes = card.Notes, ColorIndex = card.ColorIndex, Status = TopicStatus.Completed
            }).ToList()
        };
    }

    private static Dictionary<string, JsonElement> History() => new()
    {
        ["actualMinutes"] = JsonSerializer.SerializeToElement(17),
        ["timerHistory"] = JsonSerializer.SerializeToElement(new[] { 8, 9 }),
        ["completedAt"] = JsonSerializer.SerializeToElement("2026-11-01T09:00:00Z"),
        ["studyPrompt"] = JsonSerializer.SerializeToElement("My custom interview prompt")
    };

    private static string Snapshot(StudyTopic topic) => JsonSerializer.Serialize(topic);
    private static Guid VersionTwoId(string key) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes($"PostIt/curriculum/2/{key}"))[..16]);
    private static string[] FindBackups(string path) => Directory.GetFiles(Path.GetDirectoryName(path)!,
        $"{Path.GetFileNameWithoutExtension(path)}.before-curriculum-*.json");

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }

        Console.WriteLine($"PASS {message}");
    }
}
