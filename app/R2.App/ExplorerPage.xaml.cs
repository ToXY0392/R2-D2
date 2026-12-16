using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using R2.Core;

namespace R2.App;

/// <summary>The file explorer, a page of the drawer: it only reads, and works without the model.</summary>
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

    public ExplorerPage()
    {
        InitializeComponent();
        foreach (var name in new[] { "Nom", "Date", "Taille", "Type" }) SortBox.Items.Add(name);
        SortBox.SelectedIndex = 0;
        SortBox.SelectionChanged += (_, _) => SortWith((SortBy)SortBox.SelectedIndex, _descending);
        ShowView();
        foreach (var (name, path) in UserFolders.Places)
            if (Directory.Exists(path)) Tree.Items.Add(Node(path, name));
        // USB sticks come and go while the page is shown.
        _drives.Tick += (_, _) => _ = ShowDrivesAsync();
        // Many changes in a row make one refresh.
        _refresh.Tick += (_, _) => { _refresh.Stop(); _ = ShowAsync(); };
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
        };
    }

    // Every move goes through here: a refusal is written at the bottom and nothing changes.
    private void Open(Action move)
    {
        try { move(); }
        catch (Exception error) when (error is FileRefusedException or IOException or ArgumentException or NotSupportedException)
        {
            Status.Text = error.Message;
            return;
        }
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
        var (sort, descending) = (_sort, _descending);
        IReadOnlyList<BrowserItem> items = [];
        string? problem = null;
        try { items = await Task.Run(() => Browser.Read(folder, sort, descending)); }
        catch (FileRefusedException error) { problem = error.Message; }
        if (turn != _listing) return;
        var selected = (_icons ? Icons : (ListBox)Details).SelectedItem is BrowserItem item ? item.Path : null;
        Details.ItemsSource = Icons.ItemsSource = items;
        Details.SelectedItem = Icons.SelectedItem = items.FirstOrDefault(i => i.Path == selected);
        Status.Text = problem ?? (items.Count == 1 ? "1 élément" : items.Count + " éléments");
    }

    private void Watch()
    {
        _watcher?.Dispose();
        _watcher = null;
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

    // Files are opened in the next part (7b).
    private void OnOpen(object sender, RoutedEventArgs e)
    {
        if (((ListBox)sender).SelectedItem is BrowserItem { IsFolder: true } folder) Open(() => _browser.Go(folder.Path));
    }

    private void OnBack(object sender, RoutedEventArgs e) => Open(_browser.Back);

    private void OnForward(object sender, RoutedEventArgs e) => Open(_browser.Forward);

    private void OnUp(object sender, RoutedEventArgs e) => Open(_browser.Up);

    private void OnView(object sender, RoutedEventArgs e)
    {
        var selected = (_icons ? Icons : (ListBox)Details).SelectedItem;
        _icons = !_icons;
        Details.SelectedItem = Icons.SelectedItem = selected;
        ShowView();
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
        var list = _icons ? Icons : (ListBox)Details;
        if (alt && key == Key.Left) Open(_browser.Back);
        else if (alt && key == Key.Right) Open(_browser.Forward);
        else if ((alt && key == Key.Up) || (key == Key.Back && !Address.IsKeyboardFocused)) Open(_browser.Up);
        else if (key == Key.F5) _ = ShowAsync();
        else if (key == Key.L && Keyboard.Modifiers == ModifierKeys.Control)
        {
            Address.Focus();
            Address.SelectAll();
        }
        else if (key == Key.Enter && list.IsKeyboardFocusWithin) OnOpen(list, e);
        else return;
        e.Handled = true;
    }
}
