using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.Observers;

public class ChangeLog : ITaskObserver
{
    private readonly List<string> _entries = [];
    public IReadOnlyList<string> Entries => _entries;

    public void OnTaskChanged(TaskItem task)
    {
        _entries.Add($"{DateTime.Now:HH:mm:ss}: '{task.Title}' -> {task.GetStateName()}");
    }
    
    public List<string> GetEntries()
    {
        return new List<string>(_entries);
    }
}