using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.States;

public interface ITaskState
{
    void Start(TaskItem task);
    void Complete(TaskItem task);
    string GetName();
}