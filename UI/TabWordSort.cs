using System.Diagnostics;
using System.Text.RegularExpressions;
using Lab4SortingApp.Algorithms;

namespace Lab4SortingApp.UI;

public class TabWordSort : TabPage
{
    private readonly TextBox txtInput = new() { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };
    private readonly CheckBox chkLower = new() { Text = "Приводить к нижнему регистру", Dock = DockStyle.Fill };
    private readonly ComboBox cmbBase = new() { Dock = DockStyle.Fill };
    private readonly ComboBox cmbFast = new() { Dock = DockStyle.Fill };
    
    private readonly Button btnLoad = new() { Text = "Загрузить .txt", Dock = DockStyle.Top, Height = 30 };
    private readonly Button btnSort = new() { Text = "Сортировать (оба алгоритма)", Dock = DockStyle.Top, Height = 30 };
    private readonly Button btnExperiment = new() { Text = "Эксперимент (100...10000)", Dock = DockStyle.Top, Height = 30 };
    private readonly Button btnExport = new() { Text = "Экспорт эксперимента в CSV", Dock = DockStyle.Top, Height = 30 };
    
    private readonly DataGridView gridFreq = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
    private readonly DataGridView gridExp = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
    private readonly RichTextBox logBox = new() { Dock = DockStyle.Bottom, Height = 80 };
    private readonly Panel chart = new() { Dock = DockStyle.Bottom, Height = 200, BackColor = Color.White };

    private string[] lastWords = Array.Empty<string>();
    private readonly List<(int n, double a, double b)> experimentResults = new();
    
