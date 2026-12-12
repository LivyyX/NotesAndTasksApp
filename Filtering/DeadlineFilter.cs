using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.Filtering;

public class DeadlineFilter : ITaskFilter
{
    private readonly DateTime _before;
    public DeadlineFilter(DateTime before) => _before = before;
    public bool Matches(TaskItem task) => task.DueDate.HasValue && task.DueDate.Value <= _before;
}