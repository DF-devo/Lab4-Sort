using System.Globalization;

namespace Lab4SortingApp.Algorithms;

public static class ExternalSort
{
    public class ExternalStep
    {
        public string Description = "";
        public List<string[]> CurrentData = new();
        public string File1Info = "";
        public string File2Info = "";
        public string ResultInfo = "";
        public List<List<string[]>> Runs = new();
        public int ActiveRunA = -1;
        public int ActiveRunB = -1;
        public List<string[]> Merged = new();
        public List<List<string[]>> OutputRuns = new();
    }

    // 1. Прямое слияние (с заданным размером серии)
    public static IEnumerable<ExternalStep> StraightMerge(List<string[]> rows, int keyCol, int runSize, StepLogger log)
    {
        var runs = new List<List<string[]>>();
        for (int i = 0; i < rows.Count; i += runSize)
        {
            var chunk = rows.Skip(i).Take(runSize).ToList();
            chunk.Sort((x, y) => string.Compare(x[keyCol], y[keyCol], StringComparison.CurrentCulture));
            runs.Add(chunk);
        }

        log.LogInfo($"Прямое слияние: разбиваем на {runs.Count} серий по {runSize} записей.");
        yield return new ExternalStep 
        { 
            Description = "Начальное разбиение на серии.", 
            CurrentData = runs.SelectMany(r => r).ToList(),
            File1Info = $"Файл 1: {runs.Count} серий",
            File2Info = "Файл 2: пуст",
            ResultInfo = "Результат: пуст", Runs = runs.Select(r => r.ToList()).ToList()
        };

        while (runs.Count > 1)
        {
            var next = new List<List<string[]>>();
            for (int i = 0; i < runs.Count; i += 2)
            {
                if (i + 1 >= runs.Count) { next.Add(runs[i]); continue; }
                var merged = new List<string[]>();
                int p = 0, q = 0;
                var A = runs[i]; var B = runs[i + 1];
                while (p < A.Count && q < B.Count)
                {
                    if (string.Compare(A[p][keyCol], B[q][keyCol], StringComparison.CurrentCulture) <= 0) { merged.Add(A[p]); p++; }
                    else { merged.Add(B[q]); q++; }
                    
                    yield return new ExternalStep 
                    { 
                        Description = "Сливаем две серии...", 
                        CurrentData = next.SelectMany(r => r).Concat(merged).Concat(A.Skip(p)).Concat(B.Skip(q)).ToList(),
                        File1Info = $"Файл 1: серия A (осталось {A.Count - p})",
                        File2Info = $"Файл 2: серия B (осталось {B.Count - q})",
                        ResultInfo = $"Результат: {merged.Count} записей", Runs = runs.Select(r => r.ToList()).ToList(), ActiveRunA = i, ActiveRunB = i + 1, Merged = merged.ToList(), OutputRuns = next.Select(r => r.ToList()).Append(merged.ToList()).ToList()
                    };
                }
                while (p < A.Count) merged.Add(A[p++]);
                while (q < B.Count) merged.Add(B[q++]);
                next.Add(merged);
            }
            runs = next;
            yield return new ExternalStep { Description = "Завершён проход слияния.", CurrentData = runs.SelectMany(r => r).ToList(), Runs = runs.Select(r => r.ToList()).ToList(), OutputRuns = runs.Select(r => r.ToList()).ToList() };
            log.LogInfo($"Проход слияния завершён, осталось серий: {runs.Count}.");
        }
        yield return new ExternalStep { Description = "Сортировка завершена.", CurrentData = runs.SelectMany(r => r).ToList(), Runs = runs.Select(r => r.ToList()).ToList(), OutputRuns = runs.Select(r => r.ToList()).ToList() };
    }

