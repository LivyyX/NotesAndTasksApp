using NotesAndTasksApp.Observers;
using NotesAndTasksApp.States;

namespace NotesAndTasksApp.Domain;

public class Note : IWorkItem
{
    public string Title { get; }
    public string Category { get; set; } = string.Empty;
    public List<string> Tags { get; } = [];
    public string Content { get; private set; }

    public Note(string title, string content = "")
    {
        Title = title;
        Content = content;
    }

    public void Edit(string newContent) => Content = newContent;

    public List<TaskItem> GetTasks() => [];
}