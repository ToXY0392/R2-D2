using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using R2.Core;

namespace R2.App;

/// <summary>The file explorer, a page of the drawer. It works without the model.</summary>
public partial class ExplorerPage : UserControl
{
    private const string ListIcon = "M4,7 H5 M9,7 H20 M4,12 H5 M9,12 H20 M4,17 H5 M9,17 H20", GridIcon = "M4,4 H10 V10 H4 Z M14,4 H20 V10 H14 Z M4,14 H10 V20 H4 Z M14,14 H20 V20 H14 Z";

    private readonly Browser _browser = new(UserFolders.Places["Profil"]);
    private readonly DispatcherTimer _refresh = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private readonly DispatcherTimer _drives = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly List<TreeViewItem> _driveNodes = [];
    private FileSystemWatcher? _watcher;
    private SortBy _sort = SortBy.Name;
    private bool _descending, _icons;
    // Raised at every listing, so that a slow folder cannot overwrite the next one.
    private int _listing;
    private bool _readingDrives;
    // The same engine rules and journal as R2, but questions are asked in this page.
    private FileEngine? _engine;
    private TaskCompletionSource<bool>? _asking;
    // True while files are being changed: one operation at a time.
    private bool _busy;
    // Already confirmed for the whole selection.
    private bool _approved;
    // Stops the copy under way.
    private CancellationTokenSource? _stop;
    // Where a press on an item started, until it turns into a drag or is released.
    private Point? _pressed;
    private BrowserItem? _keptSelection;
    // Results of a search are shown instead of the folder, and are not re-read.
    private CancellationTokenSource? _searching;
    private bool _results;
    // Shown at the bottom when nothing, or several items, are selected.
    private string _summary = "";

