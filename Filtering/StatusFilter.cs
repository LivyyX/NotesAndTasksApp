using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.Filtering;

public class StatusFilter : ITaskFilter
{
    private readonly string _stateName;
    public StatusFilter(string stateName) => _stateName = stateName;
    public bool Matches(TaskItem task) => task.GetStateName().Equals(_stateName, StringComparison.OrdinalIgnoreCase);
}