using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HostsEditor.Services;

namespace HostsEditor.UI
{
    public class BackupsDialog : Window
    {
        private readonly BackupManager _backupManager;
        private readonly ListBox _backupsListBox;
        private readonly TextBox _previewTextBox;
        private readonly Button _restoreButton;
        private readonly TextBlock _summaryText;

        public string SelectedBackupToRestore { get; private set; }

        public BackupsDialog(BackupManager backupManager)
        {
            _backupManager = backupManager;

            Title = "Hosts File Backups";
            Icon = AppIcon.GetWindowIcon();
            Width = 780;
            Height = 500;
            MinWidth = 640;
            MinHeight = 400;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = (Brush)Application.Current.Resources["WindowBgBrush"];
            FontFamily = new FontFamily("Segoe UI");

            DockPanel root = new DockPanel();
            root.Margin = new Thickness(20);

            // Header
            StackPanel header = new StackPanel();
            header.Margin = new Thickness(0, 0, 0, 14);
            DockPanel.SetDock(header, Dock.Top);

            TextBlock title = new TextBlock();
            title.Text = "Backup Versions";
            title.FontSize = 18;
            title.FontWeight = FontWeights.SemiBold;
            title.Foreground = (Brush)Application.Current.Resources["TextPrimaryBrush"];
            header.Children.Add(title);

            _summaryText = new TextBlock();
            _summaryText.FontSize = 12.5;
            _summaryText.Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"];
            _summaryText.Margin = new Thickness(0, 4, 0, 0);
            _summaryText.TextWrapping = TextWrapping.Wrap;
            header.Children.Add(_summaryText);

            root.Children.Add(header);

            // Footer
            DockPanel footer = new DockPanel();
            footer.Margin = new Thickness(0, 14, 0, 0);
            DockPanel.SetDock(footer, Dock.Bottom);

            Button openFolderBtn = new Button();
            openFolderBtn.Content = "Open Backups Folder";
            openFolderBtn.Style = (Style)Application.Current.Resources["SecondaryButton"];
            openFolderBtn.Click += OnOpenFolderClicked;
            DockPanel.SetDock(openFolderBtn, Dock.Left);
            footer.Children.Add(openFolderBtn);

            StackPanel rightBtns = new StackPanel();
            rightBtns.Orientation = Orientation.Horizontal;
            rightBtns.HorizontalAlignment = HorizontalAlignment.Right;
            DockPanel.SetDock(rightBtns, Dock.Right);

            _restoreButton = new Button();
            _restoreButton.Content = "Restore Selected Backup";
            _restoreButton.Style = (Style)Application.Current.Resources["PrimaryButton"];
            _restoreButton.Margin = new Thickness(0, 0, 8, 0);
            _restoreButton.IsEnabled = false;
            _restoreButton.Click += OnRestoreClicked;
            rightBtns.Children.Add(_restoreButton);

            Button closeBtn = new Button();
            closeBtn.Content = "Close";
            closeBtn.Style = (Style)Application.Current.Resources["SecondaryButton"];
            closeBtn.IsCancel = true;
            closeBtn.MinWidth = 84;
            rightBtns.Children.Add(closeBtn);

            footer.Children.Add(rightBtns);
            root.Children.Add(footer);

            // Main Split Grid
            Grid split = new Grid();
            ColumnDefinition leftCol = new ColumnDefinition();
            leftCol.Width = new GridLength(250);
            ColumnDefinition spacerCol = new ColumnDefinition();
            spacerCol.Width = new GridLength(12);
            ColumnDefinition rightCol = new ColumnDefinition();
            rightCol.Width = new GridLength(1, GridUnitType.Star);
            split.ColumnDefinitions.Add(leftCol);
            split.ColumnDefinitions.Add(spacerCol);
            split.ColumnDefinitions.Add(rightCol);

            // Left backup list card
            Border leftCard = new Border();
            leftCard.Background = (Brush)Application.Current.Resources["SurfaceBrush"];
            leftCard.BorderBrush = (Brush)Application.Current.Resources["BorderBrushLight"];
            leftCard.BorderThickness = new Thickness(1);
            leftCard.CornerRadius = new CornerRadius(8);
            leftCard.Padding = new Thickness(6);

            _backupsListBox = new ListBox();
            _backupsListBox.BorderThickness = new Thickness(0);
            _backupsListBox.Background = Brushes.Transparent;
            _backupsListBox.SelectionChanged += OnBackupSelected;
            leftCard.Child = _backupsListBox;
            Grid.SetColumn(leftCard, 0);
            split.Children.Add(leftCard);

            // Right preview card
            Border rightCard = new Border();
            rightCard.Background = (Brush)Application.Current.Resources["SurfaceBrush"];
            rightCard.BorderBrush = (Brush)Application.Current.Resources["BorderBrushLight"];
            rightCard.BorderThickness = new Thickness(1);
            rightCard.CornerRadius = new CornerRadius(8);
            rightCard.Padding = new Thickness(10);

            DockPanel previewPanel = new DockPanel();
            TextBlock previewTitle = new TextBlock();
            previewTitle.Text = "BACKUP FILE PREVIEW";
            previewTitle.FontSize = 11;
            previewTitle.FontWeight = FontWeights.SemiBold;
            previewTitle.Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"];
            previewTitle.Margin = new Thickness(0, 0, 0, 8);
            DockPanel.SetDock(previewTitle, Dock.Top);
            previewPanel.Children.Add(previewTitle);

            _previewTextBox = new TextBox();
            _previewTextBox.IsReadOnly = true;
            _previewTextBox.FontFamily = new FontFamily("Consolas");
            _previewTextBox.FontSize = 12;
            _previewTextBox.Background = new SolidColorBrush(Color.FromRgb(250, 251, 252));
            _previewTextBox.BorderBrush = (Brush)Application.Current.Resources["BorderBrushLight"];
            _previewTextBox.BorderThickness = new Thickness(1);
            _previewTextBox.Padding = new Thickness(8);
            _previewTextBox.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            _previewTextBox.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            _previewTextBox.AcceptsReturn = true;
            previewPanel.Children.Add(_previewTextBox);

            rightCard.Child = previewPanel;
            Grid.SetColumn(rightCard, 2);
            split.Children.Add(rightCard);

            root.Children.Add(split);
            Content = root;

            LoadBackups();
        }

