using System.Windows;
using System.Windows.Controls;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using MapiReader.Services;
using MapiReader.Models;

namespace MapiReader;

public partial class MainWindow : Window
{
    private ObservableCollection<string> _selectedFiles = new();
    private ObservableCollection<MapiProperty> _properties = new();
    private CancellationTokenSource? _cancellationTokenSource;

    public MainWindow()
    {
        InitializeComponent();
        FileListBox.ItemsSource = _selectedFiles;
        PropertiesGrid.ItemsSource = _properties;
    }

    private void BrowseFiles_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "MSG Files (*.msg)|*.msg|All Files (*.*)|*.*",
            Multiselect = true,
            Title = "Select MSG Files"
        };

        if (dialog.ShowDialog() == true)
        {
            foreach (var file in dialog.FileNames)
            {
                if (!_selectedFiles.Contains(file))
                {
                    _selectedFiles.Add(file);
                }
            }
            UpdateSelectedCount();
        }
    }

    private void BrowseFolders_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog();

        if (dialog.ShowDialog() == true)
        {
            var msgFiles = Directory.GetFiles(dialog.FolderName, "*.msg", SearchOption.AllDirectories);
            foreach (var file in msgFiles)
            {
                if (!_selectedFiles.Contains(file))
                {
                    _selectedFiles.Add(file);
                }
            }
            UpdateSelectedCount();
        }
    }

    private async void Start_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedFiles.Count == 0)
        {
            MessageBox.Show("Please select at least one MSG file or folder.", "No Files Selected", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _cancellationTokenSource = new CancellationTokenSource();
        StartBtn.IsEnabled = false;
        CancelBtn.IsEnabled = true;
        BrowseFilesBtn.IsEnabled = false;
        BrowseFoldersBtn.IsEnabled = false;

        try
        {
            await ProcessFiles(_cancellationTokenSource.Token);
        }
        finally
        {
            StartBtn.IsEnabled = true;
            CancelBtn.IsEnabled = false;
            BrowseFilesBtn.IsEnabled = true;
            BrowseFoldersBtn.IsEnabled = true;
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _cancellationTokenSource?.Cancel();
    }

    private async Task ProcessFiles(CancellationToken cancellationToken)
    {
        var reader = new MsgFileReader();
        int total = _selectedFiles.Count;
        int processed = 0;

        foreach (var filePath in _selectedFiles)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                ProgressTxt.Text = $"Processing {processed + 1} of {total}...";
                ProgressBar.Value = (processed + 1.0 / total) * 100;

                var properties = await Task.Run(() => reader.ExtractProperties(filePath), cancellationToken);

                if (ExportCheckbox.IsChecked == true)
                {
                    var outputPath = Path.ChangeExtension(filePath, ".txt");
                    await Task.Run(() => reader.ExportPropertiesToFile(properties, outputPath), cancellationToken);
                }

                processed++;
                StatusTxt.Text = $"Processed: {processed}/{total}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error processing {Path.GetFileName(filePath)}: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        ProgressBar.Value = 100;
        ProgressTxt.Text = "Complete!";
        StatusTxt.Text = $"Successfully processed {processed} file(s)";
        MessageBox.Show($"Processing complete! {processed} file(s) processed.", "Complete", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void FileList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _properties.Clear();

        if (FileListBox.SelectedItem is string filePath)
        {
            var reader = new MsgFileReader();
            var properties = reader.ExtractProperties(filePath);
            foreach (var prop in properties)
            {
                _properties.Add(prop);
            }
        }
    }

    private void UpdateSelectedCount()
    {
        SelectedCountTxt.Text = $"{_selectedFiles.Count} file(s)";
    }
}
