using System.Collections.Generic;
using System.Globalization;
using System.Text;

// Tiny JSON reader (objects -> Dictionary<string,object>, arrays -> List<object>, numbers -> double).
// JsonUtility can't do dictionaries / free-form params, and level data needs both.
public static class MiniJson
{
    public static object Parse(string s) { int i = 0; var v = Val(s, ref i); return v; }
    static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
    static object Val(string s, ref int i)
    {
        Ws(s, ref i); if (i >= s.Length) return null; char c = s[i];
        if (c == '{')
        {
            var d = new Dictionary<string, object>(); i++; Ws(s, ref i);
            if (s[i] == '}') { i++; return d; }
            while (true) { Ws(s, ref i); var k = Str(s, ref i); Ws(s, ref i); i++; d[k] = Val(s, ref i); Ws(s, ref i); if (s[i] == ',') { i++; continue; } i++; return d; }
        }
        if (c == '[')
        {
            var l = new List<object>(); i++; Ws(s, ref i);
            if (s[i] == ']') { i++; return l; }
            while (true) { l.Add(Val(s, ref i)); Ws(s, ref i); if (s[i] == ',') { i++; continue; } i++; return l; }
        }
        if (c == '"') return Str(s, ref i);
        if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
        if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
        if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
        int st = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
        return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
    }
    static string Str(string s, ref int i)
    {
        var sb = new StringBuilder(); i++;
        while (s[i] != '"')
        {
            if (s[i] == '\\')
            {
                i++; char e = s[i];
                if (e == 'n') sb.Append('\n'); else if (e == 't') sb.Append('\t'); else if (e == 'u') { sb.Append((char)int.Parse(s.Substring(i + 1, 4), NumberStyles.HexNumber)); i += 4; }
                else sb.Append(e);
            }
            else sb.Append(s[i]);
            i++;
        }
        i++; return sb.ToString();
    }
}

// typed accessors over the parsed tree
public class JObj
{
    public Dictionary<string, object> d;
    public JObj(object o) { d = o as Dictionary<string, object> ?? new Dictionary<string, object>(); }
    public bool Has(string k) => d.ContainsKey(k) && d[k] != null;
    public string S(string k, string def = "") => Has(k) ? System.Convert.ToString(d[k], CultureInfo.InvariantCulture) : def;
    public float F(string k, float def = 0) => Has(k) && d[k] is double v ? (float)v : def;
    public int I(string k, int def = 0) => Has(k) && d[k] is double v ? (int)v : def;
    public bool B(string k, bool def = false) => Has(k) && d[k] is bool v ? v : def;
    public JObj O(string k) => new JObj(Has(k) ? d[k] : null);
    public List<object> L(string k) => Has(k) ? d[k] as List<object> ?? new List<object>() : new List<object>();
    public List<string> Strs(string k) { var r = new List<string>(); foreach (var o in L(k)) r.Add(System.Convert.ToString(o, CultureInfo.InvariantCulture)); return r; }
    public static int[] Ints(object o) { var l = o as List<object>; var r = new int[l?.Count ?? 0]; for (int i = 0; i < r.Length; i++) r[i] = (int)(double)l[i]; return r; }
}
