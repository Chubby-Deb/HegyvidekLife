using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HL.EditorTools.World
{
    /// <summary>
    /// Small strict JSON reader for the Blender export (world.json, materials.json): objects become
    /// <c>Dictionary&lt;string, object&gt;</c>, arrays <c>List&lt;object&gt;</c>, numbers <c>double</c>, plus string, bool and null.
    /// JsonUtility cannot read nested arrays or nulls, hence this reader. Editor-only (M2).
    /// </summary>
    public static class MiniJson
    {
        /// <summary>Parses a JSON text; throws FormatException with the offset on malformed input.</summary>
        public static object Parse(string text)
        {
            if (text == null) throw new ArgumentNullException("text");
            var p = new Parser(text);
            p.SkipWs();
            object value = p.ReadValue();
            p.SkipWs();
            if (!p.End) throw p.Error("trailing characters");
            return value;
        }

        /// <summary>Object member or null.</summary>
        public static object Get(this Dictionary<string, object> obj, string key)
        {
            object v;
            return obj != null && obj.TryGetValue(key, out v) ? v : null;
        }

        /// <summary>Number member, or <paramref name="fallback"/> when missing or null.</summary>
        public static float Num(this Dictionary<string, object> obj, string key, float fallback = 0f)
        {
            object v = obj.Get(key);
            if (v is double) return (float)(double)v;
            if (v is bool) return (bool)v ? 1f : 0f;
            return fallback;
        }

        /// <summary>Double member, or <paramref name="fallback"/>.</summary>
        public static double Dbl(this Dictionary<string, object> obj, string key, double fallback = 0d)
        {
            object v = obj.Get(key);
            return v is double ? (double)v : fallback;
        }

        /// <summary>String member, or <paramref name="fallback"/> when missing, null or not a string.</summary>
        public static string Str(this Dictionary<string, object> obj, string key, string fallback = "")
        {
            object v = obj.Get(key);
            return v as string ?? fallback;
        }

        /// <summary>Bool member, or <paramref name="fallback"/>.</summary>
        public static bool Bool(this Dictionary<string, object> obj, string key, bool fallback = false)
        {
            object v = obj.Get(key);
            if (v is bool) return (bool)v;
            if (v is double) return (double)v != 0d;
            return fallback;
        }

        /// <summary>Array member or an empty list.</summary>
        public static List<object> Arr(this Dictionary<string, object> obj, string key)
        {
            return obj.Get(key) as List<object> ?? new List<object>();
        }

        /// <summary>Object member or null.</summary>
        public static Dictionary<string, object> Obj(this Dictionary<string, object> obj, string key)
        {
            return obj.Get(key) as Dictionary<string, object>;
        }

        private sealed class Parser
        {
            private readonly string s;
            private int i;

            public Parser(string text) { s = text; }

            public bool End { get { return i >= s.Length; } }

            public FormatException Error(string what)
            {
                return new FormatException("JSON " + what + " at offset " + i);
            }

            public void SkipWs()
            {
                while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r')) i++;
            }

            public object ReadValue()
            {
                if (End) throw Error("unexpected end");
                char c = s[i];
                switch (c)
                {
                    case '{': return ReadObject();
                    case '[': return ReadArray();
                    case '"': return ReadString();
                    case 't': Expect("true"); return true;
                    case 'f': Expect("false"); return false;
                    case 'n': Expect("null"); return null;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9')) return ReadNumber();
                        throw Error("unexpected character '" + c + "'");
                }
            }

            private void Expect(string word)
            {
                if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0) throw Error("expected " + word);
                i += word.Length;
            }

            private Dictionary<string, object> ReadObject()
            {
                var obj = new Dictionary<string, object>();
                i++; // {
                SkipWs();
                if (i < s.Length && s[i] == '}') { i++; return obj; }
                while (true)
                {
                    SkipWs();
                    if (End || s[i] != '"') throw Error("expected key");
                    string key = ReadString();
                    SkipWs();
                    if (End || s[i] != ':') throw Error("expected ':'");
                    i++;
                    SkipWs();
                    obj[key] = ReadValue();
                    SkipWs();
                    if (End) throw Error("unterminated object");
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return obj; }
                    throw Error("expected ',' or '}'");
                }
            }

            private List<object> ReadArray()
            {
                var list = new List<object>();
                i++; // [
                SkipWs();
                if (i < s.Length && s[i] == ']') { i++; return list; }
                while (true)
                {
                    SkipWs();
                    list.Add(ReadValue());
                    SkipWs();
                    if (End) throw Error("unterminated array");
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return list; }
                    throw Error("expected ',' or ']'");
                }
            }

            private string ReadString()
            {
                i++; // opening quote
                var sb = new StringBuilder();
                while (true)
                {
                    if (End) throw Error("unterminated string");
                    char c = s[i++];
                    if (c == '"') return sb.ToString();
                    if (c != '\\') { sb.Append(c); continue; }
                    if (End) throw Error("bad escape");
                    char e = s[i++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 > s.Length) throw Error("bad unicode escape");
                            sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            i += 4;
                            break;
                        default: throw Error("bad escape");
                    }
                }
            }

            private double ReadNumber()
            {
                int start = i;
                if (s[i] == '-') i++;
                while (i < s.Length)
                {
                    char c = s[i];
                    if ((c >= '0' && c <= '9') || c == '.' || c == 'e' || c == 'E' || c == '+' || c == '-') i++;
                    else break;
                }
                double value;
                if (!double.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                    throw Error("bad number");
                return value;
            }
        }
    }
}
