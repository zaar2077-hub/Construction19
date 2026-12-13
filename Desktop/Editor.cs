global using Construction.Domain;
global using Construction.Application;
using System.Globalization;
namespace Construction.Desktop;

internal record Option(Guid Id, string Caption)
{
    public override string ToString() => Caption;
}

internal sealed class Editor : Form
{
    private readonly FlowLayoutPanel fields = new()
    {
        Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
        AutoScroll = true, Padding = new Padding(14)
    };
    private readonly Button save = new() { Text = "Сохранить", Width = 135, Height = 36 };

    public Editor(string title)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(630, 640);
        BackColor = Color.White;
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, FlowDirection = FlowDirection.RightToLeft };
        var cancel = new Button { Text = "Закрыть", DialogResult = DialogResult.Cancel, Width = 110, Height = 36 };
        footer.Controls.AddRange([cancel, save]);
        Controls.AddRange([fields, footer]);
        CancelButton = cancel;
    }

    private T Field<T>(string label, T input) where T : Control
    {
        input.Width = 560;
        fields.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(3, 10, 3, 0) });
        fields.Controls.Add(input);
        return input;
    }

    public Func<string> Line(string label, string value = "")
    {
        var box = Field(label, new TextBox { Text = value });
        return () => box.Text.Trim();
    }

    public Func<DateOnly> Day(string label, DateOnly? value = null)
    {
        var date = Field(label, new DateTimePicker { Format = DateTimePickerFormat.Short,
            Value = value?.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today });
        return () => DateOnly.FromDateTime(date.Value);
    }

    public Func<int> Years(int value)
    {
        var number = Field("Стаж, полных лет", new NumericUpDown { Maximum = 150, Value = value });
        return () => (int)number.Value;
    }

    public Func<string> Gender(string? value)
    {
        var box = Field("Пол", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        box.Items.AddRange(["М", "Ж"]);
        box.SelectedItem = value ?? "М";
        return () => box.Text;
    }

    private static void Needed(Option[] items, string label)
    {
        if (items.Length == 0) throw new ArgumentException($"Сначала заполните раздел «{label}».");
    }

    public Func<Guid> Pick(string label, Option[] items, Guid? selected = null)
    {
        Needed(items, label);
        var box = Field(label, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        box.Items.AddRange(items);
        box.SelectedIndex = Math.Max(0, Array.FindIndex(items, x => x.Id == selected));
        return () => ((Option)box.SelectedItem!).Id;
    }

    public Func<Guid[]> Many(string label, Option[] items, IEnumerable<Guid> selected)
    {
        Needed(items, label);
        var list = Field(label, new CheckedListBox { CheckOnClick = true, Height = 165 });
        foreach (var item in items) list.Items.Add(item, selected.Contains(item.Id));
        return () => list.CheckedItems.Cast<Option>().Select(x => x.Id).ToArray();
    }

    public Func<Position[]> Lines(Option[] items, bool prices = false, Estimate[]? initial = null, bool work = false)
    {
        Needed(items, work ? "Виды работ" : "Материалы");
        var grid = Field("Заполните только нужные строки. Для удаления очистите количество.", new DataGridView
        {
            Height = 245, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White, EditMode = DataGridViewEditMode.EditOnEnter
        });
        grid.Columns.Add("item", work ? "Вид работы" : "Материал");
        grid.Columns[0].ReadOnly = true;
        grid.Columns[0].FillWeight = 190;
        grid.Columns.Add("amount", work ? "Объём" : "Количество");
        if (prices) grid.Columns.Add("price", "Цена, ₽");
        foreach (var item in items)
        {
            var value = initial?.FirstOrDefault(e => e.MaterialId == item.Id)?.Quantity;
            grid.Rows[grid.Rows.Add(item.Caption, value?.ToString() ?? "")].Tag = item.Id;
        }
        return () =>
        {
            grid.EndEdit();
            var result = new List<Position>();
            foreach (DataGridViewRow row in grid.Rows)
            {
                var amount = row.Cells[1].Value?.ToString()?.Trim();
                var price = prices ? row.Cells[2].Value?.ToString()?.Trim() : null;
                if (string.IsNullOrEmpty(amount) && string.IsNullOrEmpty(price)) continue;
                result.Add(new((Guid)row.Tag!, Parse(amount), prices ? Parse(price) : 0));
            }
            return result.ToArray();
        };
    }

    private static decimal Parse(string? text) =>
        decimal.TryParse(text?.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n)
            ? n : throw new ArgumentException("Введите число для количества и, если требуется, цены.");

    public void Run(Action submit)
    {
        save.Click += (_, _) =>
        {
            try { submit(); DialogResult = DialogResult.OK; }
            catch (Exception ex) { Program.Error(ex); }
        };
        ShowDialog(Form.ActiveForm);
    }
}
