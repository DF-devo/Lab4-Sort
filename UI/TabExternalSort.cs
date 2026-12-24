using Lab4SortingApp.Algorithms;

namespace Lab4SortingApp.UI;

public class TabExternalSort : TabPage
{
    private readonly DataGridView grid = new() { Dock = DockStyle.Fill, ReadOnly = true };
    private readonly ComboBox cmbSeparator = new() { Dock = DockStyle.Fill };
    private readonly ComboBox cmbKeyCol = new() { Dock = DockStyle.Fill };
    private readonly ComboBox cmbMethod = new() { Dock = DockStyle.Fill };
    private readonly NumericUpDown numRunSize = new() { Minimum = 1, Maximum = 10, Value = 2, Dock = DockStyle.Fill };
    private readonly NumericUpDown numK = new() { Minimum = 2, Maximum = 16, Value = 4, Dock = DockStyle.Fill };
    private readonly NumericUpDown numDelay = new() { Minimum = 0, Maximum = 2000, Value = 200, Dock = DockStyle.Fill };
    private readonly Button btnOpen = new() { Text = "Открыть файл", Dock = DockStyle.Top, Height = 30 };
    private readonly Button btnLoadDemo = new() { Text = "Загрузить демо-данные (countries.csv)", Dock = DockStyle.Top, Height = 30 };
    private readonly Button btnSave = new() { Text = "Сохранить результат", Dock = DockStyle.Top, Height = 30 };
    private readonly Button btnStart = new() { Text = "Подготовить шаги", Dock = DockStyle.Left, Width = 130 };
    private readonly Button btnPrevious = new() { Text = "◀ Назад", Dock = DockStyle.Left, Width = 90, Enabled = false };
    private readonly Button btnNext = new() { Text = "Вперёд ▶", Dock = DockStyle.Left, Width = 90, Enabled = false };
    private readonly Button btnAuto = new() { Text = "Авто", Dock = DockStyle.Left, Width = 80, Enabled = false };
    private readonly Label lblStep = new() { Text = "Шаги не подготовлены", Dock = DockStyle.Left, Width = 160, TextAlign = ContentAlignment.MiddleLeft };
    private readonly RichTextBox logBox = new() { Dock = DockStyle.Bottom, Height = 100 };
    
    // Панель графа прохождения серий и состояния файлов
    private readonly Panel treePanel = new() { Dock = DockStyle.Fill, BackColor = Color.White, AutoScroll = true };
    private readonly Label lblFilesState = new() { Dock = DockStyle.Bottom, Height = 60, BackColor = Color.LightYellow, Font = new Font("Arial", 9, FontStyle.Bold) };

    private List<string[]> rows = new();
    private string[] headers = Array.Empty<string>();
    private readonly StepLogger logger = new();
    private ExternalSort.ExternalStep? currentStep;
    private List<ExternalSort.ExternalStep> steps = new();
    private int stepIndex = -1;
    private bool autoPlaying;

