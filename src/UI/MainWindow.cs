using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using HostsEditor.Models;
using HostsEditor.Services;

namespace HostsEditor.UI
{
    public class MainWindow : Window
    {
        private readonly string _hostsFilePath;
        private readonly HostsFileService _hostsService;
        private readonly BackupManager _backupManager;
        private readonly DnsFlushService _dnsFlushService;

        private HostsDocument _document;
        private readonly ObservableCollection<HostsEntry> _entries;
        private ICollectionView _entriesView;
        private bool _isDirty;

        // UI Controls
        private DataGrid _grid;
        private TextBox _searchBox;
        private Button _clearSearchBtn;
        private Button _editBtn;
        private Button _deleteBtn;
        private Button _backupsBtn;
        private Button _saveBtn;
        private CheckBox _autoFlushCheckBox;
        private Border _dirtyBadge;
        private TextBlock _statusText;
        private TextBlock _countsText;

        public MainWindow(string hostsFilePath, string backupDirectory)
        {
            _hostsFilePath = string.IsNullOrWhiteSpace(hostsFilePath)
                ? HostsFileService.DefaultHostsPath
                : hostsFilePath;

            _hostsService = new HostsFileService();
            _backupManager = string.IsNullOrWhiteSpace(backupDirectory)
                ? new BackupManager()
                : new BackupManager(backupDirectory, BackupManager.DefaultMaxRetainedBackups);
            _dnsFlushService = new DnsFlushService();
            _entries = new ObservableCollection<HostsEntry>();

            Title = "Windows Hosts Editor";
            Icon = AppIcon.GetWindowIcon();
            Width = 980;
            Height = 640;
            MinWidth = 760;
            MinHeight = 480;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = (Brush)Application.Current.Resources["WindowBgBrush"];
            FontFamily = new FontFamily("Segoe UI");

            BuildLayout();
            RegisterShortcuts();

            Closing += OnWindowClosing;
            Loaded += delegate
            {
                LoadHostsFile(false);
                UpdateBackupCountBadge();
            };
        }

        private void BuildLayout()
        {
            DockPanel root = new DockPanel();
            root.Margin = new Thickness(18, 16, 18, 14);

            // 1. Header Bar
            DockPanel header = BuildHeaderBar();
            DockPanel.SetDock(header, Dock.Top);
            root.Children.Add(header);

            // 2. Toolbar
            Border toolbarCard = BuildToolbar();
            DockPanel.SetDock(toolbarCard, Dock.Top);
            root.Children.Add(toolbarCard);

            // 3. Footer + Status Bar
            StackPanel bottomArea = BuildBottomBar();
            DockPanel.SetDock(bottomArea, Dock.Bottom);
            root.Children.Add(bottomArea);

            // 4. Main DataGrid Card
            Border gridCard = BuildDataGridCard();
            root.Children.Add(gridCard);

            Content = root;
        }

        private DockPanel BuildHeaderBar()
        {
            DockPanel header = new DockPanel();
            header.Margin = new Thickness(0, 0, 0, 12);

            StackPanel titleRow = new StackPanel();
            titleRow.Orientation = Orientation.Horizontal;
            titleRow.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(titleRow, Dock.Left);

            ImageSource headerIconSrc = AppIcon.GetHeaderIcon();
            if (headerIconSrc != null)
            {
                Image iconImg = new Image();
                iconImg.Source = headerIconSrc;
                iconImg.Width = 38;
                iconImg.Height = 38;
                iconImg.Margin = new Thickness(0, 0, 12, 0);
                iconImg.VerticalAlignment = VerticalAlignment.Center;
                RenderOptions.SetBitmapScalingMode(iconImg, BitmapScalingMode.HighQuality);
                titleRow.Children.Add(iconImg);
            }

            StackPanel titleStack = new StackPanel();
            titleStack.VerticalAlignment = VerticalAlignment.Center;

            TextBlock titleText = new TextBlock();
            titleText.Text = "Windows Hosts Editor";
            titleText.FontSize = 21;
            titleText.FontWeight = FontWeights.SemiBold;
            titleText.Foreground = (Brush)Application.Current.Resources["TextPrimaryBrush"];
            titleStack.Children.Add(titleText);

            TextBlock pathText = new TextBlock();
            pathText.Text = _hostsFilePath;
            pathText.FontFamily = new FontFamily("Consolas");
            pathText.FontSize = 11.5;
            pathText.Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"];
            pathText.Margin = new Thickness(0, 2, 0, 0);
            titleStack.Children.Add(pathText);

            titleRow.Children.Add(titleStack);
            header.Children.Add(titleRow);

            // Right-side status pills
            StackPanel badges = new StackPanel();
            badges.Orientation = Orientation.Horizontal;
            badges.VerticalAlignment = VerticalAlignment.Center;
            badges.HorizontalAlignment = HorizontalAlignment.Right;
            DockPanel.SetDock(badges, Dock.Right);

            // Unsaved changes badge
            _dirtyBadge = new Border();
            _dirtyBadge.Background = (Brush)Application.Current.Resources["WarningBgBrush"];
            _dirtyBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(234, 197, 79));
            _dirtyBadge.BorderThickness = new Thickness(1);
            _dirtyBadge.CornerRadius = new CornerRadius(12);
            _dirtyBadge.Padding = new Thickness(10, 4, 10, 4);
            _dirtyBadge.Margin = new Thickness(0, 0, 8, 0);
            _dirtyBadge.Visibility = Visibility.Collapsed;

