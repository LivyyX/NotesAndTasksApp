namespace NotesAndTasksApp.Domain;

public interface IWorkItem
{
    string Title { get; }
    string Category { get; set; }
    List<string> Tags { get; }
    List<TaskItem> GetTasks();
}