    public TabExternalSort()
    {
        Text = "2. Внешняя сортировка";

        cmbSeparator.Items.AddRange(new[] { ";", ",", "\t" });
        cmbSeparator.SelectedIndex = 0;
        cmbMethod.Items.AddRange(new[] { "Прямое слияние", "Естественное слияние", "k-путевое слияние" });
        cmbMethod.SelectedIndex = 0;

        var top = new TableLayoutPanel { Dock = DockStyle.Top, Height = 190, ColumnCount = 2, RowCount = 6 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        top.Controls.Add(new Label { Text = "Разделитель:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        top.Controls.Add(cmbSeparator, 1, 0);
        top.Controls.Add(new Label { Text = "Ключевой столбец:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        top.Controls.Add(cmbKeyCol, 1, 1);
        top.Controls.Add(new Label { Text = "Метод сортировки:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
        top.Controls.Add(cmbMethod, 1, 2);
        top.Controls.Add(new Label { Text = "Размер серии (порций):", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 3);
        top.Controls.Add(numRunSize, 1, 3);
        top.Controls.Add(new Label { Text = "k (для k-путевого):", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 4);
        top.Controls.Add(numK, 1, 4);
        top.Controls.Add(new Label { Text = "Задержка шага (мс):", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 5);
        top.Controls.Add(numDelay, 1, 5);

        for (int i = 0; i < 6; i++) top.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));

        var fileButtons = new Panel { Dock = DockStyle.Top, Height = 90 };
        fileButtons.Controls.Add(btnSave);
        fileButtons.Controls.Add(btnLoadDemo);
        fileButtons.Controls.Add(btnOpen);

        var ctrlButtons = new Panel { Dock = DockStyle.Top, Height = 40 };
        ctrlButtons.Controls.Add(lblStep);
        ctrlButtons.Controls.Add(btnAuto);
        ctrlButtons.Controls.Add(btnNext);
        ctrlButtons.Controls.Add(btnPrevious);
        ctrlButtons.Controls.Add(btnStart);

        // Сборка интерфейса
        var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        split.Controls.Add(grid, 0, 0);
        split.Controls.Add(treePanel, 0, 1);
        treePanel.Paint += DrawSeriesGraph;
        treePanel.Controls.Add(lblFilesState);  // Состояния файлов

        Controls.Add(split);
        Controls.Add(logBox);
        Controls.Add(ctrlButtons);
        Controls.Add(fileButtons);
        Controls.Add(top);

        // События
        btnOpen.Click += (_, _) => OpenFile();
        btnLoadDemo.Click += (_, _) => LoadDemoData();
        btnSave.Click += (_, _) => SaveResult();
        btnStart.Click += async (_, _) => await StartSortAsync();
        btnPrevious.Click += (_, _) => ShowStep(stepIndex - 1);
        btnNext.Click += (_, _) => ShowStep(stepIndex + 1);
        btnAuto.Click += async (_, _) => await ToggleAutoPlayAsync();
    }

    private void LoadDemoData()
    {
        string demoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "countries.csv");
        if (!File.Exists(demoPath)) { MessageBox.Show("Файл не найден."); return; }

        cmbSeparator.SelectedIndex = 0; 
        var text = File.ReadAllLines(demoPath);
        headers = text[0].Split(';');
        rows = text.Skip(1).Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l.Split(';')).ToList();

        grid.Columns.Clear(); grid.Rows.Clear();
        foreach (var h in headers) grid.Columns.Add("", h);
        foreach (var r in rows) grid.Rows.Add(r);

        cmbKeyCol.Items.Clear(); cmbKeyCol.Items.AddRange(headers);
        if (cmbKeyCol.Items.Count > 0) cmbKeyCol.SelectedIndex = cmbKeyCol.Items.Count - 1; 
        logBox.Clear();
    }

    private void OpenFile()
    {
        using var dlg = new OpenFileDialog { Filter = "CSV/TXT (*.csv;*.txt)|*.csv;*.txt" };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        var sep = (string)cmbSeparator.SelectedItem!;
        var text = File.ReadAllLines(dlg.FileName);
        if (text.Length == 0) return;

        headers = text[0].Split(sep);
        rows = text.Skip(1).Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l.Split(sep)).ToList();

        grid.Columns.Clear(); grid.Rows.Clear();
        foreach (var h in headers) grid.Columns.Add("", h);
        foreach (var r in rows) grid.Rows.Add(r);

        cmbKeyCol.Items.Clear(); cmbKeyCol.Items.AddRange(headers);
        if (cmbKeyCol.Items.Count > 0) cmbKeyCol.SelectedIndex = 0;
    }

    private void SaveResult()
    {
        using var dlg = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        var sep = (string)cmbSeparator.SelectedItem!;
        using var w = new StreamWriter(dlg.FileName);
        w.WriteLine(string.Join(sep, headers));
        foreach (DataGridViewRow r in grid.Rows)
            w.WriteLine(string.Join(sep, r.Cells.Cast<DataGridViewCell>().Select(c => c.Value?.ToString() ?? "")));
    }

    private async Task StartSortAsync()
    {
        if (rows.Count == 0) return;
        autoPlaying = false;
        btnAuto.Text = "Авто";
        btnAuto.Enabled = false;
        btnStart.Enabled = false;
        logger.Reset();
        logBox.Clear();

        int keyCol = cmbKeyCol.SelectedIndex;
        int k = (int)numK.Value;
        int runSize = (int)numRunSize.Value;
        int method = cmbMethod.SelectedIndex;

        var dataCopy = rows.Select(r => (string[])r.Clone()).ToList();
        try
        {
            if (long.TryParse(dataCopy[0][keyCol], out _))
                foreach (var r in dataCopy) if (r.Length > keyCol) r[keyCol] = r[keyCol].PadLeft(20, '0'); 
        } catch { }

        try
        {
            var generated = await Task.Run(() =>
            {
                IEnumerable<ExternalSort.ExternalStep> gen = method switch
                {
                    0 => ExternalSort.StraightMerge(dataCopy, keyCol, runSize, logger),
                    1 => ExternalSort.NaturalMerge(dataCopy, keyCol, runSize, logger),
                    _ => ExternalSort.KWayMerge(dataCopy, keyCol, k, logger)
                };
                return gen.ToList();
            });
            steps = generated;
            ShowStep(0);
            btnAuto.Enabled = steps.Count > 1;
        }
        catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
        finally
        {
            btnStart.Enabled = true;
            btnAuto.Enabled = steps.Count > 1;
        }
    }

    private void ShowStep(int index)
    {
        if (index < 0 || index >= steps.Count) return;
        stepIndex = index;
        var step = currentStep = steps[index];
        int keyCol = Math.Clamp(cmbKeyCol.SelectedIndex, 0, Math.Max(0, headers.Length - 1));
        grid.SuspendLayout();
        grid.Rows.Clear();
        foreach (var r in step.CurrentData)
        {
            var padded = new string[headers.Length];
            for (int i = 0; i < headers.Length; i++) padded[i] = i < r.Length ? r[i] : "";
            if (keyCol < padded.Length && padded[keyCol].Length == 20 && padded[keyCol].All(char.IsDigit))
                padded[keyCol] = padded[keyCol].TrimStart('0');
            grid.Rows.Add(padded);
        }
        grid.ResumeLayout();
        lblFilesState.Text = $"{step.File1Info}\n{step.File2Info}\n{step.ResultInfo}";
        lblStep.Text = $"Шаг {index + 1} из {steps.Count}";
        btnPrevious.Enabled = index > 0;
        btnNext.Enabled = index < steps.Count - 1;
        logBox.Text = step.Description;
        treePanel.Invalidate();
    }

    private async Task ToggleAutoPlayAsync()
    {
        if (autoPlaying)
        {
            autoPlaying = false;
            btnAuto.Text = "Авто";
            return;
        }
        if (steps.Count == 0 || stepIndex >= steps.Count - 1) return;

        autoPlaying = true;
        btnAuto.Text = "Стоп авто";
        try
        {
            while (autoPlaying && stepIndex < steps.Count - 1)
            {
                await Task.Delay(Math.Max(1, (int)numDelay.Value));
                if (autoPlaying) ShowStep(stepIndex + 1);
            }
        }
        finally
        {
            autoPlaying = false;
            btnAuto.Text = "Авто";
        }
    }

    private void DrawSeriesGraph(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var step = currentStep;
        int y = 16;
        using var titleFont = new Font("Arial", 10, FontStyle.Bold);
        using var font = new Font("Arial", 8);
        g.DrawString("Граф движения серий", titleFont, Brushes.Black, 12, y);
        y += 28;
        if (step == null || step.Runs.Count == 0) { g.DrawString("Запустите сортировку, чтобы увидеть серии.", font, Brushes.Gray, 12, y); return; }
        var inputRuns = step.Runs;
        var outputRuns = step.OutputRuns;
        int fileCount = Math.Min(inputRuns.Count, cmbMethod.SelectedIndex == 2 ? (int)numK.Value : 2);
        const string letters = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ";
        int cardWidth = 210, laneWidth = 260, cardTop = 86, gap = 12;
        int maxRows = inputRuns.Concat(outputRuns).Select(r => Math.Min(r.Count, 5)).DefaultIfEmpty(1).Max();
        int cardHeight = 40 + Math.Max(1, maxRows) * 38;
        int stride = cardHeight + gap;
        int rowsNeeded = Math.Max((inputRuns.Count + fileCount - 1) / fileCount, outputRuns.Count);
        treePanel.AutoScrollMinSize = new Size(24 + (fileCount + 1) * laneWidth, cardTop + rowsNeeded * stride + 12);
        g.TranslateTransform(treePanel.AutoScrollPosition.X, treePanel.AutoScrollPosition.Y);
        int FileX(int file) => 18 + file * laneWidth;
        int InputY(int index) => cardTop + index / fileCount * stride;
        int OutputX = FileX(fileCount);
        for (int f = 0; f <= fileCount; f++)
        {
            string label = f == fileCount ? "Результат" : $"Файл {letters[f]}";
            g.DrawString(label, titleFont, Brushes.SlateGray, FileX(f), y + 8);
        }
        if (step.ActiveRunA >= 0 && outputRuns.Count > 0)
        {
            int outputY = cardTop + (outputRuns.Count - 1) * stride;
            var activeInputs = cmbMethod.SelectedIndex == 2
                ? Enumerable.Range(0, Math.Min(fileCount, inputRuns.Count))
                : new[] { step.ActiveRunA, step.ActiveRunB }.Where(i => i >= 0 && i < inputRuns.Count);
            foreach (int i in activeInputs)
                g.DrawLine(Pens.DarkOrange, FileX(i % fileCount) + cardWidth, InputY(i) + cardHeight / 2, OutputX, outputY + cardHeight / 2);
        }
        for (int i = 0; i < inputRuns.Count; i++)
            DrawRunCard(g, font, FileX(i % fileCount), InputY(i), cardWidth, cardHeight, inputRuns[i], i + 1, i == step.ActiveRunA || i == step.ActiveRunB, false);
        for (int i = 0; i < outputRuns.Count; i++)
            DrawRunCard(g, font, OutputX, cardTop + i * stride, cardWidth, cardHeight, outputRuns[i], i + 1, i == outputRuns.Count - 1 && step.Merged.Count > 0, true);
        if (outputRuns.Count == 0) g.DrawString("Пока пусто", font, Brushes.Gray, OutputX, cardTop);
    }

    private void DrawRunCard(Graphics g, Font font, int x, int y, int cardWidth, int cardHeight, List<string[]> run, int runNumber, bool active, bool output)
    {
        var rect = new Rectangle(x, y, cardWidth, cardHeight);
        using var brush = new SolidBrush(active ? Color.LightGoldenrodYellow : output ? Color.Honeydew : Color.LightBlue);
        g.FillRectangle(brush, rect);
        using var outline = new Pen(active ? Color.DarkOrange : output ? Color.ForestGreen : Color.SteelBlue, active ? 2 : 1);
        g.DrawRectangle(outline, rect);
        int keyCol = cmbKeyCol.SelectedIndex;
        var sample = run.Take(5).Select(r =>
        {
            string key = keyCol >= 0 && keyCol < r.Length ? r[keyCol].TrimStart('0') : "";
            string name = r.Length > 0 ? r[0] : "";
            if (key.Length > 0 && long.TryParse(key, out long number)) key = number.ToString("N0");
            string keyName = keyCol >= 0 && keyCol < headers.Length ? headers[keyCol] : "Ключ";
            return (Name: keyCol == 0 ? "" : name, Key: $"{keyName}: {key}");
        });
        g.DrawString($"Серия {runNumber} · {run.Count} зап.", font, Brushes.Black, x + 6, y + 5);
        int rowY = y + 22;
        foreach (var value in sample)
        {
            if (!string.IsNullOrWhiteSpace(value.Name))
            {
                g.DrawString(value.Name, font, Brushes.DimGray, new RectangleF(x + 6, rowY, cardWidth - 12, 18));
                rowY += 18;
            }
            g.DrawString(value.Key, font, Brushes.DarkSlateGray, new RectangleF(x + 6, rowY, cardWidth - 12, 18));
            rowY += 20;
        }
        if (run.Count > 5) g.DrawString($"… ещё {run.Count - 5}", font, Brushes.Gray, x + 6, rowY);
    }
}
