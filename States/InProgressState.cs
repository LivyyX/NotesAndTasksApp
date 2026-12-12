using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.States;

public class InProgressState : ITaskState
{
    public string GetName() => "InProgress";

    public void Start(TaskItem task) { }

    public void Complete(TaskItem task) => task.SetState(new DoneState());
}