using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.States;

public class TodoState : ITaskState
{
    public string GetName() => "Todo";

    public void Start(TaskItem task)
    {
        if (!task.CanStart())
            throw new InvalidOperationException("Nie można rozpocząć zadania przed zakończeniem zależności.");

        task.SetState(new InProgressState());
    }

    public void Complete(TaskItem task) => task.SetState(new DoneState());
}