using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.Observers;

public class Notifier : ITaskObserver
{
    private readonly int _daysBefore;

    public Notifier(int daysBefore = 2)
    {
        _daysBefore = daysBefore;
    }

    public void OnTaskChanged(TaskItem task)
    {
        if (task.DueDate.HasValue && !task.IsDone())
        {
            var daysLeft = (task.DueDate.Value.Date - DateTime.Today).Days;
            if (daysLeft <= _daysBefore)
            {
                Console.WriteLine($"[Przypomnienie] Zadanie '{task.Title}' ma termin za {daysLeft} dni.");
            }
        }
    }
}