            TextBlock dirtyLabel = new TextBlock();
            dirtyLabel.Text = "Unsaved changes";
            dirtyLabel.FontSize = 12;
            dirtyLabel.FontWeight = FontWeights.SemiBold;
            dirtyLabel.Foreground = (Brush)Application.Current.Resources["WarningBrush"];
            _dirtyBadge.Child = dirtyLabel;
            badges.Children.Add(_dirtyBadge);

            // Admin badge
            bool isAdmin = IsRunningAsAdministrator();
            Border adminBadge = new Border();
            adminBadge.Background = isAdmin
                ? (Brush)Application.Current.Resources["SuccessBgBrush"]
                : (Brush)Application.Current.Resources["WarningBgBrush"];
            adminBadge.BorderBrush = isAdmin
                ? new SolidColorBrush(Color.FromRgb(163, 217, 165))
                : new SolidColorBrush(Color.FromRgb(234, 197, 79));
            adminBadge.BorderThickness = new Thickness(1);
            adminBadge.CornerRadius = new CornerRadius(12);
            adminBadge.Padding = new Thickness(10, 4, 10, 4);

            TextBlock adminLabel = new TextBlock();
            adminLabel.Text = isAdmin ? "Administrator" : "Standard User";
            adminLabel.FontSize = 12;
            adminLabel.FontWeight = FontWeights.SemiBold;
            adminLabel.Foreground = isAdmin
                ? (Brush)Application.Current.Resources["SuccessBrush"]
                : (Brush)Application.Current.Resources["WarningBrush"];
            adminBadge.Child = adminLabel;
            badges.Children.Add(adminBadge);

            if (!isAdmin)
            {
                Button elevateBtn = new Button();
                elevateBtn.Content = "Restart as Admin";
                elevateBtn.Style = (Style)Application.Current.Resources["SecondaryButton"];
                elevateBtn.Margin = new Thickness(8, 0, 0, 0);
                elevateBtn.Padding = new Thickness(10, 4, 10, 4);
                elevateBtn.FontSize = 12;
                elevateBtn.Click += delegate { RestartAsAdministrator(); };
                badges.Children.Add(elevateBtn);
            }

            header.Children.Add(badges);
            return header;
        }

