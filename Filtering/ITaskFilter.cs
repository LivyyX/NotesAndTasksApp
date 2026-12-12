using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.Filtering;

public interface ITaskFilter
{
    bool Matches(TaskItem task);
}