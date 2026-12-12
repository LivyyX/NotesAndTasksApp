using NotesAndTasksApp.Domain;

namespace NotesAndTasksApp.Filtering;

public class SavedSearch
{
    public string Name { get; }
    public ITaskFilter Filter { get; }

    public SavedSearch(string name, ITaskFilter filter)
    {
        Name = name;
        Filter = filter;
    }

    public List<TaskItem> Run(IEnumerable<TaskItem> tasks) => tasks.Where(Filter.Matches).ToList();
}