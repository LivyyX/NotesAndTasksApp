using NotesAndTasksApp.Domain;
using NotesAndTasksApp.Filtering;
using NotesAndTasksApp.Observers;
using NotesAndTasksApp.States;

var changeLog = new ChangeLog();
var notifier = new Notifier(daysBefore: 2);

var project = new Project("Projekt semestralny")
{
    Category = "Studia"
};

var note = new Note("Wymagania", "Sprawdzić zgodność z UML.")
{
    Category = "Dokumentacja"
};
note.Tags.Add("uml");

var task1 = new TaskItem("Przygotować diagram UML", new TodoState())
{
    Category = "Projektowanie",
    Priority = Priority.High,
    DueDate = DateTime.Today.AddDays(1)
};
task1.Tags.Add("ważne");
task1.Attach(changeLog);
task1.Attach(notifier);

var task2 = new TaskItem("Napisać szkielet w C#", new TodoState())
{
    Category = "Implementacja",
    Priority = Priority.Medium,
    DueDate = DateTime.Today.AddDays(5)
};
task2.Tags.Add("kod");
task2.AddDependency(task1);
task2.Attach(changeLog);
task2.Attach(notifier);

project.Add(note);
project.Add(task1);
project.Add(task2);

try
{
    task2.Start();
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Blokada: {ex.Message}");
}

task1.Start();
task1.Complete();

task2.Start();

Console.WriteLine($"Postęp projektu: {project.GetProgress():P0}");

var urgentSearch = new SavedSearch("Pilne zadania", new TagFilter("ważne"));
var urgentTasks = urgentSearch.Run(project.GetTasks());

Console.WriteLine($"Wyniki '{urgentSearch.Name}': {string.Join(", ", urgentTasks.Select(t => t.Title))}");

Console.WriteLine("Historia zmian:");
foreach (var entry in changeLog.Entries)
{
    Console.WriteLine($" - {entry}");
}