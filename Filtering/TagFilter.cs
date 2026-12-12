using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.Filtering;

public class TagFilter : ITaskFilter
{
    private readonly string _tag;
    public TagFilter(string tag) => _tag = tag;
    public bool Matches(TaskItem task) => task.Tags.Contains(_tag, StringComparer.OrdinalIgnoreCase);
}