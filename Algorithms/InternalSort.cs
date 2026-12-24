namespace Lab4SortingApp.Algorithms;

public static class InternalSort
{
    // 1. Сортировка обменом (ExchangeSort) — квадратичная
    public static IEnumerable<SortStep> ExchangeSort(int[] src, StepLogger log)
    {
        var a = (int[])src.Clone();
        int n = a.Length;
        for (int i = 0; i < n - 1; i++)
        {
            for (int j = i + 1; j < n; j++)
            {
                log.LogCompare($"Сравниваем a[{i}]={a[i]} и a[{j}]={a[j]}");
                yield return new SortStep { Type = StepType.Compare, IndexA = i, IndexB = j, ArraySnapshot = (int[])a.Clone(), Message = $"Сравниваем a[{i}] и a[{j}]." };
                if (a[i] > a[j])
                {
                    (a[i], a[j]) = (a[j], a[i]);
                    log.LogSwap($"Меняем a[{i}] и a[{j}]");
                    yield return new SortStep { Type = StepType.Swap, IndexA = i, IndexB = j, ArraySnapshot = (int[])a.Clone(), Message = "Меняем элементы местами." };
                }
            }
        }
        yield return Done(a);
    }

    // 2. Сортировка простыми вставками (InsertSort) — квадратичная
    public static IEnumerable<SortStep> InsertSort(int[] src, StepLogger log)
    {
        var a = (int[])src.Clone();
        int n = a.Length;
        for (int i = 1; i < n; i++)
        {
            int key = a[i];
            int j = i - 1;
            while (j >= 0)
            {
                log.LogCompare($"Сравниваем ключ {key} с a[{j}]={a[j]}");
                yield return new SortStep { Type = StepType.Compare, IndexA = j, IndexB = i, ArraySnapshot = (int[])a.Clone(), Message = $"Сравниваем ключ {key} с a[{j}]." };
                if (a[j] <= key) break;
                a[j + 1] = a[j];
                yield return new SortStep { Type = StepType.Set, IndexA = j + 1, ArraySnapshot = (int[])a.Clone(), Message = $"Сдвигаем {a[j]} вправо." };
                j--;
            }
            if (j + 1 != i)
            {
                a[j + 1] = key;
                yield return new SortStep { Type = StepType.Set, IndexA = j + 1, ArraySnapshot = (int[])a.Clone(), Message = $"Ставим ключ {key} на позицию {j + 1}." };
            }
        }
        yield return Done(a);
    }

    // 3. Сортировка расчёской (CombSort) — усовершенствованная
    public static IEnumerable<SortStep> CombSort(int[] src, StepLogger log)
    {
        var a = (int[])src.Clone();
        int n = a.Length;
        int gap = n;
        bool swapped = true;

        while (gap > 1 || swapped)
        {
            gap = (int)(gap / 1.3);
            if (gap < 1) gap = 1;
            swapped = false;

            for (int i = 0; i + gap < n; i++)
            {
                yield return new SortStep { Type = StepType.Compare, IndexA = i, IndexB = i + gap, ArraySnapshot = (int[])a.Clone(), Message = $"Сравниваем элементы с шагом {gap}." };
                if (a[i] > a[i + gap])
                {
                    (a[i], a[i + gap]) = (a[i + gap], a[i]);
                    yield return new SortStep { Type = StepType.Swap, IndexA = i, IndexB = i + gap, ArraySnapshot = (int[])a.Clone(), Message = "Меняем элементы местами." };
                    swapped = true;
                }
            }
        }
        yield return Done(a);
    }

    // 4. Пирамидальная сортировка (HeapSort) — усовершенствованная
    public static IEnumerable<SortStep> HeapSort(int[] src, StepLogger log)
    {
        var a = (int[])src.Clone();
        int n = a.Length;

        for (int i = n / 2 - 1; i >= 0; i--)
            foreach (var s in SiftDown(a, i, n, log)) yield return s;

        for (int end = n - 1; end > 0; end--)
        {
            yield return new SortStep { Type = StepType.Swap, IndexA = 0, IndexB = end, ArraySnapshot = (int[])a.Clone(), Message = $"Максимум {a[0]} уходит в конец." };
            (a[0], a[end]) = (a[end], a[0]);
            foreach (var s in SiftDown(a, 0, end, log)) yield return s;
        }
        yield return Done(a);
    }

    private static IEnumerable<SortStep> SiftDown(int[] a, int root, int n, StepLogger log)
    {
        while (true)
        {
            int child = 2 * root + 1;
            if (child >= n) yield break;
            if (child + 1 < n)
            {
                yield return new SortStep { Type = StepType.Compare, IndexA = child, IndexB = child + 1, ArraySnapshot = (int[])a.Clone(), Message = $"Ищем большего ребёнка." };
                if (a[child + 1] > a[child]) child++;
            }
            yield return new SortStep { Type = StepType.Compare, IndexA = root, IndexB = child, ArraySnapshot = (int[])a.Clone(), Message = $"Сравниваем корень {a[root]} с ребёнком {a[child]}." };
            if (a[root] >= a[child]) yield break;

            (a[root], a[child]) = (a[child], a[root]);
            yield return new SortStep { Type = StepType.Swap, IndexA = root, IndexB = child, ArraySnapshot = (int[])a.Clone(), Message = "Меняем корень и ребёнка." };
            root = child;
        }
    }

    private static SortStep Done(int[] a) => new()
    {
        Type = StepType.Done,
        ArraySnapshot = (int[])a.Clone(),
        Message = "Сортировка завершена!"
    };
}