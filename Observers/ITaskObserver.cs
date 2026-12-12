using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.Observers;

public interface ITaskObserver
{
    void OnTaskChanged(TaskItem task);
}

public class ChangeLog : ITaskObserver
{
    private readonly List<string> _entries = [];
    public IReadOnlyList<string> Entries => _entries;

    public void OnTaskChanged(TaskItem task) =>
        _entries.Add($"{DateTime.Now:HH:mm:ss}: '{task.Title}' -> {task.GetStateName()}");
}