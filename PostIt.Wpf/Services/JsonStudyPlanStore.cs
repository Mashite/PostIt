using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using PostIt.Wpf.Models;

namespace PostIt.Wpf.Services;

public sealed class JsonStudyPlanStore : IStudyPlanStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _filePath;
    private readonly string _mutexName;
    private readonly bool _applyCurriculumUpdate;

    public string? UpgradeNotice { get; private set; }

    public JsonStudyPlanStore()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PostIt", "study-plan.json"))
    {
    }

    public JsonStudyPlanStore(string filePath, bool applyCurriculumUpdate = false)
    {
        _applyCurriculumUpdate = applyCurriculumUpdate;
        _filePath = Path.GetFullPath(filePath);
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        _mutexName = $"Local\\PostIt.StudyPlan.{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(_filePath.ToUpperInvariant())))}";
    }

    public StudyPlan Load() => WithLock(LoadPlan);

    public void Save(StudyPlan plan) => WithLock(() =>
    {
        WritePlan(plan);
        return true;
    });

    private StudyPlan LoadPlan()
    {
        UpgradeNotice = null;
        if (!File.Exists(_filePath))
        {
            var seeded = DefaultStudyPlan.Create();
            WritePlan(seeded);
            return seeded;
        }

        var json = File.ReadAllText(_filePath);
        var plan = JsonSerializer.Deserialize<StudyPlan>(json, Options);
        if (plan is null || plan.TotalDays < 1 || plan.Topics is null || plan.ArchivedTopics is null ||
            plan.Topics.Concat(plan.ArchivedTopics).Any(topic => topic is null))
        {
            throw new InvalidDataException("The existing study plan could not be read safely.");
        }

        // Opening an existing board must never opt it into a different schedule.
        if (!_applyCurriculumUpdate)
        {
            return plan;
        }

        if (StudyPlanExpansion.TryApply(plan, out var conflict))
        {
            var backupPath = Path.Combine(Path.GetDirectoryName(_filePath)!,
                $"{Path.GetFileNameWithoutExtension(_filePath)}.before-curriculum-v{StudyPlanExpansion.Version}.{DateTime.UtcNow:yyyyMMddTHHmmssfffZ}.{Guid.NewGuid():N}.json");
            File.Copy(_filePath, backupPath);
            WritePlan(plan);
        }
        else
        {
            UpgradeNotice = conflict;
        }

        return plan;
    }

    private T WithLock<T>(Func<T> work)
    {
        using var mutex = new Mutex(false, _mutexName);
        try
        {
            if (!mutex.WaitOne(TimeSpan.FromSeconds(10)))
            {
                throw new IOException("The study plan is being written by another process.");
            }
        }
        catch (AbandonedMutexException)
        {
            // The prior writer exited. Only an atomically committed file is read.
        }

        try
        {
            return work();
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }

    private void WritePlan(StudyPlan plan)
    {
        var json = JsonSerializer.Serialize(plan, Options);
        var temporaryPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, _filePath, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
