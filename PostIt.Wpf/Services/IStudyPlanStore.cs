using PostIt.Wpf.Models;

namespace PostIt.Wpf.Services;

public interface IStudyPlanStore
{
    StudyPlan Load();
    void Save(StudyPlan plan);
}