        private Border BuildToolbar()
        {
            Border card = new Border();
            card.Background = (Brush)Application.Current.Resources["SurfaceBrush"];
            card.BorderBrush = (Brush)Application.Current.Resources["BorderBrushLight"];
            card.BorderThickness = new Thickness(1);
            card.CornerRadius = new CornerRadius(8);
            card.Padding = new Thickness(10, 8, 10, 8);
            card.Margin = new Thickness(0, 0, 0, 12);

            DockPanel bar = new DockPanel();
            bar.LastChildFill = true;

            // Left CRUD buttons
            StackPanel leftTools = new StackPanel();
            leftTools.Orientation = Orientation.Horizontal;
            DockPanel.SetDock(leftTools, Dock.Left);

            Button addBtn = new Button();
            addBtn.Content = "+ Add Entry";
            addBtn.Style = (Style)Application.Current.Resources["PrimaryButton"];
            addBtn.ToolTip = "Add a new hosts entry (Ctrl+N)";
            addBtn.Margin = new Thickness(0, 0, 6, 0);
            addBtn.Click += delegate { AddEntry(); };
            leftTools.Children.Add(addBtn);

            _editBtn = new Button();
            _editBtn.Content = "Edit";
            _editBtn.Style = (Style)Application.Current.Resources["SecondaryButton"];
            _editBtn.ToolTip = "Edit selected entry and its comment (Enter)";
            _editBtn.Margin = new Thickness(0, 0, 6, 0);
            _editBtn.IsEnabled = false;
            _editBtn.Click += delegate { EditSelectedEntry(); };
            leftTools.Children.Add(_editBtn);

            _deleteBtn = new Button();
            _deleteBtn.Content = "Delete";
            _deleteBtn.Style = (Style)Application.Current.Resources["DangerButton"];
            _deleteBtn.ToolTip = "Delete selected entry (Del)";
            _deleteBtn.Margin = new Thickness(0, 0, 12, 0);
            _deleteBtn.IsEnabled = false;
            _deleteBtn.Click += delegate { DeleteSelectedEntry(); };
            leftTools.Children.Add(_deleteBtn);

            bar.Children.Add(leftTools);

            // Right utility buttons
            StackPanel rightTools = new StackPanel();
            rightTools.Orientation = Orientation.Horizontal;
            DockPanel.SetDock(rightTools, Dock.Right);

            _backupsBtn = new Button();
            _backupsBtn.Content = "Backups (0/2)";
            _backupsBtn.Style = (Style)Application.Current.Resources["SecondaryButton"];
            _backupsBtn.ToolTip = "View or restore retained backup versions (keeps 2 previous versions)";
            _backupsBtn.Margin = new Thickness(12, 0, 6, 0);
            _backupsBtn.Click += delegate { OpenBackupsDialog(); };
            rightTools.Children.Add(_backupsBtn);

            Button reloadBtn = new Button();
            reloadBtn.Content = "Reload";
            reloadBtn.Style = (Style)Application.Current.Resources["SecondaryButton"];
            reloadBtn.ToolTip = "Reload hosts file from disk (F5)";
            reloadBtn.Margin = new Thickness(0, 0, 6, 0);
            reloadBtn.Click += delegate { ReloadWithConfirmation(); };
            rightTools.Children.Add(reloadBtn);

            Button flushBtn = new Button();
            flushBtn.Content = "Flush DNS";
            flushBtn.Style = (Style)Application.Current.Resources["SecondaryButton"];
            flushBtn.ToolTip = "Flush Windows DNS resolver cache immediately";
            flushBtn.Click += delegate { FlushDnsNow(); };
            rightTools.Children.Add(flushBtn);

            bar.Children.Add(rightTools);

            // Center Search Box
            Grid searchContainer = new Grid();
            searchContainer.VerticalAlignment = VerticalAlignment.Center;

            _searchBox = new TextBox();
            _searchBox.Style = (Style)Application.Current.Resources["ModernTextBox"];
            _searchBox.Padding = new Thickness(9, 5, 28, 5);
            _searchBox.ToolTip = "Filter entries by IP address, hostname, or comment (Ctrl+F)";
            _searchBox.TextChanged += OnSearchTextChanged;
            searchContainer.Children.Add(_searchBox);

            TextBlock placeholder = new TextBlock();
            placeholder.Text = "Filter by IP, hostname, or comment...";
            placeholder.Foreground = new SolidColorBrush(Color.FromRgb(145, 152, 163));
            placeholder.FontSize = 12.5;
            placeholder.Margin = new Thickness(11, 0, 28, 0);
            placeholder.VerticalAlignment = VerticalAlignment.Center;
            placeholder.IsHitTestVisible = false;
            searchContainer.Children.Add(placeholder);

            _clearSearchBtn = new Button();
            _clearSearchBtn.Content = "x";
            _clearSearchBtn.Width = 22;
            _clearSearchBtn.Height = 22;
            _clearSearchBtn.HorizontalAlignment = HorizontalAlignment.Right;
            _clearSearchBtn.VerticalAlignment = VerticalAlignment.Center;
            _clearSearchBtn.Margin = new Thickness(0, 0, 5, 0);
            _clearSearchBtn.Background = Brushes.Transparent;
            _clearSearchBtn.BorderThickness = new Thickness(0);
            _clearSearchBtn.Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"];
            _clearSearchBtn.FontWeight = FontWeights.Bold;
            _clearSearchBtn.Cursor = Cursors.Hand;
            _clearSearchBtn.Visibility = Visibility.Collapsed;
            _clearSearchBtn.Click += delegate { _searchBox.Text = string.Empty; _searchBox.Focus(); };
            searchContainer.Children.Add(_clearSearchBtn);

            _searchBox.TextChanged += delegate
            {
                bool empty = string.IsNullOrEmpty(_searchBox.Text);
                placeholder.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
                _clearSearchBtn.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            };

            bar.Children.Add(searchContainer);
            card.Child = bar;
            return card;
        }