    public TabWordSort()
    {
        Text = "3. Слова + частоты + эксперимент";

        cmbBase.Items.AddRange(new[] { "QuickSort", "MergeSort", "HeapSort (встроенный)" });
        cmbBase.SelectedIndex = 0;
        cmbFast.Items.AddRange(new[] { "RadixSort", "ABC-сортировка (MSD)" });
        cmbFast.SelectedIndex = 0;

        // --- ВЕРХНЯЯ ПАНЕЛЬ (Настройки) ---
        var top = new TableLayoutPanel 
        { 
            Dock = DockStyle.Top, 
            Height = 160, 
            ColumnCount = 2, 
            RowCount = 4
        };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        top.Controls.Add(new Label { Text = "Первый алгоритм:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        top.Controls.Add(cmbBase, 1, 0);
        top.Controls.Add(new Label { Text = "Второй алгоритм:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        top.Controls.Add(cmbFast, 1, 1);
        top.Controls.Add(new Label { Text = "Настройки:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
        top.Controls.Add(chkLower, 1, 2);
        top.Controls.Add(new Label { Text = "Текст:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 3);
        top.Controls.Add(txtInput, 1, 3);

        top.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        top.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        top.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        top.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        // --- ПАНЕЛЬ С КНОПКАМИ ---
        var actionButtons = new Panel { Dock = DockStyle.Top, Height = 130 };
        actionButtons.Controls.Add(btnExport);
        actionButtons.Controls.Add(btnExperiment);
        actionButtons.Controls.Add(btnSort);
        actionButtons.Controls.Add(btnLoad);

        // --- ТАБЛИЦЫ ---
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };
        gridFreq.Columns.Add("w", "Слово");
        gridFreq.Columns.Add("c", "Количество");
        split.Panel1.Controls.Add(gridFreq);

        gridExp.Columns.Add("n", "N слов");
        gridExp.Columns.Add("a", "Время A (мс)");
        gridExp.Columns.Add("b", "Время B (мс)");
        split.Panel2.Controls.Add(gridExp);

        // --- НИЖНЯЯ ПАНЕЛЬ (График и Лог) ---
        var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 280 };
        bottomPanel.Controls.Add(chart);
        bottomPanel.Controls.Add(logBox);

        // --- ДОБАВЛЯЕМ НА ВКЛАДКУ ---
        Controls.Add(split);
        Controls.Add(bottomPanel);
        Controls.Add(actionButtons);
        Controls.Add(top);

        txtInput.Text = "яблоко банан вишня груша слива абрикос персик виноград арбуз дыня ананас манго киви лимон лайм кокос банан яблоко груша абрикос слива вишня виноград персик";

        btnLoad.Click += (_, _) => LoadText();
        btnSort.Click += (_, _) => DoSort();
        btnExperiment.Click += (_, _) => RunExperiment();
        btnExport.Click += (_, _) => ExportExperiment();
        chart.Paint += DrawChart;
    }

    private void LoadText()
    {
        using var dlg = new OpenFileDialog { Filter = "Текст (*.txt)|*.txt|Все (*.*)|*.*" };
        if (dlg.ShowDialog() == DialogResult.OK)
            txtInput.Text = File.ReadAllText(dlg.FileName);
    }

    private void DoSort()
    {
        if (!PrepareWords(out var words)) return;

        var w1 = (string[])words.Clone();
        var w2 = (string[])words.Clone();
        var log1 = new StepLogger();
        var log2 = new StepLogger();

        int idxBase = cmbBase.SelectedIndex;
        if (idxBase == 0) WordSort.QuickSort(w1, log1);
        else if (idxBase == 1) WordSort.MergeSort(w1, log1);
        else Array.Sort(w1, StringComparer.Ordinal);

        try
        {
            if (cmbFast.SelectedIndex == 0) WordSort.RadixSort(w2, log2);
            else WordSort.AbcSort(w2, log2);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка во втором алгоритме: {ex.Message}", "Ошибка");
            return;
        }

        bool ok1 = w1.SequenceEqual(w2);
        lastWords = w1;
        
        logBox.Text =
            $"1-й алгоритм: {log1.Comparisons} сравнений, {log1.Swaps} перестановок\n" +
            $"2-й алгоритм: {log2.Comparisons} сравнений, {log2.Swaps} перестановок\n" +
            $"Результаты совпадают: {(ok1 ? "ДА" : "НЕТ")}\n";

        var freq = lastWords.GroupBy(w => w)
            .Select(g => (Word: g.Key, Count: g.Count()))
            .OrderByDescending(t => t.Count).ThenBy(t => t.Word);

        gridFreq.Rows.Clear();
        foreach (var f in freq) gridFreq.Rows.Add(f.Word, f.Count);
    }

    // --- ИСПРАВЛЕННЫЙ МЕТОД ЭКСПЕРИМЕНТА (БЕЗ ЗАВИСАНИЙ) ---
    private void RunExperiment()
    {
        if (!PrepareWords(out var baseWords)) return;
        if (baseWords.Length == 0)
        {
            MessageBox.Show("В тексте нет слов для эксперимента!", "Ошибка");
            return;
        }

        experimentResults.Clear();
        gridExp.Rows.Clear();
        var sizes = new[] { 100, 500, 1000, 2000, 5000, 10000 };
        var rnd = new Random(42);

        btnExperiment.Enabled = false;
        logBox.Text = "Идет замер времени... Пожалуйста, подождите.\n";

        Task.Run(() =>
        {
            try
            {
                foreach (var n in sizes)
                {
                    var sample = new string[n];
                    for (int i = 0; i < n; i++) 
                    {
                        int randomIndex = rnd.Next(baseWords.Length);
                        sample[i] = baseWords[randomIndex];
                    }

                    double tA = Measure(() => QuickCloneSort(sample, cmbBase.SelectedIndex));
                    double tB = Measure(() => RadixCloneSort(sample, cmbFast.SelectedIndex));
                    
                    this.Invoke((MethodInvoker)delegate
                    {
                        experimentResults.Add((n, tA, tB));
                        gridExp.Rows.Add(n, tA.ToString("F2"), tB.ToString("F2"));
                        logBox.AppendText($"Замерено для {n} слов.\n");
                        logBox.ScrollToCaret();
                    });
                }

                this.Invoke((MethodInvoker)delegate
                {
                    chart.Invalidate();
                    logBox.AppendText("Эксперимент успешно завершен!\n");
                });
            }
            catch (Exception ex)
            {
                this.Invoke((MethodInvoker)delegate
                {
                    MessageBox.Show($"Ошибка в эксперименте: {ex.Message}", "Ошибка");
                    logBox.AppendText($"Ошибка: {ex.Message}\n");
                });
            }
            finally
            {
                // Кнопка включится обратно в любом случае
                this.Invoke((MethodInvoker)delegate
                {
                    btnExperiment.Enabled = true;
                });
            }
        });
    }

    private static double Measure(Action action, int repeats = 3)
    {
        double best = double.MaxValue;
        for (int i = 0; i < repeats; i++)
        {
            var sw = Stopwatch.StartNew();
            action();
            sw.Stop();
            best = Math.Min(best, sw.Elapsed.TotalMilliseconds);
        }
        return best;
    }

    private static void QuickCloneSort(string[] src, int algo)
    {
        var a = (string[])src.Clone();
        var log = new StepLogger();
        if (algo == 0) WordSort.QuickSort(a, log);
        else if (algo == 1) WordSort.MergeSort(a, log);
        else Array.Sort(a, StringComparer.Ordinal);
    }

    private static void RadixCloneSort(string[] src, int algo)
    {
        var a = (string[])src.Clone();
        var log = new StepLogger();
        if (algo == 0) WordSort.RadixSort(a, log);
        else WordSort.AbcSort(a, log);
    }

    private bool PrepareWords(out string[] words)
    {
        var text = txtInput.Text;
        var matches = Regex.Matches(text, @"\b\w+\b");
        var list = new List<string>();
        foreach (Match m in matches)
            list.Add(chkLower.Checked ? m.Value.ToLowerInvariant() : m.Value);
        words = list.ToArray();
        if (words.Length == 0) { logBox.Text = "Нет слов для сортировки."; return false; }
        return true;
    }

    private void ExportExperiment()
    {
        using var dlg = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        using var w = new StreamWriter(dlg.FileName);
        w.WriteLine("N,TimeA_ms,TimeB_ms");
        foreach (var r in experimentResults)
            w.WriteLine($"{r.n},{r.a:F2},{r.b:F2}");
    }

    private void DrawChart(object? sender, PaintEventArgs e)
    {
        if (experimentResults.Count < 2) return;
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        int w = chart.Width, h = chart.Height;
        int padLeft = 60, padRight = 30, padTop = 30, padBottom = 50;

        double maxY = experimentResults.Max(r => Math.Max(r.a, r.b)) * 1.1;
        double maxX = experimentResults.Max(r => r.n) * 1.05;

        int drawWidth = w - padLeft - padRight;
        int drawHeight = h - padTop - padBottom;

        var penA = new Pen(Color.SteelBlue, 2);
        var penB = new Pen(Color.OrangeRed, 2);
        var brushA = new SolidBrush(Color.SteelBlue);
        var brushB = new SolidBrush(Color.OrangeRed);
        var axisPen = new Pen(Color.Gray, 1);
        var font = new Font("Arial", 8);

        int ScaleX(double val) => padLeft + (int)((val / maxX) * drawWidth);
        int ScaleY(double val) => h - padBottom - (int)((val / maxY) * drawHeight);

        g.DrawLine(axisPen, padLeft, h - padBottom, padLeft, h - padBottom - drawHeight); 
        g.DrawLine(axisPen, padLeft, h - padBottom, padLeft + drawWidth, h - padBottom);  

        string format = maxY < 1.0 ? "F2" : (maxY < 10.0 ? "F1" : "F0");
        
        for (int i = 0; i <= 5; i++)
        {
            double val = maxY * i / 5;
            int yPos = ScaleY(val);
            g.DrawLine(axisPen, padLeft - 5, yPos, padLeft, yPos);
            g.DrawString(val.ToString(format), font, Brushes.Black, 5, yPos - 6);
        }

        foreach (var res in experimentResults)
        {
            int xPos = ScaleX(res.n);
            g.DrawLine(axisPen, xPos, h - padBottom, xPos, h - padBottom + 5);
            g.DrawString(res.n.ToString(), font, Brushes.Black, xPos - 10, h - padBottom + 8);
        }
        
        g.DrawString("N (Количество слов)", font, Brushes.Black, padLeft + drawWidth / 2 - 40, h - 15);
        g.DrawString("Время (мс)", font, Brushes.Black, 5, padTop - 10);

        for (int i = 0; i < experimentResults.Count - 1; i++)
        {
            var r1 = experimentResults[i];
            var r2 = experimentResults[i + 1];
            Point p1A = new(ScaleX(r1.n), ScaleY(r1.a));
            Point p2A = new(ScaleX(r2.n), ScaleY(r2.a));
            Point p1B = new(ScaleX(r1.n), ScaleY(r1.b));
            Point p2B = new(ScaleX(r2.n), ScaleY(r2.b));

            g.DrawLine(penA, p1A, p2A);
            g.DrawLine(penB, p1B, p2B);

            g.FillEllipse(brushA, p1A.X - 3, p1A.Y - 3, 6, 6);
            g.FillEllipse(brushB, p1B.X - 3, p1B.Y - 3, 6, 6);
            
            if (i == experimentResults.Count - 2)
            {
                g.FillEllipse(brushA, p2A.X - 3, p2A.Y - 3, 6, 6);
                g.FillEllipse(brushB, p2B.X - 3, p2B.Y - 3, 6, 6);
            }
        }

        g.DrawString("— Алгоритм A", font, Brushes.SteelBlue, padLeft + 10, padTop - 20);
        g.DrawString("— Алгоритм B", font, Brushes.OrangeRed, padLeft + 110, padTop - 20);
    }
}