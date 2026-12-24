using Lab4SortingApp.Algorithms;

namespace Lab4SortingApp.UI;

public class TabInternalSort : TabPage
{
    private readonly TextBox txtArray = new() { Multiline = true, Dock = DockStyle.Fill };
    private readonly ComboBox cmbAlgo = new() { Dock = DockStyle.Fill };
    private readonly NumericUpDown numDelay = new() { Minimum = 0, Maximum = 2000, Value = 200, Dock = DockStyle.Fill };
    private readonly NumericUpDown numLen = new() { Minimum = 5, Maximum = 200, Value = 30, Dock = DockStyle.Fill };
    private readonly Button btnRandom = new() { Text = "Сгенерировать массив", Dock = DockStyle.Top, Height = 30 };
    private readonly Button btnStart = new() { Text = "Старт", Dock = DockStyle.Left, Width = 80 };
    private readonly Button btnPause = new() { Text = "Пауза", Dock = DockStyle.Left, Width = 80 };
    private readonly Button btnStop = new() { Text = "Стоп", Dock = DockStyle.Left, Width = 80 };
    private readonly Button btnSaveLog = new() { Text = "Сохранить лог", Dock = DockStyle.Left, Width = 120 };
    private readonly Panel canvas = new() { Dock = DockStyle.Fill, BackColor = Color.White };
    private readonly RichTextBox logBox = new() { Dock = DockStyle.Bottom, Height = 180 };
    private readonly Label lblCounters = new() { Dock = DockStyle.Bottom, Height = 24 };

    private int[] currentArray = Array.Empty<int>();
    private int highlightA = -1, highlightB = -1;
    private CancellationTokenSource? cts;
    private readonly ManualResetEventSlim pauseEvent = new(true);
    private readonly StepLogger logger = new();

