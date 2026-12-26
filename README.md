# Notatki i zadania

Projekt na ZTP. Aplikacja okienkowa (C#, WinForms), w której można trzymać notatki i zadania w jednym miejscu, grupować je w projekty, pilnować terminów i zależności między zadaniami oraz widzieć, ile z projektu jest już zrobione.

Autorzy: Oliwia Łankiewicz, Helena Kiśluk, Hubert Parzych

<p align="center"><img src="img/aplikacja.gif" width="846" alt="Aplikacja nie pozwala zacząć zadania, dopóki nie skończy się zadanie, od którego ono zależy. Po zakończeniu pierwszego postęp projektu rośnie do 50%"></p>

Zadanie z zależnością da się zacząć dopiero wtedy, gdy poprzednie jest skończone.

## Co umie aplikacja

- dodawanie notatek, zadań i podprojektów, każdy element ma kategorię i tagi,
- zadanie ma termin, priorytet (Low / Medium / High) i status (Todo, InProgress, Done),
- zadanie może zależeć od innych zadań i nie da się go rozpocząć, dopóki tamte nie są skończone,
- filtrowanie zadań po tagu, statusie albo terminie i zapisywanie wyszukiwań pod nazwą,
- historia zmian statusów i przypomnienia o zbliżających się terminach,
- postęp projektu (procent skończonych zadań), zaległe zadania są oznaczone na czerwono, skończone na szaro.

## Diagram

Diagram klas z najważniejszymi elementami. Kolory odpowiadają tym z prezentacji: niebieski to elementy projektu, zielony stany zadania, fioletowy obserwatorzy, żółty filtry.

```mermaid
classDiagram
    direction TB

    class IWorkItem {
        <<interface>>
        +Title: string
        +Category: string
        +Tags: List~string~
        +GetTasks() List~TaskItem~
    }
    class Project {
        -_children: List~IWorkItem~
        +Add(item)
        +Remove(item)
        +GetTasks() List~TaskItem~
        +GetProgress() double
    }
    class Note {
        +Content: string
        +Edit(text)
        +GetTasks() List~TaskItem~
    }
    class TaskItem {
        +DueDate: DateTime?
        +Priority: Priority
        +State: ITaskState
        -_dependsOn: List~TaskItem~
        -_observers: List~ITaskObserver~
        +Start()
        +Complete()
        +SetState(state)
        +CanStart() bool
        +IsDone() bool
        +IsOverdue(today) bool
        +AddDependency(task)
        +Attach(observer)
        +Detach(observer)
        -Notify()
    }
    class Priority {
        <<enumeration>>
        Low
        Medium
        High
    }

    class ITaskState {
        <<interface>>
        +Start(task)
        +Complete(task)
        +GetName() string
    }
    class TodoState {
        +Start(task)
        +Complete(task)
        +GetName() string
    }
    class InProgressState {
        +Start(task)
        +Complete(task)
        +GetName() string
    }
    class DoneState {
        +Start(task)
        +Complete(task)
        +GetName() string
    }

    class ITaskObserver {
        <<interface>>
        +OnTaskChanged(task)
    }
    class ChangeLog {
        +Entries: IReadOnlyList~string~
        +OnTaskChanged(task)
        +GetEntries() List~string~
    }
    class Notifier {
        -_daysBefore: int
        +OnTaskChanged(task)
    }

    class ITaskFilter {
        <<interface>>
        +Matches(task) bool
    }
    class StatusFilter {
        -_stateName: string
        +Matches(task) bool
    }
    class TagFilter {
        -_tag: string
        +Matches(task) bool
    }
    class DeadlineFilter {
        -_before: DateTime
        +Matches(task) bool
    }
    class SavedSearch {
        +Name: string
        +Filter: ITaskFilter
        +Run(tasks) List~TaskItem~
    }

    IWorkItem <|.. Project
    IWorkItem <|.. Note
    IWorkItem <|.. TaskItem
    Project *-- "0..*" IWorkItem : children
    TaskItem --> "0..*" TaskItem : dependsOn
    TaskItem --> Priority

    TaskItem o-- "1" ITaskState
    ITaskState <|.. TodoState
    ITaskState <|.. InProgressState
    ITaskState <|.. DoneState

    TaskItem o-- "0..*" ITaskObserver
    ITaskObserver <|.. ChangeLog
    ITaskObserver <|.. Notifier

    SavedSearch o-- "1" ITaskFilter
    TaskItem <.. ITaskFilter : Matches
    ITaskFilter <|.. StatusFilter
    ITaskFilter <|.. TagFilter
    ITaskFilter <|.. DeadlineFilter

    style IWorkItem fill:#dae8fc,color:#000,stroke:#555
    style Project fill:#dae8fc,color:#000,stroke:#555
    style Note fill:#dae8fc,color:#000,stroke:#555
    style TaskItem fill:#dae8fc,color:#000,stroke:#555
    style ITaskState fill:#d5e8d4,color:#000,stroke:#555
    style TodoState fill:#d5e8d4,color:#000,stroke:#555
    style InProgressState fill:#d5e8d4,color:#000,stroke:#555
    style DoneState fill:#d5e8d4,color:#000,stroke:#555
    style ITaskObserver fill:#e1d5e7,color:#000,stroke:#555
    style ChangeLog fill:#e1d5e7,color:#000,stroke:#555
    style Notifier fill:#e1d5e7,color:#000,stroke:#555
    style ITaskFilter fill:#fff2cc,color:#000,stroke:#555
    style StatusFilter fill:#fff2cc,color:#000,stroke:#555
    style TagFilter fill:#fff2cc,color:#000,stroke:#555
    style DeadlineFilter fill:#fff2cc,color:#000,stroke:#555
    style SavedSearch fill:#fff2cc,color:#000,stroke:#555
    style Priority fill:#f5f5f5,color:#000,stroke:#555
```

Na diagramie nie ma GUI. `MainForm` korzysta z wszystkich tych klas, a do tego sam jest obserwatorem zadań (odświeża widok po każdej zmianie).

Struktura katalogów:

```
Domain/      IWorkItem, Project, Note, TaskItem, Priority
States/      ITaskState, TodoState, InProgressState, DoneState
Observers/   ITaskObserver, ChangeLog, Notifier
Filtering/   ITaskFilter, StatusFilter, TagFilter, DeadlineFilter, SavedSearch
Gui/         MainForm, ItemDialog
Program.cs   punkt wejścia
```

## Decyzje projektowe

### 1. Projekt jako drzewo elementów (Composite)

**Problem.** W projekcie mają leżeć obok siebie zadania i notatki, a docelowo też podprojekty. Chcieliśmy móc policzyć postęp projektu albo wyciągnąć z niego wszystkie zadania bez pisania osobnej pętli dla każdego typu elementu.

**Wektor zmian.** Nowe rodzaje elementów w projekcie, np. checklisty, załączniki. Podprojekty już działają.

**Rozwiązanie.** `Project`, `TaskItem` i `Note` implementują wspólny interfejs `IWorkItem`. Projekt trzyma po prostu listę `IWorkItem`. Najważniejsza jest metoda `GetTasks()`: zadanie zwraca samo siebie, notatka pustą listę, a projekt zbiera wyniki od swoich dzieci. Dzięki temu `GetProgress()` to dwie linijki i działa też dla zagnieżdżonych podprojektów.

**Dlaczego tak.** Rozważaliśmy osobne listy `List<Task>` i `List<Note>` w klasie `Project`. Na początku byłoby prościej, ale każdy nowy typ elementu albo zagnieżdżanie wymagałoby zmian w `Project`. Teraz nowy typ elementu wystarczy, że zaimplementuje `IWorkItem`.

**Konsekwencje.**
- (+) Jedna obsługa dla wszystkich elementów. GUI buduje drzewo jedną rekurencyjną metodą.
- (+) Podprojekty dostaliśmy praktycznie za darmo.
- (-) Notatka musi mieć `GetTasks()`, które nic nie robi (zwraca pustą listę).
- (-) Kod, który potrzebuje konkretnego typu (np. formularz szczegółów), i tak musi sprawdzać `is TaskItem` / `is Note`.

**W kodzie:**
- interfejs: [Domain/IWorkItem.cs](Domain/IWorkItem.cs)
- kompozyt: [Domain/Project.cs:24](Domain/Project.cs#L24) (`GetTasks`), [Domain/Project.cs:26](Domain/Project.cs#L26) (`GetProgress`)
- liście: [Domain/TaskItem.cs:57](Domain/TaskItem.cs#L57), [Domain/Note.cs:21](Domain/Note.cs#L21)
- użycie: rekurencyjne budowanie drzewa w [Gui/MainForm.cs:279](Gui/MainForm.cs#L279), usuwanie całej gałęzi w [Gui/MainForm.cs:441](Gui/MainForm.cs#L441)

### 2. Statusy zadania jako obiekty (State)

**Problem.** Zadanie przechodzi przez etapy Todo, InProgress i Done. To, co robią „Rozpocznij” i „Zakończ”, zależy od etapu, a niektóre przejścia powinny być zablokowane (np. rozpoczęcie zadania, którego zależności nie są skończone).

**Wektor zmian.** Nowe statusy, np. Blocked albo InReview, i zmiana reguł przejść między nimi.

**Rozwiązanie.** `TaskItem` trzyma aktualny obiekt `ITaskState` i przekazuje mu wywołania `Start()` i `Complete()`. To stan decyduje, czy i na jaki stan przejść, i ustawia go przez `task.SetState(...)`. Obecne przejścia:

| Stan | Start() | Complete() |
|---|---|---|
| Todo | InProgress (tylko gdy `CanStart()`) | Done |
| InProgress | nic | Done |
| Done | InProgress (ponowne otwarcie) | nic |

**Dlaczego tak.** Alternatywą był enum `TaskStatus` i `switch` w klasie zadania. Przy trzech statusach bez reguł to by wystarczyło, ale u nas Todo ma już warunek z zależnościami, a nowe statusy dokładałyby kolejne gałęzie w każdej metodzie. Teraz reguły jednego stanu są w jednym pliku.

**Konsekwencje.**
- (+) W `TaskItem` nie ma żadnego `switch` po statusach. Nowy status to nowa klasa.
- (+) `SetState` to jedno miejsce, przez które przechodzi każda zmiana statusu, więc tam podpięliśmy powiadamianie obserwatorów.
- (-) Więcej małych klas.
- (-) Inne części kodu porównują nazwę stanu jako string (`IsDone()`, `StatusFilter`), więc zmiana nazwy stanu wymaga poprawek w kilku miejscach.
- (-) `TodoState.Complete()` pozwala zamknąć zadanie od razu, bez sprawdzania zależności. Na razie zostawiliśmy to świadomie, ale jest to miejsce do poprawy.

**W kodzie:**
- interfejs: [States/ITaskState.cs](States/ITaskState.cs)
- stany: [States/TodoState.cs](States/TodoState.cs), [States/InProgressState.cs](States/InProgressState.cs), [States/DoneState.cs](States/DoneState.cs)
- delegowanie w zadaniu: [Domain/TaskItem.cs:33-41](Domain/TaskItem.cs#L33-L41)
- nowe zadanie zawsze startuje od `TodoState`: [Gui/ItemDialog.cs:104](Gui/ItemDialog.cs#L104)

### 3. Reakcje na zmiany zadań (Observer)

**Problem.** Po zmianie statusu zadania kilka rzeczy ma się stać samo: wpis do historii, ewentualne przypomnienie o terminie, odświeżenie okna. Nie chcieliśmy, żeby `TaskItem` wiedział o historii, przypomnieniach czy WinForms.

**Wektor zmian.** Nowe automatyczne akcje, np. wysyłanie powiadomień, statystyki, automatyzacje przy zmianie statusu.

**Rozwiązanie.** `TaskItem` ma listę `ITaskObserver` i w `Notify()` wywołuje `OnTaskChanged(this)` na każdym z nich. Obserwatorami są `ChangeLog` (dopisuje wpis z godziną i nowym stanem), `Notifier` (sprawdza, czy do terminu zostało mniej niż `daysBefore` dni) i samo okno `MainForm`. Okno podpina wszystkie trzy przy dodawaniu zadania i odpina przy usuwaniu.

**Dlaczego tak.** Mogliśmy wywoływać `changeLog.Add(...)` i `notifier.Check(...)` bezpośrednio w `TaskItem`. Przy dwóch odbiorcach byłoby szybciej, ale domena zależałaby od konkretnych klas, a trzeciego odbiorcy (GUI) nie dałoby się dodać bez zmiany zadania.

**Konsekwencje.**
- (+) Nową reakcję dodaje się jedną klasą i jednym `Attach`, bez ruszania `TaskItem`.
- (+) `Notifier` nie wie nic o GUI, dostaje tylko funkcję do wypisania tekstu, więc da się go użyć też w konsoli.
- (-) Patrząc na `TaskItem`, nie widać, co się uruchomi po zmianie. Trzeba szukać, kto robi `Attach`.
- (-) Powiadomienie idzie tylko przy zmianie stanu. Zmiana terminu czy priorytetu go nie wywołuje, dlatego GUI woła `Notifier` ręcznie po zapisaniu zmian.

**W kodzie:**
- interfejs: [Observers/ITaskObserver.cs](Observers/ITaskObserver.cs)
- `ChangeLog`: [Observers/ChangeLog.cs](Observers/ChangeLog.cs)
- `Notifier`: [Observers/Notifier.cs](Observers/Notifier.cs)
- podmiot: [Domain/TaskItem.cs:45-55](Domain/TaskItem.cs#L45-L55)
- podpinanie i odpinanie: [Gui/MainForm.cs:392](Gui/MainForm.cs#L392), [Gui/MainForm.cs:457-462](Gui/MainForm.cs#L457-L462)
- okno jako obserwator: [Gui/MainForm.cs:68](Gui/MainForm.cs#L68)

### 4. Filtry i zapisane wyszukiwania (Strategy)

**Problem.** Użytkownik chce filtrować zadania po różnych kryteriach i zapisywać ulubione wyszukiwania. Nie chcieliśmy jednej metody `Search(...)` z kilkunastoma opcjonalnymi parametrami.

**Wektor zmian.** Nowe kryteria (priorytet, tekst w tytule, zależności) i łączenie kilku warunków w jeden filtr.

**Rozwiązanie.** Każde kryterium to osobna klasa z metodą `Matches(TaskItem): bool`. `SavedSearch` trzyma nazwę i jeden filtr, a `Run(tasks)` zwraca pasujące zadania. Zapisane wyszukiwanie przechowuje obiekt filtra, więc po ponownym uruchomieniu działa na aktualnej liście zadań.

**Dlaczego tak.** Metody z wieloma parametrami nie dałoby się wygodnie zapisać jako gotowego wyszukiwania. Filtr jako obiekt da się trzymać na liście, wymienić i uruchomić drugi raz. Bieżące, niezapisane wyszukiwanie w GUI to też `SavedSearch`, tylko z nazwą „Bieżące”, więc jest jedna ścieżka kodu.

**Konsekwencje.**
- (+) Nowe kryterium to nowa klasa, `SavedSearch` i reszta zostają bez zmian.
- (+) Filtr łączony (np. AND kilku filtrów) można dopisać jako kolejny `ITaskFilter`, który trzyma listę innych filtrów.
- (-) Przy wielu kryteriach przybywa drobnych klas.
- (-) GUI musi wiedzieć, jaki filtr zbudować z pól formularza (`switch` w `ZbudujFiltr`), więc nowy filtr wymaga też zmiany w oknie.

**W kodzie:**
- interfejs: [Filtering/ITaskFilter.cs](Filtering/ITaskFilter.cs)
- filtry: [Filtering/StatusFilter.cs](Filtering/StatusFilter.cs), [Filtering/TagFilter.cs](Filtering/TagFilter.cs), [Filtering/DeadlineFilter.cs](Filtering/DeadlineFilter.cs)
- kontekst: [Filtering/SavedSearch.cs:16](Filtering/SavedSearch.cs#L16)
- wybór filtra w GUI: [Gui/MainForm.cs:513](Gui/MainForm.cs#L513)

### 5. Zależności między zadaniami

**Problem.** Często jedno zadanie można zacząć dopiero po skończeniu innego. Aplikacja ma to pilnować, a nie tylko pokazywać.

**Wektor zmian.** Bardziej rozbudowany harmonogram: wykrywanie cykli w zależnościach, automatyczne przesuwanie terminów.

**Rozwiązanie.** `TaskItem` ma listę poprzedników `_dependsOn` i metodę `CanStart()`, która sprawdza, czy wszystkie są skończone. `TodoState.Start()` sprawdza `CanStart()` i rzuca `InvalidOperationException`, jeśli nie. GUI łapie ten wyjątek i pokazuje komunikat. Lista jest prywatna, na zewnątrz wystawiamy tylko `IReadOnlyList`, a dodaje się przez `AddDependency()`.

Dodatkowo GUI nie pozwala usunąć zadania (ani projektu, który je zawiera), jeśli zależą od niego inne zadania.

**Dlaczego tak.** Reguła siedzi w modelu, a nie w oknie, więc nie da się jej obejść, wywołując `task.Start()` z innego miejsca.

**Konsekwencje.**
- (+) Zadanie samo pilnuje swoich reguł.
- (-) `TaskItem` ma przez to więcej pól i metod.
- (-) Nie wykrywamy cykli (A zależy od B, B od A). W GUI zależności wybiera się tylko spośród istniejących zadań, więc cyklu nie da się tam utworzyć, ale z kodu już tak.

**W kodzie:**
- [Domain/TaskItem.cs:25-27](Domain/TaskItem.cs#L25-L27) (`AddDependency`, `CanStart`)
- [States/TodoState.cs:9-15](States/TodoState.cs#L9-L15) (blokada startu)
- [Gui/MainForm.cs:469](Gui/MainForm.cs#L469) (obsługa wyjątku), [Gui/MainForm.cs:441-453](Gui/MainForm.cs#L441-L453) (blokada usuwania)

## Rzeczy specyficzne dla C# i .NET

- **WinForms bez designera.** Całe okno jest budowane w kodzie (`TableLayoutPanel`, `SplitContainer`, `FlowLayoutPanel`), nie ma plików `.Designer.cs`. Łatwiej było to czytać i scalać w gicie.
- **`TreeNode.Tag` trzyma obiekt domeny.** Każdy węzeł drzewa ma w `Tag` swój `IWorkItem`, więc po kliknięciu od razu mamy obiekt i nie trzeba nic mapować. Szukanie węzła po obiekcie idzie przez `ReferenceEquals`.
- **Okno jako obserwator.** `MainForm` dziedziczy po `Form` i implementuje `ITaskObserver`. W C# klasa ma jedną klasę bazową, ale może implementować dowolnie wiele interfejsów, więc to nic nie kosztuje.
- **`Action<string>` zamiast osobnego interfejsu.** `Notifier` dostaje w konstruktorze delegat do wypisywania (domyślnie `Console.WriteLine`). GUI przekazuje metodę, która dopisuje tekst do listy przypomnień.
- **LINQ.** `Project.GetTasks()` to `SelectMany` po dzieciach, `CanStart()` to `All`, `SavedSearch.Run` to `Where(Filter.Matches)` z przekazaną metodą zamiast lambdy.
- **Wyrażenia kolekcji i nullable.** Używamy `[]` z C# 12 do pustych list, a projekt ma włączone `Nullable`, stąd `DateTime?` dla terminu (zadanie może go nie mieć).
- **Kolekcje tylko do odczytu.** `Project.Children` i `TaskItem.DependsOn` są wystawione jako `IReadOnlyList`, żeby nie dało się dodać dziecka albo zależności z pominięciem metod klasy.
- **`switch` z dopasowaniem wzorców.** W GUI etykiety i opisy w drzewie wybieramy przez `el switch { Project p => ..., Note n => ..., TaskItem t => ... }`.
- **`record` do list.** `WpisZadania` to `record`, który opakowuje zadanie i nadpisuje `ToString()`, bo `ListBox` i `CheckedListBox` wyświetlają właśnie `ToString()`.
- **`EnableWindowsTargeting`.** Dzięki temu projekt kompiluje się też na macOS/Linuksie, ale uruchomić da się go tylko na Windowsie.

## Uruchomienie

Wymagania: Windows i .NET 10 SDK.

```
git clone <adres repozytorium>
cd NotesAndTasksApp
dotnet run
```

Można też otworzyć `NotesAndTasksApp.csproj` w Visual Studio albo Riderze i uruchomić normalnie.

## Jak używać

Po starcie aplikacja ma przykładowy „Projekt semestralny” z jedną notatką i dwoma zadaniami. Drugie zadanie zależy od pierwszego.

- **Drzewo po lewej.** Przyciski na dole dodają notatkę, zadanie albo podprojekt do zaznaczonego projektu (lub do projektu, w którym jest zaznaczony element). „Usuń” usuwa zaznaczony element.
- **Szczegóły po prawej.** Tu można zmienić kategorię, tagi (po przecinku), priorytet, termin i treść notatki, a potem kliknąć „Zapisz zmiany”. Przyciski „Rozpocznij” i „Zakończ” zmieniają status zadania. Jeśli zadanie ma nieskończone zależności, pojawi się komunikat i status się nie zmieni.
- **Zakładki na dole:**
  - *Historia zmian*: każda zmiana statusu z godziną,
  - *Przypomnienia*: zadania, którym zostały najwyżej 2 dni do terminu,
  - *Wyszukiwanie*: wybierz typ filtra (Tag, Status, Termin do), ustaw wartość i kliknij „Szukaj”. Żeby zapisać wyszukiwanie, wpisz nazwę i kliknij „Zapisz wyszukiwanie”. Dwuklik na zapisanym uruchamia je jeszcze raz, dwuklik na wyniku pokazuje zadanie w drzewie.
- **Pasek na dole** pokazuje postęp całego projektu.

Dane są tylko w pamięci, po zamknięciu okna znikają.

## Wkład członków zespołu


