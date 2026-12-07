using System.IO;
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

    public JsonStudyPlanStore()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PostIt", "study-plan.json"))
    {
    }

    public JsonStudyPlanStore(string filePath)
    {
        _filePath = Path.GetFullPath(filePath);
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
    }

    public StudyPlan Load()
    {
        if (!File.Exists(_filePath))
        {
            var seeded = DefaultStudyPlan.Create();
            Save(seeded);
            return seeded;
        }

        var json = File.ReadAllText(_filePath);
        var plan = JsonSerializer.Deserialize<StudyPlan>(json, Options);
        if (plan is null || plan.TotalDays < 1)
        {
            return DefaultStudyPlan.Create();
        }

        plan.Topics ??= [];
        return plan;
    }

    public void Save(StudyPlan plan)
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
