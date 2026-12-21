using NotesAndTasksApp.Domain;
using NotesAndTasksApp.States;

namespace NotesAndTasksApp.Gui;

public enum Rodzaj
{
    Notatka,
    Zadanie,
    Projekt
}


public class ItemDialog : Form
{
    private readonly Rodzaj _rodzaj;
    private readonly TextBox _tytul = new() { Dock = DockStyle.Fill };
    private readonly TextBox _kategoria = new() { Dock = DockStyle.Fill };
    private readonly TextBox _tagi = new() { Dock = DockStyle.Fill, PlaceholderText = "np. ważne, kod" };
    private readonly TextBox _tresc = new() { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, Height = 90 };
    private readonly ComboBox _priorytet = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly DateTimePicker _termin = new() { Dock = DockStyle.Fill, ShowCheckBox = true, Checked = false, Format = DateTimePickerFormat.Short };
    private readonly CheckedListBox _zaleznosci = new() { Dock = DockStyle.Fill, CheckOnClick = true, Height = 90 };


    public ItemDialog(Rodzaj rodzaj, IEnumerable<TaskItem> zadania)
    {
        _rodzaj = rodzaj;
        Text = rodzaj switch
        {
            Rodzaj.Notatka => "Nowa notatka",
            Rodzaj.Zadanie => "Nowe zadanie",
            _ => "Nowy podprojekt"
        };
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(10);

        _priorytet.Items.AddRange(Enum.GetValues<Priority>().Cast<object>().ToArray());
        _priorytet.SelectedItem = Priority.Medium;
        foreach (var x in zadania)
            _zaleznosci.Items.Add(new WpisZadania(x));

        var uklad = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill, Width = 420 };
        uklad.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        uklad.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300));

        DodajWiersz(uklad, "Tytuł:", _tytul);
        DodajWiersz(uklad, "Kategoria:", _kategoria);
        DodajWiersz(uklad, "Tagi (po przecinku):", _tagi);
        if (rodzaj == Rodzaj.Notatka)
            DodajWiersz(uklad, "Treść:", _tresc);
        if (rodzaj == Rodzaj.Zadanie)
        {
            DodajWiersz(uklad, "Priorytet:", _priorytet);
            DodajWiersz(uklad, "Termin:", _termin);
            DodajWiersz(uklad, "Zależy od:", _zaleznosci);
        }

        var ok = new Button { Text = "Dodaj", DialogResult = DialogResult.OK, AutoSize = true };
        var anuluj = new Button { Text = "Anuluj", DialogResult = DialogResult.Cancel, AutoSize = true };
        var przyciski = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
        przyciski.Controls.Add(anuluj);
        przyciski.Controls.Add(ok);
        uklad.Controls.Add(przyciski, 0, uklad.RowCount);
        uklad.SetColumnSpan(przyciski, 2);

        Controls.Add(uklad);
        AcceptButton = ok;
        CancelButton = anuluj;
    }


    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (DialogResult == DialogResult.OK && string.IsNullOrWhiteSpace(_tytul.Text))
        {
            MessageBox.Show(this, "Podaj tytuł.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            e.Cancel = true;
        }
        base.OnFormClosing(e);
    }


    private static void DodajWiersz(TableLayoutPanel uklad, string etykieta, Control kontrolka)
    {
        var wiersz = uklad.RowCount++;
        uklad.Controls.Add(new Label { Text = etykieta, AutoSize = true, Margin = new Padding(3, 6, 3, 3) }, 0, wiersz);
        uklad.Controls.Add(kontrolka, 1, wiersz);
    }


    public IWorkItem ZbudujElement()
    {
        var tytul = _tytul.Text.Trim();
        IWorkItem el = _rodzaj switch
        {
            Rodzaj.Notatka => new Note(tytul, _tresc.Text),
            Rodzaj.Projekt => new Project(tytul),
            _ => new TaskItem(tytul, new TodoState())
        };
        el.Category = _kategoria.Text.Trim();
        el.Tags.AddRange(ParsujTagi(_tagi.Text));

        if (el is TaskItem zadanie)
        {
            zadanie.Priority = (Priority)_priorytet.SelectedItem!;
            zadanie.DueDate = _termin.Checked ? _termin.Value.Date : null;
            foreach (WpisZadania x in _zaleznosci.CheckedItems)
                zadanie.AddDependency(x.Zadanie);
        }
        return el;
    }


    public static List<string> ParsujTagi(string tekst) =>
        tekst.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
}


public sealed record WpisZadania(TaskItem Zadanie)
{
    public override string ToString() => $"[{Zadanie.GetStateName()}] {Zadanie.Title}";
}
