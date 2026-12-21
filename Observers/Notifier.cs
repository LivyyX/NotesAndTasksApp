using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.Observers;

public class Notifier : ITaskObserver
{
    private readonly int _daysBefore;
    private readonly Action<string> _wypisz;

    public Notifier(int daysBefore = 2, Action<string>? wypisz = null)
    {
        _daysBefore = daysBefore;
        _wypisz = wypisz ?? Console.WriteLine;
    }

    public void OnTaskChanged(TaskItem task)
    {
        if (task.DueDate.HasValue && !task.IsDone())
        {
            var daysLeft = (task.DueDate.Value.Date - DateTime.Today).Days;
            if (daysLeft <= _daysBefore)
            {
                _wypisz($"[Przypomnienie] Zadanie '{task.Title}' ma termin za {daysLeft} dni.");
            }
        }
    }
}