    public ExplorerPage()
    {
        InitializeComponent();
        foreach (var name in new[] { "Nom", "Date", "Taille", "Type" }) SortBox.Items.Add(name);
        SortBox.SelectedIndex = 0;
        SortBox.SelectionChanged += (_, _) => SortWith((SortBy)SortBox.SelectedIndex, _descending);
        foreach (var name in new[] { "Tous types", "Dossiers", "Images", "Documents", "Audio et vidéo", "Archives" }) KindBox.Items.Add(name);
        foreach (var name in new[] { "Toute date", "24 heures", "7 jours", "30 jours", "1 an" }) DateBox.Items.Add(name);
        KindBox.SelectedIndex = DateBox.SelectedIndex = 0;
        Details.SelectionChanged += (_, _) => ShowProperties();
        Icons.SelectionChanged += (_, _) => ShowProperties();
        ShowView();
        foreach (var (name, path) in UserFolders.Places)
            if (Directory.Exists(path)) Tree.Items.Add(Node(path, name));
        // USB sticks come and go while the page is shown.
        _drives.Tick += (_, _) => { _ = ShowDrivesAsync(); _ = RereadAsync(); };
        // Many changes in a row make one refresh.
        _refresh.Tick += (_, _) => { _refresh.Stop(); _ = ShowAsync(); };
        // An empty folder must still take the keyboard, to paste into it.
        Details.Focusable = Icons.Focusable = true;
        // A hidden page watches nothing, so that a stick can be ejected.
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                _drives.Start();
                _ = ShowDrivesAsync();
                Open(() => { });
                return;
            }
            _refresh.Stop();
            _drives.Stop();
            _watcher?.Dispose();
            _watcher = null;
            _asking?.TrySetResult(false);
        };
    }

    public void Attach(Journal journal, Action<Operation> started) =>
        _engine = new FileEngine(PathGuard.ForCurrentUser(), journal, new WindowsRecycleBin(), Confirm) { Started = started };

    // Every move goes through here: a refusal is written at the bottom and nothing changes.
    private void Open(Action move)
    {
        try { move(); }
        catch (Exception error) when (error is FileRefusedException or IOException or ArgumentException or NotSupportedException)
        {
            Status.Text = error.Message;
            return;
        }
        if (Address.Text != _browser.Current) Say("");
        EndSearch();
        Address.Text = _browser.Current;
        BackKey.IsEnabled = _browser.CanGoBack;
        ForwardKey.IsEnabled = _browser.CanGoForward;
        UpKey.IsEnabled = _browser.CanGoUp;
        Watch();
        _ = ShowAsync();
    }

    private async Task ShowAsync()
    {
        var turn = ++_listing;
        var folder = _browser.Current;
        var (sort, descending, hidden) = (_sort, _descending, HiddenBox.IsChecked == true);
        IReadOnlyList<BrowserItem> items = [];
        string? problem = null;
        try { items = await Task.Run(() => Browser.Read(folder, sort, descending, hidden)); }
        catch (FileRefusedException error) { problem = error.Message; }
        if (turn != _listing || _results) return;
        var selected = Selected().Select(i => i.Path).ToList();
        Show(items, selected);
        _summary = problem ?? (items.Count == 1 ? "1 élément" : items.Count + " éléments");
        ShowProperties();
    }

    private void OnHidden(object sender, RoutedEventArgs e) => _ = ShowAsync();

    // Raised at every preview, so that a slow file cannot overwrite the next one.
    private int _previewing;

    private void OnPreviewBox(object sender, RoutedEventArgs e)
    {
        var on = PreviewBox.IsChecked == true;
        PreviewFrame.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        PreviewColumn.Width = on ? new GridLength(280) : new GridLength(0);
        _ = ShowPreviewAsync();
    }

    private async Task ShowPreviewAsync()
    {
        if (PreviewBox.IsChecked != true) return;
        var turn = ++_previewing;
        PreviewImage.Visibility = Visibility.Collapsed;
        PreviewImage.Source = null;
        PreviewScroll.Visibility = Visibility.Visible;
        if (Selected() is not [var item])
        {
            PreviewText.Text = "";
            return;
        }
        if (item.IsFolder)
        {
            PreviewText.Text = "Dossier";
            return;
        }
        if (Preview.IsImage(item.Path))
        {
            try
            {
                var picture = new System.Windows.Media.Imaging.BitmapImage();
                picture.BeginInit();
                picture.UriSource = new Uri(item.Path);
                picture.DecodePixelWidth = 560;
                picture.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                picture.EndInit();
                PreviewImage.Source = picture;
                PreviewImage.Visibility = Visibility.Visible;
                PreviewScroll.Visibility = Visibility.Collapsed;
            }
            catch (Exception error) when (error is IOException or NotSupportedException or InvalidOperationException or UnauthorizedAccessException)
            {
                PreviewText.Text = "Image illisible.";
            }
            return;
        }
        PreviewText.Text = "…";
        var text = await Task.Run(() => Preview.Text(item.Path));
        if (turn == _previewing) PreviewText.Text = text ?? "Pas d'aperçu pour ce type de fichier.";
    }

    // One selected item: its properties at the bottom; otherwise the count.
    private void ShowProperties()
    {
        _ = ShowPreviewAsync();
        if (_results && Selected().Count != 1) return;
        Status.Text = Selected() is [var item]
            ? item.Path + "  ·  " + (item.IsFolder ? "Dossier" : item.SizeText + " (" + item.Size.ToString("N0") + " octets)") + "  ·  modifié le " + item.Modified.ToString("dd/MM/yyyy HH:mm")
            : _summary;
    }

    private ListBox List => _icons ? Icons : Details;

    private List<BrowserItem> Selected() => List.SelectedItems.Cast<BrowserItem>().ToList();

    private void Show(IReadOnlyList<BrowserItem> items, ICollection<string> selected)
    {
        var focused = List.IsKeyboardFocusWithin;
        Details.ItemsSource = Icons.ItemsSource = items;
        Select(items.Where(i => selected.Contains(i.Path)));
        if (focused) List.Focus();
    }

    private void Select(IEnumerable<BrowserItem> items)
    {
        List.SelectedItems.Clear();
        foreach (var item in items) List.SelectedItems.Add(item);
    }

    private void Watch()
    {
        _watcher?.Dispose();
        _watcher = null;
        // A watcher keeps its drive busy and Windows then refuses to eject it: those folders are read again instead.
        if (!OnSystemDrive(_browser.Current)) return;
        try
        {
            var watcher = new FileSystemWatcher(_browser.Current)
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size | NotifyFilters.LastWrite
            };
            FileSystemEventHandler changed = (_, _) => Dispatcher.BeginInvoke(() => { _refresh.Stop(); _refresh.Start(); });
            watcher.Created += changed;
            watcher.Deleted += changed;
            watcher.Changed += changed;
            watcher.Renamed += (sender, e) => changed(sender, e);
            watcher.EnableRaisingEvents = true;
            _watcher = watcher;
        }
        // A folder Windows refuses to watch is still shown; F5 refreshes it.
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException) { }
    }

    private static bool OnSystemDrive(string folder) =>
        string.Equals(Path.GetPathRoot(folder), Path.GetPathRoot(Environment.SystemDirectory), StringComparison.OrdinalIgnoreCase);

    // Shows the folder again only if something changed in it.
    private async Task RereadAsync()
    {
        var folder = _browser.Current;
        if (_busy || _results || OnSystemDrive(folder) || Details.ItemsSource is not IReadOnlyList<BrowserItem> shown) return;
        var (sort, descending, hidden) = (_sort, _descending, HiddenBox.IsChecked == true);
        try
        {
            var items = await Task.Run(() => Browser.Read(folder, sort, descending, hidden));
            if (folder == _browser.Current && !items.SequenceEqual(shown)) await ShowAsync();
        }
        catch (FileRefusedException) { }
    }

    // Folders of the tree are read only when their branch is opened.
    private TreeViewItem Node(string path, string label)
    {
        var node = new TreeViewItem { Header = label, Tag = path };
        node.Items.Add(null);
        node.Expanded += async (sender, e) =>
        {
            if (e.OriginalSource != sender || node.Items is not [null]) return;
            IReadOnlyList<BrowserItem> items = [];
            try { items = await Task.Run(() => Browser.Read(path)); }
            catch (FileRefusedException error) { Status.Text = error.Message; }
            node.Items.Clear();
            foreach (var folder in items.Where(i => i.IsFolder)) node.Items.Add(Node(folder.Path, folder.Name));
        };
        return node;
    }

    // Read in the background: a stick being mounted can take seconds to answer.
    private async Task ShowDrivesAsync()
    {
        if (_readingDrives) return;
        _readingDrives = true;
        var current = _browser.Current;
        var (drives, lost) = await Task.Run(() => (Browser.Drives(), !Directory.Exists(current)));
        _readingDrives = false;
        foreach (var node in _driveNodes.Where(n => drives.All(d => d.Path != (string)n.Tag)).ToList())
        {
            _driveNodes.Remove(node);
            Tree.Items.Remove(node);
        }
        foreach (var (path, name) in drives)
        {
            if (_driveNodes.Any(n => (string)n.Tag == path)) continue;
            var node = Node(path, name);
            _driveNodes.Add(node);
            Tree.Items.Add(node);
        }
        // The folder being looked at is gone: its stick was pulled out.
        if (lost && current == _browser.Current) Open(() => _browser.Go(UserFolders.Places["Profil"]));
    }

    private void ShowView()
    {
        Details.Visibility = _icons ? Visibility.Collapsed : Visibility.Visible;
        Icons.Visibility = _icons ? Visibility.Visible : Visibility.Collapsed;
        var label = _icons ? "Vue en liste" : "Vue en icônes";
        ViewKey.Tag = Geometry.Parse(_icons ? ListIcon : GridIcon);
        ViewKey.ToolTip = label;
        System.Windows.Automation.AutomationProperties.SetName(ViewKey, label);
    }

    private void SortWith(SortBy by, bool descending)
    {
        (_sort, _descending) = (by, descending);
        SortBox.SelectedIndex = (int)by;
        _ = ShowAsync();
    }

    // A second click on the same column reverses the order.
    private void OnHeader(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not GridViewColumnHeader { Column.Header: string header }) return;
        var by = header switch { "Modifié le" => SortBy.Modified, "Taille" => SortBy.Size, "Type" => SortBy.Type, _ => SortBy.Name };
        SortWith(by, by == _sort && !_descending);
    }

    private void OnTree(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is TreeViewItem { Tag: string path }) Open(() => _browser.Go(path));
    }

    // A folder is entered, a file opens with its usual program.
    private void OnOpen(object sender, RoutedEventArgs e)
    {
        // A double-click on a column title or the scroll bar opens nothing.
        if (e is MouseButtonEventArgs && (e.OriginalSource is not DependencyObject hit || ItemsControl.ContainerFromElement(List, hit) is null)) return;
        if (List.SelectedItem is not BrowserItem item) return;
        if (item.IsFolder) Open(() => _browser.Go(item.Path));
        else
        {
            try { Process.Start(new ProcessStartInfo(item.Path) { UseShellExecute = true }); }
            catch (Exception error) when (error is Win32Exception or FileNotFoundException) { Say(error.Message); }
        }
    }

    private void Say(string message)
    {
        Notice.Text = message;
        Notice.Visibility = message.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    // Shows a question under the list. A name to type is asked when `name` is given.
    private Task<bool> Ask(string question, string yes, string? name = null)
    {
        _asking?.TrySetResult(false);
        var asking = _asking = new TaskCompletionSource<bool>();
        Question.Text = question;
        YesButton.Content = yes;
        Answer.Visibility = name is null ? Visibility.Collapsed : Visibility.Visible;
        Answer.Text = name ?? "";
        Prompt.Visibility = Visibility.Visible;
        if (name is null) YesButton.Focus();
        else
        {
            Dispatcher.BeginInvoke(() =>
            {
                Answer.Focus();
                // The extension stays out of the selection.
                Answer.Select(0, Path.GetFileNameWithoutExtension(name).Length);
            }, DispatcherPriority.Input);
        }
        return Wait();

        async Task<bool> Wait()
        {
            var answer = await asking.Task;
            if (asking == _asking) Prompt.Visibility = Visibility.Collapsed;
            return answer;
        }
    }

    private void OnYes(object sender, RoutedEventArgs e) => _asking?.TrySetResult(true);

    private void OnNo(object sender, RoutedEventArgs e) => _asking?.TrySetResult(false);

    // Called by the engine on a worker thread.
    private bool Confirm(string path) => _approved || Dispatcher.Invoke(() => Ask("Mettre à la Corbeille ?\n" + path, "Mettre à la Corbeille")).Result;

    // Runs file operations off the interface thread, says what was refused, then shows the folder again.
    private async Task Change(Func<FileEngine, IEnumerable<string>> work)
    {
        if (_busy || _engine is not { } engine) return;
        _busy = true;
        Say("En cours…");
        List<string> done = [];
        var message = "";
        try { await Task.Run(() => done.AddRange(work(engine))); }
        catch (Exception error) when (error is FileRefusedException or IOException or UnauthorizedAccessException or OperationCanceledException) { message = error.Message; }
        _busy = false;
        _approved = false;
        Say(message);
        await ShowAsync();
        var made = List.Items.Cast<BrowserItem>().Where(i => done.Contains(i.Path)).ToList();
        if (made.Count > 0)
        {
            Select(made);
            List.ScrollIntoView(made[0]);
        }
        List.Focus();
    }

    private async void OnNewFolder(object sender, RoutedEventArgs e)
    {
        var folder = _browser.Current;
        var proposed = Path.GetFileName(FileEngine.FreeName(folder, "Nouveau dossier", isFolder: true));
        if (!await Ask("Nom du nouveau dossier", "Créer", proposed)) return;
        var name = Answer.Text.Trim();
        await Change(engine => name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            ? throw new FileRefusedException("Nom impossible : " + name)
            : [engine.CreateFolder(Path.Combine(folder, name))]);
    }

    private async void OnCompress(object sender, RoutedEventArgs e)
    {
        var sources = Selected().Select(i => i.Path).ToArray();
        if (sources.Length == 0) return;
        var folder = _browser.Current;
        var stem = sources.Length == 1 ? Path.GetFileNameWithoutExtension(sources[0]) : Path.GetFileName(folder.TrimEnd('\\'));
        var proposed = Path.GetFileName(FileEngine.FreeName(folder, (stem.Length > 0 ? stem : "Archive") + ".zip", isFolder: false));
        if (!await Ask("Nom de l'archive ZIP", "Compresser", proposed)) return;
        var name = Answer.Text.Trim();
        if (!name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) name += ".zip";
        await Change(engine => name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            ? throw new FileRefusedException("Nom impossible : " + name)
            : [engine.Compress(sources, Path.Combine(folder, name))]);
    }

    private async void OnExtract(object sender, RoutedEventArgs e)
    {
        if (Selected() is not [{ IsFolder: false } zip]) return;
        await Change(engine => [engine.Extract(zip.Path)]);
    }

    private async void OnRename(object sender, RoutedEventArgs e)
    {
        if (Selected() is not [var item]) return;
        if (!await Ask("Nouveau nom de " + item.Name, "Renommer", item.Name)) return;
        var name = Answer.Text;
        await Change(engine => [engine.Rename(item.Path, name)]);
    }

    private async void OnRecycle(object sender, RoutedEventArgs e)
    {
        var items = Selected();
        if (items.Count == 0 || _busy) return;
        var what = items.Count == 1 ? items[0].Name : items.Count + " éléments";
        if (!await Ask("Mettre à la Corbeille " + what + " ?", "Mettre à la Corbeille")) return;
        _approved = true;
        await Change(engine =>
        {
            foreach (var item in items) engine.Recycle(item.Path);
            return [];
        });
    }

    private async void OnUndo(object sender, RoutedEventArgs e)
    {
        var message = "";
        await Change(engine =>
        {
            message = engine.Undo();
            return [];
        });
        if (message.Length > 0) Say(message);
    }

    private void OnCopy(object sender, RoutedEventArgs e) => Hold(DragDropEffects.Copy);

    private void OnCut(object sender, RoutedEventArgs e) => Hold(DragDropEffects.Move);

    // The Windows clipboard, so that copy and paste also work with the Windows explorer.
    private void Hold(DragDropEffects effect)
    {
        var items = Selected();
        if (items.Count == 0) return;
        var files = new StringCollection();
        files.AddRange(items.Select(i => i.Path).ToArray());
        var data = new DataObject();
        data.SetFileDropList(files);
        data.SetData("Preferred DropEffect", new MemoryStream(BitConverter.GetBytes((int)effect)));
        try { Clipboard.SetDataObject(data, copy: true); }
        catch (System.Runtime.InteropServices.ExternalException) { Say("Le presse-papiers est occupé, réessayez."); return; }
        Say((items.Count == 1 ? items[0].Name : items.Count + " éléments") + (effect == DragDropEffects.Move ? " à déplacer" : " à copier"));
    }

    private async void OnPaste(object sender, RoutedEventArgs e)
    {
        string[] sources;
        bool move;
        try
        {
            if (!Clipboard.ContainsFileDropList()) return;
            sources = Clipboard.GetFileDropList().Cast<string>().ToArray();
            move = Clipboard.GetData("Preferred DropEffect") is MemoryStream effect && (effect.ToArray()[0] & (byte)DragDropEffects.Move) != 0;
        }
        catch (System.Runtime.InteropServices.ExternalException) { Say("Le presse-papiers est occupé, réessayez."); return; }
        var folder = _browser.Current;
        await Transfer(sources, folder, move);
        // What was moved is no longer there to be pasted again.
        if (move && sources.All(s => !Path.Exists(s))) Clipboard.Clear();
    }

    // Paste and drop: a long copy shows how far it is and can be stopped.
    private async Task Transfer(string[] sources, string folder, bool move)
    {
        if (_busy) return;
        using var stop = _stop = new CancellationTokenSource();
        long total = 0, done = 0;
        var show = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        show.Tick += (_, _) =>
        {
            var written = Interlocked.Read(ref done);
            if (written == 0) return;
            Progress.Visibility = Visibility.Visible;
            Bar.IsIndeterminate = total <= 0;
            if (total > 0) Bar.Value = (double)written / total;
        };
        show.Start();
        try
        {
            await Change(engine =>
            {
                // A move on the same drive writes nothing.
                total = sources.Where(s => !move || !string.Equals(Path.GetPathRoot(s), Path.GetPathRoot(folder), StringComparison.OrdinalIgnoreCase)).Sum(FileEngine.SizeOf);
                return Paste(engine, sources, folder, move, n => Interlocked.Add(ref done, n), stop.Token);
            });
        }
        finally
        {
            show.Stop();
            Progress.Visibility = Visibility.Collapsed;
            _stop = null;
        }
    }

    private void OnStop(object sender, RoutedEventArgs e) => _stop?.Cancel();

    private void OnDragStart(object sender, MouseButtonEventArgs e)
    {
        var list = (ListBox)sender;
        _pressed = null;
        _keptSelection = null;
        if (e.OriginalSource is not DependencyObject hit || ItemsControl.ContainerFromElement(list, hit) is not ListBoxItem { Content: BrowserItem item } row) return;
        _pressed = e.GetPosition(this);
        // Pressing one of several selected items must not drop the others before they are dragged.
        if (e.ClickCount == 1 && Keyboard.Modifiers == ModifierKeys.None && row.IsSelected && list.SelectedItems.Count > 1)
        {
            _keptSelection = item;
            row.Focus();
            e.Handled = true;
        }
    }

    // Released without dragging: only that item stays selected, as usual.
    private void OnDragEnd(object sender, MouseButtonEventArgs e)
    {
        if (_keptSelection is { } item) Select([item]);
        _pressed = null;
        _keptSelection = null;
    }

    private void OnDragMove(object sender, MouseEventArgs e)
    {
        if (_pressed is not { } start || e.LeftButton != MouseButtonState.Pressed) return;
        var moved = e.GetPosition(this) - start;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        _pressed = null;
        _keptSelection = null;
        var paths = Selected().Select(i => i.Path).ToArray();
        if (paths.Length > 0) DragDrop.DoDragDrop((ListBox)sender, new DataObject(DataFormats.FileDrop, paths), DragDropEffects.Copy | DragDropEffects.Move);
    }

    // The folder under the pointer: an item of the list, a branch of the tree, or else the folder shown.
    private string? Target(object sender, DependencyObject? hit)
    {
        if (sender == Tree)
        {
            while (hit is not null and not TreeViewItem) hit = VisualTreeHelper.GetParent(hit is Visual ? hit : LogicalTreeHelper.GetParent(hit)!);
            return (hit as TreeViewItem)?.Tag as string;
        }
        return hit is not null && ItemsControl.ContainerFromElement((ListBox)sender, hit) is ListBoxItem { Content: BrowserItem { IsFolder: true } folder }
            ? folder.Path : _browser.Current;
    }

    // As Windows does: move on the same drive, copy to another one; Ctrl copies, Shift moves.
    private static DragDropEffects EffectFor(DragEventArgs e, string[] sources, string folder)
    {
        if (e.KeyStates.HasFlag(DragDropKeyStates.ControlKey)) return DragDropEffects.Copy;
        if (e.KeyStates.HasFlag(DragDropKeyStates.ShiftKey)) return DragDropEffects.Move;
        return string.Equals(Path.GetPathRoot(sources[0]), Path.GetPathRoot(folder), StringComparison.OrdinalIgnoreCase) ? DragDropEffects.Move : DragDropEffects.Copy;
    }

    private (string[] Sources, string Folder, DragDropEffects Effect)? Plan(object sender, DragEventArgs e)
    {
        if (_busy || e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: > 0 } sources) return null;
        if (Target(sender, e.OriginalSource as DependencyObject) is not { } folder) return null;
        // Onto itself, or moved to where it already is: nothing to do.
        var effect = EffectFor(e, sources, folder) & e.AllowedEffects;
        if (effect == DragDropEffects.None || sources.Contains(folder, StringComparer.OrdinalIgnoreCase)) return null;
        if (effect == DragDropEffects.Move && sources.All(s => folder.Equals(Path.GetDirectoryName(s), StringComparison.OrdinalIgnoreCase))) return null;
        return (sources, folder, effect);
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = Plan(sender, e)?.Effect ?? DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        var drop = Plan(sender, e);
        // The source is told nothing was done, so that it never deletes anything itself.
        e.Effects = DragDropEffects.None;
        e.Handled = true;
        if (drop is var (sources, folder, effect)) await Transfer(sources, folder, effect == DragDropEffects.Move);
    }

    // A taken name gets a number: nothing is ever replaced.
    private static IEnumerable<string> Paste(FileEngine engine, string[] sources, string folder, bool move, Action<long> copied, CancellationToken cancel)
    {
        foreach (var source in sources)
        {
            var from = Path.TrimEndingDirectorySeparator(source);
            if (move && folder.Equals(Path.GetDirectoryName(from), StringComparison.OrdinalIgnoreCase)) continue;
            var to = FileEngine.FreeName(folder, Path.GetFileName(from), Directory.Exists(from));
            cancel.ThrowIfCancellationRequested();
            yield return move ? engine.Move(from, to, copied, cancel) : engine.Copy(from, to, copied, cancel);
        }
    }

    private void OnMenuOpened(object sender, RoutedEventArgs e)
    {
        var count = List.SelectedItems.Count;
        foreach (var item in ((ContextMenu)sender).Items.OfType<MenuItem>())
            item.IsEnabled = !_busy && (string?)item.Tag switch
            {
                "one" => count == 1,
                "some" => count > 0,
                "zip" => Selected() is [{ IsFolder: false } one] && Path.GetExtension(one.Path).Equals(".zip", StringComparison.OrdinalIgnoreCase),
                "paste" => Clipboard.ContainsFileDropList(),
                _ => true
            };
    }

    // A click beside the items gives the list the keyboard.
    private void OnListPressed(object sender, MouseButtonEventArgs e)
    {
        var list = (ListBox)sender;
        if (e.OriginalSource is DependencyObject hit && ItemsControl.ContainerFromElement(list, hit) is null) list.Focus();
    }

    private void OnBack(object sender, RoutedEventArgs e) => Open(_browser.Back);

    private void OnForward(object sender, RoutedEventArgs e) => Open(_browser.Forward);

    private void OnUp(object sender, RoutedEventArgs e) => Open(_browser.Up);

    private void OnView(object sender, RoutedEventArgs e)
    {
        var selected = Selected();
        _icons = !_icons;
        Select(selected);
        ShowView();
    }

    /// <summary>True when Escape belongs to the search (clear it) and must not close the drawer.</summary>
    public bool KeepsEscape => Search.IsKeyboardFocused && (Search.Text.Length > 0 || _results);

    private void EndSearch()
    {
        _searching?.Cancel();
        _searching = null;
        _results = false;
    }

    private async void OnSearch(object sender, KeyEventArgs e)
    {
        var key = e.Key;
        if (key == Key.Escape)
        {
            e.Handled = true;
            Search.Text = "";
            KindBox.SelectedIndex = DateBox.SelectedIndex = 0;
            if (_results)
            {
                EndSearch();
                await ShowAsync();
            }
            return;
        }
        if (key != Key.Enter) return;
        e.Handled = true;
        var kind = (SearchKind)KindBox.SelectedIndex;
        DateTime? since = DateBox.SelectedIndex switch { 1 => DateTime.Now.AddDays(-1), 2 => DateTime.Now.AddDays(-7), 3 => DateTime.Now.AddDays(-30), 4 => DateTime.Now.AddYears(-1), _ => null };
        if (Search.Text.Trim().Length == 0 && kind == SearchKind.All && since is null)
        {
            if (_results)
            {
                EndSearch();
                await ShowAsync();
            }
            return;
        }
        EndSearch();
        var stop = _searching = new CancellationTokenSource();
        _results = true;
        var (folder, query) = (_browser.Current, Search.Text);
        Status.Text = "Recherche en cours…";
        try
        {
            var truncated = false;
            var items = await Task.Run(() => FileSearch.Find(folder, query, kind, since, stop.Token, out truncated), stop.Token);
            Show(items, []);
            Status.Text = (items.Count == 1 ? "1 résultat" : items.Count + " résultats") + (truncated ? " (les plus récents seulement : précise la recherche)" : "");
        }
        catch (OperationCanceledException) { }
    }

    private void OnAddress(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        Open(() => _browser.Go(Address.Text));
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var alt = Keyboard.Modifiers == ModifierKeys.Alt;
        var control = Keyboard.Modifiers == ModifierKeys.Control;
        var inList = List.IsKeyboardFocusWithin;
        if (_asking is { Task.IsCompleted: false } && Prompt.IsKeyboardFocusWithin && key == Key.Enter && Answer.IsKeyboardFocused) OnYes(this, e);
        else if (inList && control && key == Key.C) OnCopy(this, e);
        else if (inList && control && key == Key.X) OnCut(this, e);
        else if (inList && control && key == Key.V) OnPaste(this, e);
        else if (inList && control && key == Key.Z) OnUndo(this, e);
        else if (inList && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && key == Key.N) OnNewFolder(this, e);
        else if (inList && key == Key.F2) OnRename(this, e);
        else if (inList && key == Key.Delete) OnRecycle(this, e);
        else if (alt && key == Key.Left) Open(_browser.Back);
        else if (alt && key == Key.Right) Open(_browser.Forward);
        else if ((alt && key == Key.Up) || (key == Key.Back && Keyboard.FocusedElement is not TextBox)) Open(_browser.Up);
        else if (key == Key.F5)
        {
            EndSearch();
            _ = ShowAsync();
        }
        else if (key == Key.F && control)
        {
            Search.Focus();
            Search.SelectAll();
        }
        else if (key == Key.L && Keyboard.Modifiers == ModifierKeys.Control)
        {
            Address.Focus();
            Address.SelectAll();
        }
        else if (key == Key.Enter && inList) OnOpen(List, e);
        else return;
        e.Handled = true;
    }
}
