using System;
using System.Collections.Generic;

namespace Echoes.UI
{
    // Balanced word wrap: as few lines as greedy wrapping at maxWidth needs, but with the breaks chosen so the
    // lines are as even as possible (no one-word orphan). The narrowest width that still gives that line count
    // is found by bisection, then wrapped greedily. measure(text) = rendered width in pixels.
    public static class TextWrap
    {
        public static List<string> Balanced(string paragraph, float maxWidth, Func<string, float> measure)
        {
            var words = Words(paragraph);
            var lines = Greedy(words, maxWidth, measure);
            if (lines.Count < 2) return lines;
            float lo = 0f, hi = maxWidth;
            foreach (var w in words) lo = Math.Max(lo, measure(w));
            if (Greedy(words, lo, measure).Count == lines.Count) return Greedy(words, lo, measure);
            for (int i = 0; i < 14 && hi - lo > 0.5f; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (Greedy(words, mid, measure).Count <= lines.Count) hi = mid;
                else lo = mid;
            }
            return Greedy(words, hi, measure);
        }

        // Start index in `text` of every line after the first (the space there becomes the line break).
        // Single spaces between words are assumed, as in narrator lines.
        public static List<int> BreakIndices(string text, float maxWidth, Func<string, float> measure)
        {
            var result = new List<int>();
            int pos = 0;
            var lines = Balanced(text, maxWidth, measure);
            for (int i = 0; i < lines.Count; i++)
            {
                int at = text.IndexOf(lines[i], pos, StringComparison.Ordinal);
                if (at < 0) break;
                if (i > 0) result.Add(at - 1);
                pos = at + lines[i].Length;
            }
            return result;
        }

        static List<string> Greedy(List<string> words, float maxWidth, Func<string, float> measure)
        {
            var lines = new List<string>();
            string line = null;
            foreach (var word in words)
            {
                if (line == null) { line = word; continue; }
                string longer = line + " " + word;
                if (measure(longer) <= maxWidth) { line = longer; continue; }
                lines.Add(line);
                line = word;
            }
            if (line != null) lines.Add(line);
            return lines;
        }

        static List<string> Words(string paragraph)
        {
            var words = new List<string>();
            if (string.IsNullOrEmpty(paragraph)) return words;
            foreach (var w in paragraph.Split(' '))
                if (w.Length > 0) words.Add(w);
            return words;
        }
    }
}
