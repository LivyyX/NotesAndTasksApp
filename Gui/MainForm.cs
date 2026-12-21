using NotesAndTasksApp.Domain;
using NotesAndTasksApp.Filtering;
using NotesAndTasksApp.Observers;
using NotesAndTasksApp.States;

namespace NotesAndTasksApp.Gui;

public class MainForm : Form, ITaskObserver
{
    private static readonly string[] Stany = ["Todo", "InProgress", "Done"];

    private readonly Project _root;
    private readonly ChangeLog _historia = new();
    private readonly Notifier _przypominacz;

    private readonly TreeView _drzewo = new() { Dock = DockStyle.Fill, HideSelection = false };

    private readonly Label _typ = new() { AutoSize = true, Font = new Font(SystemFonts.DefaultFont, FontStyle.Bold) };
    private readonly Label _tytul = new() { AutoSize = true, Font = new Font(SystemFonts.DefaultFont.FontFamily, 12f, FontStyle.Bold) };
    private readonly TextBox _kategoria = new() { Dock = DockStyle.Fill };
    private readonly TextBox _tagi = new() { Dock = DockStyle.Fill };
    private readonly ComboBox _priorytet = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly DateTimePicker _termin = new() { Dock = DockStyle.Fill, ShowCheckBox = true, Format = DateTimePickerFormat.Short };
    private readonly Label _stan = new() { AutoSize = true };
    private readonly Label _zaleznosci = new() { AutoSize = true, MaximumSize = new Size(400, 0) };
    private readonly TextBox _tresc = new() { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, Height = 120 };
    private readonly Label _postepProjektu = new() { AutoSize = true };
    private readonly Button _rozpocznij = new() { Text = "Rozpocznij", AutoSize = true };
    private readonly Button _zakoncz = new() { Text = "Zakończ", AutoSize = true };
    private readonly Button _zapisz = new() { Text = "Zapisz zmiany", AutoSize = true };
    private readonly TableLayoutPanel _szczegoly = new() { Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true, Padding = new Padding(8) };
    private readonly Dictionary<Control, Label> _etykiety = [];

    private readonly ListBox _listaHistorii = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly ListBox _listaPrzypomnien = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly ComboBox _typFiltra = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    private readonly TextBox _filtrTag = new() { Width = 140, PlaceholderText = "tag" };
    private readonly ComboBox _filtrStan = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    private readonly DateTimePicker _filtrData = new() { Format = DateTimePickerFormat.Short, Width = 110 };
    private readonly TextBox _nazwaWyszukiwania = new() { Width = 140, PlaceholderText = "nazwa wyszukiwania" };
    private readonly ListBox _zapisane = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly ListBox _wyniki = new() { Dock = DockStyle.Fill, IntegralHeight = false };

    private readonly ToolStripProgressBar _pasekPostepu = new() { Maximum = 100, Width = 200 };
    private readonly ToolStripStatusLabel _procent = new();


    public MainForm()
    {
        Text = "Notatki i zadania";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1100, 720);
        MinimumSize = new Size(900, 600);

        _przypominacz = new Notifier(daysBefore: 2, wypisz: DodajPrzypomnienie);
        _root = DaneStartowe();
        foreach (var x in _root.GetTasks())
            Podepnij(x);

