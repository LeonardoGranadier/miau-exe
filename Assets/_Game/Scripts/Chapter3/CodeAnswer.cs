using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ElGato
{
    // Checks a line the player typed against a puzzle. Forgiving about what a real compiler would
    // not care about (spaces, indentation, ' vs ", optional ;, x = x + 1 vs x += 1 vs x++, JS == vs ===),
    // strict about what changes behavior. Accept entries may use "*" for any string literal and § for any number.
    public static class CodeAnswer
    {
        public enum Verdict { Pass, Fail, Unchanged, Syntax, Empty }

        public struct Result
        {
            public Verdict Verdict;
            public string Message;
            public int WrongFix; // index into Fixes of a known wrong answer, or -1
            public List<CodeEval.CaseResult> Cases; // when the line was RUN against the client's tests
        }

        public static bool Typeable(CodePuzzle p) =>
            p.Kind == PuzzleKind.FixBug || p.Kind == PuzzleKind.PassTests || p.Kind == PuzzleKind.CompleteLine || p.Kind == PuzzleKind.WriteCode;

        // What the player starts editing: the buggy line, or (WriteCode) the starter body of the function.
        public static string Original(CodePuzzle p) =>
            p.Kind == PuzzleKind.WriteCode ? string.Join("\n", p.Lines.Skip(p.BugLine).Take(p.BodyLines)) : p.Lines[p.BugLine];

        static string Lang(string language)
        {
            var l = (language ?? "").ToLowerInvariant();
            return l.StartsWith("c#") ? "c#" : l;
        }

        static string CommentToken(string lang) => lang == "python" ? "#" : lang == "sql" ? "--" : "//";

        // Canonical form used for comparison.
        public static string Normalize(string line, string language)
        {
            if (line == null) return "";
            var lang = Lang(language);
            if (line.IndexOf('\n') >= 0)
            {
                // Several lines: each one normalized; in Python the (relative) indentation is part of the meaning.
                var rows = line.Replace("\r", "").Replace("\t", "    ").Split('\n')
                    .Select(l => (ind: l.Length - l.TrimStart().Length, norm: Normalize(l, language))).Where(r => r.norm.Length > 0).ToList();
                if (rows.Count == 0) return "";
                int min = rows.Min(r => r.ind);
                return string.Join("\n", rows.Select(r => (lang == "python" ? new string('>', (r.ind - min + 2) / 4) : "") + r.norm));
            }
            bool charQuotes = lang == "c#" || lang == "java";
            string comment = CommentToken(lang);
            var sb = new StringBuilder();
            char quote = '\0';
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (quote != '\0')
                {
                    if (c == '\\' && i + 1 < line.Length) { sb.Append(c).Append(line[++i]); continue; }
                    if (c == quote) { sb.Append(charQuotes ? c : '"'); quote = '\0'; continue; }
                    sb.Append(c);
                    continue;
                }
                if (string.CompareOrdinal(line, i, comment, 0, comment.Length) == 0) break;
                if (c == '"' || c == '\'' || c == '`') { quote = c; sb.Append(charQuotes ? c : '"'); continue; }
                if (char.IsWhiteSpace(c)) continue;
                sb.Append(lang == "sql" ? char.ToUpperInvariant(c) : c);
            }
            var s = sb.ToString().TrimEnd(';');
            // Increments: x++ / ++x → x+=1 (also inside for headers).
            s = Regex.Replace(s, @"(?<![\w+])\+\+([A-Za-z_]\w*)", "$1+=1");
            s = Regex.Replace(s, @"(?<![\w-])--([A-Za-z_]\w*)", "$1-=1");
            s = Regex.Replace(s, @"([A-Za-z_][\w\.\[\]]*)\+\+", "$1+=1");
            s = Regex.Replace(s, @"([A-Za-z_][\w\.\[\]]*)--(?!\w)", "$1-=1");
            // x = x + y → x += y, when that cannot change the meaning.
            var m = Regex.Match(s, @"^(?<head>(?:[A-Za-z_][\w<>\[\]]*\s*)?)(?<v>[A-Za-z_][\w\.\[\]]*)=(?<v2>[A-Za-z_][\w\.\[\]]*)(?<op>[+\-*/])(?<rest>.+)$");
            if (m.Success && m.Groups["v"].Value == m.Groups["v2"].Value && m.Groups["head"].Value.Length == 0)
            {
                string op = m.Groups["op"].Value, rest = m.Groups["rest"].Value;
                bool safe = op == "+" || op == "-" ? !HasTopLevel(rest, "+-") : !HasTopLevel(rest, "+-*/%");
                if (safe) s = m.Groups["v"].Value + op + "=" + rest;
            }
            if (lang == "javascript")
            {
                s = s.Replace("===", "==").Replace("!==", "!=");
                s = Regex.Replace(s, @"^(let|var)(?=[A-Za-z_])", "const");
                s = Regex.Replace(s, @"(?<=\()(let|var)(?=[A-Za-z_])", "const");
            }
            return s;
        }

        static bool HasTopLevel(string s, string ops)
        {
            int depth = 0;
            char quote = '\0';
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (quote != '\0') { if (c == quote) quote = '\0'; continue; }
                if (c == '"' || c == '\'') { quote = c; continue; }
                if (c == '(' || c == '[' || c == '{') depth++;
                else if (c == ')' || c == ']' || c == '}') depth--;
                else if (depth == 0 && ops.IndexOf(c) >= 0 && i > 0) return true;
            }
            return false;
        }

        static readonly Dictionary<string, Regex> PatternCache = new Dictionary<string, Regex>();

        static bool Matches(string typedNorm, string accepted, string language)
        {
            var norm = Normalize(accepted, language);
            if (norm.IndexOf("\"*\"") < 0 && norm.IndexOf('§') < 0) return typedNorm == norm;
            string key = language + "\n" + norm;
            if (!PatternCache.TryGetValue(key, out var rx))
            {
                var pattern = Regex.Escape(norm).Replace("\"\\*\"", "\"[^\"]*\"").Replace("§", "-?[0-9][0-9.eEfFdDmM\\-]*");
                rx = new Regex("^" + pattern + "$");
                PatternCache[key] = rx;
            }
            return rx.IsMatch(typedNorm);
        }

        public static bool Accepts(CodePuzzle p, string typed)
        {
            var t = Normalize(typed, p.Language);
            if (t.Length == 0) return false;
            if (Matches(t, p.Fixes[0], p.Language)) return true;
            if (p.Accept != null)
                foreach (var a in p.Accept) if (Matches(t, a, p.Language)) return true;
            return false;
        }

        // Unclosed brackets or quotes, like a compiler would report them.
        public static string SyntaxError(string line, string language)
        {
            var lang = Lang(language);
            string comment = CommentToken(lang);
            var stack = new Stack<char>();
            char quote = '\0';
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (quote != '\0')
                {
                    if (c == '\\') { i++; continue; }
                    if (c == quote) quote = '\0';
                    continue;
                }
                if (string.CompareOrdinal(line, i, comment, 0, comment.Length) == 0) break;
                if (c == '"' || c == '\'' || c == '`') { quote = c; continue; }
                if (c == '(' || c == '[' || c == '{') stack.Push(c);
                else if (c == ')' || c == ']' || c == '}')
                {
                    char open = c == ')' ? '(' : c == ']' ? '[' : '{';
                    if (stack.Count == 0 || stack.Peek() != open) return $"'{c}' sobrando (não tem quem abrir)";
                    stack.Pop();
                }
            }
            if (quote != '\0') return $"texto sem fechar: falta um {quote}";
            if (stack.Count > 0)
            {
                char open = stack.Peek();
                // A line that opens a block ({ at the end) is fine: the } is on another line.
                if (open == '{' && stack.Count == 1 && line.TrimEnd().EndsWith("{")) return null;
                return $"falta fechar '{(open == '(' ? ')' : open == '[' ? ']' : '}')}'";
            }
            return null;
        }

        // A review problem with a typed fix, as a one-line FixBug job (run against the issue's Cases).
        public static CodePuzzle ReviewFix(CodePuzzle p, int issue)
        {
            var i = p.Issues[issue];
            if (i.Fix == null) return null;
            return new CodePuzzle
            {
                Id = p.Id + "#" + issue, Kind = PuzzleKind.FixBug, Client = p.Client, Language = p.Language, Tier = p.Tier,
                Lines = p.Lines, BugLine = i.Line, Fixes = new[] { i.Fix }, Accept = i.Accept, Harness = i.Harness, Cases = i.Cases,
                Explanation = i.Comments[0],
            };
        }

        public static Result Check(CodePuzzle p, string typed, string original)
        {
            var t = Normalize(typed, p.Language);
            if (t.Length == 0 || t == "____") return new Result { Verdict = Verdict.Empty, Message = p.Kind == PuzzleKind.WriteCode ? "Só tem comentário aí. Escreva o código da função." : "A linha está vazia. Escreva o código que vai nela.", WrongFix = -1 };
            if (Accepts(p, typed)) return new Result { Verdict = Verdict.Pass, WrongFix = -1 };
            if (t == Normalize(original, p.Language)) return new Result { Verdict = Verdict.Unchanged, Message = p.Kind == PuzzleKind.WriteCode ? "Nada mudou: a função ainda está pela metade. Escreva o código e teste." : "Nada mudou: é a mesma linha com o bug. Edite e teste de novo.", WrongFix = -1 };
            // Lines that continue a statement from another line (an open "(" above) can't be checked alone.
            var syntax = SyntaxError(original, p.Language) == null ? SyntaxError(typed, p.Language) : null;
            if (syntax != null) return new Result { Verdict = Verdict.Syntax, Message = $"Erro de sintaxe: {syntax}.", WrongFix = -1 };
            int wrong = -1;
            for (int i = 1; i < p.Fixes.Length; i++)
                if (Matches(t, p.Fixes[i], p.Language)) { wrong = i; break; }
            if (CodeEval.HasCases(p))
            {
                // Run it: any line that passes every test is accepted, written however the player likes.
                var runs = CodeEval.RunCases(p, typed);
                int passed = runs.Count(r => r.Pass);
                if (passed == runs.Count && wrong < 0) return new Result { Verdict = Verdict.Pass, WrongFix = -1, Cases = runs };
                var first = runs.FirstOrDefault(r => !r.Pass);
                string why = first.Label == null ? "o resultado continua errado." :
                    first.Got != null && (first.Got.Contains("Error") || first.Got.Contains("Exception") || first.Got.StartsWith("erro"))
                        ? $"{first.Label} deu erro: {first.Got}"
                        : $"{first.Label}: esperava {first.Expected}, veio {first.Got}.";
                // Didn't even run (syntax, unknown name or method): reported, but not counted as a failed delivery.
                bool NotRun(string g) => g != null && (g.StartsWith("SyntaxError") || g.StartsWith("IndentationError") || g.StartsWith("NameError") || g.StartsWith("AttributeError"));
                if (wrong < 0 && runs.Where(r => !r.Pass).All(r => NotRun(r.Got)))
                    return new Result { Verdict = Verdict.Syntax, WrongFix = -1, Cases = runs,
                        Message = (first.Got.StartsWith("SyntaxError") ? "Erro de sintaxe: " + first.Got.Replace("SyntaxError: ", "") : "Erro ao rodar: " + first.Got) + "." };
                return new Result { Verdict = Verdict.Fail, WrongFix = wrong, Cases = runs, Message = $"{passed} de {runs.Count} testes passaram. {why}" };
            }
            if (wrong >= 0) return new Result { Verdict = Verdict.Fail, WrongFix = wrong, Message = "Compilou, mas o resultado continua errado." };
            return new Result { Verdict = Verdict.Fail, WrongFix = -1, Message = "Compilou, mas o resultado não é o que o cliente pediu." };
        }
    }
}