    public TabInternalSort()
    {
        Text = "1. Внутренняя сортировка";

        var top = new TableLayoutPanel { Dock = DockStyle.Top, Height = 130, ColumnCount = 2, RowCount = 4 };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        top.Controls.Add(new Label { Text = "Длина массива:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        top.Controls.Add(numLen, 1, 0);
        top.Controls.Add(new Label { Text = "Задержка (мс):", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        top.Controls.Add(numDelay, 1, 1);
        top.Controls.Add(new Label { Text = "Алгоритм:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
        top.Controls.Add(cmbAlgo, 1, 2);
        top.Controls.Add(new Label { Text = "Массив:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 3);
        
        var pnlArray = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 4) };
        pnlArray.Controls.Add(txtArray);
        top.Controls.Add(pnlArray, 1, 3);

        top.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        top.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        top.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        top.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));

        var panelRandom = new Panel { Dock = DockStyle.Top, Height = 35, Padding = new Padding(0, 5, 0, 0) };
        panelRandom.Controls.Add(btnRandom);

        var buttons = new Panel { Dock = DockStyle.Top, Height = 40 };
        buttons.Controls.Add(btnSaveLog);
        buttons.Controls.Add(btnStop);
        buttons.Controls.Add(btnPause);
        buttons.Controls.Add(btnStart);

        Controls.Add(canvas);
        Controls.Add(logBox);
        Controls.Add(lblCounters);
        Controls.Add(buttons);
        Controls.Add(panelRandom);
        Controls.Add(top);

        cmbAlgo.Items.AddRange(new[]
        {
            "Сортировка обменом (ExchangeSort)",
            "Сортировка вставками (InsertSort)",
            "Сортировка расчёской (CombSort)",
            "Пирамидальная сортировка (HeapSort)"
        });
        cmbAlgo.SelectedIndex = 0;
        txtArray.Text = "5, 3, 8, 1, 9, 2, 7, 4, 6";

        btnRandom.Click += (_, _) => GenerateRandom();
        btnStart.Click += async (_, _) => await StartSortAsync();
        btnPause.Click += (_, _) => TogglePause();
        btnStop.Click += (_, _) => StopSort();
        btnSaveLog.Click += (_, _) => SaveLog();
        canvas.Paint += DrawCanvas;
    }

    private void GenerateRandom()
    {
        var rnd = new Random();
        currentArray = Enumerable.Range(0, (int)numLen.Value).Select(_ => rnd.Next(1, 100)).ToArray();
        txtArray.Text = string.Join(", ", currentArray);
        highlightA = highlightB = -1;
        canvas.Invalidate();
    }

    private void TogglePause()
    {
        if (pauseEvent.IsSet) { pauseEvent.Reset(); btnPause.Text = "Продолжить"; }
        else { pauseEvent.Set(); btnPause.Text = "Пауза"; }
    }

    private void StopSort() => cts?.Cancel();

    private async Task StartSortAsync()
    {
        if (!TryParseArray(out var arr)) { MessageBox.Show("Введите числа."); return; }

        btnStart.Enabled = false;
        currentArray = arr;
        logger.Reset();
        logBox.Clear();
        lblCounters.Text = "Счётчики: 0 сравнений, 0 перестановок";

        cts = new CancellationTokenSource();
        pauseEvent.Set();
        var token = cts.Token;
        int delay = (int)numDelay.Value;
        var algo = cmbAlgo.SelectedIndex;
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        var generator = algo switch
        {
            0 => InternalSort.ExchangeSort(arr, logger),
            1 => InternalSort.InsertSort(arr, logger),
            2 => InternalSort.CombSort(arr, logger),
            3 => InternalSort.HeapSort(arr, logger),
            _ => InternalSort.ExchangeSort(arr, logger)
        };

        try
        {
            foreach (var step in generator)
            {
                if (token.IsCancellationRequested) break;
                while (!pauseEvent.IsSet)
                {
                    await Task.Delay(50, token); 
                    if (token.IsCancellationRequested) break;
                }
                if (token.IsCancellationRequested) break;

                currentArray = step.ArraySnapshot;
                highlightA = step.IndexA;
                highlightB = step.IndexB;

                logBox.AppendText(step.Message + Environment.NewLine);
                lblCounters.Text = $"Счётчики: {logger.Comparisons} сравнений, {logger.Swaps} перестановок";
                
                canvas.Invalidate();
                Application.DoEvents(); 
                logBox.ScrollToCaret();

                if (delay > 0) await Task.Delay(delay, token);
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            stopwatch.Stop();
            lblCounters.Text += $" | Время: {stopwatch.ElapsedMilliseconds} мс";
            highlightA = highlightB = -1;
            canvas.Invalidate();
            btnStart.Enabled = true;
            btnPause.Text = "Пауза";
        }
    }

    private bool TryParseArray(out int[] arr)
    {
        var parts = txtArray.Text.Split(new[] { ',', ' ', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        var list = new List<int>();
        foreach (var p in parts) if (int.TryParse(p, out var v)) list.Add(v);
        arr = list.ToArray();
        return arr.Length > 0;
    }

    private void DrawCanvas(object? sender, PaintEventArgs e)
    {
        if (currentArray.Length == 0) return;
        var g = e.Graphics;
        int w = canvas.Width / currentArray.Length;
        int max = Math.Max(1, currentArray.Max());
        int h = canvas.Height;

        for (int i = 0; i < currentArray.Length; i++)
        {
            int barH = (int)((double)currentArray[i] / max * (h - 20));
            var brush = (i == highlightA || i == highlightB) ? Brushes.Red : Brushes.SteelBlue;
            g.FillRectangle(brush, i * w + 2, h - barH - 2, w - 4, barH);
            g.DrawString(currentArray[i].ToString(), SystemFonts.DefaultFont, Brushes.Black, i * w + 2, h - barH - 18);
        }
    }

    private void SaveLog()
    {
        using var dlg = new SaveFileDialog { Filter = "Text files (*.txt)|*.txt" };
        if (dlg.ShowDialog() == DialogResult.OK) File.WriteAllText(dlg.FileName, logger.Log.ToString());
    }
}