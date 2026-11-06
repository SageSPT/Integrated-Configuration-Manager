using System;
using System.Text;

namespace IntegratedConfigurationManager
{
    // Wraps the words being searched for in TextMeshPro highlight tags.
    internal static class SearchHighlight
    {
        private const string Open = "<mark=#E6C35C40><color=#FFE38F>";
        private const string Close = "</color></mark>";

        private static string[] _terms = new string[0];

        public static void SetTerms(string[] terms)
        {
            _terms = terms ?? new string[0];
        }

        public static string Apply(string text)
        {
            if (string.IsNullOrEmpty(text) || _terms.Length == 0)
            {
                return text;
            }

            bool[] hit = new bool[text.Length];
            bool any = false;
            foreach (string term in _terms)
            {
                if (string.IsNullOrEmpty(term))
                {
                    continue;
                }
                int index = text.IndexOf(term, 0, StringComparison.OrdinalIgnoreCase);
                while (index >= 0)
                {
                    for (int i = index; i < index + term.Length; i++)
                    {
                        hit[i] = true;
                    }
                    any = true;
                    index = text.IndexOf(term, index + term.Length, StringComparison.OrdinalIgnoreCase);
                }
            }
            if (!any)
            {
                return text;
            }

            // leave any rich text tags the mod author put in their own text alone
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != '<')
                {
                    continue;
                }
                int end = text.IndexOf('>', i);
                if (end < 0)
                {
                    break;
                }
                for (int j = i; j <= end; j++)
                {
                    hit[j] = false;
                }
                i = end;
            }

            StringBuilder result = new StringBuilder(text.Length + 64);
            bool open = false;
            for (int i = 0; i < text.Length; i++)
            {
                if (hit[i] && !open)
                {
                    result.Append(Open);
                    open = true;
                }
                else if (!hit[i] && open)
                {
                    result.Append(Close);
                    open = false;
                }
                result.Append(text[i]);
            }
            if (open)
            {
                result.Append(Close);
            }
            return result.ToString();
        }
    }
}
