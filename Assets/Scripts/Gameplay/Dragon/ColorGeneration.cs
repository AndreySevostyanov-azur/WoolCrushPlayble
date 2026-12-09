using System;
using System.Collections.Generic;
using AzurGames.Wool.Gameplay;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Playeble.Scripts.Gameplay.Dragon
{
    [Serializable]
    public struct IntRange
    {
        public int Min;
        public int Max;

        public IntRange(int min, int max)
        {
            Min = min;
            Max = max;
        }

        public bool Contains(int value)
        {
            return Min <= value && value <= Max;
        }
    }

    /// <summary>Настройки покраски блоков (WoolCrush BlocksColorConfig). По умолчанию — "Level2 Blocks" (уровень Basic_1).</summary>
    [Serializable]
    public sealed class BlockColorSettings
    {
        [Tooltip("Красить блоки генератором (иначе — случайный цвет из DragonColorBlock.Awake)")]
        public bool Enabled = true;
        [Tooltip("Минимальное и максимальное кол-во блоков одного цвета")]
        public IntRange SameColorRange = new IntRange(2, 6);
        [Tooltip("0 — максимально равномерно, 1 — кол-ва блоков цветов разъезжаются к Min/Max")]
        [Range(0f, 1f)] public float ColorSpread = 1f;
        public bool HasColorLimit;
        [Min(0)] public int MaxColors;
        public Colors[] Palette =
        {
            Colors.Red,
            Colors.Yellow,
            Colors.Cyan,
            Colors.Purple,
            Colors.Pink,
            Colors.Green,
            Colors.Blue,
            Colors.Orange,
        };
        [Tooltip("Радиус, в котором соседние блоки стараются не повторять цвет (BoxPainterSystem.NeighborRadius)")]
        [Min(0f)] public float NeighborRadius = 2.5f;
    }

    [Serializable]
    public struct OddSplitSection
    {
        [Tooltip("Сколько разных цветов можно поделить в этом диапазоне")]
        [Min(0)] public int Colors;
        [Tooltip("Диапазон длины дракона в %, от головы")]
        public IntRange Range;
    }

    [Serializable]
    public struct EvenSplitPreset
    {
        [Min(0)] public int Splits;
        [Range(0f, 100f)] public float Chance;

        public EvenSplitPreset(int splits, float chance)
        {
            Splits = splits;
            Chance = chance;
        }
    }

    /// <summary>Настройки раскраски дракона (WoolCrush DragonColorsConfig). По умолчанию — "Dragon Level 2" (уровень Basic_1).</summary>
    [Serializable]
    public sealed class DragonColorSettings
    {
        [Tooltip("Генерировать порядок цветов дракона (иначе — по порядку массива блоков)")]
        public bool Enabled = true;
        [Tooltip("Максимальная длина секции одного цвета")]
        [Min(1)] public int LengthLimit = 11;

        [Header("Глубокие цвета (перенос к голове)")]
        [Min(0)] public int DeepColorsCount;
        [Min(0)] public int DeepSegmentsCount;
        [Tooltip("Начальный диапазон размещения, в секциях от головы")]
        public IntRange DeepStartingRange;
        [Tooltip("Расстояние между перенесёнными секциями")]
        public IntRange DeepOffset;

        [Header("Нечётное деление")]
        public IntRange OddOptions = new IntRange(1, 5);
        public OddSplitSection[] OddSections = new OddSplitSection[0];

        [Header("Чётное деление")]
        public EvenSplitPreset EvenSmall = new EvenSplitPreset(2, 40f);
        public EvenSplitPreset EvenMedium = new EvenSplitPreset(1, 60f);
        public EvenSplitPreset EvenLarge = new EvenSplitPreset(2, 80f);
        public IntRange EvenOffset = new IntRange(1, 3);

        public EvenSplitPreset GetEven(int shape)
        {
            switch ((BoxType)shape)
            {
                case BoxType.Small:
                    return EvenSmall;
                case BoxType.Medium:
                    return EvenMedium;
                case BoxType.Large:
                    return EvenLarge;
            }

            return default(EvenSplitPreset);
        }
    }

    /// <summary>
    /// Порт WoolCrush BoxPainterSystem: целевые количества блоков на цвет + раскраска
    /// с избеганием одинаковых цветов у соседей.
    /// </summary>
    public static class BlockColorPainter
    {
        public static void Paint(IList<DragonColorBlock> source, BlockColorSettings settings)
        {
            if (source == null || settings == null || settings.Palette == null)
            {
                return;
            }

            var blocks = new List<DragonColorBlock>(source.Count);
            for (var i = 0; i < source.Count; i++)
            {
                var block = source[i];
                if (block != null && block.RandomizeColor && !blocks.Contains(block))
                {
                    blocks.Add(block);
                }
            }

            var totalBoxes = blocks.Count;
            if (totalBoxes == 0)
            {
                return;
            }

            var listed = settings.Palette.Length;
            var requested = settings.HasColorLimit ? settings.MaxColors : listed;
            var colorsCount = Mathf.Min(requested, listed);
            if (colorsCount <= 0)
            {
                Debug.LogError("[BlockColorPainter] Нет цветов для покраски блоков");
                return;
            }

            var perMin = Mathf.Max(settings.SameColorRange.Min, 0);
            var perMax = Mathf.Max(settings.SameColorRange.Max, settings.SameColorRange.Min);
            var paintedTotal = Mathf.Clamp(totalBoxes, perMin * colorsCount, perMax * colorsCount);
            if (paintedTotal != totalBoxes)
            {
                Debug.LogWarning($"[BlockColorPainter] Блоков {totalBoxes}, а цветов {colorsCount} по {perMin}-{perMax}: распределение посчитано на {paintedTotal}");
            }

            var targetCounts = BuildTargetCounts(colorsCount, paintedTotal, perMin, perMax, settings.ColorSpread);
            ApplyColors(blocks, settings, targetCounts);
        }

        private static int[] BuildTargetCounts(int colorsCount, int totalBoxes, int globalMin, int globalMax, float spread)
        {
            var targetCounts = new int[colorsCount];
            var range = globalMax - globalMin;

            // 1. Равномерное распределение (центр диапазона).
            var baseCount = Mathf.Clamp(Mathf.FloorToInt((float)totalBoxes / colorsCount), globalMin, globalMax);
            for (var i = 0; i < colorsCount; i++)
            {
                targetCounts[i] = baseCount;
            }

            var currentSum = baseCount * colorsCount;
            if (currentSum < totalBoxes)
            {
                var remaining = totalBoxes - currentSum;
                while (remaining > 0)
                {
                    var idx = Random.Range(0, colorsCount);
                    if (targetCounts[idx] >= globalMax)
                    {
                        continue;
                    }

                    targetCounts[idx]++;
                    remaining--;
                }
            }
            else if (currentSum > totalBoxes)
            {
                var excess = currentSum - totalBoxes;
                while (excess > 0)
                {
                    var idx = Random.Range(0, colorsCount);
                    if (targetCounts[idx] <= globalMin)
                    {
                        continue;
                    }

                    targetCounts[idx]--;
                    excess--;
                }
            }

            var clampedSpread = Mathf.Clamp01(spread);
            if (clampedSpread <= 0f || range == 0 || colorsCount == 1)
            {
                return targetCounts;
            }

            // 2. "Размазываем" распределение к экстремумам: забрали 1 у одного цвета, отдали другому.
            var maxSteps = Mathf.RoundToInt(colorsCount * range * 0.75f);
            var steps = Mathf.RoundToInt(maxSteps * clampedSpread);
            for (var step = 0; step < steps; step++)
            {
                var from = -1;
                var to = -1;
                for (var attempt = 0; attempt < colorsCount * 2; attempt++)
                {
                    var idx = Random.Range(0, colorsCount);
                    if (targetCounts[idx] > globalMin)
                    {
                        from = idx;
                        break;
                    }
                }

                for (var attempt = 0; attempt < colorsCount * 2; attempt++)
                {
                    var idx = Random.Range(0, colorsCount);
                    if (idx == from)
                    {
                        continue;
                    }

                    if (targetCounts[idx] < globalMax)
                    {
                        to = idx;
                        break;
                    }
                }

                if (from < 0 || to < 0)
                {
                    break;
                }

                targetCounts[from]--;
                targetCounts[to]++;
            }

            return targetCounts;
        }

        private static void ApplyColors(List<DragonColorBlock> blocks, BlockColorSettings settings, int[] targetCounts)
        {
            var colorsCount = targetCounts.Length;
            var remainingCounts = (int[])targetCounts.Clone();
            var colorIndexPerBox = new int[blocks.Count];
            var forbidden = new bool[colorsCount];
            var candidates = new List<int>(colorsCount);
            var radiusSq = settings.NeighborRadius * settings.NeighborRadius;

            for (var current = 0; current < blocks.Count; current++)
            {
                colorIndexPerBox[current] = -1;
                for (var c = 0; c < colorsCount; c++)
                {
                    forbidden[c] = false;
                }

                var currentPos = blocks[current].transform.position;
                for (var prev = 0; prev < current; prev++)
                {
                    if ((currentPos - blocks[prev].transform.position).sqrMagnitude <= radiusSq)
                    {
                        var neighborColor = colorIndexPerBox[prev];
                        if (neighborColor >= 0)
                        {
                            forbidden[neighborColor] = true;
                        }
                    }
                }

                var totalWeight = CollectCandidates(remainingCounts, forbidden, candidates, true);
                if (candidates.Count == 0)
                {
                    // Все оставшиеся цвета уже есть у соседей — берём любые оставшиеся.
                    totalWeight = CollectCandidates(remainingCounts, forbidden, candidates, false);
                }

                if (candidates.Count == 0)
                {
                    Debug.LogWarning($"[BlockColorPainter] Цвета закончились: {blocks.Count - current} блок(ов) остаются со случайным цветом");
                    break;
                }

                // Взвешенный выбор по оставшимся количествам, чтобы соблюсти targetCounts.
                var randomValue = Random.Range(0, totalWeight);
                var chosen = candidates[0];
                for (var i = 0; i < candidates.Count; i++)
                {
                    var remaining = remainingCounts[candidates[i]];
                    if (randomValue < remaining)
                    {
                        chosen = candidates[i];
                        break;
                    }

                    randomValue -= remaining;
                }

                colorIndexPerBox[current] = chosen;
                remainingCounts[chosen]--;
                blocks[current].SetColor(settings.Palette[chosen]);
            }
        }

        private static int CollectCandidates(int[] remainingCounts, bool[] forbidden, List<int> candidates, bool respectForbidden)
        {
            candidates.Clear();
            var totalWeight = 0;
            for (var c = 0; c < remainingCounts.Length; c++)
            {
                if (remainingCounts[c] > 0 && (!respectForbidden || !forbidden[c]))
                {
                    candidates.Add(c);
                    totalWeight += remainingCounts[c];
                }
            }

            return totalWeight;
        }
    }

    /// <summary>
    /// Порт WoolCrush DragonPainterSystem: порядок цветов дракона по симуляции разбора поля,
    /// перенос "глубоких" цветов к голове, нечётное и чётное деление секций.
    /// Индекс 0 — секция у головы (разматывается первой).
    /// </summary>
    public static class DragonColorGenerator
    {
        private const int PercentsMax = 100;

        private struct Segment
        {
            public int Id;
            public Colors Color;
            public int Shape;
            public int Size;
            public bool IsTutorial;
            public bool WasShifted;
        }

        private struct BoxEntry
        {
            public DragonColorBlock Block;
            public Colors Color;
            public int Shape;
            public int Size;
            public bool IsTutorial;
        }

        private sealed class Rarity
        {
            public Colors Color;
            public int Total;
            public int Count;

            public float Average
            {
                get { return Total / (float)Count; }
            }
        }

        public static List<GameContext.DragonScaleColorSlot> Generate(
            IList<DragonColorBlock> source,
            DragonColorBlock tutorialBlock,
            DragonColorSettings settings,
            out int totalTurns)
        {
            totalTurns = 0;
            if (source == null || settings == null)
            {
                return null;
            }

            var maxLength = Mathf.Max(1, settings.LengthLimit);
            var segments = new List<Segment>();
            var splitLimits = new List<int>();
            var randomIndexes = new List<int>();
            List<Rarity> rarities;
            var total = BuildBoxSegments(source, tutorialBlock, settings, segments, splitLimits, randomIndexes, out rarities);
            totalTurns = total;
            if (total <= 0)
            {
                return new List<GameContext.DragonScaleColorSlot>();
            }

            ShiftRareColors(settings, maxLength, segments, splitLimits, randomIndexes, rarities);
            ApplyOddSplits(settings, segments, randomIndexes, total);
            ApplyEvenSplits(settings, maxLength, segments, splitLimits);
            LogSegments(segments);

            var slots = new List<GameContext.DragonScaleColorSlot>(segments.Count);
            for (var i = 0; i < segments.Count; i++)
            {
                var segment = segments[i];
                if (segment.Size <= 0)
                {
                    continue;
                }

                slots.Add(new GameContext.DragonScaleColorSlot
                {
                    Type = segment.Color,
                    Count = segment.Size,
                    ColorOffset = Mathf.Clamp(segment.Color.GetOffset(), 0, 9),
                });
            }

            return slots;
        }

        private static int BuildBoxSegments(
            IList<DragonColorBlock> source,
            DragonColorBlock tutorialBlock,
            DragonColorSettings settings,
            List<Segment> segments,
            List<int> splitLimits,
            List<int> randomIndexes,
            out List<Rarity> rarities)
        {
            var boxes = new List<BoxEntry>(source.Count + 1);
            var raritiesByColor = new Dictionary<Colors, Rarity>();
            rarities = new List<Rarity>();

            for (var i = 0; i <= source.Count; i++)
            {
                // Блок под пальцем учитываем, даже если его забыли положить в массив блоков.
                var block = i < source.Count ? source[i] : tutorialBlock;
                if (block == null || ContainsBlock(boxes, block))
                {
                    continue;
                }

                var entry = new BoxEntry
                {
                    Block = block,
                    Color = block.Type,
                    Shape = (int)block.BoxType,
                    Size = Mathf.Max(0, block.Turns),
                    IsTutorial = block == tutorialBlock,
                };
                boxes.Add(entry);

                if (entry.Size <= 0)
                {
                    continue;
                }

                // DepthComponent.CalculateMoves: сколько блоков надо убрать, чтобы освободить этот.
                var depth = CalculateMoves(block);
                Rarity rarity;
                if (!raritiesByColor.TryGetValue(entry.Color, out rarity))
                {
                    rarity = new Rarity { Color = entry.Color };
                    raritiesByColor.Add(entry.Color, rarity);
                    rarities.Add(rarity);
                }

                rarity.Total += depth;
                rarity.Count++;
            }

            var total = 0;
            var lastSizeBit = 0;
            var lastColor = default(Colors);
            var warnedDeadlock = false;
            while (boxes.Count > 0)
            {
                var selectedIndex = -1;
                var isTutorialSelection = false;
                for (var i = 0; i < boxes.Count; i++)
                {
                    if (boxes[i].IsTutorial)
                    {
                        if (IsUnobstructed(boxes, i))
                        {
                            selectedIndex = i;
                            isTutorialSelection = true;
                        }

                        break;
                    }
                }

                if (!isTutorialSelection)
                {
                    var sizeMask = 0;
                    var colorMask = 0;
                    randomIndexes.Clear();
                    for (var i = 0; i < boxes.Count; i++)
                    {
                        if (IsUnobstructed(boxes, i))
                        {
                            randomIndexes.Add(i);
                            colorMask |= (int)boxes[i].Color;
                            sizeMask |= SizeBit(boxes[i].Shape);
                        }
                    }

                    // Не продолжаем прошлый цвет, если есть другие варианты.
                    if (colorMask != (int)lastColor)
                    {
                        sizeMask = 0;
                        for (var i = randomIndexes.Count - 1; i >= 0; i--)
                        {
                            var box = boxes[randomIndexes[i]];
                            if (box.Color != lastColor)
                            {
                                sizeMask |= SizeBit(box.Shape);
                                continue;
                            }

                            randomIndexes.RemoveAt(i);
                        }
                    }

                    // И, по возможности, прошлый размер.
                    if (sizeMask != lastSizeBit)
                    {
                        for (var i = randomIndexes.Count - 1; i >= 0; i--)
                        {
                            if (SizeBit(boxes[randomIndexes[i]].Shape) == lastSizeBit)
                            {
                                randomIndexes.RemoveAt(i);
                            }
                        }
                    }

                    if (randomIndexes.Count == 0)
                    {
                        // В оригинале здесь исключение (взаимоблокирующие блоки). В плейбле — продолжаем как есть.
                        if (!warnedDeadlock)
                        {
                            warnedDeadlock = true;
                            Debug.LogWarning($"[DragonColorGenerator] Осталось {boxes.Count} взаимоблокирующих блоков, дальше порядок случайный");
                        }

                        for (var i = 0; i < boxes.Count; i++)
                        {
                            randomIndexes.Add(i);
                        }
                    }

                    selectedIndex = randomIndexes[Random.Range(0, randomIndexes.Count)];
                }

                var selected = boxes[selectedIndex];
                boxes.RemoveAt(selectedIndex);
                if (selected.Size <= 0)
                {
                    continue;
                }

                total += selected.Size;
                lastSizeBit = SizeBit(selected.Shape);
                if (selected.Color != lastColor || isTutorialSelection)
                {
                    lastColor = selected.Color;
                    segments.Add(new Segment
                    {
                        Id = segments.Count,
                        Color = selected.Color,
                        Shape = selected.Shape,
                        Size = selected.Size,
                        IsTutorial = selected.IsTutorial,
                    });
                    splitLimits.Add(settings.GetEven(selected.Shape).Splits);
                }
                else
                {
                    var previousIndex = segments.Count - 1;
                    var previous = segments[previousIndex];
                    previous.Shape = Mathf.Max(previous.Shape, selected.Shape);
                    previous.Size += selected.Size;
                    segments[previousIndex] = previous;
                    splitLimits[previous.Id] = settings.GetEven(previous.Shape).Splits;
                }
            }

            return total;
        }

        private static void ShiftRareColors(
            DragonColorSettings settings,
            int maxLength,
            List<Segment> segments,
            List<int> splitLimits,
            List<int> randomIndexes,
            List<Rarity> rarities)
        {
            // Самые "глубокие" цвета (в среднем больше ходов до блока) — первыми.
            rarities.Sort((a, b) => b.Average.CompareTo(a.Average));
            var range = settings.DeepStartingRange;
            var maxColorSwaps = Mathf.Min(settings.DeepColorsCount, rarities.Count);
            for (var shifts = 0; shifts < maxColorSwaps; shifts++)
            {
                var preset = rarities[shifts].Color;
                for (var attempts = 0; attempts < settings.DeepSegmentsCount; attempts++)
                {
                    var position = -1;
                    for (var i = segments.Count - 1; i >= range.Min && i >= 0; i--)
                    {
                        if (position >= 0)
                        {
                            break;
                        }

                        var segment = segments[i];
                        if (segment.Color != preset || segment.WasShifted)
                        {
                            continue;
                        }

                        if (range.Contains(i))
                        {
                            // Уже на нужном расстоянии от головы.
                            segment.WasShifted = true;
                            segments[i] = segment;
                            position = i;
                            continue;
                        }

                        var lastIndex = segments.Count - 1;
                        var minIndex = Mathf.Min(Mathf.Max(range.Min, 0), lastIndex);
                        var maxIndex = Mathf.Min(range.Max, lastIndex);
                        if (maxIndex < minIndex)
                        {
                            continue;
                        }

                        segments.RemoveAt(i);
                        randomIndexes.Clear();
                        for (var offset = maxIndex; offset >= minIndex; offset--)
                        {
                            if (CanInsert(offset, preset, segments))
                            {
                                randomIndexes.Add(offset);
                            }
                        }

                        if (randomIndexes.Count < 1)
                        {
                            segments.Insert(i, segment);
                            continue;
                        }

                        var j = randomIndexes[Random.Range(0, randomIndexes.Count)];
                        segment.WasShifted = true;
                        segments.Insert(j, segment);
                        position = j;
                        if (segment.Size % 2 == 0 && segment.Size > maxLength)
                        {
                            var duplicate = SplitEven(j, maxLength, segments, splitLimits);
                            var back = i > j ? i + 1 : i;
                            segments.Insert(back, duplicate);
                        }
                    }

                    if (position < 0)
                    {
                        break;
                    }

                    var delta = position + 1;
                    range = new IntRange(settings.DeepOffset.Min + delta, settings.DeepOffset.Max + delta);
                }
            }
        }

        private static void ApplyOddSplits(
            DragonColorSettings settings,
            List<Segment> segments,
            List<int> randomIndexes,
            int total)
        {
            var oddSettings = settings.OddSections;
            if (oddSettings == null || oddSettings.Length == 0)
            {
                return;
            }

            var cumulativeLength = 0;
            var sectionIndex = 0;
            var processedColors = 0;
            for (var i = 0; i < segments.Count; i++)
            {
                if (sectionIndex >= oddSettings.Length)
                {
                    break;
                }

                var segment = segments[i];
                if (segment.Size % 2 != 0)
                {
                    cumulativeLength += segment.Size;
                    continue;
                }

                var percent = Weight(cumulativeLength, total);
                cumulativeLength += segment.Size;
                while (sectionIndex < oddSettings.Length && percent >= oddSettings[sectionIndex].Range.Max)
                {
                    sectionIndex++;
                    processedColors = 0;
                }

                if (sectionIndex >= oddSettings.Length)
                {
                    break;
                }

                var range = oddSettings[sectionIndex].Range;
                if (percent < range.Min)
                {
                    continue;
                }

                var colorBit = (int)segment.Color;
                if (segment.IsTutorial || segment.WasShifted || (processedColors & colorBit) == colorBit
                    || CountColors(processedColors) >= oddSettings[sectionIndex].Colors)
                {
                    continue;
                }

                randomIndexes.Clear();
                var extraLength = cumulativeLength;
                var middle = (range.Max + range.Min) / 2;
                var isLeft = Weight(cumulativeLength - segment.Size / 2, total) < middle;
                if (isLeft)
                {
                    for (var j = i + 1; j <= segments.Count && Weight(extraLength, total) <= range.Max; j++)
                    {
                        if (CanInsert(j, segment.Color, segments))
                        {
                            randomIndexes.Add(j);
                        }

                        if (j < segments.Count)
                        {
                            extraLength += segments[j].Size;
                        }
                    }
                }

                if (!isLeft || randomIndexes.Count < 1)
                {
                    extraLength = cumulativeLength;
                    for (var j = i; j >= 0 && Weight(extraLength - segments[j].Size, total) >= range.Min; j--)
                    {
                        if (CanInsert(j, segment.Color, segments))
                        {
                            randomIndexes.Add(j);
                        }

                        extraLength -= segments[j].Size;
                    }
                }

                if (randomIndexes.Count < 1)
                {
                    continue;
                }

                var targetIndex = randomIndexes[randomIndexes.Count - 1];
                Segment duplicate;
                if (!SplitOdd(i, settings.OddOptions, segments, out duplicate))
                {
                    continue;
                }

                processedColors |= (int)duplicate.Color;
                if (targetIndex >= i)
                {
                    cumulativeLength -= duplicate.Size;
                }
                else
                {
                    i++;
                }

                segments.Insert(targetIndex, duplicate);
            }
        }

        private static void ApplyEvenSplits(
            DragonColorSettings settings,
            int maxLength,
            List<Segment> segments,
            List<int> splitLimits)
        {
            var evenOffset = settings.EvenOffset;
            for (var i = 0; i < segments.Count; i++)
            {
                var segment = segments[i];
                var size = segment.Size;
                // Никогда не делим секции, которые нельзя разбить на чётные.
                if (segment.IsTutorial || size < 3 || size <= maxLength && (segment.WasShifted || splitLimits[segment.Id] < 1 || size % 2 != 0))
                {
                    continue;
                }

                // Последнюю секцию дальше не сдвинуть.
                if (segments.Count < i + evenOffset.Min || size <= maxLength && settings.GetEven(segment.Shape).Chance <= Random.Range(0f, 100f))
                {
                    continue;
                }

                var minIndex = Mathf.Max(i + evenOffset.Min, 0);
                var maxIndex = Mathf.Min(i + evenOffset.Max, segments.Count);
                for (var j = minIndex; j <= maxIndex; j++)
                {
                    if (CanInsert(j, segment.Color, segments))
                    {
                        var duplicate = SplitEven(i, maxLength, segments, splitLimits);
                        segments.Insert(j, duplicate);
                        break;
                    }
                }
            }

            for (var i = segments.Count - 1; i >= 0; i--)
            {
                var segment = segments[i];
                var size = segment.Size;
                if (segment.IsTutorial || size < 3 || size <= maxLength)
                {
                    continue;
                }

                var minIndex = Mathf.Min(Mathf.Max(i - evenOffset.Max, 0), segments.Count);
                var maxIndex = Mathf.Max(Mathf.Min(i - evenOffset.Min, segments.Count), 0);
                for (var j = minIndex; j <= maxIndex; j++)
                {
                    if (CanInsert(j, segment.Color, segments))
                    {
                        var duplicate = SplitEven(i, maxLength, segments, splitLimits);
                        segments.Insert(j, duplicate);
                        break;
                    }
                }
            }
        }

        private static bool IsUnobstructed(List<BoxEntry> boxes, int index)
        {
            var blockers = boxes[index].Block.BlockingBlocks;
            if (blockers == null)
            {
                return true;
            }

            for (var b = 0; b < blockers.Length; b++)
            {
                var blocker = blockers[b];
                if (blocker == null)
                {
                    continue;
                }

                for (var j = 0; j < boxes.Count; j++)
                {
                    if (j != index && boxes[j].Block == blocker)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static int CalculateMoves(DragonColorBlock block)
        {
            var moves = new HashSet<DragonColorBlock>();
            CollectBlockers(block, moves);
            moves.Remove(block);
            return moves.Count;
        }

        private static void CollectBlockers(DragonColorBlock block, HashSet<DragonColorBlock> moves)
        {
            var blockers = block.BlockingBlocks;
            if (blockers == null)
            {
                return;
            }

            for (var i = 0; i < blockers.Length; i++)
            {
                var blocker = blockers[i];
                if (blocker != null && moves.Add(blocker))
                {
                    CollectBlockers(blocker, moves);
                }
            }
        }

        private static bool ContainsBlock(List<BoxEntry> boxes, DragonColorBlock block)
        {
            for (var i = 0; i < boxes.Count; i++)
            {
                if (boxes[i].Block == block)
                {
                    return true;
                }
            }

            return false;
        }

        private static int SizeBit(int shape)
        {
            return 1 << (shape + 1);
        }

        private static bool CanInsert(int j, Colors preset, List<Segment> segments)
        {
            return (j == 0 || j > 0 && segments.Count > 0 && segments[j - 1].Color != preset)
                   && (segments.Count == j || j < segments.Count && !segments[j].IsTutorial && segments[j].Color != preset);
        }

        private static int Weight(int cumulative, int total)
        {
            return PercentsMax * cumulative / total;
        }

        private static int CountColors(int mask)
        {
            var value = 0;
            while (mask != 0)
            {
                if ((mask & 1) != 0)
                {
                    value++;
                }

                mask >>= 1;
            }

            return value;
        }

        private static bool SplitOdd(int i, IntRange oddOptions, List<Segment> segments, out Segment duplicate)
        {
            var segment = segments[i];
            var options = new List<int>();
            for (var j = oddOptions.Min; j <= oddOptions.Max && j < segment.Size; j++)
            {
                if (j > 0 && j % 2 == 1)
                {
                    options.Add(j);
                }
            }

            duplicate = segment;
            if (options.Count == 0)
            {
                return false;
            }

            var take = options[Random.Range(0, options.Count)];
            duplicate.Size = take;
            segment.Size -= take;
            segments[i] = segment;
            return true;
        }

        private static Segment SplitEven(int i, int maxLength, List<Segment> segments, List<int> splitLimits)
        {
            var segment = segments[i];
            var length = segment.Size;
            var take = length;
            if (length / maxLength > 0)
            {
                var remaining = take;
                while (remaining >= maxLength || remaining % 2 != 0)
                {
                    remaining--;
                }

                take -= remaining;
            }
            else
            {
                var count = (length - 1) / 2;
                take = count > 0 ? 2 * Random.Range(1, count + 1) : length;
            }

            splitLimits[segment.Id] -= 1;
            var duplicate = segment;
            duplicate.Size = take;
            duplicate.WasShifted = false;
            segment.Size -= take;
            segments[i] = segment;
            return duplicate;
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private static void LogSegments(List<Segment> segments)
        {
            var builder = new System.Text.StringBuilder("[DragonColorGenerator] Секции от головы: ");
            for (var i = 0; i < segments.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(segments[i].Color).Append('x').Append(segments[i].Size);
                if (segments[i].IsTutorial)
                {
                    builder.Append("(tutorial)");
                }
            }

            builder.Append(" | секций=").Append(segments.Count);
            Debug.Log(builder.ToString());
        }
    }
}