    // 2. Естественное слияние (с заданным размером серии)
    public static IEnumerable<ExternalStep> NaturalMerge(List<string[]> rows, int keyCol, int runSize, StepLogger log)
    {
        var runs = new List<List<string[]>>();
        var current = new List<string[]> { rows[0] };
        for (int i = 1; i < rows.Count; i++)
        {
            if (string.Compare(rows[i - 1][keyCol], rows[i][keyCol], StringComparison.CurrentCulture) <= 0 && current.Count < runSize)
                current.Add(rows[i]);
            else
            {
                runs.Add(current);
                current = new List<string[]> { rows[i] };
            }
        }
        runs.Add(current);

        log.LogInfo($"Естественное слияние: нашли {runs.Count} серий.");
        yield return new ExternalStep { Description = "Выделили естественные серии.", CurrentData = runs.SelectMany(r => r).ToList(), File1Info = $"Файл 1: {runs.Count} серий", Runs = runs.Select(r => r.ToList()).ToList() };

        while (runs.Count > 1)
        {
            var next = new List<List<string[]>>();
            for (int i = 0; i < runs.Count; i += 2)
            {
                if (i + 1 >= runs.Count) { next.Add(runs[i]); continue; }
                var merged = new List<string[]>();
                int p = 0, q = 0;
                var A = runs[i]; var B = runs[i + 1];
                while (p < A.Count && q < B.Count)
                {
                    if (string.Compare(A[p][keyCol], B[q][keyCol], StringComparison.CurrentCulture) <= 0) merged.Add(A[p++]);
                    else merged.Add(B[q++]);
                    yield return new ExternalStep { Description = "Сливаем серии...", CurrentData = next.SelectMany(r => r).Concat(merged).ToList(), File1Info = $"Файл 1: серия {i + 1}", File2Info = $"Файл 2: серия {i + 2}", ResultInfo = $"Результат: {merged.Count}", Runs = runs.Select(r => r.ToList()).ToList(), ActiveRunA = i, ActiveRunB = i + 1, Merged = merged.ToList(), OutputRuns = next.Select(r => r.ToList()).Append(merged.ToList()).ToList() };
                }
                while (p < A.Count) merged.Add(A[p++]);
                while (q < B.Count) merged.Add(B[q++]);
                next.Add(merged);
            }
            runs = next;
            yield return new ExternalStep { Description = "Завершён проход слияния.", CurrentData = runs.SelectMany(r => r).ToList(), Runs = runs.Select(r => r.ToList()).ToList(), OutputRuns = runs.Select(r => r.ToList()).ToList() };
        }
        yield return new ExternalStep { Description = "Сортировка завершена.", CurrentData = runs.SelectMany(r => r).ToList(), Runs = runs.Select(r => r.ToList()).ToList(), OutputRuns = runs.Select(r => r.ToList()).ToList() };
    }

    // 3. k-путевое слияние
    public static IEnumerable<ExternalStep> KWayMerge(List<string[]> rows, int keyCol, int k, StepLogger log)
    {
        if (k < 2) k = 2;
        var runs = new List<List<string[]>>();
        int size = Math.Max(1, rows.Count / k);
        for (int i = 0; i < rows.Count; i += size)
            runs.Add(rows.GetRange(i, Math.Min(size, rows.Count - i)));

        foreach (var r in runs) r.Sort((x, y) => string.Compare(x[keyCol], y[keyCol], StringComparison.CurrentCulture));

        log.LogInfo($"k-путевое слияние: {runs.Count} серий, k={k}.");
        yield return new ExternalStep { Description = "Разбили на серии.", CurrentData = runs.SelectMany(r => r).ToList(), File1Info = $"Файл 1: {runs.Count} серий", Runs = runs.Select(r => r.ToList()).ToList() };

        while (runs.Count > 1)
        {
            var group = runs.Take(k).ToList();
            runs = runs.Skip(k).ToList();
            var sourceRuns = group.Concat(runs).Select(r => r.ToList()).ToList();

            var merged = new List<string[]>();
            var pos = new int[group.Count];
            while (true)
            {
                int best = -1;
                for (int g = 0; g < group.Count; g++)
                {
                    if (pos[g] >= group[g].Count) continue;
                    if (best == -1 || string.Compare(group[g][pos[g]][keyCol], group[best][pos[best]][keyCol], StringComparison.CurrentCulture) < 0)
                        best = g;
                }
                if (best == -1) break;
                merged.Add(group[best][pos[best]++]);
                yield return new ExternalStep { Description = "k-путевое слияние...", CurrentData = merged.ToList(), File1Info = $"Читаем из {group.Count} файлов", ResultInfo = $"Результат: {merged.Count}", Runs = sourceRuns, ActiveRunA = best, Merged = merged.ToList(), OutputRuns = new List<List<string[]>> { merged.ToList() } };
            }
            runs.Insert(0, merged);
        }
        yield return new ExternalStep { Description = "Сортировка завершена.", CurrentData = runs.SelectMany(r => r).ToList(), Runs = runs.Select(r => r.ToList()).ToList(), OutputRuns = runs.Select(r => r.ToList()).ToList() };
    }
}
