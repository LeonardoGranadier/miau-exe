using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ElGato
{
    // A tiny interpreter for ONE line of code, so typed answers are judged by RUNNING the client's tests
    // (any solution that passes is accepted, not only the ones we listed). It understands a common subset
    // of Python, JavaScript, C# and Java expressions: numbers (int vs decimal division where the language
    // has it), strings, booleans, lists, comparisons, and/or/not, ternaries, lambdas, indexing, slices and a
    // handful of the usual string/list/Math methods. Anything else is a runtime error, reported like a real one.
    public static class CodeEval
    {
        public class EvalError : Exception { public EvalError(string m) : base(m) { } }

        public struct CaseResult
        {
            public string Label, Expected, Got;
            public bool Pass;
        }

        // ---------------- Public entry points ----------------

        public static bool HasCases(CodePuzzle p) => p.Cases != null && p.Cases.Length > 0 && !string.IsNullOrEmpty(p.Harness);

        // Runs the puzzle's harness with the typed line for every case.
        public static List<CaseResult> RunCases(CodePuzzle p, string typedLine)
        {
            var results = new List<CaseResult>();
            foreach (var c in p.Cases)
            {
                var parts = c.Split('|');
                string label = parts[0].Trim(), setup = parts.Length > 2 ? parts[1].Trim() : "", expected = parts[parts.Length - 1].Trim();
                var r = new CaseResult { Label = label, Expected = expected };
                try
                {
                    var ctx = new Ctx(p.Language);
                    foreach (var s in SplitTop(setup, ';')) if (s.Trim().Length > 0) ctx.Exec(s);
                    object result = null;
                    if (p.Language == "SQL") result = ctx.RunSql(p.Harness.Replace("{line}", typedLine.Trim()));
                    else foreach (var raw in p.Harness.Split('\n'))
                    {
                        var line = raw.Trim();
                        if (line.Length == 0) continue;
                        if (line == "{line}") { ctx.Exec(typedLine); continue; }
                        if (line == "{body}") { ctx.RunBlock(typedLine); continue; }
                        // "each: stmt" runs stmt once per value the typed for-loop header visited (the loop's body).
                        if (line.StartsWith("each:"))
                        {
                            if (!(ctx.Vars.TryGetValue("__for", out var seen) && seen is List<object> values)) throw new EvalError("SyntaxError: essa linha precisa ser um laço for");
                            foreach (var v in values) { ctx.Vars[(string)ctx.Vars["__forvar"]] = v; ctx.Exec(line.Substring(5)); }
                            continue;
                        }
                        if (line.StartsWith("=")) { result = ctx.Eval(line.Substring(1)); continue; }
                        ctx.Exec(line);
                    }
                    var want = new Ctx(p.Language).Eval(expected);
                    r.Got = Show(result, p.Language);
                    r.Pass = Same(result, want);
                }
                catch (EvalError e) { r.Got = e.Message; r.Pass = false; }
                catch (Exception) { r.Got = "erro ao executar"; r.Pass = false; }
                results.Add(r);
            }
            return results;
        }

        // ---------------- Values ----------------

        public delegate object Fn(object[] args);

        static bool IsNum(object o) => o is long || o is double;
        static double D(object o) => o is long l ? l : o is double d ? d : o is bool b ? (b ? 1 : 0) : throw new EvalError($"TypeError: '{TypeName(o)}' não é número");

        static string TypeName(object o) => o == null ? "null" : o is string ? "texto" : o is bool ? "bool" : IsNum(o) ? "número" : o is List<object> ? "lista" : o is Dictionary<string, object> ? "objeto" : o is Fn ? "função" : o.GetType().Name;

        public static bool Truthy(object o) => o is bool b ? b : o == null ? false : o is long l ? l != 0 : o is double d ? d != 0 : o is string s ? s.Length > 0 : o is List<object> li ? li.Count > 0 : true;

        public static bool Same(object a, object b)
        {
            if (a == null || b == null) return a == null && b == null;
            if (IsNum(a) && IsNum(b)) return Math.Abs(D(a) - D(b)) < 1e-9;
            if (a is List<object> la && b is List<object> lb) return la.Count == lb.Count && la.Zip(lb, Same).All(x => x);
            if (a is bool ba && b is bool bb) return ba == bb;
            if (a is string sa && b is string sb) return sa == sb;
            return false;
        }

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Show(object o, string language)
        {
            bool py = language == "Python";
            switch (o)
            {
                case null: return py ? "None" : language == "JavaScript" ? "undefined" : "null";
                case bool b: return py ? (b ? "True" : "False") : (b ? "true" : "false");
                case long l: return l.ToString(Inv);
                case double d: return double.IsInfinity(d) ? (d > 0 ? "Infinity" : "-Infinity") : d == Math.Floor(d) && Math.Abs(d) < 1e15 && py ? d.ToString("0.0", Inv) : d.ToString("R", Inv);
                case string s: return "\"" + s + "\"";
                case List<object> li: return "[" + string.Join(", ", li.Select(x => Show(x, language))) + "]";
                case Dictionary<string, object> ob: return "{" + string.Join(", ", ob.Select(kv => kv.Key + ": " + Show(kv.Value, language))) + "}";
                default: return o.ToString();
            }
        }

        static IEnumerable<string> SplitTop(string s, char sep)
        {
            int depth = 0, start = 0;
            char quote = '\0';
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (quote != '\0') { if (c == '\\') i++; else if (c == quote) quote = '\0'; continue; }
                if (c == '"' || c == '\'' || c == '`') quote = c;
                else if (c == '(' || c == '[' || c == '{') depth++;
                else if (c == ')' || c == ']' || c == '}') depth--;
                else if (c == sep && depth == 0) { yield return s.Substring(start, i - start); start = i + 1; }
            }
            yield return s.Substring(start);
        }

        // ---------------- Tokens ----------------

        enum K { Num, Str, Id, Op, End }

        struct Tok
        {
            public K Kind;
            public string Text;
            public object Value;
            public override string ToString() => Text;
        }

        static readonly string[] Ops = { "===", "!==", "**", "==", "!=", "<=", ">=", "=>", "->", "&&", "||", "//", "+=", "-=", "*=", "/=", "++", "--", "??", "?." };

        static List<Tok> Lex(string s, string lang)
        {
            var list = new List<Tok>();
            string comment = lang == "Python" ? "#" : lang == "SQL" ? "--" : "//";
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                if (string.CompareOrdinal(s, i, comment, 0, comment.Length) == 0 && !(comment == "//" && lang == "Python")) break;
                if (c == '"' || c == '\'' || c == '`')
                {
                    var sb = new StringBuilder();
                    int j = i + 1;
                    for (; j < s.Length && s[j] != c; j++)
                    {
                        if (s[j] == '\\' && j + 1 < s.Length)
                        {
                            j++;
                            sb.Append(s[j] == 'n' ? '\n' : s[j] == 't' ? '\t' : s[j]);
                        }
                        else sb.Append(s[j]);
                    }
                    if (j >= s.Length) throw new EvalError("SyntaxError: texto sem fechar");
                    list.Add(new Tok { Kind = K.Str, Text = s.Substring(i, j - i + 1), Value = sb.ToString() });
                    i = j + 1;
                    continue;
                }
                if (char.IsDigit(c) || (c == '.' && i + 1 < s.Length && char.IsDigit(s[i + 1])))
                {
                    int j = i;
                    bool dot = false;
                    while (j < s.Length && (char.IsDigit(s[j]) || (s[j] == '.' && !dot && j + 1 < s.Length && char.IsDigit(s[j + 1])) || s[j] == '_'))
                    {
                        if (s[j] == '.') dot = true;
                        j++;
                    }
                    if (j < s.Length && (s[j] == 'e' || s[j] == 'E') && j + 1 < s.Length && (char.IsDigit(s[j + 1]) || s[j + 1] == '-'))
                    {
                        dot = true;
                        j += 2;
                        while (j < s.Length && char.IsDigit(s[j])) j++;
                    }
                    var text = s.Substring(i, j - i).Replace("_", "");
                    bool suffixFloat = j < s.Length && "fFdDmM".IndexOf(s[j]) >= 0;
                    if (suffixFloat) j++;
                    else if (j < s.Length && (s[j] == 'L' || s[j] == 'l')) j++;
                    object v = dot || suffixFloat ? (object)double.Parse(text, Inv) : long.Parse(text, Inv);
                    list.Add(new Tok { Kind = K.Num, Text = s.Substring(i, j - i), Value = v });
                    i = j;
                    continue;
                }
                if (char.IsLetter(c) || c == '_' || c == '$')
                {
                    int j = i;
                    while (j < s.Length && (char.IsLetterOrDigit(s[j]) || s[j] == '_' || s[j] == '$')) j++;
                    list.Add(new Tok { Kind = K.Id, Text = s.Substring(i, j - i) });
                    i = j;
                    continue;
                }
                string op = Ops.FirstOrDefault(o => string.CompareOrdinal(s, i, o, 0, o.Length) == 0) ?? c.ToString();
                list.Add(new Tok { Kind = K.Op, Text = op });
                i += op.Length;
            }
            list.Add(new Tok { Kind = K.End, Text = "" });
            return list;
        }

        // ---------------- Interpreter ----------------

        delegate object Node(Dictionary<string, object> env);

        class Lambda
        {
            public string[] Params;
            public Node Body;
            public Dictionary<string, object> Env;
        }

        class Ctx
        {
            readonly string _lang;
            readonly bool _intDiv, _py, _js, _java, _sql;
            public readonly Dictionary<string, object> Vars = new Dictionary<string, object>();
            List<Tok> _t;
            int _p;

            public Ctx(string language)
            {
                _lang = (language ?? "").StartsWith("C#") ? "C#" : language;
                _intDiv = _lang == "C#" || _lang == "Java";
                _py = _lang == "Python";
                _js = _lang == "JavaScript";
                _java = _lang == "Java";
                _sql = _lang == "SQL";
            }

            Tok Peek(int ahead = 0) => _t[Math.Min(_p + ahead, _t.Count - 1)];
            Tok Next() => _t[_p++];
            bool IsOp(string op, int ahead = 0) => Peek(ahead).Kind == K.Op && Peek(ahead).Text == op;
            bool IsId(string id, int ahead = 0) => Peek(ahead).Kind == K.Id && Peek(ahead).Text == id;
            bool Accept(string op) { if (IsOp(op)) { _p++; return true; } return false; }
            void Expect(string op) { if (!Accept(op)) throw new EvalError($"SyntaxError: esperava '{op}'{(Peek().Kind == K.End ? " no fim da linha" : $" perto de '{Peek().Text}'")}"); }

            public object Eval(string expr)
            {
                _t = Lex(expr, _lang);
                _p = 0;
                var n = Expr();
                if (Peek().Kind != K.End) throw new EvalError($"SyntaxError: '{Peek().Text}' inesperado");
                return n(Vars);
            }

            static readonly HashSet<string> Types = new HashSet<string> { "var", "let", "const", "int", "long", "double", "float", "decimal", "string", "String", "bool", "boolean", "char", "final", "auto" };

            // One line of code: if, return, declarations, assignments (incl. += and ++), or an expression.
            public void Exec(string line)
            {
                foreach (var part in SplitTop(line, ';'))
                {
                    var s = part.Trim();
                    if (s.Length == 0) continue;
                    if (Vars.ContainsKey("__done")) return;
                    ExecOne(s);
                }
            }

            void ExecOne(string s)
            {
                _t = Lex(s, _lang);
                _p = 0;
                if (Peek().Kind == K.End) return;
                if (IsOp("{") || IsOp("}")) { _p++; if (Peek().Kind == K.End) return; }
                if (IsId("await")) _p++;
                if (IsId("for")) { ForHeader(); return; }
                if (IsId("if"))
                {
                    _p++;
                    var cond = Expr()(Vars);
                    bool ok = Truthy(cond);
                    Vars["__cond"] = ok;
                    Accept(":");
                    if (!ok) return; // the rest of the line is the if's body
                }
                // One or more statements ({ a; b; } blocks written on a single line).
                while (Peek().Kind != K.End && !Vars.ContainsKey("__done"))
                {
                    if (Accept(";") || Accept("{") || Accept("}")) continue;
                    Statement();
                    if (Peek().Kind != K.End && !IsOp(";") && !IsOp("}")) throw new EvalError($"SyntaxError: '{Peek().Text}' inesperado");
                }
            }

            // A for-loop header: runs the loop and records the values its variable takes (__for) for the
            // harness's "each:" line, which plays the loop's body.
            void ForHeader()
            {
                _p++;
                var seen = new List<object>();
                string name;
                if (Accept("("))
                {
                    int q = _p;
                    while (Types.Contains(_t[q].Text) && _t[q + 1].Kind == K.Id) q++;
                    if (_t[q].Kind == K.Id && (_t[q + 1].Text == "of" || _t[q + 1].Text == ":" || _t[q + 1].Text == "in"))
                    {
                        // for (const x of lista) / for (Tipo x : lista)
                        name = _t[q].Text;
                        _p = q + 2;
                        seen.AddRange(Items(Expr()(Vars)));
                        Expect(")");
                    }
                    else
                    {
                        name = _t[q].Text;
                        if (!IsOp(";")) Statement();
                        Expect(";");
                        Node cond = IsOp(";") ? (Node)(env => true) : Expr();
                        Expect(";");
                        int stepStart = _p, depth = 0, end = _p;
                        for (; end < _t.Count && _t[end].Kind != K.End; end++)
                        {
                            if (_t[end].Kind != K.Op) continue;
                            if (_t[end].Text == "(") depth++;
                            else if (_t[end].Text == ")") { if (depth == 0) break; depth--; }
                        }
                        if (end >= _t.Count || _t[end].Kind == K.End) throw new EvalError("SyntaxError: faltou fechar o '(' do for");
                        while (Truthy(cond(Vars)))
                        {
                            if (seen.Count >= 1000) throw new EvalError("Loop infinito: o for passou de 1000 voltas");
                            seen.Add(Get(name));
                            if (stepStart == end) continue;
                            _p = stepStart;
                            Statement();
                            if (_p != end) throw new EvalError($"SyntaxError: '{Peek().Text}' inesperado no for");
                        }
                        _p = end + 1;
                    }
                }
                else
                {
                    // Python: for x in iteravel:
                    if (Peek().Kind != K.Id) throw new EvalError("SyntaxError: nome da variável depois do for");
                    name = Next().Text;
                    if (!IsId("in")) throw new EvalError("SyntaxError: faltou o 'in' no for");
                    _p++;
                    seen.AddRange(Items(Expr()(Vars)));
                    Expect(":");
                }
                Accept("{");
                if (Peek().Kind != K.End) throw new EvalError($"SyntaxError: '{Peek().Text}' inesperado depois do for");
                Vars["__for"] = seen;
                Vars["__forvar"] = name;
            }

            // ---------------- Blocks (several lines: if/elif/else, for, while, return) ----------------

            class Stmt
            {
                public string Kind, Head; // "do" (a simple statement), "if", "for", "while"
                public List<Stmt> Body, Else;
            }

            public void RunBlock(string code)
            {
                var block = _py ? ParsePython(code) : ParseBraces(code);
                Run(block);
                Vars.Remove("__break"); Vars.Remove("__continue");
                // A function that ends without return gives None / undefined / null.
                if (!Vars.ContainsKey("__ret")) Vars["__ret"] = null;
            }

            int _steps;

            void Run(List<Stmt> block)
            {
                foreach (var st in block)
                {
                    if (Vars.ContainsKey("__done")) return;
                    if (++_steps > 20000) throw new EvalError("Loop infinito: o código não terminou");
                    switch (st.Kind)
                    {
                        case "do": Exec(st.Head); break;
                        case "if":
                            if (Truthy(Eval(st.Head))) Run(st.Body);
                            else if (st.Else != null) Run(st.Else);
                            break;
                        case "while":
                            while (!Vars.ContainsKey("__done") && Truthy(Eval(st.Head))) { if (!Loop(st.Body)) break; }
                            break;
                        case "for": RunFor(st); break;
                    }
                }
            }

            // One pass of a loop body. False = stop the loop (break or return).
            bool Loop(List<Stmt> body)
            {
                if (++_steps > 20000) throw new EvalError("Loop infinito: o código não terminou");
                Run(body);
                if (Vars.ContainsKey("__break")) { Vars.Remove("__break"); Vars.Remove("__done"); return false; }
                if (Vars.ContainsKey("__continue")) { Vars.Remove("__continue"); Vars.Remove("__done"); }
                return !Vars.ContainsKey("__done");
            }

            void RunFor(Stmt st)
            {
                var head = st.Head.Trim();
                if (_py)
                {
                    var m = System.Text.RegularExpressions.Regex.Match(head, @"^for\s+([A-Za-z_]\w*)\s+in\s+(.+?):?$");
                    if (!m.Success) throw new EvalError("SyntaxError: for precisa ser 'for x in algo:'");
                    foreach (var v in Items(Eval(m.Groups[2].Value)).ToList()) { Vars[m.Groups[1].Value] = v; if (!Loop(st.Body)) break; }
                    return;
                }
                int open = head.IndexOf('('), close = head.LastIndexOf(')');
                if (open < 0 || close < open) throw new EvalError("SyntaxError: for sem parênteses");
                var inner = head.Substring(open + 1, close - open - 1);
                var parts = SplitTop(inner, ';').ToList();
                if (parts.Count == 1)
                {
                    // for (const x of lista) / for (int x : lista) / foreach (var x in lista)
                    var m = System.Text.RegularExpressions.Regex.Match(inner.Trim(), @"^(?:[A-Za-z_][\w<>\[\]]*\s+)*([A-Za-z_]\w*)\s*(?:\bof\b|:|\bin\b)\s*(.+)$");
                    if (!m.Success) throw new EvalError("SyntaxError: for sem os três pedaços (início; condição; passo)");
                    foreach (var v in Items(Eval(m.Groups[2].Value)).ToList()) { Vars[m.Groups[1].Value] = v; if (!Loop(st.Body)) break; }
                    return;
                }
                if (parts.Count != 3) throw new EvalError("SyntaxError: for precisa de (início; condição; passo)");
                if (parts[0].Trim().Length > 0) Exec(parts[0]);
                while (!Vars.ContainsKey("__done") && (parts[1].Trim().Length == 0 || Truthy(Eval(parts[1]))))
                {
                    if (!Loop(st.Body)) break;
                    if (parts[2].Trim().Length > 0) Exec(parts[2]);
                }
            }

            static string StripComment(string line, string comment)
            {
                char quote = '\0';
                for (int i = 0; i < line.Length; i++)
                {
                    char c = line[i];
                    if (quote != '\0') { if (c == '\\') i++; else if (c == quote) quote = '\0'; continue; }
                    if (c == '"' || c == '\'' || c == '`') quote = c;
                    else if (string.CompareOrdinal(line, i, comment, 0, comment.Length) == 0) return line.Substring(0, i);
                }
                return line;
            }

            // Python: blocks by indentation.
            List<Stmt> ParsePython(string code)
            {
                var lines = new List<(int ind, string text)>();
                foreach (var raw in code.Replace("\r", "").Replace("\t", "    ").Split('\n'))
                {
                    var t = StripComment(raw, "#").TrimEnd();
                    if (t.Trim().Length == 0) continue;
                    lines.Add((t.Length - t.TrimStart().Length, t.Trim()));
                }
                int i = 0;
                var block = lines.Count == 0 ? new List<Stmt>() : PyBlock(lines, ref i, lines[0].ind);
                if (i < lines.Count) throw new EvalError($"IndentationError: a linha '{lines[i].text}' está com o recuo errado");
                return block;
            }

            static List<Stmt> PyBlock(List<(int ind, string text)> lines, ref int i, int ind)
            {
                var block = new List<Stmt>();
                while (i < lines.Count && lines[i].ind == ind)
                {
                    var t = lines[i].text;
                    string kw = System.Text.RegularExpressions.Regex.Match(t, @"^(if|elif|else|for|while)\b").Value;
                    if (kw == "elif" || kw == "else") throw new EvalError($"SyntaxError: '{kw}' sem um if antes");
                    if (kw == "")
                    {
                        block.Add(new Stmt { Kind = "do", Head = t });
                        i++;
                        continue;
                    }
                    var st = PyHeader(lines, ref i, ind, kw);
                    block.Add(st);
                    if (kw != "if") continue;
                    // elif / else chain
                    var tail = st;
                    while (i < lines.Count && lines[i].ind == ind)
                    {
                        var n = lines[i].text;
                        if (System.Text.RegularExpressions.Regex.IsMatch(n, @"^elif\b"))
                        {
                            var e = PyHeader(lines, ref i, ind, "elif");
                            e.Kind = "if";
                            tail.Else = new List<Stmt> { e };
                            tail = e;
                        }
                        else if (System.Text.RegularExpressions.Regex.IsMatch(n, @"^else\s*:"))
                            tail.Else = PyHeader(lines, ref i, ind, "else").Body;
                        else break;
                    }
                }
                if (i < lines.Count && lines[i].ind > ind) throw new EvalError($"IndentationError: recuo inesperado em '{lines[i].text}'");
                return block;
            }

            // "if cond:" + its indented body (or "if cond: stmt" on one line).
            static Stmt PyHeader(List<(int ind, string text)> lines, ref int i, int ind, string kw)
            {
                var t = lines[i].text;
                int colon = HeaderColon(t);
                if (colon < 0) throw new EvalError($"SyntaxError: faltou ':' no fim de '{t}'");
                string head = kw == "for" ? t.Substring(0, colon) : t.Substring(kw.Length, colon - kw.Length).Trim();
                string rest = t.Substring(colon + 1).Trim();
                var st = new Stmt { Kind = kw == "elif" ? "if" : kw, Head = head };
                i++;
                if (rest.Length > 0) st.Body = new List<Stmt> { new Stmt { Kind = "do", Head = rest } };
                else
                {
                    if (i >= lines.Count || lines[i].ind <= ind) throw new EvalError($"IndentationError: depois de '{t}' vem um bloco com recuo");
                    st.Body = PyBlock(lines, ref i, lines[i].ind);
                }
                return st;
            }

            // The ':' that ends a Python header (not one inside brackets, strings, slices or lambdas).
            static int HeaderColon(string t)
            {
                int depth = 0; char quote = '\0';
                for (int k = 0; k < t.Length; k++)
                {
                    char c = t[k];
                    if (quote != '\0') { if (c == '\\') k++; else if (c == quote) quote = '\0'; continue; }
                    if (c == '"' || c == '\'') quote = c;
                    else if (c == '(' || c == '[' || c == '{') depth++;
                    else if (c == ')' || c == ']' || c == '}') depth--;
                    else if (c == ':' && depth == 0 && !System.Text.RegularExpressions.Regex.IsMatch(t.Substring(0, k), @"\blambda\b[^:]*$")) return k;
                }
                return -1;
            }

            // C-like languages: statements end in ';', blocks are { }, headers are if (...) / for (...) / while (...).
            List<Stmt> ParseBraces(string code)
            {
                var pieces = new List<string>();
                var sb = new StringBuilder();
                int depth = 0; char quote = '\0';
                string comment = "//";
                var clean = string.Join("\n", code.Replace("\r", "").Split('\n').Select(l => StripComment(l, comment)));
                void Flush() { var t = sb.ToString().Trim(); if (t.Length > 0) pieces.Add(t); sb.Clear(); }
                bool HeaderSoFar() => System.Text.RegularExpressions.Regex.IsMatch(sb.ToString().Trim(), @"^(if|for|foreach|while)\s*\(") ||
                                      System.Text.RegularExpressions.Regex.IsMatch(sb.ToString().Trim(), @"^else\s+if\s*\(");
                for (int k = 0; k < clean.Length; k++)
                {
                    char c = clean[k];
                    if (quote != '\0') { sb.Append(c); if (c == '\\' && k + 1 < clean.Length) sb.Append(clean[++k]); else if (c == quote) quote = '\0'; continue; }
                    if (c == '"' || c == '\'' || c == '`') { quote = c; sb.Append(c); continue; }
                    if (c == '(' || c == '[') { depth++; sb.Append(c); continue; }
                    if (c == ')' || c == ']')
                    {
                        depth--; sb.Append(c);
                        if (depth == 0 && c == ')' && HeaderSoFar())
                        {
                            var h = sb.ToString().Trim();
                            if (h.StartsWith("else")) { pieces.Add("else"); sb.Clear(); sb.Append(h.Substring(4).Trim()); }
                            Flush();
                        }
                        continue;
                    }
                    if (depth == 0 && (c == '{' || c == '}' || c == ';'))
                    {
                        // An object literal ({a: 1}) after '=' or 'return' stays part of the statement.
                        if (c == '{' && System.Text.RegularExpressions.Regex.IsMatch(sb.ToString(), @"(=|return|\(|,)\s*$")) { depth++; sb.Append(c); continue; }
                        Flush();
                        if (c != ';') pieces.Add(c.ToString());
                        continue;
                    }
                    if (depth > 0 && c == '}') { depth--; sb.Append(c); continue; }
                    if (depth == 0 && char.IsWhiteSpace(c) && sb.ToString().Trim() == "else") { Flush(); continue; }
                    sb.Append(c);
                }
                if (quote != '\0') throw new EvalError("SyntaxError: texto sem fechar");
                Flush();
                int i = 0;
                var block = new List<Stmt>();
                while (i < pieces.Count) block.AddRange(BraceStmt(pieces, ref i));
                return block;
            }

            static List<Stmt> BraceStmt(List<string> p, ref int i)
            {
                if (i >= p.Count) throw new EvalError("SyntaxError: o código terminou antes do bloco");
                var t = p[i];
                if (t == "{")
                {
                    i++;
                    var block = new List<Stmt>();
                    while (i < p.Count && p[i] != "}") block.AddRange(BraceStmt(p, ref i));
                    if (i >= p.Count) throw new EvalError("SyntaxError: faltou fechar '}'");
                    i++;
                    return block;
                }
                if (t == "}") throw new EvalError("SyntaxError: '}' sobrando");
                if (t == "else") throw new EvalError("SyntaxError: 'else' sem um if antes");
                var m = System.Text.RegularExpressions.Regex.Match(t, @"^(if|for|foreach|while)\s*\(");
                i++;
                if (!m.Success) return new List<Stmt> { new Stmt { Kind = "do", Head = t } };
                string kw = m.Groups[1].Value;
                var st = new Stmt { Kind = kw == "foreach" ? "for" : kw };
                if (kw == "for" || kw == "foreach") st.Head = t;
                else st.Head = t.Substring(t.IndexOf('(') + 1, t.LastIndexOf(')') - t.IndexOf('(') - 1);
                st.Body = BraceStmt(p, ref i);
                if (kw == "if" && i < p.Count && p[i] == "else") { i++; st.Else = BraceStmt(p, ref i); }
                return new List<Stmt> { st };
            }

            // ---------------- SQL ----------------
            // SELECT col FROM tabela [WHERE cond] and UPDATE tabela SET col = valor [WHERE cond], over a table
            // given as a list of objects. NULL compares as unknown (never equal), like a real database.
            public object RunSql(string stmt)
            {
                stmt = stmt.Trim().TrimEnd(';', ' ');
                var opts = System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline;
                var sel = System.Text.RegularExpressions.Regex.Match(stmt, @"^SELECT\s+(.+?)\s+FROM\s+(\w+)(?:\s+(?!WHERE\b)\w+)?(?:\s+WHERE\s+(.+))?$", opts);
                if (sel.Success)
                {
                    var col = sel.Groups[1].Value.Split(',')[0].Trim();
                    if (col.Contains(".")) col = col.Substring(col.IndexOf('.') + 1);
                    var outRows = new List<object>();
                    foreach (var row in Table(sel.Groups[2].Value))
                        if (!sel.Groups[3].Success || Truthy(SqlEval(sel.Groups[3].Value, row)))
                            outRows.Add(col == "*" ? row : row.TryGetValue(col, out var v) ? v : throw new EvalError($"Erro SQL: coluna '{col}' não existe"));
                    return outRows;
                }
                var upd = System.Text.RegularExpressions.Regex.Match(stmt, @"^UPDATE\s+(\w+)\s+SET\s+(\w+)\s*=\s*(.+?)(?:\s+WHERE\s+(.+))?$", opts);
                if (upd.Success)
                {
                    var rows = Table(upd.Groups[1].Value);
                    string col = upd.Groups[2].Value;
                    if (rows.Count > 0 && !rows[0].ContainsKey(col)) throw new EvalError($"Erro SQL: coluna '{col}' não existe");
                    foreach (var row in rows)
                        if (!upd.Groups[4].Success || Truthy(SqlEval(upd.Groups[4].Value, row)))
                            row[col] = SqlEval(upd.Groups[3].Value, row);
                    return rows.Select(r => r[col]).ToList();
                }
                throw new EvalError("SyntaxError: comando SQL incompleto ou fora de ordem");
            }

            List<Dictionary<string, object>> Table(string name)
            {
                if (Vars.TryGetValue(name, out var t) && t is List<object> l) return l.Cast<Dictionary<string, object>>().ToList();
                throw new EvalError($"Erro SQL: tabela '{name}' não existe");
            }

            object SqlEval(string expr, Dictionary<string, object> row)
            {
                var c = new Ctx("SQL");
                foreach (var kv in row) c.Vars[kv.Key] = kv.Value;
                return c.Eval(SqlToExpr(expr));
            }

            // SQL condition → this interpreter's syntax: AND/OR/NOT/NULL/IS in lower case, = → ==, <> → !=.
            static string SqlToExpr(string sql)
            {
                var sb = new StringBuilder();
                for (int i = 0; i < sql.Length; i++)
                {
                    char ch = sql[i];
                    if (ch == '\'' || ch == '"')
                    {
                        int j = sql.IndexOf(ch, i + 1);
                        if (j < 0) j = sql.Length - 1;
                        sb.Append(sql, i, j - i + 1);
                        i = j;
                        continue;
                    }
                    if (char.IsLetter(ch))
                    {
                        int j = i;
                        while (j < sql.Length && (char.IsLetterOrDigit(sql[j]) || sql[j] == '_')) j++;
                        var w = sql.Substring(i, j - i);
                        var up = w.ToUpperInvariant();
                        sb.Append(up == "AND" || up == "OR" || up == "NOT" || up == "NULL" || up == "IS" || up == "TRUE" || up == "FALSE" ? w.ToLowerInvariant() : w);
                        i = j - 1;
                        continue;
                    }
                    if (ch == '<' && i + 1 < sql.Length && sql[i + 1] == '>') { sb.Append("!="); i++; continue; }
                    if (ch == '=' && (i == 0 || "<>!=".IndexOf(sql[i - 1]) < 0) && (i + 1 >= sql.Length || sql[i + 1] != '=')) { sb.Append("=="); continue; }
                    sb.Append(ch);
                }
                return sb.ToString();
            }

            void Statement()
            {
                if (IsId("break") || IsId("continue") || IsId("pass"))
                {
                    var w = Next().Text;
                    if (w != "pass") { Vars["__" + w] = true; Vars["__done"] = true; }
                    return;
                }
                if (IsId("return"))
                {
                    _p++;
                    Vars["__ret"] = Peek().Kind == K.End || IsOp("}") ? null : Expr()(Vars);
                    Vars["__done"] = true;
                    return;
                }
                string coerce = null;
                while (Peek().Kind == K.Id && Types.Contains(Peek().Text) && Peek(1).Kind == K.Id) coerce = Next().Text;
                if (Peek().Kind == K.Id && (IsOp("=", 1) || IsOp("+=", 1) || IsOp("-=", 1) || IsOp("*=", 1) || IsOp("/=", 1)))
                {
                    string name = Next().Text, op = Next().Text;
                    var v = Expr()(Vars);
                    if (op != "=") v = Binary(op.Substring(0, 1), Get(name), v);
                    if (coerce == "int" || coerce == "long") v = (long)Math.Truncate(D(v));
                    else if (coerce == "double" || coerce == "float" || coerce == "decimal") v = D(v);
                    Vars[name] = v;
                    // let a = 0, b = 0;  /  int x = 1, y = 2;
                    while (coerce != null && Peek(1).Kind == K.Id && Accept(","))
                    {
                        string more = Next().Text;
                        object mv = Accept("=") ? Expr()(Vars) : null;
                        if (coerce == "int" || coerce == "long") mv = (long)Math.Truncate(D(mv ?? 0L));
                        else if (coerce == "double" || coerce == "float" || coerce == "decimal") mv = D(mv ?? 0L);
                        Vars[more] = mv;
                    }
                    return;
                }
                if (Peek().Kind == K.Id && (IsOp("++", 1) || IsOp("--", 1)))
                {
                    string name = Next().Text;
                    Vars[name] = Binary(Next().Text == "++" ? "+" : "-", Get(name), 1L);
                    return;
                }
                if ((IsOp("++") || IsOp("--")) && Peek(1).Kind == K.Id)
                {
                    string op = Next().Text, name = Next().Text;
                    Vars[name] = Binary(op == "++" ? "+" : "-", Get(name), 1L);
                    return;
                }
                Expr()(Vars);
            }

            object Get(string name)
            {
                if (Vars.TryGetValue(name, out var v)) return v;
                throw new EvalError($"NameError: '{name}' não existe");
            }

            // expr := lambda | ternary
            Node Expr()
            {
                if (Peek().Kind == K.Id && (IsOp("=>", 1) || IsOp("->", 1)))
                {
                    var name = Next().Text;
                    _p++;
                    var body = Expr();
                    return env => new Lambda { Params = new[] { name }, Body = body, Env = env };
                }
                if (IsOp("(") && Peek(1).Kind == K.Id && IsOp(")", 2) && (IsOp("=>", 3) || IsOp("->", 3)))
                {
                    _p++;
                    var name = Next().Text;
                    _p += 2;
                    var body = Expr();
                    return env => new Lambda { Params = new[] { name }, Body = body, Env = env };
                }
                if (IsId("lambda"))
                {
                    _p++;
                    var names = new List<string>();
                    while (Peek().Kind == K.Id) { names.Add(Next().Text); if (!Accept(",")) break; }
                    Expect(":");
                    var body = Expr();
                    return env => new Lambda { Params = names.ToArray(), Body = body, Env = env };
                }
                return Ternary();
            }

            Node Ternary()
            {
                var a = Coalesce();
                if (Accept("?"))
                {
                    var yes = Expr();
                    Expect(":");
                    var no = Expr();
                    return env => Truthy(a(env)) ? yes(env) : no(env);
                }
                if (_py && IsId("if"))
                {
                    _p++;
                    var cond = Or();
                    if (!IsId("else")) throw new EvalError("SyntaxError: faltou o 'else'");
                    _p++;
                    var no = Expr();
                    return env => Truthy(cond(env)) ? a(env) : no(env);
                }
                return a;
            }

            Node Coalesce()
            {
                var a = Or();
                while (Accept("??"))
                {
                    var b = Or();
                    var l = a;
                    a = env => l(env) ?? b(env);
                }
                return a;
            }

            Node Or()
            {
                var a = And();
                while (IsOp("||") || IsId("or"))
                {
                    _p++;
                    var b = And();
                    var l = a;
                    a = env => { var x = l(env); return Truthy(x) ? (_js || _py ? x : true) : (_js || _py ? b(env) : (object)Truthy(b(env))); };
                }
                return a;
            }

            Node And()
            {
                var a = Not();
                while (IsOp("&&") || IsId("and"))
                {
                    _p++;
                    var b = Not();
                    var l = a;
                    a = env => { var x = l(env); return !Truthy(x) ? (_js || _py ? x : false) : (_js || _py ? b(env) : (object)Truthy(b(env))); };
                }
                return a;
            }

            Node Not()
            {
                if (IsId("not") || IsOp("!"))
                {
                    _p++;
                    var a = Not();
                    return env => !Truthy(a(env));
                }
                return Compare();
            }

            Node Compare()
            {
                // Assignment inside a condition (the classic if (x = 1) bug): assigns and yields the value.
                if (Peek().Kind == K.Id && IsOp("=", 1))
                {
                    var name = Next().Text;
                    _p++;
                    var v = Compare();
                    return env => { var val = v(env); env[name] = val; return val; };
                }
                var a = Add();
                while (true)
                {
                    string op = null;
                    if (Peek().Kind == K.Op && (Peek().Text == "==" || Peek().Text == "===" || Peek().Text == "!=" || Peek().Text == "!==" ||
                                                Peek().Text == "<" || Peek().Text == ">" || Peek().Text == "<=" || Peek().Text == ">=")) op = Next().Text;
                    else if (IsId("is")) { _p++; bool neg = IsId("not"); if (neg) _p++; op = _sql ? (neg ? "isnot" : "is") : neg ? "!=" : "=="; }
                    else if (IsId("in")) { _p++; op = "in"; }
                    else if (IsId("not") && IsId("in", 1)) { _p += 2; op = "notin"; }
                    if (op == null) return a;
                    if (op == "=" ) throw new EvalError("SyntaxError");
                    var b = Add();
                    var l = a;
                    var o = op;
                    a = env => CompareOp(o, l(env), b(env));
                }
            }

            object CompareOp(string op, object x, object y)
            {
                if (op == "is") return Same(x, y);
                if (op == "isnot") return !Same(x, y);
                if (_sql && (x == null || y == null) && op != "in" && op != "notin") return false; // NULL is never equal (nor different)
                // Java: == on Strings compares the objects, not the text.
                if (_java && (op == "==" || op == "!=") && x is string && y is string) return op == "==" ? ReferenceEquals(x, y) : !ReferenceEquals(x, y);
                switch (op)
                {
                    case "==": case "===": return (IsNum(x) && IsNum(y) ? D(x) == D(y) : Same(x, y)) || (_js && op == "==" && x != null && y != null && x.GetType() != y.GetType() && LooseEq(x, y));
                    case "!=": case "!==": return !(bool)CompareOp(op == "!=" ? "==" : "===", x, y);
                    case "in": return Contains(y, x);
                    case "notin": return !Contains(y, x);
                }
                int c;
                if (IsNum(x) && IsNum(y)) c = D(x).CompareTo(D(y));
                else if (x is string sx && y is string sy) c = string.CompareOrdinal(sx, sy);
                else throw new EvalError($"TypeError: não dá para comparar {TypeName(x)} com {TypeName(y)}");
                return op == "<" ? c < 0 : op == ">" ? c > 0 : op == "<=" ? c <= 0 : c >= 0;
            }

            static bool LooseEq(object x, object y)
            {
                try { return Math.Abs(ToNumber(x) - ToNumber(y)) < 1e-9; } catch (EvalError) { return false; }
            }

            static bool Contains(object container, object item)
            {
                if (container is string s && item is string t) return s.Contains(t);
                if (container is List<object> l) return l.Any(x => Same(x, item));
                throw new EvalError($"TypeError: 'in' não funciona com {TypeName(container)}");
            }

            Node Add()
            {
                var a = Mul();
                while (IsOp("+") || IsOp("-"))
                {
                    var op = Next().Text;
                    var b = Mul();
                    var l = a;
                    a = env => Binary(op, l(env), b(env));
                }
                return a;
            }

            Node Mul()
            {
                var a = Unary();
                while (IsOp("*") || IsOp("/") || IsOp("%") || IsOp("//"))
                {
                    var op = Next().Text;
                    var b = Unary();
                    var l = a;
                    a = env => Binary(op, l(env), b(env));
                }
                return a;
            }

            Node Unary()
            {
                if (Accept("-")) { var a = Unary(); return env => { var v = a(env); return v is long l ? (object)(-l) : -D(v); }; }
                if (Accept("+")) { var a = Unary(); return env => { var v = a(env); return _js ? ToNumberValue(v) : v is long || v is double ? v : throw new EvalError($"TypeError: +{TypeName(v)}"); }; }
                return Postfix();
            }

            public object Binary(string op, object x, object y)
            {
                if (op == "+")
                {
                    if (x is string || y is string)
                    {
                        if (_py && !(x is string && y is string)) throw new EvalError($"TypeError: não dá para somar {TypeName(x)} com {TypeName(y)}");
                        return Str(x) + Str(y);
                    }
                    if (x is List<object> lx && y is List<object> ly) return lx.Concat(ly).ToList();
                }
                if (op == "*" && _py && (x is string || y is string))
                {
                    var s = x as string ?? (string)y;
                    var n = x is string ? y : x;
                    if (!(n is long times)) throw new EvalError("TypeError: texto * precisa de inteiro");
                    return string.Concat(Enumerable.Repeat(s, (int)Math.Max(0, times)));
                }
                if (_js && (x is string || y is string) && op != "+") { x = ToNumberValue(x); y = ToNumberValue(y); }
                if (!(IsNum(x) || x is bool) || !(IsNum(y) || y is bool))
                    throw new EvalError($"TypeError: operação '{op}' entre {TypeName(x)} e {TypeName(y)}");
                if (x is bool) x = (long)((bool)x ? 1 : 0);
                if (y is bool) y = (long)((bool)y ? 1 : 0);
                if (x is long a && y is long b)
                {
                    switch (op)
                    {
                        case "+": return a + b;
                        case "-": return a - b;
                        case "*": return a * b;
                        case "%": if (b == 0) throw new EvalError("ZeroDivisionError: divisão por zero"); return a % b;
                        case "//": if (b == 0) throw new EvalError("ZeroDivisionError: divisão por zero"); return (long)Math.Floor((double)a / b);
                        case "/":
                            if (_intDiv) { if (b == 0) throw new EvalError("DivideByZeroException: divisão por zero"); return a / b; }
                            if (b == 0) { if (_py) throw new EvalError("ZeroDivisionError: divisão por zero"); return a == 0 ? double.NaN : a > 0 ? double.PositiveInfinity : double.NegativeInfinity; }
                            return (double)a / b;
                    }
                }
                double p = D(x), q = D(y);
                if ((op == "/" || op == "//" || op == "%") && q == 0 && _py) throw new EvalError("ZeroDivisionError: divisão por zero");
                switch (op)
                {
                    case "+": return p + q;
                    case "-": return p - q;
                    case "*": return p * q;
                    case "/": return p / q;
                    case "//": return Math.Floor(p / q);
                    case "%": return p % q;
                }
                throw new EvalError($"SyntaxError: operador '{op}'");
            }

            static double ToNumber(object v)
            {
                if (IsNum(v)) return D(v);
                if (v is bool b) return b ? 1 : 0;
                if (v == null) return 0;
                if (v is string s)
                {
                    s = s.Trim();
                    if (s.Length == 0) return 0;
                    if (double.TryParse(s, NumberStyles.Float, Inv, out var d)) return d;
                    return double.NaN;
                }
                throw new EvalError($"TypeError: {TypeName(v)} não vira número");
            }

            static object ToNumberValue(object v)
            {
                var d = ToNumber(v);
                return d == Math.Floor(d) && Math.Abs(d) < 1e15 && !(v is double) && !(v is string s && s.Contains(".")) ? (object)(long)d : d;
            }

            string Str(object v) => v is string s ? s : v is double d ? (d == Math.Floor(d) && Math.Abs(d) < 1e15 && !_py ? ((long)d).ToString(Inv) : Show(v, _lang)) : Show(v, _lang);

            static readonly HashSet<string> Casts = new HashSet<string> { "int", "long", "double", "float", "decimal", "string", "String" };

            Node Postfix()
            {
                var a = Primary();
                while (true)
                {
                    if (IsOp(".") || IsOp("?."))
                    {
                        bool nullSafe = Next().Text == "?.";
                        if (Peek().Kind != K.Id) throw new EvalError("SyntaxError: nome depois do '.'");
                        var name = Next().Text;
                        var target = a;
                        if (IsOp("("))
                        {
                            var args = Args("(", ")");
                            a = env => { var t = target(env); if (t == null && nullSafe) return null; return CallMethod(t, name, args.Select(x => x(env)).ToArray()); };
                        }
                        else a = env => { var t = target(env); if (t == null && nullSafe) return null; return Property(t, name); };
                        continue;
                    }
                    if (IsOp("["))
                    {
                        _p++;
                        var target = a;
                        Node start = null, stop = null, step = null;
                        bool slice = false;
                        if (!IsOp(":")) start = Expr();
                        if (Accept(":"))
                        {
                            slice = true;
                            if (!IsOp(":") && !IsOp("]")) stop = Expr();
                            if (Accept(":") && !IsOp("]")) step = Expr();
                        }
                        Expect("]");
                        if (slice) a = env => Slice(target(env), start?.Invoke(env), stop?.Invoke(env), step?.Invoke(env));
                        else a = env => Index(target(env), start(env));
                        continue;
                    }
                    if (IsOp("("))
                    {
                        var args = Args("(", ")");
                        var target = a;
                        a = env => Call(target(env), args.Select(x => x(env)).ToArray());
                        continue;
                    }
                    return a;
                }
            }

            List<Node> Args(string open, string close)
            {
                Expect(open);
                var list = new List<Node>();
                if (Accept(close)) return list;
                do list.Add(Expr()); while (Accept(","));
                Expect(close);
                return list;
            }

            Node Primary()
            {
                var t = Peek();
                if (t.Kind == K.Num) { _p++; var v = t.Value; return env => v; }
                if (t.Kind == K.Str) { _p++; var v = t.Value; return env => v; }
                if (t.Kind == K.Op && t.Text == "(")
                {
                    // Casts: (double)x, (int)x
                    if (Peek(1).Kind == K.Id && Casts.Contains(Peek(1).Text) && IsOp(")", 2) && Peek(3).Kind != K.Op | IsOp("(", 3))
                    {
                        var type = Peek(1).Text;
                        _p += 3;
                        var inner = Unary();
                        return env =>
                        {
                            var v = inner(env);
                            if (type == "int" || type == "long") return (long)Math.Truncate(D(v));
                            if (type == "string" || type == "String") return v is string ? v : throw new EvalError($"InvalidCastException: {TypeName(v)} não vira string");
                            return D(v);
                        };
                    }
                    _p++;
                    var first = Expr();
                    if (Accept(","))
                    {
                        var items = new List<Node> { first };
                        while (!IsOp(")")) { items.Add(Expr()); if (!Accept(",")) break; }
                        Expect(")");
                        return env => items.Select(x => x(env)).ToList();
                    }
                    Expect(")");
                    return first;
                }
                if (t.Kind == K.Op && t.Text == "{")
                {
                    // Object literal: {nome: "Ana", idade: 3}
                    _p++;
                    var keys = new List<string>();
                    var vals = new List<Node>();
                    while (!IsOp("}"))
                    {
                        var k = Next();
                        if (k.Kind != K.Id && k.Kind != K.Str) throw new EvalError("SyntaxError: nome do campo no objeto");
                        Expect(":");
                        keys.Add(k.Kind == K.Str ? (string)k.Value : k.Text);
                        vals.Add(Expr());
                        if (!Accept(",")) break;
                    }
                    Expect("}");
                    return env =>
                    {
                        var o = new Dictionary<string, object>();
                        for (int i = 0; i < keys.Count; i++) o[keys[i]] = vals[i](env);
                        return o;
                    };
                }
                if (t.Kind == K.Op && t.Text == "[")
                {
                    var items = Args("[", "]");
                    return env => items.Select(x => x(env)).ToList();
                }
                if (t.Kind == K.Id)
                {
                    _p++;
                    switch (t.Text)
                    {
                        case "True": case "true": return env => true;
                        case "False": case "false": return env => false;
                        case "None": case "null": case "undefined": return env => null;
                        case "new":
                            if (Peek().Kind == K.Id && (Peek().Text == "string" || Peek().Text == "String"))
                            {
                                _p++;
                                var args = Args("(", ")");
                                return env =>
                                {
                                    var arg = args.Count == 1 ? args[0](env) : null;
                                    if (arg is List<object> chars) return string.Concat(chars.Select(c => c as string ?? Str(c)));
                                    return arg is string src ? new string(src.ToCharArray()) : (object)""; // a NEW object, as in Java
                                };
                            }
                            throw new EvalError("SyntaxError: 'new' não suportado aqui");
                        case "await": { var inner = Unary(); return inner; }
                    }
                    var name = t.Text;
                    return env => env.TryGetValue(name, out var v) ? v : Builtin(name);
                }
                throw new EvalError(t.Kind == K.End ? "SyntaxError: a linha terminou cedo demais" : $"SyntaxError: '{t.Text}' inesperado");
            }

            // ---------------- Library ----------------

            class Ns { public string Name; public override string ToString() => Name; }

            object Builtin(string name)
            {
                switch (name)
                {
                    case "Math": case "string": case "String": case "Objects": case "System": case "Number": case "str": case "int": case "float": case "list": case "len": case "sum": case "abs": case "min": case "max": case "round": case "parseFloat": case "parseInt": case "input": case "print": case "sorted": case "range": case "char": case "Character":
                        return new Ns { Name = name };
                }
                throw new EvalError($"NameError: '{name}' não existe");
            }

            object Call(object f, object[] args)
            {
                if (f is Lambda l) return Invoke(l, args);
                if (!(f is Ns ns)) throw new EvalError($"TypeError: {TypeName(f)} não é uma função");
                object A(int i) => i < args.Length ? args[i] : throw new EvalError($"TypeError: {ns.Name}() precisa de mais argumentos");
                switch (ns.Name)
                {
                    case "len": return (long)Len(A(0));
                    case "str": case "String": return Str(A(0));
                    case "int":
                    case "parseInt":
                        if (A(0) is string si)
                        {
                            if (long.TryParse(si.Trim(), NumberStyles.Integer, Inv, out var li)) return li;
                            if (ns.Name == "parseInt" && double.TryParse(si.Trim(), NumberStyles.Float, Inv, out var di)) return (long)Math.Truncate(di);
                            throw new EvalError($"ValueError: '{si}' não é um inteiro");
                        }
                        return (long)Math.Truncate(D(A(0)));
                    case "float":
                    case "parseFloat":
                        if (A(0) is string sf) { if (double.TryParse(sf.Trim(), NumberStyles.Float, Inv, out var df)) return df; if (ns.Name == "float") throw new EvalError($"ValueError: '{sf}' não é número"); return double.NaN; }
                        return D(A(0));
                    case "Number": return ToNumber(A(0));
                    case "abs": return A(0) is long la ? (object)Math.Abs(la) : Math.Abs(D(A(0)));
                    case "sum": return Items(A(0)).Aggregate((object)0L, (acc, x) => Binary("+", acc, x));
                    case "min": case "max":
                        {
                            var items = args.Length == 1 ? Items(args[0]) : args.ToList();
                            if (items.Count == 0) throw new EvalError($"ValueError: {ns.Name}() de lista vazia");
                            return items.Aggregate((x, y) => (bool)CompareOp(ns.Name == "min" ? "<=" : ">=", x, y) ? x : y);
                        }
                    case "round": return args.Length > 1 ? Math.Round(D(A(0)), (int)D(A(1)), MidpointRounding.ToEven) : (object)(long)Math.Round(D(A(0)), MidpointRounding.ToEven);
                    case "list": return Items(A(0));
                    case "sorted": return Items(A(0)).OrderBy(x => x, Comparer<object>.Create((x, y) => (bool)CompareOp("<", x, y) ? -1 : Same(x, y) ? 0 : 1)).ToList();
                    case "input": return Vars.TryGetValue("__input", out var inp) ? inp : "";
                    case "print": return null;
                    case "range":
                        {
                            long from = args.Length > 1 ? (long)D(A(0)) : 0, to = (long)D(args.Length > 1 ? A(1) : A(0)), by = args.Length > 2 ? (long)D(A(2)) : 1;
                            if (by == 0) throw new EvalError("ValueError: range() com passo zero");
                            var r = new List<object>();
                            for (long i = from; by > 0 ? i < to : i > to; i += by) { r.Add(i); if (r.Count > 10000) throw new EvalError("MemoryError: range grande demais"); }
                            return r;
                        }
                }
                throw new EvalError($"TypeError: {ns.Name} não é uma função");
            }

            object Invoke(Lambda l, object[] args)
            {
                var env = new Dictionary<string, object>(l.Env);
                for (int i = 0; i < l.Params.Length; i++) env[l.Params[i]] = i < args.Length ? args[i] : null;
                return l.Body(env);
            }

            static int Len(object o) => o is string s ? s.Length : o is List<object> l ? l.Count : throw new EvalError($"TypeError: {TypeName(o)} não tem tamanho");

            List<object> Items(object o)
            {
                if (o is List<object> l) return l;
                if (o is string s) return s.Select(c => (object)c.ToString()).ToList();
                throw new EvalError($"TypeError: {TypeName(o)} não é uma lista");
            }

            object Property(object t, string name)
            {
                if (t is Ns ns && ns.Name == "Math" && name == "PI") return Math.PI;
                switch (name)
                {
                    case "length": case "Length": case "Count": return (long)Len(t);
                }
                if (t == null) throw new EvalError($"NullReferenceException: '.{name}' em null");
                if (t is Dictionary<string, object> o)
                {
                    if (o.TryGetValue(name, out var v)) return v;
                    if (_js) return null;
                }
                throw new EvalError($"AttributeError: {TypeName(t)} não tem '{name}'");
            }

            object CallMethod(object t, string name, object[] a)
            {
                object A(int i) => i < a.Length ? a[i] : throw new EvalError($"TypeError: {name}() precisa de mais argumentos");
                if (t is Ns ns)
                {
                    string n = ns.Name + "." + name;
                    switch (n)
                    {
                        case "Math.Abs": case "Math.abs": return A(0) is long la ? (object)Math.Abs(la) : Math.Abs(D(A(0)));
                        case "Math.Max": case "Math.max": return (bool)CompareOp(">=", A(0), A(1)) ? A(0) : A(1);
                        case "Math.Min": case "Math.min": return (bool)CompareOp("<=", A(0), A(1)) ? A(0) : A(1);
                        case "Math.Round": case "Math.round":
                            if (a.Length > 1) return Math.Round(D(A(0)), (int)D(A(1)), _js ? MidpointRounding.AwayFromZero : MidpointRounding.ToEven);
                            return _js ? (object)(long)Math.Floor(D(A(0)) + 0.5) : Math.Round(D(A(0)), MidpointRounding.ToEven);
                        case "Math.Floor": case "Math.floor": return Math.Floor(D(A(0)));
                        case "Math.Ceiling": case "Math.ceil": return Math.Ceiling(D(A(0)));
                        case "Math.sqrt": case "Math.Sqrt": return Math.Sqrt(D(A(0)));
                        case "string.Concat": case "String.Concat": return string.Concat((a.Length == 1 && a[0] is List<object> l0 ? l0 : a.ToList()).Select(x => x as string ?? Str(x)));
                        case "string.Join": case "String.join": case "String.Join": return string.Join(Str(A(0)), Items(A(1)).Select(x => x as string ?? Str(x)));
                        case "string.IsNullOrEmpty": return A(0) == null || (A(0) is string se && se.Length == 0);
                        case "Objects.equals": return Same(A(0), A(1));
                        case "char.IsDigit": case "Character.isDigit": return A(0) is string cd && cd.Length == 1 && char.IsDigit(cd[0]);
                        case "char.IsLetter": case "Character.isLetter": return A(0) is string cl && cl.Length == 1 && char.IsLetter(cl[0]);
                        case "char.IsUpper": case "Character.isUpperCase": return A(0) is string cu && cu.Length == 1 && char.IsUpper(cu[0]);
                        case "Number.parseFloat": return Call(new Ns { Name = "parseFloat" }, a);
                        case "Number.parseInt": return Call(new Ns { Name = "parseInt" }, a);
                    }
                    throw new EvalError($"AttributeError: {ns.Name} não tem '{name}'");
                }
                if (t == null) throw new EvalError($"NullReferenceException: '.{name}()' em null");
                if (IsNum(t) && name == "toFixed") return D(t).ToString("F" + (a.Length > 0 ? (int)D(A(0)) : 0), Inv); // JS: a STRING
                if (t is string s)
                {
                    switch (name)
                    {
                        case "lower": case "ToLower": case "toLowerCase": case "casefold": case "ToLowerInvariant": return s.ToLowerInvariant();
                        case "upper": case "ToUpper": case "toUpperCase": case "ToUpperInvariant": return s.ToUpperInvariant();
                        case "strip": case "trim": case "Trim": return s.Trim();
                        case "replace": case "Replace": case "replaceAll":
                            {
                                var from = Str(A(0));
                                if (from.Length == 0) return s;
                                if (_js && name == "replace")
                                {
                                    int i = s.IndexOf(from, StringComparison.Ordinal);
                                    return i < 0 ? s : s.Substring(0, i) + Str(A(1)) + s.Substring(i + from.Length);
                                }
                                return s.Replace(from, Str(A(1)));
                            }
                        case "split": case "Split":
                            if (a.Length == 0) return s.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Select(x => (object)x).ToList();
                            return s.Split(new[] { Str(A(0)) }, StringSplitOptions.None).Select(x => (object)x).ToList();
                        case "join": return string.Join(s, Items(A(0)).Select(x => x as string ?? Str(x)));
                        case "equals": case "Equals": return Same(s, A(0));
                        case "equalsIgnoreCase": return A(0) is string other && string.Equals(s, other, StringComparison.OrdinalIgnoreCase);
                        case "compareTo": case "CompareTo": return (long)Math.Sign(string.CompareOrdinal(s, Str(A(0))));
                        case "isEmpty": return s.Length == 0;
                        case "Contains": case "includes": case "contains": return s.Contains(Str(A(0)));
                        case "startswith": case "StartsWith": case "startsWith": return s.StartsWith(Str(A(0)), StringComparison.Ordinal);
                        case "endswith": case "EndsWith": case "endsWith": return s.EndsWith(Str(A(0)), StringComparison.Ordinal);
                        case "encode": case "ToString": case "toString": return s;
                        case "ToCharArray": return Items(s);
                        case "isdigit": return s.Length > 0 && s.All(char.IsDigit);
                        case "count": return (long)(Str(A(0)).Length == 0 ? s.Length + 1 : (s.Length - s.Replace(Str(A(0)), "").Length) / Str(A(0)).Length);
                        case "Any": case "All": case "some": case "every": return CallMethod(Items(s), name, a);
                        case "charAt": return s[(int)D(A(0))].ToString();
                        case "length": return (long)s.Length;
                        case "Select": case "map": case "Where": case "filter": case "Reverse": case "reverse": return CallMethod(Items(s), name, a);
                    }
                }
                if (t is List<object> list)
                {
                    switch (name)
                    {
                        case "Select": case "map": return list.Select(x => CallFn(A(0), x)).ToList();
                        case "Where": case "filter": return list.Where(x => Truthy(CallFn(A(0), x))).ToList();
                        case "ToArray": case "ToList": case "copy": case "slice": return list.ToList();
                        case "join": return string.Join(a.Length > 0 ? Str(A(0)) : ",", list.Select(x => x as string ?? Str(x)));
                        case "Sum": return list.Aggregate((object)0L, (acc, x) => Binary("+", acc, x));
                        case "Max": return list.Aggregate((x, y) => (bool)CompareOp(">=", x, y) ? x : y);
                        case "Min": return list.Aggregate((x, y) => (bool)CompareOp("<=", x, y) ? x : y);
                        case "Count": return (long)(a.Length == 0 ? list.Count : list.Count(x => Truthy(CallFn(A(0), x))));
                        case "Contains": case "includes": case "contains": return list.Any(x => Same(x, A(0)));
                        case "Reverse": case "reverse": { var r = list.ToList(); r.Reverse(); return r; }
                        case "First": return list.Count > 0 ? list[0] : throw new EvalError("InvalidOperationException: lista vazia");
                        case "push": case "append": case "add": case "Add": list.Add(A(0)); return null;
                        case "count": return (long)list.Count(x => Same(x, A(0)));
                        case "Any": case "some": return a.Length == 0 ? list.Count > 0 : list.Any(x => Truthy(CallFn(A(0), x)));
                        case "All": case "every": return list.All(x => Truthy(CallFn(A(0), x)));
                    }
                }
                if (IsNum(t) && (name == "ToString" || name == "toString")) return Str(t);
                throw new EvalError($"AttributeError: {TypeName(t)} não tem '{name}()'");
            }

            object CallFn(object f, object x) => f is Lambda l ? Invoke(l, new[] { x }) : throw new EvalError("TypeError: esperava uma função (ex.: x => x[0])");

            object Index(object t, object i)
            {
                if (t == null) throw new EvalError("NullReferenceException: índice em null");
                int n = Len(t);
                long k = i is long li ? li : IsNum(i) ? (long)D(i) : throw new EvalError("TypeError: índice precisa ser inteiro");
                if (k < 0 && _py) k += n;
                if (k < 0 || k >= n)
                {
                    if (_js) return null;
                    throw new EvalError(_py ? "IndexError: índice fora da lista" : "IndexOutOfRangeException: índice fora do limite");
                }
                return t is string s ? s[(int)k].ToString() : ((List<object>)t)[(int)k];
            }

            object Slice(object t, object start, object stop, object step)
            {
                var items = Items(t);
                int n = items.Count;
                int st = step == null ? 1 : (int)D(step);
                if (st == 0) throw new EvalError("ValueError: passo zero");
                int Norm(object v, int def) { if (v == null) return def; int x = (int)D(v); if (x < 0) x += n; return x; }
                var res = new List<object>();
                if (st > 0)
                {
                    int a0 = Math.Max(0, Norm(start, 0)), b0 = Math.Min(n, Norm(stop, n));
                    for (int i = a0; i < b0; i += st) res.Add(items[i]);
                }
                else
                {
                    int a0 = Math.Min(n - 1, Norm(start, n - 1)), b0 = stop == null ? -1 : Math.Max(-1, Norm(stop, -1));
                    for (int i = a0; i > b0; i += st) res.Add(items[i]);
                }
                return t is string ? string.Concat(res.Select(x => (string)x)) : (object)res;
            }
        }
    }
}
