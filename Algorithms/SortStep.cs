namespace Lab4SortingApp.Algorithms;

/// <summary>Тип шага сортировки.</summary>
public enum StepType
{
    Compare,   // сравниваем два элемента
    Swap,      // меняем местами
    Set,       // записываем значение в ячейку
    Done       // сортировка завершена
}

/// <summary>Один шаг сортировки.</summary>
public class SortStep
{
    public StepType Type { get; init; }
    public int IndexA { get; init; }
    public int IndexB { get; init; }
    public int[] ArraySnapshot { get; init; } = Array.Empty<int>();
    public string Message { get; init; } = "";
    public string[]? StringSnapshot { get; init; } // для вкладки 3
}
