using NotesAndTasksApp.Observers;
using NotesAndTasksApp.States;

namespace NotesAndTasksApp.Domain;

public class Project : IWorkItem
{
    private readonly List<IWorkItem> _children = [];

    public string Title { get; }
    public string Category { get; set; } = string.Empty;
    public List<string> Tags { get; } = [];
    public IReadOnlyList<IWorkItem> Children => _children;

    public Project(string title)
    {
        Title = title;
    }

    public void Add(IWorkItem item) => _children.Add(item);

    public void Remove(IWorkItem item) => _children.Remove(item);

    public List<TaskItem> GetTasks() => _children.SelectMany(c => c.GetTasks()).ToList();

    public double GetProgress()
    {
        var tasks = GetTasks();
        if (tasks.Count == 0) return 0.0;
        return (double)tasks.Count(t => t.IsDone()) / tasks.Count;
    }
}