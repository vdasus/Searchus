using Searchus.WinForms;

namespace Searchus.Demo.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var paths = DemoData.Paths(10_000);
        var rows = DemoData.Rows(paths.Take(2_000));

        var combo = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDown, MaxDropDownItems = 20 };
        var gridSearch = new TextBox { Dock = DockStyle.Top, PlaceholderText = "Search the grid by name or folder" };
        var bindingSource = new BindingSource();
        var grid = new DataGridView { Dock = DockStyle.Fill, DataSource = bindingSource, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };

        using var form = new Form { Text = "Searchus WinForms demo", Width = 900, Height = 600 };
        form.Controls.Add(grid);
        form.Controls.Add(gridSearch);
        form.Controls.Add(new Label { Dock = DockStyle.Top, Text = "Grid (2 000 rows, two fields):", AutoSize = true });
        form.Controls.Add(combo);
        form.Controls.Add(new Label { Dock = DockStyle.Top, Text = "Combo box (10 000 paths), try \"drobs\":", AutoSize = true });

        using var comboSearch = FuzzySearch.Attach(combo, paths);
        using var rowSearch = FuzzySearch.Attach(gridSearch, bindingSource, rows, r => r.Name, r => r.Path);

        Application.Run(form);
    }
}
