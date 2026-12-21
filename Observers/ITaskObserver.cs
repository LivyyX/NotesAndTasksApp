using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.Observers;

public interface ITaskObserver
{
    void OnTaskChanged(TaskItem task);
}