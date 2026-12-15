using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Searchus.Wpf;

namespace Searchus.Demo.Wpf;

/// <summary>The demo window.</summary>
public partial class MainWindow : Window
{
    /// <summary>Creates the window with generated data.</summary>
    public MainWindow()
    {
        Paths = DemoData.Paths(10_000);
        Rows = DemoData.Rows(Paths.Take(2_000));
        InitializeComponent();
        DataContext = this;
    }

    /// <summary>Items of the combo box.</summary>
    public List<string> Paths { get; }

    /// <summary>Rows of the grid.</summary>
    public List<FileRow> Rows { get; }

    private void OnGridSearchChanged(object sender, TextChangedEventArgs e)
    {
        var view = (ListCollectionView)CollectionViewSource.GetDefaultView(Rows);
        FuzzyCollectionView.Apply(view, GridSearch.Text, row => ((FileRow)row!).Name, row => ((FileRow)row!).Path);
    }
}
