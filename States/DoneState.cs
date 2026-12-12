using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.States;

public class DoneState : ITaskState
{
    public string GetName() => "Done";

    public void Start(TaskItem task) => task.SetState(new InProgressState());

    public void Complete(TaskItem task) { }
}