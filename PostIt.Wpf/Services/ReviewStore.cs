using System.IO;
using System.Text.Json;
using PostIt.Wpf.Models;

namespace PostIt.Wpf.Services;

public sealed record ReviewTopic(Guid Id, string Title, TopicStatus Status);

public sealed record ReviewQuestion(string Id, string Topic, string Question, string Answer,
    string[]? Options = null, string? Explanation = null);

public sealed record ReviewCard(ReviewQuestion Item, ReviewTopic Topic);

public sealed class ReviewStore(string directory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    public string BankPath { get; } = Path.Combine(directory, "questions.json");
    private readonly string _resultsPath = Path.Combine(directory, "review-results.json");

    public void CreateBankIfMissing()
    {
        Directory.CreateDirectory(directory);
        if (File.Exists(BankPath)) return;
        using var stream = new FileStream(BankPath, FileMode.CreateNew);
        JsonSerializer.Serialize(stream, Array.Empty<ReviewQuestion>(), Json);
    }

    private static T Read<T>(string path) where T : class, new()
    {
        try
        {
            using var stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<T>(stream, Json)
                ?? throw new InvalidDataException($"Empty data in {Path.GetFileName(path)}.");
        }
        catch (FileNotFoundException) { return new(); }
        catch (DirectoryNotFoundException) { return new(); }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Check {Path.GetFileName(path)}. {error.Message}", error);
        }
    }

    public List<ReviewCard> SelectQuestions(ReviewTopic[] topics)
    {
        var bank = Read<List<ReviewQuestion>>(BankPath);
        var results = Read<Dictionary<string, bool>>(_resultsPath);
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cards = new List<ReviewCard>();
        foreach (var item in bank)
        {
            if (item is null || string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
                string.IsNullOrWhiteSpace(item.Topic) || string.IsNullOrWhiteSpace(item.Question) ||
                string.IsNullOrWhiteSpace(item.Answer))
                throw new InvalidDataException("Each entry needs a unique id, topic, question and answer.");

            if (item.Options is { } options && (options.Length < 2 || options.Any(string.IsNullOrWhiteSpace) ||
                options.Select(o => o.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Length ||
                !options.Contains(item.Answer) || string.IsNullOrWhiteSpace(item.Explanation)))
                throw new InvalidDataException($"Check '{item.Id}'. Use distinct options, an exact answer and an explanation.");

            var matches = Guid.TryParse(item.Topic, out var id)
                ? topics.Where(t => t.Id == id)
                : topics.Where(t => string.Equals(t.Title, item.Topic, StringComparison.OrdinalIgnoreCase));
            var candidates = matches.Take(2).ToArray();
            if (candidates.Length > 1)
                throw new InvalidDataException($"Ambiguous topic for '{item.Id}'. Use its topic ID.");
            if (candidates is [var topic] && topic.Status is TopicStatus.Completed or TopicStatus.NeedReview)
                cards.Add(new(item, topic));
        }

        // Unanswered questions come before known ones within each topic priority.
        return cards.OrderByDescending(c => results.TryGetValue(c.Item.Id, out var known) && !known)
            .ThenByDescending(c => c.Topic.Status == TopicStatus.NeedReview)
            .ThenBy(c => results.ContainsKey(c.Item.Id))
            .ThenBy(_ => Random.Shared.Next())
            .DistinctBy(c => c.Item.Question.Trim(), StringComparer.OrdinalIgnoreCase)
            .Take(10).ToList();
    }

    public void Save(string id, bool known)
    {
        Directory.CreateDirectory(directory);
        using var mutex = new Mutex(false, @"Local\PostIt.QuickReview.Results");
        try
        {
            if (!mutex.WaitOne(TimeSpan.FromSeconds(2)))
                throw new IOException("Review results are busy. Please try again.");
        }
        catch (AbandonedMutexException) { /* The previous writer exited before releasing the lock. */ }

        try
        {
            var results = Read<Dictionary<string, bool>>(_resultsPath);
            results[id] = known;
            var temp = $"{_resultsPath}.{Guid.NewGuid():N}.tmp";
            try
            {
                File.WriteAllText(temp, JsonSerializer.Serialize(results, Json));
                File.Move(temp, _resultsPath, overwrite: true);
            }
            finally { File.Delete(temp); }
        }
        finally { mutex.ReleaseMutex(); }
    }
}
