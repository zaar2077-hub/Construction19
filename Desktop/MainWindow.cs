using System.Data;
namespace Construction.Desktop;

internal record Command(string Title, Action Execute);
internal interface IMainView
{
    Guid Selected { get; }
    void Display(DataTable data, params Command[] commands);
}

internal sealed class MainWindow : Form, IMainView
{
    private readonly ListBox menu = new()
    {
        Dock = DockStyle.Left, Width = 212, BackColor = Color.FromArgb(25, 48, 69),
        ForeColor = Color.White, BorderStyle = BorderStyle.None, IntegralHeight = false,
        DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 40
    };
    private readonly Label heading = new()
    {
        Dock = DockStyle.Top, Height = 60, Font = new Font("Segoe UI", 17, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(25, 48, 69)
    };
    private readonly FlowLayoutPanel bar = new() { Dock = DockStyle.Top, Height = 55, AutoScroll = true };
    private readonly DataGridView grid = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells, BackgroundColor = Color.White,
        BorderStyle = BorderStyle.None, AllowUserToOrderColumns = true, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
    };
    private readonly TextBox search = new() { Dock = DockStyle.Top, PlaceholderText = "Поиск по всем столбцам…" };
    private DataTable? table;

    public Guid Selected => grid.CurrentRow?.DataBoundItem is DataRowView row
        ? (Guid)row[0] : throw new ArgumentException("Выберите строку в таблице.");

    public MainWindow()
    {
        Text = "Строительная организация   •   Захаров А. В.   /   АВТ-514";
        Font = new Font("Segoe UI", 10);
        Size = new Size(1180, 750);
        MinimumSize = new Size(850, 580);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 0, 20, 18) };
        grid.RowTemplate.Height = 36;
        grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
        grid.DefaultCellStyle.SelectionBackColor = Color.Teal;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.AliceBlue;
        body.Controls.AddRange([grid, new Panel { Height = 14, Dock = DockStyle.Top }, search, bar, heading]);
        Controls.AddRange([body, menu]);
        menu.DrawItem += (_, e) =>
        {
            if (e.Index < 0) return;
            e.DrawBackground();
            TextRenderer.DrawText(e.Graphics, menu.Items[e.Index]!.ToString(), Font,
                new Rectangle(14, e.Bounds.Top, menu.Width - 16, e.Bounds.Height), Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        };
        search.TextChanged += (_, _) => Filter();
    }

    private void Filter()
    {
        if (table == null) return;
        var matches = table.Clone();
        foreach (DataRow row in table.Rows)
            if (row.ItemArray.Skip(1).Any(x => x?.ToString()?.Contains(search.Text.Trim(),
                StringComparison.CurrentCultureIgnoreCase) == true)) matches.ImportRow(row);
        grid.DataSource = matches;
        if (grid.Columns.Count > 0) grid.Columns[0].Visible = false;
    }

    public void Connect(Presenter presenter)
    {
        menu.Items.AddRange(presenter.Sections.Keys.ToArray());
        menu.SelectedIndexChanged += (_, _) =>
        {
            if (menu.SelectedItem is not string section) return;
            heading.Text = section;
            table = null;
            search.Clear();
            Execute(presenter.Sections[section]);
        };
        Shown += (_, _) => menu.SelectedIndex = 0;
    }

    private static void Execute(Action action)
    {
        try { action(); }
        catch (Exception ex) { Program.Error(ex); }
    }

    public void Display(DataTable data, params Command[] commands)
    {
        table = data;
        Filter();
        while (bar.Controls.Count > 0) bar.Controls[0].Dispose();
        foreach (var command in commands)
        {
            var button = new Button { Text = command.Title, AutoSize = true, Height = 36,
                Padding = new Padding(7, 2, 7, 2), FlatStyle = FlatStyle.Flat, ForeColor = Color.Teal };
            button.Click += (_, _) => Execute(command.Execute);
            bar.Controls.Add(button);
        }
    }
}
