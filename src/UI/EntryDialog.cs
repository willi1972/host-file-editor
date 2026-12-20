using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using HostsEditor.Models;

namespace HostsEditor.UI
{
    public class EntryDialog : Window
    {
        private readonly CheckBox _enabledCheckBox;
        private readonly TextBox _ipTextBox;
        private readonly TextBox _hostnamesTextBox;
        private readonly TextBox _commentTextBox;
        private readonly TextBlock _previewText;
        private readonly Border _errorBanner;
        private readonly TextBlock _errorText;

        public HostsEntry ResultEntry { get; private set; }

        public EntryDialog(HostsEntry existingEntry)
        {
            bool isEdit = existingEntry != null;
            Title = isEdit ? "Edit Hosts Entry" : "Add Hosts Entry";
            Icon = AppIcon.GetWindowIcon();
            Width = 520;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = (Brush)Application.Current.Resources["WindowBgBrush"];
            FontFamily = new FontFamily("Segoe UI");

            StackPanel root = new StackPanel();
            root.Margin = new Thickness(20);

            TextBlock heading = new TextBlock();
            heading.Text = isEdit ? "Edit Hosts Entry" : "Add New Hosts Entry";
            heading.FontSize = 18;
            heading.FontWeight = FontWeights.SemiBold;
            heading.Foreground = (Brush)Application.Current.Resources["TextPrimaryBrush"];
            heading.Margin = new Thickness(0, 0, 0, 14);
            root.Children.Add(heading);

            // Validation error banner
            _errorBanner = new Border();
            _errorBanner.Background = (Brush)Application.Current.Resources["DangerBgBrush"];
            _errorBanner.BorderBrush = (Brush)Application.Current.Resources["DangerBrush"];
            _errorBanner.BorderThickness = new Thickness(1);
            _errorBanner.CornerRadius = new CornerRadius(5);
            _errorBanner.Padding = new Thickness(10, 8, 10, 8);
            _errorBanner.Margin = new Thickness(0, 0, 0, 12);
            _errorBanner.Visibility = Visibility.Collapsed;

            _errorText = new TextBlock();
            _errorText.Foreground = (Brush)Application.Current.Resources["DangerBrush"];
            _errorText.FontSize = 12.5;
            _errorText.TextWrapping = TextWrapping.Wrap;
            _errorBanner.Child = _errorText;
            root.Children.Add(_errorBanner);

            // Card container
            Border card = new Border();
            card.Background = (Brush)Application.Current.Resources["SurfaceBrush"];
            card.BorderBrush = (Brush)Application.Current.Resources["BorderBrushLight"];
            card.BorderThickness = new Thickness(1);
            card.CornerRadius = new CornerRadius(8);
            card.Padding = new Thickness(16);

            StackPanel form = new StackPanel();

            // Enabled checkbox
            _enabledCheckBox = new CheckBox();
            _enabledCheckBox.Content = "Entry is active (uncheck to keep commented out in hosts file)";
            _enabledCheckBox.IsChecked = isEdit ? existingEntry.IsEnabled : true;
            _enabledCheckBox.FontSize = 13;
            _enabledCheckBox.Margin = new Thickness(0, 0, 0, 14);
            _enabledCheckBox.Checked += delegate { UpdatePreview(); };
            _enabledCheckBox.Unchecked += delegate { UpdatePreview(); };
            form.Children.Add(_enabledCheckBox);

            // IP Address label + presets
            DockPanel ipHeader = new DockPanel();
            ipHeader.Margin = new Thickness(0, 0, 0, 5);

            TextBlock ipLabel = CreateFieldLabel("IP Address");
            DockPanel.SetDock(ipLabel, Dock.Left);
            ipHeader.Children.Add(ipLabel);

            StackPanel presets = new StackPanel();
            presets.Orientation = Orientation.Horizontal;
            presets.HorizontalAlignment = HorizontalAlignment.Right;
            DockPanel.SetDock(presets, Dock.Right);

            presets.Children.Add(CreatePresetButton("127.0.0.1"));
            presets.Children.Add(CreatePresetButton("::1"));
            presets.Children.Add(CreatePresetButton("0.0.0.0"));
            ipHeader.Children.Add(presets);
            form.Children.Add(ipHeader);

            _ipTextBox = new TextBox();
            _ipTextBox.Style = (Style)Application.Current.Resources["ModernTextBox"];
            _ipTextBox.FontFamily = new FontFamily("Consolas");
            _ipTextBox.Text = isEdit ? existingEntry.IpAddress : "127.0.0.1";
            _ipTextBox.Margin = new Thickness(0, 0, 0, 12);
            _ipTextBox.TextChanged += delegate { HideError(); UpdatePreview(); };
            form.Children.Add(_ipTextBox);

            // Hostname(s)
            form.Children.Add(CreateFieldLabel("Hostname(s)"));
            _hostnamesTextBox = new TextBox();
            _hostnamesTextBox.Style = (Style)Application.Current.Resources["ModernTextBox"];
            _hostnamesTextBox.Text = isEdit ? existingEntry.Hostnames : string.Empty;
            _hostnamesTextBox.Margin = new Thickness(0, 5, 0, 3);
            _hostnamesTextBox.TextChanged += delegate { HideError(); UpdatePreview(); };
            form.Children.Add(_hostnamesTextBox);

            TextBlock hostHint = new TextBlock();
            hostHint.Text = "Separate multiple hostnames with spaces (e.g. myapp.local www.myapp.local)";
            hostHint.FontSize = 11.5;
            hostHint.Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"];
            hostHint.Margin = new Thickness(0, 0, 0, 12);
            form.Children.Add(hostHint);

            // Comment
            form.Children.Add(CreateFieldLabel("Comment (optional)"));
            _commentTextBox = new TextBox();
            _commentTextBox.Style = (Style)Application.Current.Resources["ModernTextBox"];
            _commentTextBox.Text = isEdit ? existingEntry.Comment : string.Empty;
            _commentTextBox.Margin = new Thickness(0, 5, 0, 3);
            _commentTextBox.TextChanged += delegate { UpdatePreview(); };
            form.Children.Add(_commentTextBox);

            TextBlock commentHint = new TextBlock();
            commentHint.Text = "Saved inline as '# your comment' next to this entry.";
            commentHint.FontSize = 11.5;
            commentHint.Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"];
            commentHint.Margin = new Thickness(0, 0, 0, 14);
            form.Children.Add(commentHint);

            // Live line preview
            TextBlock previewLabel = new TextBlock();
            previewLabel.Text = "HOSTS FILE LINE PREVIEW";
            previewLabel.FontSize = 10.5;
            previewLabel.FontWeight = FontWeights.SemiBold;
            previewLabel.Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"];
            previewLabel.Margin = new Thickness(0, 0, 0, 4);
            form.Children.Add(previewLabel);

            Border previewBox = new Border();
            previewBox.Background = new SolidColorBrush(Color.FromRgb(245, 247, 250));
            previewBox.BorderBrush = (Brush)Application.Current.Resources["BorderBrushLight"];
            previewBox.BorderThickness = new Thickness(1);
            previewBox.CornerRadius = new CornerRadius(5);
            previewBox.Padding = new Thickness(10, 8, 10, 8);

            _previewText = new TextBlock();
            _previewText.FontFamily = new FontFamily("Consolas");
            _previewText.FontSize = 12.5;
            _previewText.Foreground = (Brush)Application.Current.Resources["TextPrimaryBrush"];
            _previewText.TextWrapping = TextWrapping.Wrap;
            previewBox.Child = _previewText;
            form.Children.Add(previewBox);

            card.Child = form;
            root.Children.Add(card);

            // Footer buttons
            StackPanel buttons = new StackPanel();
            buttons.Orientation = Orientation.Horizontal;
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            buttons.Margin = new Thickness(0, 16, 0, 0);

            Button cancelButton = new Button();
            cancelButton.Content = "Cancel";
            cancelButton.Style = (Style)Application.Current.Resources["SecondaryButton"];
            cancelButton.IsCancel = true;
            cancelButton.MinWidth = 88;
            cancelButton.Margin = new Thickness(0, 0, 8, 0);
            buttons.Children.Add(cancelButton);

            Button okButton = new Button();
            okButton.Content = isEdit ? "Update Entry" : "Add Entry";
            okButton.Style = (Style)Application.Current.Resources["PrimaryButton"];
            okButton.IsDefault = true;
            okButton.MinWidth = 110;
            okButton.Click += OnSaveClicked;
            buttons.Children.Add(okButton);

            root.Children.Add(buttons);
            Content = root;

            Loaded += delegate
            {
                if (isEdit)
                {
                    _hostnamesTextBox.Focus();
                    _hostnamesTextBox.SelectAll();
                }
                else
                {
                    _hostnamesTextBox.Focus();
                }
                UpdatePreview();
            };

            KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Escape)
                {
                    DialogResult = false;
                }
            };
        }

        private TextBlock CreateFieldLabel(string text)
        {
            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.FontSize = 12.5;
            tb.FontWeight = FontWeights.SemiBold;
            tb.Foreground = (Brush)Application.Current.Resources["TextPrimaryBrush"];
            tb.VerticalAlignment = VerticalAlignment.Center;
            return tb;
        }

        private Button CreatePresetButton(string ipValue)
        {
            Button btn = new Button();
            btn.Content = ipValue;
            btn.Style = (Style)Application.Current.Resources["ChipButton"];
            btn.Margin = new Thickness(4, 0, 0, 0);
            btn.ToolTip = "Fill " + ipValue;
            btn.Click += delegate
            {
                _ipTextBox.Text = ipValue;
                _hostnamesTextBox.Focus();
            };
            return btn;
        }

        private void HideError()
        {
            _errorBanner.Visibility = Visibility.Collapsed;
        }

        private void ShowError(string message)
        {
            _errorText.Text = message;
            _errorBanner.Visibility = Visibility.Visible;
        }

        private void UpdatePreview()
        {
            bool enabled = _enabledCheckBox.IsChecked == true;
            string ip = string.IsNullOrWhiteSpace(_ipTextBox.Text) ? "<ip-address>" : _ipTextBox.Text.Trim();
            string hosts = string.IsNullOrWhiteSpace(_hostnamesTextBox.Text)
                ? "<hostname>"
                : HostsEntry.NormalizeHostnames(_hostnamesTextBox.Text);
            string comment = HostsEntry.NormalizeComment(_commentTextBox.Text);

            HostsEntry previewEntry = new HostsEntry(enabled, ip, hosts, comment);
            _previewText.Text = previewEntry.FormatLine();
            _previewText.Foreground = enabled
                ? (Brush)Application.Current.Resources["TextPrimaryBrush"]
                : (Brush)Application.Current.Resources["TextSecondaryBrush"];
        }

        private void OnSaveClicked(object sender, RoutedEventArgs e)
        {
            string ip = _ipTextBox.Text;
            string hostnames = _hostnamesTextBox.Text;
            string error = HostsEntry.Validate(ip, hostnames);

            if (error != null)
            {
                ShowError(error);
                return;
            }

            ResultEntry = new HostsEntry(
                _enabledCheckBox.IsChecked == true,
                ip,
                hostnames,
                _commentTextBox.Text);

            DialogResult = true;
        }
    }
}
