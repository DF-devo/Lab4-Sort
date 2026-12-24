namespace Lab4SortingApp.Algorithms;

public static class WordSort
{
    // -------- QuickSort (базовый/усовершенствованный) --------
    public static void QuickSort(string[] a, StepLogger log)
    {
        Qs(a, 0, a.Length - 1, log);
    }

    private static void Qs(string[] a, int lo, int hi, StepLogger log)
    {
        if (lo >= hi) return;
        int i = lo, j = hi;
        string pivot = a[(lo + hi) / 2];
        while (i <= j)
        {
            while (string.Compare(a[i], pivot, StringComparison.Ordinal) < 0)
            { log.LogCompare($"a[{i}]=\"{a[i]}\" < \"{pivot}\""); i++; }
            while (string.Compare(a[j], pivot, StringComparison.Ordinal) > 0)
            { log.LogCompare($"a[{j}]=\"{a[j]}\" > \"{pivot}\""); j--; }
            if (i <= j)
            {
                (a[i], a[j]) = (a[j], a[i]);
                log.LogSwap($"Меняем \"{a[j]}\" и \"{a[i]}\".");
                i++; j--;
            }
        }
        Qs(a, lo, j, log);
        Qs(a, i, hi, log);
    }

    // -------- MergeSort (альтернатива) --------
    public static void MergeSort(string[] a, StepLogger log)
    {
        if (a.Length < 2) return;
        var tmp = new string[a.Length];
        Ms(a, tmp, 0, a.Length - 1, log);
    }

    private static void Ms(string[] a, string[] tmp, int lo, int hi, StepLogger log)
    {
        if (lo >= hi) return;
        int mid = (lo + hi) / 2;
        Ms(a, tmp, lo, mid, log);
        Ms(a, tmp, mid + 1, hi, log);
        int i = lo, j = mid + 1, k = lo;
        while (i <= mid && j <= hi)
        {
            log.LogCompare($"\"{a[i]}\" vs \"{a[j]}\"");
            if (string.Compare(a[i], a[j], StringComparison.Ordinal) <= 0)
                tmp[k++] = a[i++];
            else tmp[k++] = a[j++];
        }
        while (i <= mid) tmp[k++] = a[i++];
        while (j <= hi) tmp[k++] = a[j++];
        for (int t = lo; t <= hi; t++) a[t] = tmp[t];
    }

    // -------- RadixSort (поразрядная, LSD) --------
    public static void RadixSort(string[] a, StepLogger log)
    {
        if (a.Length == 0) return;
        
        // Находим максимальную длину слова
        int maxLen = a.Max(s => s.Length);

        // Проходим по каждому разряду (справа налево)
        for (int pos = maxLen - 1; pos >= 0; pos--)
        {
            // Используем Dictionary вместо массива на 256 элементов, 
            // чтобы поддерживать кириллицу и любые другие символы
            var buckets = new Dictionary<int, List<string>>();

            foreach (var s in a)
            {
                // Если слово короче текущей позиции, считаем его символ "пустым" (0)
                int c = pos < s.Length ? s[pos] : 0;
                
                if (!buckets.ContainsKey(c))
                    buckets[c] = new List<string>();
                
                buckets[c].Add(s);
                log.LogCompare($"Раскладываем \"{s}\" в корзину {c}.");
            }

            // Собираем обратно, сортируя ключи корзин
            int idx = 0;
            foreach (var key in buckets.Keys.OrderBy(k => k))
            {
                foreach (var s in buckets[key])
                {
                    a[idx++] = s;
                }
            }
            log.LogSwap($"После разряда {pos}: массив пересобран.");
        }
    }

    // -------- ABC-сортировка (MSD, упрощённая и безопасная) --------
    public static void AbcSort(string[] a, StepLogger log)
    {
        if (a.Length == 0) return;
        
        // Создаем корзины (256 для символов + 1 для пустого места)
        var buckets = new List<string>[257];
        for (int i = 0; i < 257; i++) buckets[i] = new List<string>();

        foreach (var s in a)
        {
            // Если слово пустое, отправляем его в корзину 0
            int c = 0; 
            if (s.Length > 0)
            {
                // Берем код первого символа и сдвигаем на 1
                c = s[0] + 1; 
            }
            
            // Защита от выхода за границы (для Unicode-символов)
            c = c % 257;
            buckets[c].Add(s);
            log.LogCompare($"\"{s}\" → корзина {c}.");
        }

        // Собираем обратно
        int idx = 0;
        foreach (var b in buckets)
        {
            if (b.Count > 0)
            {
                // Сортируем содержимое корзины обычным способом
                if (b.Count > 1)
                {
                    b.Sort(StringComparer.Ordinal);
                }
                
                foreach (var s in b)
                {
                    a[idx++] = s;
                }
            }
        }
        log.LogSwap("ABC-сортировка завершена.");
    }
}