        ZbudujUklad();
        OdswiezWszystko();
        _drzewo.SelectedNode = _drzewo.Nodes.Count > 0 ? _drzewo.Nodes[0] : null;
        foreach (var x in _root.GetTasks())
            _przypominacz.OnTaskChanged(x);
    }


    public void OnTaskChanged(TaskItem task) => OdswiezWszystko();


    private static Project DaneStartowe()
    {
        var projekt = new Project("Projekt semestralny") { Category = "Studia" };

        var notatka = new Note("Wymagania", "Sprawdzić zgodność z UML.") { Category = "Dokumentacja" };
        notatka.Tags.Add("uml");

        var zadanie1 = new TaskItem("Przygotować diagram UML", new TodoState())
        {
            Category = "Projektowanie",
            Priority = Priority.High,
            DueDate = DateTime.Today.AddDays(1)
        };
        zadanie1.Tags.Add("ważne");

        var zadanie2 = new TaskItem("Napisać szkielet w C#", new TodoState())
        {
            Category = "Implementacja",
            Priority = Priority.Medium,
            DueDate = DateTime.Today.AddDays(5)
        };
        zadanie2.Tags.Add("kod");
        zadanie2.AddDependency(zadanie1);

        projekt.Add(notatka);
        projekt.Add(zadanie1);
        projekt.Add(zadanie2);
        return projekt;
    }


    private void ZbudujUklad()
    {
        var glowny = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 340 };
        var prawy = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 400 };

        glowny.Panel1.Controls.Add(ZbudujPanelDrzewa());
        prawy.Panel1.Controls.Add(ZbudujSzczegoly());
        prawy.Panel2.Controls.Add(ZbudujZakladki());
        glowny.Panel2.Controls.Add(prawy);

        var pasek = new StatusStrip();
        pasek.Items.Add(new ToolStripStatusLabel("Postęp projektu:"));
        pasek.Items.Add(_pasekPostepu);
        pasek.Items.Add(_procent);

        Controls.Add(glowny);
        Controls.Add(pasek);
    }


    private Control ZbudujPanelDrzewa()
    {
        var panel = new Panel { Dock = DockStyle.Fill };
        var przyciski = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(4) };

        var notatka = new Button { Text = "+ Notatka", AutoSize = true };
        var zadanie = new Button { Text = "+ Zadanie", AutoSize = true };
        var projekt = new Button { Text = "+ Podprojekt", AutoSize = true };
        var usun = new Button { Text = "Usuń", AutoSize = true };

        notatka.Click += (_, _) => Dodaj(Rodzaj.Notatka);
        zadanie.Click += (_, _) => Dodaj(Rodzaj.Zadanie);
        projekt.Click += (_, _) => Dodaj(Rodzaj.Projekt);
        usun.Click += (_, _) => UsunZaznaczony();

        przyciski.Controls.AddRange([notatka, zadanie, projekt, usun]);
        _drzewo.AfterSelect += (_, _) => PokazSzczegoly(Zaznaczony);

        panel.Controls.Add(_drzewo);
        panel.Controls.Add(przyciski);
        return panel;
    }


    private Control ZbudujSzczegoly()
    {
        _szczegoly.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _szczegoly.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _priorytet.Items.AddRange(Enum.GetValues<Priority>().Cast<object>().ToArray());

        DodajWiersz(null, _typ);
        DodajWiersz(null, _tytul);
        DodajWiersz("Kategoria:", _kategoria);
        DodajWiersz("Tagi:", _tagi);
        DodajWiersz("Priorytet:", _priorytet);
        DodajWiersz("Termin:", _termin);
        DodajWiersz("Stan:", _stan);
        DodajWiersz("Zależy od:", _zaleznosci);
        DodajWiersz("Postęp:", _postepProjektu);
        DodajWiersz("Treść:", _tresc);

        var akcje = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        akcje.Controls.AddRange([_rozpocznij, _zakoncz, _zapisz]);
        DodajWiersz(null, akcje);

        _rozpocznij.Click += (_, _) => ZmienStan(x => x.Start());
        _zakoncz.Click += (_, _) => ZmienStan(x => x.Complete());
        _zapisz.Click += (_, _) => ZapiszSzczegoly();
        return _szczegoly;
    }


    private void DodajWiersz(string? etykieta, Control kontrolka)
    {
        var wiersz = _szczegoly.RowCount++;
        _szczegoly.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        if (etykieta is null)
        {
            _szczegoly.Controls.Add(kontrolka, 0, wiersz);
            _szczegoly.SetColumnSpan(kontrolka, 2);
            return;
        }
        var opis = new Label { Text = etykieta, AutoSize = true, Margin = new Padding(3, 6, 8, 3) };
        _szczegoly.Controls.Add(opis, 0, wiersz);
        _szczegoly.Controls.Add(kontrolka, 1, wiersz);
        _etykiety[kontrolka] = opis;
    }


    private Control ZbudujZakladki()
    {
        var zakladki = new TabControl { Dock = DockStyle.Fill };

        var historia = new TabPage("Historia zmian");
        historia.Controls.Add(_listaHistorii);

        var przypomnienia = new TabPage("Przypomnienia");
        przypomnienia.Controls.Add(_listaPrzypomnien);

        zakladki.TabPages.AddRange([historia, przypomnienia, ZbudujWyszukiwanie()]);
        return zakladki;
    }


    private TabPage ZbudujWyszukiwanie()
    {
        var strona = new TabPage("Wyszukiwanie");

        _typFiltra.Items.AddRange(["Tag", "Status", "Termin do"]);
        _typFiltra.SelectedIndex = 0;
        _typFiltra.SelectedIndexChanged += (_, _) => PokazPolaFiltra();
        _filtrStan.Items.AddRange(Stany);
        _filtrStan.SelectedIndex = 0;
        _filtrData.Value = DateTime.Today.AddDays(7);

        var szukaj = new Button { Text = "Szukaj", AutoSize = true };
        var zapisz = new Button { Text = "Zapisz wyszukiwanie", AutoSize = true };
        szukaj.Click += (_, _) => Wyszukaj(new SavedSearch("Bieżące", ZbudujFiltr()));
        zapisz.Click += (_, _) => ZapiszWyszukiwanie();

        var gora = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(4) };
        gora.Controls.AddRange([_typFiltra, _filtrTag, _filtrStan, _filtrData, szukaj, _nazwaWyszukiwania, zapisz]);

        _zapisane.DisplayMember = nameof(SavedSearch.Name);
        _zapisane.DoubleClick += (_, _) =>
        {
            if (_zapisane.SelectedItem is SavedSearch x)
                Wyszukaj(x);
        };
        _wyniki.DoubleClick += (_, _) =>
        {
            if (_wyniki.SelectedItem is WpisZadania x)
                Zaznacz(x.Zadanie);
        };

        var podzial = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 220 };
        podzial.Panel1.Controls.Add(_zapisane);
        podzial.Panel1.Controls.Add(new Label { Text = "Zapisane (dwuklik = uruchom):", Dock = DockStyle.Top });
        podzial.Panel2.Controls.Add(_wyniki);
        podzial.Panel2.Controls.Add(new Label { Text = "Wyniki (dwuklik = pokaż):", Dock = DockStyle.Top });

        strona.Controls.Add(podzial);
        strona.Controls.Add(gora);
        PokazPolaFiltra();
        return strona;
    }


    private IWorkItem? Zaznaczony => _drzewo.SelectedNode?.Tag as IWorkItem;


    private void OdswiezWszystko()
    {
        var zaznaczony = Zaznaczony;
        _drzewo.BeginUpdate();
        _drzewo.Nodes.Clear();
        _drzewo.Nodes.Add(UtworzWezel(_root));
        _drzewo.ExpandAll();
        _drzewo.EndUpdate();
        if (zaznaczony is not null)
            Zaznacz(zaznaczony);
        PokazSzczegoly(Zaznaczony);

        _listaHistorii.BeginUpdate();
        _listaHistorii.Items.Clear();
        foreach (var x in _historia.Entries)
            _listaHistorii.Items.Add(x);
        _listaHistorii.EndUpdate();
        if (_listaHistorii.Items.Count > 0)
            _listaHistorii.TopIndex = _listaHistorii.Items.Count - 1;

        var postep = _root.GetProgress();
        _pasekPostepu.Value = (int)Math.Round(postep * 100);
        _procent.Text = postep.ToString("P0");
    }


    private TreeNode UtworzWezel(IWorkItem el)
    {
        var wezel = new TreeNode(Opis(el)) { Tag = el };
        if (el is TaskItem zadanie && zadanie.IsDone())
            wezel.ForeColor = Color.Gray;
        else if (el is TaskItem spoznione && spoznione.IsOverdue(DateTime.Today))
            wezel.ForeColor = Color.Firebrick;
        if (el is Project projekt)
            foreach (var x in projekt.Children)
                wezel.Nodes.Add(UtworzWezel(x));
        return wezel;
    }


    private static string Opis(IWorkItem el) => el switch
    {
        Project p => $"Projekt: {p.Title} ({p.GetProgress():P0})",
        Note n => $"Notatka: {n.Title}",
        TaskItem t => $"[{t.GetStateName()}] {t.Title}" + (t.DueDate is { } d ? $" (do {d:d})" : ""),
        _ => el.Title
    };


    private void Zaznacz(IWorkItem el)
    {
        var wezel = Znajdz(_drzewo.Nodes, el);
        if (wezel is not null)
            _drzewo.SelectedNode = wezel;
    }


    private static TreeNode? Znajdz(TreeNodeCollection wezly, IWorkItem el)
    {
        foreach (TreeNode wezel in wezly)
        {
            if (ReferenceEquals(wezel.Tag, el))
                return wezel;
            var wynik = Znajdz(wezel.Nodes, el);
            if (wynik is not null)
                return wynik;
        }
        return null;
    }


    private void PokazSzczegoly(IWorkItem? el)
    {
        var zadanie = el as TaskItem;
        var notatka = el as Note;
        var projekt = el as Project;

        _typ.Text = el switch
        {
            Project => "Projekt",
            Note => "Notatka",
            TaskItem => "Zadanie",
            _ => "Wybierz element z drzewa"
        };
        _tytul.Text = el?.Title ?? "";
        _kategoria.Text = el?.Category ?? "";
        _tagi.Text = el is null ? "" : string.Join(", ", el.Tags);

        PokazWiersz(_kategoria, el is not null);
        PokazWiersz(_tagi, el is not null);
        PokazWiersz(_priorytet, zadanie is not null);
        PokazWiersz(_termin, zadanie is not null);
        PokazWiersz(_stan, zadanie is not null);
        PokazWiersz(_zaleznosci, zadanie is not null);
        PokazWiersz(_tresc, notatka is not null);
        PokazWiersz(_postepProjektu, projekt is not null);
        _rozpocznij.Visible = zadanie is not null;
        _zakoncz.Visible = zadanie is not null;
        _zapisz.Visible = el is not null;

        if (zadanie is not null)
        {
            _priorytet.SelectedItem = zadanie.Priority;
            _termin.Checked = zadanie.DueDate.HasValue;
            _termin.Value = zadanie.DueDate ?? DateTime.Today;
            _stan.Text = zadanie.GetStateName() + (zadanie.IsOverdue(DateTime.Today) ? " (po terminie!)" : "");
            _zaleznosci.Text = zadanie.DependsOn.Count == 0
                ? "brak"
                : string.Join(Environment.NewLine, zadanie.DependsOn.Select(x => $"[{x.GetStateName()}] {x.Title}"));
            _rozpocznij.Enabled = zadanie.GetStateName() != "InProgress";
            _zakoncz.Enabled = !zadanie.IsDone();
        }

        if (notatka is not null)
            _tresc.Text = notatka.Content;

        if (projekt is not null)
        {
            var zadania = projekt.GetTasks();
            _postepProjektu.Text = $"{projekt.GetProgress():P0} ({zadania.Count(x => x.IsDone())}/{zadania.Count} zadań)";
        }
    }


    private void PokazWiersz(Control kontrolka, bool widoczny)
    {
        kontrolka.Visible = widoczny;
        if (_etykiety.TryGetValue(kontrolka, out var opis))
            opis.Visible = widoczny;
    }


    private void DodajPrzypomnienie(string tekst)
    {
        _listaPrzypomnien.Items.Add($"{DateTime.Now:HH:mm:ss} {tekst}");
        _listaPrzypomnien.TopIndex = _listaPrzypomnien.Items.Count - 1;
    }


    private void Podepnij(TaskItem zadanie)
    {
        zadanie.Attach(_historia);
        zadanie.Attach(_przypominacz);
        zadanie.Attach(this);
    }


    private Project DocelowyProjekt()
    {
        var wezel = _drzewo.SelectedNode;
        while (wezel is not null)
        {
            if (wezel.Tag is Project projekt)
                return projekt;
            wezel = wezel.Parent;
        }
        return _root;
    }


    private void Dodaj(Rodzaj rodzaj)
    {
        using var okno = new ItemDialog(rodzaj, _root.GetTasks());
        if (okno.ShowDialog(this) != DialogResult.OK)
            return;

        var el = okno.ZbudujElement();
        DocelowyProjekt().Add(el);
        if (el is TaskItem zadanie)
            Podepnij(zadanie);
        OdswiezWszystko();
        Zaznacz(el);
        if (el is TaskItem nowe)
            _przypominacz.OnTaskChanged(nowe);
    }


    private void UsunZaznaczony()
    {
        var wezel = _drzewo.SelectedNode;
        if (wezel?.Tag is not IWorkItem el)
            return;
        if (wezel.Parent?.Tag is not Project rodzic)
        {
            MessageBox.Show(this, "Nie można usunąć głównego projektu.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var usuwane = el.GetTasks();
        var zablokowane = _root.GetTasks()
            .Except(usuwane)
            .Where(x => x.DependsOn.Any(usuwane.Contains))
            .ToList();
        if (zablokowane.Count > 0)
        {
            MessageBox.Show(this,
                "Nie można usunąć – zależą od tego inne zadania:" + Environment.NewLine +
                string.Join(Environment.NewLine, zablokowane.Select(x => " - " + x.Title)),
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (MessageBox.Show(this, $"Usunąć „{el.Title}”?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        foreach (var x in usuwane)
        {
            x.Detach(_historia);
            x.Detach(_przypominacz);
            x.Detach(this);
        }
        rodzic.Remove(el);
        _drzewo.SelectedNode = wezel.Parent;
        OdswiezWszystko();
    }


    private void ZmienStan(Action<TaskItem> akcja)
    {
        if (Zaznaczony is not TaskItem zadanie)
            return;
        try
        {
            akcja(zadanie);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message, "Blokada", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }


    private void ZapiszSzczegoly()
    {
        var el = Zaznaczony;
        if (el is null)
            return;

        el.Category = _kategoria.Text.Trim();
        el.Tags.Clear();
        el.Tags.AddRange(ItemDialog.ParsujTagi(_tagi.Text));
        if (el is TaskItem zadanie)
        {
            zadanie.Priority = (Priority)_priorytet.SelectedItem!;
            zadanie.DueDate = _termin.Checked ? _termin.Value.Date : null;
            _przypominacz.OnTaskChanged(zadanie);
        }
        if (el is Note notatka)
            notatka.Edit(_tresc.Text);
        OdswiezWszystko();
    }


    private void PokazPolaFiltra()
    {
        _filtrTag.Visible = _typFiltra.SelectedIndex == 0;
        _filtrStan.Visible = _typFiltra.SelectedIndex == 1;
        _filtrData.Visible = _typFiltra.SelectedIndex == 2;
    }


    private ITaskFilter ZbudujFiltr() => _typFiltra.SelectedIndex switch
    {
        1 => new StatusFilter((string)_filtrStan.SelectedItem!),
        2 => new DeadlineFilter(_filtrData.Value.Date),
        _ => new TagFilter(_filtrTag.Text.Trim())
    };


    private void ZapiszWyszukiwanie()
    {
        var nazwa = _nazwaWyszukiwania.Text.Trim();
        if (nazwa.Length == 0)
        {
            MessageBox.Show(this, "Podaj nazwę wyszukiwania.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var wyszukiwanie = new SavedSearch(nazwa, ZbudujFiltr());
        _zapisane.Items.Add(wyszukiwanie);
        _nazwaWyszukiwania.Clear();
        Wyszukaj(wyszukiwanie);
    }


    private void Wyszukaj(SavedSearch wyszukiwanie)
    {
        _wyniki.BeginUpdate();
        _wyniki.Items.Clear();
        foreach (var x in wyszukiwanie.Run(_root.GetTasks()))
            _wyniki.Items.Add(new WpisZadania(x));
        if (_wyniki.Items.Count == 0)
            _wyniki.Items.Add($"Brak wyników dla „{wyszukiwanie.Name}”.");
        _wyniki.EndUpdate();
    }
}
