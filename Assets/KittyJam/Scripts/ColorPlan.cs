using System.Collections.Generic;
using UnityEngine;

namespace KittyJam
{
    public sealed class ColorPlan
    {
        private readonly LevelRules _rules;
        private readonly System.Random _random;

        public ColorPlan(LevelRules rules)
        {
            _rules = rules;
            _random = new System.Random(rules.Seed);
        }

        public int[] PaintKittens(Vector3[] positions)
        {
            var left = new int[_rules.ColorCount];
            for (var i = 0; i < Mathf.Max(positions.Length, _rules.ColorCount * 2); i++)
            {
                left[i % left.Length]++;
            }

            var colors = new int[positions.Length];
            for (var i = 0; i < positions.Length; i++)
            {
                colors[i] = PickKittenColor(positions, colors, left, i);
                left[colors[i]]--;
            }

            return colors;
        }

        public List<int> PaintScarf(KittenGrid grid, int[] kittenColors, int firstKitten)
        {
            var segments = new List<Segment>();
            var opened = new bool[kittenColors.Length];
            var layer = new List<int>();
            var lastColor = -1;
            for (var done = 0; done < kittenColors.Length; done++)
            {
                if (layer.Count == 0)
                {
                    grid.CollectReachable(opened, layer);
                }

                var chosen = done == 0 ? layer.IndexOf(firstKitten) : -1;
                var pick = chosen >= 0 ? chosen : PickFromLayer(layer, kittenColors, lastColor);
                var kitten = layer[pick];
                layer.RemoveAt(pick);
                opened[kitten] = true;
                lastColor = kittenColors[kitten];
                Append(segments, lastColor, _rules.ChargesPerKitten);
            }

            ShiftRareColors(segments);
            Split(segments, 0.2f, 0.6f, 1, 5, 1);
            Split(segments, 0.6f, 1f, 1, 5, 1);
            Split(segments, 0f, 1f, 2, 6, 2);
            return Flatten(segments);
        }

        private int PickKittenColor(Vector3[] positions, int[] colors, int[] left, int index)
        {
            var taken = new bool[left.Length];
            for (var i = 0; i < index; i++)
            {
                if ((positions[i] - positions[index]).sqrMagnitude <= _rules.NeighborRadius * _rules.NeighborRadius)
                {
                    taken[colors[i]] = true;
                }
            }

            var color = PickWeighted(left, taken);
            return color >= 0 ? color : PickWeighted(left, new bool[left.Length]);
        }

        private int PickWeighted(int[] weights, bool[] excluded)
        {
            var total = 0;
            for (var i = 0; i < weights.Length; i++)
            {
                total += excluded[i] ? 0 : weights[i];
            }

            if (total == 0)
            {
                return -1;
            }

            var value = _random.Next(total);
            for (var i = 0; i < weights.Length; i++)
            {
                if (excluded[i])
                {
                    continue;
                }

                if (value < weights[i])
                {
                    return i;
                }

                value -= weights[i];
            }

            return -1;
        }

        private int PickFromLayer(List<int> layer, int[] colors, int lastColor)
        {
            var start = _random.Next(layer.Count);
            for (var i = 0; i < layer.Count; i++)
            {
                var index = (start + i) % layer.Count;
                if (colors[layer[index]] != lastColor)
                {
                    return index;
                }
            }

            return start;
        }

        private void ShiftRareColors(List<Segment> segments)
        {
            for (var n = 0; n < 2; n++)
            {
                var from = 5 + _random.Next(Mathf.Max(1, segments.Count - 5));
                var to = from - _random.Next(5, 8);
                if (from >= segments.Count || to < 1)
                {
                    continue;
                }

                var segment = segments[from];
                if (CanInsert(segments, to, segment.Color) && CanClose(segments, from))
                {
                    segments.RemoveAt(from);
                    segments.Insert(to, segment);
                }
            }
        }

        private void Split(List<Segment> segments, float sectionStart, float sectionEnd, int minimum, int maximum, int step)
        {
            var from = Mathf.FloorToInt(segments.Count * sectionStart);
            var to = Mathf.FloorToInt(segments.Count * sectionEnd);
            for (var i = to - 1; i >= from; i--)
            {
                var size = minimum + step * _random.Next((maximum - minimum) / step + 1);
                var target = i + _random.Next(2, 8);
                var segment = segments[i];
                if (segment.Count <= size + 1 || !CanInsert(segments, target, segment.Color))
                {
                    continue;
                }

                segment.Count -= size;
                segments[i] = segment;
                segments.Insert(target, new Segment { Color = segment.Color, Count = size });
            }
        }

        private static bool CanInsert(List<Segment> segments, int index, int color)
        {
            return index > 0 && index < segments.Count && segments[index - 1].Color != color && segments[index].Color != color;
        }

        private static bool CanClose(List<Segment> segments, int index)
        {
            return index + 1 >= segments.Count || segments[index - 1].Color != segments[index + 1].Color;
        }

        private static void Append(List<Segment> segments, int color, int count)
        {
            var last = segments.Count - 1;
            if (last >= 0 && segments[last].Color == color)
            {
                segments[last] = new Segment { Color = color, Count = segments[last].Count + count };
                return;
            }

            segments.Add(new Segment { Color = color, Count = count });
        }

        private static List<int> Flatten(List<Segment> segments)
        {
            var rows = new List<int>();
            for (var i = 0; i < segments.Count; i++)
            {
                for (var n = 0; n < segments[i].Count; n++)
                {
                    rows.Add(segments[i].Color);
                }
            }

            return rows;
        }

        private struct Segment
        {
            public int Color;
            public int Count;
        }
    }
}
