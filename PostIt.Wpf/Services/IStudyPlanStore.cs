using PostIt.Wpf.Models;

namespace PostIt.Wpf.Services;

public interface IStudyPlanStore
{
    string? UpgradeNotice => null;
    StudyPlan Load();
    void Save(StudyPlan plan);
}