        private void LoadBackups()
        {
            List<BackupInfo> backups = _backupManager.ListBackups();
            _summaryText.Text = string.Format(
                "Retains up to {0} previous versions before deleting the earliest version. Folder: {1}",
                _backupManager.MaxRetainedBackups,
                _backupManager.BackupDirectory);

            _backupsListBox.Items.Clear();

            if (backups.Count == 0)
            {
                _previewTextBox.Text = "No backups have been created yet.\r\n\r\nA backup copy is automatically created each time you save changes to the hosts file.";
                _restoreButton.IsEnabled = false;
                return;
            }

            for (int i = 0; i < backups.Count; i++)
            {
                BackupInfo b = backups[i];
                ListBoxItem item = new ListBoxItem();
                item.Tag = b;
                item.Padding = new Thickness(10, 8, 10, 8);

                StackPanel sp = new StackPanel();
                TextBlock primary = new TextBlock();
                primary.Text = (i == 0 ? "Latest: " : "Previous: ") + b.DisplayTimestamp;
                primary.FontWeight = FontWeights.SemiBold;
                primary.FontSize = 12.5;
                sp.Children.Add(primary);

                TextBlock meta = new TextBlock();
                meta.Text = string.Format("{0} entries  •  {1}", b.EntryCount, b.DisplaySize);
                meta.FontSize = 11.5;
                meta.Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"];
                meta.Margin = new Thickness(0, 2, 0, 0);
                sp.Children.Add(meta);

                item.Content = sp;
                _backupsListBox.Items.Add(item);
            }

            _backupsListBox.SelectedIndex = 0;
        }

        private void OnBackupSelected(object sender, SelectionChangedEventArgs e)
        {
            ListBoxItem item = _backupsListBox.SelectedItem as ListBoxItem;
            if (item == null || !(item.Tag is BackupInfo))
            {
                _restoreButton.IsEnabled = false;
                _previewTextBox.Text = string.Empty;
                return;
            }

            BackupInfo info = (BackupInfo)item.Tag;
            _previewTextBox.Text = _backupManager.ReadBackupContent(info.FullPath);
            _restoreButton.IsEnabled = true;
        }

        private void OnRestoreClicked(object sender, RoutedEventArgs e)
        {
            ListBoxItem item = _backupsListBox.SelectedItem as ListBoxItem;
            if (item == null || !(item.Tag is BackupInfo)) return;

            BackupInfo info = (BackupInfo)item.Tag;
            MessageBoxResult confirm = MessageBox.Show(
                this,
                string.Format(
                    "Restore the backup from {0}?\n\nYour current hosts file will be backed up first (keeping the 2 most recent backups), and the DNS cache will be flushed.",
                    info.DisplayTimestamp),
                "Confirm Backup Restore",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm == MessageBoxResult.Yes)
            {
                SelectedBackupToRestore = info.FullPath;
                DialogResult = true;
            }
        }

        private void OnOpenFolderClicked(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!Directory.Exists(_backupManager.BackupDirectory))
                {
                    Directory.CreateDirectory(_backupManager.BackupDirectory);
                }
                Process.Start("explorer.exe", _backupManager.BackupDirectory);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not open backups folder: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