        private Border BuildDataGridCard()
        {
            Border card = new Border();
            card.Background = (Brush)Application.Current.Resources["SurfaceBrush"];
            card.BorderBrush = (Brush)Application.Current.Resources["BorderBrushLight"];
            card.BorderThickness = new Thickness(1);
            card.CornerRadius = new CornerRadius(8);
            card.ClipToBounds = true;

            _grid = new DataGrid();
            _grid.Style = (Style)Application.Current.Resources["ModernDataGrid"];
            _grid.ColumnHeaderStyle = (Style)Application.Current.Resources["ModernColumnHeader"];
            _grid.RowStyle = (Style)Application.Current.Resources["ModernDataGridRow"];
            _grid.CellStyle = (Style)Application.Current.Resources["ModernDataGridCell"];

            // Column 1: Active toggle checkbox
            DataGridTemplateColumn activeCol = new DataGridTemplateColumn();
            activeCol.Header = "Active";
            activeCol.Width = new DataGridLength(68);
            activeCol.CanUserResize = false;

            FrameworkElementFactory checkFactory = new FrameworkElementFactory(typeof(CheckBox));
            Binding enabledBinding = new Binding("IsEnabled");
            enabledBinding.Mode = BindingMode.TwoWay;
            enabledBinding.UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged;
            checkFactory.SetBinding(CheckBox.IsCheckedProperty, enabledBinding);
            checkFactory.SetValue(CheckBox.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            checkFactory.SetValue(CheckBox.VerticalAlignmentProperty, VerticalAlignment.Center);
            checkFactory.SetValue(CheckBox.CursorProperty, Cursors.Hand);
            checkFactory.AddHandler(CheckBox.ClickEvent, new RoutedEventHandler(OnEntryEnabledToggled));

            DataTemplate activeTemplate = new DataTemplate();
            activeTemplate.VisualTree = checkFactory;
            activeCol.CellTemplate = activeTemplate;
            _grid.Columns.Add(activeCol);

            // Column 2: IP Address
            DataGridTextColumn ipCol = new DataGridTextColumn();
            ipCol.Header = "IP Address";
            ipCol.Binding = new Binding("IpAddress");
            ipCol.Width = new DataGridLength(175);
            Style ipStyle = new Style(typeof(TextBlock));
            ipStyle.Setters.Add(new Setter(TextBlock.FontFamilyProperty, new FontFamily("Consolas")));
            ipStyle.Setters.Add(new Setter(TextBlock.FontSizeProperty, 13.0));
            ipStyle.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center));
            ipCol.ElementStyle = ipStyle;
            _grid.Columns.Add(ipCol);

