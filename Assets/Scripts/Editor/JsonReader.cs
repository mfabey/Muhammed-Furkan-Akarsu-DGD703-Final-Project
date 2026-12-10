using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MetroKapisi.EditorAraclari
{
    /// <summary>Small JSON reader for the style guide file. Objects become dictionaries, arrays become lists, numbers become double.</summary>
    public class JsonReader
    {
        readonly string text;
        int index;

        JsonReader(string source) { text = source; }

        public static object Parse(string source)
        {
            var reader = new JsonReader(source);
            object value = reader.ReadValue();
            reader.SkipSpace();
            if (reader.index != source.Length) throw new System.FormatException("JSON: text after the end at " + reader.index);
            return value;
        }

        void SkipSpace() { while (index < text.Length && char.IsWhiteSpace(text[index])) index++; }

        object ReadValue()
        {
            SkipSpace();
            if (index >= text.Length) throw new System.FormatException("JSON: unexpected end");
            char c = text[index];
            if (c == '{') return ReadObject();
            if (c == '[') return ReadArray();
            if (c == '"') return ReadString();
            if (Match("true")) return true;
            if (Match("false")) return false;
            if (Match("null")) return null;
            return ReadNumber();
        }

        bool Match(string word)
        {
            if (string.CompareOrdinal(text, index, word, 0, word.Length) != 0) return false;
            index += word.Length;
            return true;
        }

        Dictionary<string, object> ReadObject()
        {
            var result = new Dictionary<string, object>();
            index++;
            SkipSpace();
            if (text[index] == '}') { index++; return result; }
            while (true)
            {
                SkipSpace();
                string key = ReadString();
                SkipSpace();
                Expect(':');
                result[key] = ReadValue();
                SkipSpace();
                if (text[index] == ',') { index++; continue; }
                Expect('}');
                return result;
            }
        }

        List<object> ReadArray()
        {
            var result = new List<object>();
            index++;
            SkipSpace();
            if (text[index] == ']') { index++; return result; }
            while (true)
            {
                result.Add(ReadValue());
                SkipSpace();
                if (text[index] == ',') { index++; continue; }
                Expect(']');
                return result;
            }
        }

        void Expect(char c)
        {
            if (index >= text.Length || text[index] != c) throw new System.FormatException("JSON: expected '" + c + "' at " + index);
            index++;
        }

        string ReadString()
        {
            Expect('"');
            var builder = new StringBuilder();
            while (true)
            {
                if (index >= text.Length) throw new System.FormatException("JSON: string without end");
                char c = text[index++];
                if (c == '"') return builder.ToString();
                if (c != '\\') { builder.Append(c); continue; }
                char e = text[index++];
                switch (e)
                {
                    case 'n': builder.Append('\n'); break;
                    case 't': builder.Append('\t'); break;
                    case 'r': builder.Append('\r'); break;
                    case 'b': builder.Append('\b'); break;
                    case 'f': builder.Append('\f'); break;
                    case 'u':
                        builder.Append((char)int.Parse(text.Substring(index, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        index += 4;
                        break;
                    default: builder.Append(e); break;
                }
            }
        }

        double ReadNumber()
        {
            int start = index;
            while (index < text.Length && "+-0123456789.eE".IndexOf(text[index]) >= 0) index++;
            if (start == index) throw new System.FormatException("JSON: unexpected character at " + index);
            return double.Parse(text.Substring(start, index - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }
    }
}
