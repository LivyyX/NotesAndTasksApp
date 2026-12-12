using NotesAndTasksApp.Observers;
using NotesAndTasksApp.States;

namespace NotesAndTasksApp.Domain;

public class TaskItem : IWorkItem
{
    private readonly List<ITaskObserver> _observers = [];
    private readonly List<TaskItem> _dependsOn = [];

    public string Title { get; }
    public string Category { get; set; } = string.Empty;
    public List<string> Tags { get; } = [];
    public DateTime? DueDate { get; set; }
    public Priority Priority { get; set; } = Priority.Medium;
    public ITaskState State { get; private set; }
    public IReadOnlyList<TaskItem> DependsOn => _dependsOn;

    public TaskItem(string title, ITaskState initialState)
    {
        Title = title;
        State = initialState;
    }

    public void AddDependency(TaskItem task) => _dependsOn.Add(task);

    public bool CanStart() => _dependsOn.All(t => t.IsDone());

    public bool IsDone() => State.GetName() == "Done";

    public bool IsOverdue(DateTime today) => DueDate.HasValue && DueDate.Value.Date < today.Date && !IsDone();

    public void Start() => State.Start(this);

    public void Complete() => State.Complete(this);

    public void SetState(ITaskState newState)
    {
        State = newState;
        Notify();
    }

    public string GetStateName() => State.GetName();

    public void Attach(ITaskObserver observer) => _observers.Add(observer);

    public void Detach(ITaskObserver observer) => _observers.Remove(observer);

    private void Notify()
    {
        foreach (var observer in _observers)
        {
            observer.OnTaskChanged(this);
        }
    }

    public List<TaskItem> GetTasks() => [this];
}