            // Column 3: Hostname(s)
            DataGridTextColumn hostCol = new DataGridTextColumn();
            hostCol.Header = "Hostname(s)";
            hostCol.Binding = new Binding("Hostnames");
            hostCol.Width = new DataGridLength(1.2, DataGridLengthUnitType.Star);
            Style hostStyle = new Style(typeof(TextBlock));
            hostStyle.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold));
            hostStyle.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center));
            hostStyle.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis));
            hostCol.ElementStyle = hostStyle;
            _grid.Columns.Add(hostCol);

            // Column 4: Comment
            DataGridTextColumn commentCol = new DataGridTextColumn();
            commentCol.Header = "Comment";
            commentCol.Binding = new Binding("Comment");
            commentCol.Width = new DataGridLength(1.4, DataGridLengthUnitType.Star);
            Style commentStyle = new Style(typeof(TextBlock));
            commentStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty, (Brush)Application.Current.Resources["TextSecondaryBrush"]));
            commentStyle.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center));
            commentStyle.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis));
            commentCol.ElementStyle = commentStyle;
            _grid.Columns.Add(commentCol);

            // Bind ObservableCollection via CollectionView for live filtering
            _entriesView = CollectionViewSource.GetDefaultView(_entries);
            _entriesView.Filter = FilterEntry;
            _grid.ItemsSource = _entriesView;

            _grid.SelectionChanged += delegate
            {
                bool hasSelection = _grid.SelectedItem is HostsEntry;
                _editBtn.IsEnabled = hasSelection;
                _deleteBtn.IsEnabled = hasSelection;
            };

            _grid.MouseDoubleClick += delegate(object sender, MouseButtonEventArgs e)
            {
                // Ignore double-click on column headers or checkboxes
                DependencyObject dep = e.OriginalSource as DependencyObject;
                while (dep != null)
                {
                    if (dep is CheckBox) return;
                    if (dep is DataGridRow)
                    {
                        EditSelectedEntry();
                        return;
                    }
                    dep = VisualTreeHelper.GetParent(dep);
                }
            };

            _grid.PreviewKeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter && _grid.SelectedItem is HostsEntry)
                {
                    e.Handled = true;
                    EditSelectedEntry();
                }
                else if (e.Key == Key.Delete && _grid.SelectedItem is HostsEntry)
                {
                    e.Handled = true;
                    DeleteSelectedEntry();
                }
            };

            // Context menu
            ContextMenu menu = new ContextMenu();
            MenuItem editItem = new MenuItem();
            editItem.Header = "Edit Entry / Comment...";
            editItem.Click += delegate { EditSelectedEntry(); };
            menu.Items.Add(editItem);

            MenuItem toggleItem = new MenuItem();
            toggleItem.Header = "Toggle Active / Disabled";
            toggleItem.Click += delegate { ToggleSelectedEntry(); };
            menu.Items.Add(toggleItem);

            MenuItem dupItem = new MenuItem();
            dupItem.Header = "Duplicate Entry";
            dupItem.Click += delegate { DuplicateSelectedEntry(); };
            menu.Items.Add(dupItem);

            menu.Items.Add(new Separator());

            MenuItem copyIpItem = new MenuItem();
            copyIpItem.Header = "Copy IP Address";
            copyIpItem.Click += delegate
            {
                HostsEntry selected = _grid.SelectedItem as HostsEntry;
                if (selected != null) Clipboard.SetText(selected.IpAddress);
            };
            menu.Items.Add(copyIpItem);

            MenuItem copyHostItem = new MenuItem();
            copyHostItem.Header = "Copy Hostname(s)";
            copyHostItem.Click += delegate
            {
                HostsEntry selected = _grid.SelectedItem as HostsEntry;
                if (selected != null) Clipboard.SetText(selected.Hostnames);
            };
            menu.Items.Add(copyHostItem);

            menu.Items.Add(new Separator());

            MenuItem deleteItem = new MenuItem();
            deleteItem.Header = "Delete Entry";
            deleteItem.Click += delegate { DeleteSelectedEntry(); };
            menu.Items.Add(deleteItem);

            _grid.ContextMenu = menu;
            card.Child = _grid;
            return card;
        }

        private StackPanel BuildBottomBar()
        {
            StackPanel container = new StackPanel();
            container.Margin = new Thickness(0, 12, 0, 0);

            // Primary Save Action Row
            Border actionBar = new Border();
            actionBar.Background = (Brush)Application.Current.Resources["SurfaceBrush"];
            actionBar.BorderBrush = (Brush)Application.Current.Resources["BorderBrushLight"];
            actionBar.BorderThickness = new Thickness(1);
            actionBar.CornerRadius = new CornerRadius(8);
            actionBar.Padding = new Thickness(14, 10, 14, 10);

            DockPanel dock = new DockPanel();

            StackPanel leftInfo = new StackPanel();
            leftInfo.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(leftInfo, Dock.Left);

            _countsText = new TextBlock();
            _countsText.FontSize = 12.5;
            _countsText.FontWeight = FontWeights.SemiBold;
            _countsText.Foreground = (Brush)Application.Current.Resources["TextPrimaryBrush"];
            leftInfo.Children.Add(_countsText);

            _statusText = new TextBlock();
            _statusText.FontSize = 12;
            _statusText.Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"];
            _statusText.Margin = new Thickness(0, 2, 0, 0);
            _statusText.Text = "Ready.";
            leftInfo.Children.Add(_statusText);

            dock.Children.Add(leftInfo);

            StackPanel saveGroup = new StackPanel();
            saveGroup.Orientation = Orientation.Horizontal;
            saveGroup.VerticalAlignment = VerticalAlignment.Center;
            saveGroup.HorizontalAlignment = HorizontalAlignment.Right;
            DockPanel.SetDock(saveGroup, Dock.Right);

            _autoFlushCheckBox = new CheckBox();
            _autoFlushCheckBox.Content = "Flush DNS after saving";
            _autoFlushCheckBox.IsChecked = true;
            _autoFlushCheckBox.VerticalAlignment = VerticalAlignment.Center;
            _autoFlushCheckBox.Margin = new Thickness(0, 0, 14, 0);
            _autoFlushCheckBox.FontSize = 12.5;
            _autoFlushCheckBox.Checked += delegate { UpdateSaveButtonText(); };
            _autoFlushCheckBox.Unchecked += delegate { UpdateSaveButtonText(); };
            saveGroup.Children.Add(_autoFlushCheckBox);

            _saveBtn = new Button();
            _saveBtn.Content = "Save & Flush DNS";
            _saveBtn.Style = (Style)Application.Current.Resources["PrimaryButton"];
            _saveBtn.Padding = new Thickness(18, 8, 18, 8);
            _saveBtn.ToolTip = "Create backup (retaining 2 previous versions), save hosts file, and flush DNS (Ctrl+S)";
            _saveBtn.Click += delegate { SaveChanges(); };
            saveGroup.Children.Add(_saveBtn);

            dock.Children.Add(saveGroup);
            actionBar.Child = dock;
            container.Children.Add(actionBar);

            return container;
        }

        private void RegisterShortcuts()
        {
            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (Keyboard.Modifiers == ModifierKeys.Control)
                {
                    if (e.Key == Key.N)
                    {
                        e.Handled = true;
                        AddEntry();
                    }
                    else if (e.Key == Key.S)
                    {
                        e.Handled = true;
                        SaveChanges();
                    }
                    else if (e.Key == Key.F)
                    {
                        e.Handled = true;
                        _searchBox.Focus();
                        _searchBox.SelectAll();
                    }
                }
                else if (e.Key == Key.F5)
                {
                    e.Handled = true;
                    ReloadWithConfirmation();
                }
            };
        }

        private void UpdateSaveButtonText()
        {
            _saveBtn.Content = (_autoFlushCheckBox.IsChecked == true)
                ? "Save & Flush DNS"
                : "Save Changes";
        }

        private void LoadHostsFile(bool showReloadStatus)
        {
            try
            {
                _document = _hostsService.Load(_hostsFilePath);
                _entries.Clear();
                foreach (HostsEntry entry in _document.GetEntries())
                {
                    _entries.Add(entry);
                }

                SetDirty(false);
                UpdateCounts();

                if (showReloadStatus)
                {
                    SetStatus(string.Format("Reloaded hosts file at {0}.", DateTime.Now.ToString("HH:mm:ss")), false);
                }
                else
                {
                    SetStatus("Loaded hosts file. Backups retain up to 2 previous versions before removing the earliest.", false);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    string.Format("Could not load hosts file '{0}':\n\n{1}", _hostsFilePath, ex.Message),
                    "Load Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private bool FilterEntry(object obj)
        {
            HostsEntry entry = obj as HostsEntry;
            if (entry == null) return false;

            string query = (_searchBox != null ? _searchBox.Text : string.Empty).Trim();
            if (string.IsNullOrEmpty(query)) return true;

            return entry.IpAddress.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || entry.Hostnames.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                || entry.Comment.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            if (_entriesView != null)
            {
                _entriesView.Refresh();
            }
        }

        private void OnEntryEnabledToggled(object sender, RoutedEventArgs e)
        {
            SetDirty(true);
            UpdateCounts();
        }

        private void AddEntry()
        {
            EntryDialog dlg = new EntryDialog(null);
            dlg.Owner = this;
            if (dlg.ShowDialog() == true && dlg.ResultEntry != null)
            {
                _document.AddEntry(dlg.ResultEntry);
                _entries.Add(dlg.ResultEntry);
                _grid.SelectedItem = dlg.ResultEntry;
                _grid.ScrollIntoView(dlg.ResultEntry);
                SetDirty(true);
                UpdateCounts();
                SetStatus(string.Format("Added entry: {0} -> {1} (remember to save).", dlg.ResultEntry.IpAddress, dlg.ResultEntry.Hostnames), false);
            }
        }

        private void EditSelectedEntry()
        {
            HostsEntry selected = _grid.SelectedItem as HostsEntry;
            if (selected == null) return;

            EntryDialog dlg = new EntryDialog(selected);
            dlg.Owner = this;
            if (dlg.ShowDialog() == true && dlg.ResultEntry != null)
            {
                selected.IsEnabled = dlg.ResultEntry.IsEnabled;
                selected.IpAddress = dlg.ResultEntry.IpAddress;
                selected.Hostnames = dlg.ResultEntry.Hostnames;
                selected.Comment = dlg.ResultEntry.Comment;

                _entriesView.Refresh();
                SetDirty(true);
                UpdateCounts();
                SetStatus(string.Format("Updated entry: {0} -> {1} (remember to save).", selected.IpAddress, selected.Hostnames), false);
            }
        }

        private void ToggleSelectedEntry()
        {
            HostsEntry selected = _grid.SelectedItem as HostsEntry;
            if (selected == null) return;

            selected.IsEnabled = !selected.IsEnabled;
            SetDirty(true);
            UpdateCounts();
        }

        private void DuplicateSelectedEntry()
        {
            HostsEntry selected = _grid.SelectedItem as HostsEntry;
            if (selected == null) return;

            HostsEntry copy = selected.Clone();
            EntryDialog dlg = new EntryDialog(copy);
            dlg.Title = "Duplicate Hosts Entry";
            dlg.Owner = this;
            if (dlg.ShowDialog() == true && dlg.ResultEntry != null)
            {
                _document.AddEntry(dlg.ResultEntry);
                _entries.Add(dlg.ResultEntry);
                _grid.SelectedItem = dlg.ResultEntry;
                _grid.ScrollIntoView(dlg.ResultEntry);
                SetDirty(true);
                UpdateCounts();
            }
        }

        private void DeleteSelectedEntry()
        {
            HostsEntry selected = _grid.SelectedItem as HostsEntry;
            if (selected == null) return;

            MessageBoxResult confirm = MessageBox.Show(
                this,
                string.Format("Delete this hosts entry?\n\nIP: {0}\nHostname(s): {1}{2}",
                    selected.IpAddress,
                    selected.Hostnames,
                    string.IsNullOrEmpty(selected.Comment) ? string.Empty : "\nComment: " + selected.Comment),
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm == MessageBoxResult.Yes)
            {
                _document.RemoveEntry(selected);
                _entries.Remove(selected);
                SetDirty(true);
                UpdateCounts();
                SetStatus(string.Format("Deleted entry: {0} ({1}) (remember to save).", selected.Hostnames, selected.IpAddress), false);
            }
        }

        private bool SaveChanges()
        {
            try
            {
                // Step 1: Create backup copy and prune earliest if more than 2 retained
                BackupResult backupResult = _backupManager.CreateBackup(_hostsFilePath);

                // Step 2: Save updated hosts file
                _hostsService.Save(_hostsFilePath, _document);

                SetDirty(false);
                UpdateBackupCountBadge();

                string backupNote = backupResult.CreatedBackupPath != null
                    ? string.Format("Backup saved ({0}/{1} retained{2}).",
                        backupResult.RetainedCount,
                        _backupManager.MaxRetainedBackups,
                        backupResult.DeletedBackupPaths.Count > 0 ? ", oldest removed" : string.Empty)
                    : "Hosts file created.";

                // Step 3: Flush DNS if enabled
                if (_autoFlushCheckBox.IsChecked == true)
                {
                    DnsFlushResult dnsResult = _dnsFlushService.FlushDns();
                    if (dnsResult.Success)
                    {
                        SetStatus(string.Format(
                            "Saved at {0}. {1} DNS cache flushed.",
                            DateTime.Now.ToString("HH:mm:ss"),
                            backupNote), false);
                    }
                    else
                    {
                        SetStatus(string.Format(
                            "Saved at {0}. {1} Warning: DNS flush failed ({2}).",
                            DateTime.Now.ToString("HH:mm:ss"),
                            backupNote,
                            dnsResult.Message), true);
                    }
                }
                else
                {
                    SetStatus(string.Format(
                        "Saved at {0}. {1}",
                        DateTime.Now.ToString("HH:mm:ss"),
                        backupNote), false);
                }

                return true;
            }
            catch (UnauthorizedAccessException)
            {
                MessageBoxResult res = MessageBox.Show(
                    this,
                    "Administrator permission is required to modify the Windows hosts file.\n\nWould you like to restart Windows Hosts Editor as Administrator?",
                    "Administrator Permission Required",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (res == MessageBoxResult.Yes)
                {
                    RestartAsAdministrator();
                }
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "Failed to save hosts file:\n\n" + ex.Message,
                    "Save Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                SetStatus("Save failed: " + ex.Message, true);
                return false;
            }
        }

        private void FlushDnsNow()
        {
            DnsFlushResult result = _dnsFlushService.FlushDns();
            if (result.Success)
            {
                SetStatus(string.Format(
                    "DNS cache flushed at {0} ({1}).",
                    DateTime.Now.ToString("HH:mm:ss"),
                    result.Method), false);
            }
            else
            {
                SetStatus("DNS flush failed: " + result.Message, true);
                MessageBox.Show(this, result.Message, "Flush DNS Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OpenBackupsDialog()
        {
            BackupsDialog dlg = new BackupsDialog(_backupManager);
            dlg.Owner = this;
            if (dlg.ShowDialog() == true && !string.IsNullOrEmpty(dlg.SelectedBackupToRestore))
            {
                try
                {
                    BackupResult br = _backupManager.RestoreBackup(dlg.SelectedBackupToRestore, _hostsFilePath);
                    LoadHostsFile(false);
                    UpdateBackupCountBadge();

                    DnsFlushResult dns = _dnsFlushService.FlushDns();
                    string dnsMsg = dns.Success ? "DNS cache flushed." : ("DNS flush warning: " + dns.Message);
                    SetStatus(string.Format(
                        "Restored backup at {0} ({1}/{2} backups retained). {3}",
                        DateTime.Now.ToString("HH:mm:ss"),
                        br.RetainedCount,
                        _backupManager.MaxRetainedBackups,
                        dnsMsg), !dns.Success);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        this,
                        "Could not restore backup:\n\n" + ex.Message,
                        "Restore Failed",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
        }

        private void ReloadWithConfirmation()
        {
            if (_isDirty)
            {
                MessageBoxResult res = MessageBox.Show(
                    this,
                    "You have unsaved changes. Reload from disk and discard them?",
                    "Discard Unsaved Changes?",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (res != MessageBoxResult.Yes) return;
            }

            LoadHostsFile(true);
            UpdateBackupCountBadge();
        }

        private void OnWindowClosing(object sender, CancelEventArgs e)
        {
            if (!_isDirty) return;

            MessageBoxResult res = MessageBox.Show(
                this,
                "You have unsaved changes to the hosts file.\n\nDo you want to save before exiting?",
                "Unsaved Changes",
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            if (res == MessageBoxResult.Cancel)
            {
                e.Cancel = true;
            }
            else if (res == MessageBoxResult.Yes)
            {
                if (!SaveChanges())
                {
                    e.Cancel = true;
                }
            }
        }

        private void SetDirty(bool dirty)
        {
            _isDirty = dirty;
            _dirtyBadge.Visibility = dirty ? Visibility.Visible : Visibility.Collapsed;
            Title = dirty ? "Windows Hosts Editor *" : "Windows Hosts Editor";
        }

        private void UpdateCounts()
        {
            int total = _entries.Count;
            int active = 0;
            foreach (HostsEntry e in _entries)
            {
                if (e.IsEnabled) active++;
            }
            int disabled = total - active;
            _countsText.Text = string.Format(
                "{0} {1} ({2} active, {3} disabled)",
                total,
                total == 1 ? "entry" : "entries",
                active,
                disabled);
        }

        private void UpdateBackupCountBadge()
        {
            int count = _backupManager.ListBackups().Count;
            _backupsBtn.Content = string.Format("Backups ({0}/{1})", count, _backupManager.MaxRetainedBackups);
        }

        private void SetStatus(string message, bool isError)
        {
            _statusText.Text = message;
            _statusText.Foreground = isError
                ? (Brush)Application.Current.Resources["DangerBrush"]
                : (Brush)Application.Current.Resources["TextSecondaryBrush"];
        }

        public static bool IsRunningAsAdministrator()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        private void RestartAsAdministrator()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                ProcessStartInfo psi = new ProcessStartInfo(exePath);
                psi.Verb = "runas";
                psi.UseShellExecute = true;
                Process.Start(psi);
                _isDirty = false;
                Application.Current.Shutdown();
            }
            catch (Win32Exception)
            {
                // User cancelled UAC prompt
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not restart as Administrator: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
