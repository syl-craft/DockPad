using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace DockPad.Tests;

/// <summary>Chaque construction et chaque lancement passent par la règle, y compris dans le lanceur natif.</summary>
public class LaunchWorkingDirectoryGuardTests
{
    private static readonly Regex Construction = new(@"\bnew\s+(?:System\.Diagnostics\.)?ProcessStartInfo\b\s*(?:\(|(?=\{))");
    private static readonly Regex Launch = new(@"\b(?:System\.Diagnostics\.)?Process\s*\.\s*Start\s*\(");
    private static readonly Regex Rule = new(@"\bWorkingDirectory\s*=\s*LaunchWorkingDirectory\s*\.\s*For\s*\(");

    [Fact]
    public void AucunLancementApplicatifNeContourneLaRegle()
    {
        var files = AppFiles(RepoRoot()).ToArray();
        Assert.Contains(files, path => path.EndsWith(Path.Combine("DockPadTerminal", "Program.cs")));
        var faults = files.SelectMany(file => Violations(File.ReadAllText(file))
            .Select(fault => $"{Path.GetRelativePath(RepoRoot(), file)} : {fault}"));
        Assert.Empty(faults);
    }

    [Fact]
    public void LeChangementDeDossierEstLaPremiereInstructionDeProgram()
    {
        string code = CodeOnly(File.ReadAllText(Path.Combine(RepoRoot(), "Program.cs")));
        var main = Regex.Match(code, @"\bMain\s*\(string\[\] args\)\s*\{(?<body>[\s\S]*)");
        Assert.True(main.Success);
        Assert.StartsWith("StartupWorkingDirectory.Initialize();", main.Groups["body"].Value.TrimStart());
    }

    [Theory]
    [InlineData("new ProcessStartInfo(exe);")]
    [InlineData("new ProcessStartInfo(exe) { UseShellExecute = true };")]
    [InlineData("new ProcessStartInfo(exe) { WorkingDirectory = home };")]
    [InlineData("new ProcessStartInfo { FileName = exe };")]
    [InlineData("Process.Start(exe);")]
    [InlineData("System.Diagnostics.Process.Start(exe, args);")]
    [InlineData("var psi = new ProcessStartInfo(exe); Process.Start(psi);")]
    [InlineData("var good = new ProcessStartInfo(exe) { WorkingDirectory = LaunchWorkingDirectory.For(exe) }; Process.Start(other);")]
    [InlineData("var good = new ProcessStartInfo(exe) { WorkingDirectory = LaunchWorkingDirectory.For(exe) }; var bad = new ProcessStartInfo(exe);")]
    [InlineData("new ProcessStartInfo(exe) { /* WorkingDirectory = LaunchWorkingDirectory.For(exe) */ UseShellExecute = true };")]
    [InlineData("var psi = new ProcessStartInfo(exe) { WorkingDirectory = LaunchWorkingDirectory.For(exe) }; psi.WorkingDirectory = home; Process.Start(psi);")]
    public void LaGardeDetecteUneRegressionMemePresDUnLancementConforme(string code) =>
        Assert.NotEmpty(Violations(code));

    [Theory]
    [InlineData("Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = LaunchWorkingDirectory.For(exe) });")]
    [InlineData("var psi = new System.Diagnostics.ProcessStartInfo(exe) {\n WorkingDirectory = LaunchWorkingDirectory.For(exe)\n };\nSystem.Diagnostics.Process.Start(psi);")]
    [InlineData("Process.Start(new ProcessStartInfo { FileName = exe, WorkingDirectory = LaunchWorkingDirectory.For(exe) });")]
    [InlineData("// Process.Start(exe);\nvar text = \"new ProcessStartInfo(exe)\";")]
    public void LaGardeAccepteLesLancementsConformesEtIgnoreLaProse(string code) =>
        Assert.Empty(Violations(code));

    private static List<string> Violations(string source)
    {
        string code = CodeOnly(source);
        var faults = new List<string>();
        if (Regex.IsMatch(code, @"\.\s*WorkingDirectory\s*="))
            faults.Add("WorkingDirectory modifié après la construction");
        var configured = new HashSet<int>();
        var variables = new Dictionary<string, int>();
        foreach (Match creation in Construction.Matches(code))
        {
            int afterArgs = code[creation.Index + creation.Length - 1] == '('
                ? AfterPair(code, creation.Index + creation.Length - 1, '(', ')')
                : creation.Index + creation.Length;
            int body = afterArgs;
            while (body < code.Length && char.IsWhiteSpace(code[body])) body++;
            int end = body < code.Length && code[body] == '{' ? AfterPair(code, body, '{', '}') : body;
            if (end == body || !Rule.IsMatch(code[body..end]))
            {
                faults.Add($"ProcessStartInfo sans règle à la ligne {Line(code, creation.Index)}");
                continue;
            }
            configured.Add(creation.Index);
            var assignment = Regex.Match(code[..creation.Index], @"\b(?:var|(?:System\.Diagnostics\.)?ProcessStartInfo)\s+(?<name>\w+)\s*=\s*$");
            if (assignment.Success) variables[assignment.Groups["name"].Value] = creation.Index;
        }
        foreach (Match launch in Launch.Matches(code))
        {
            int start = launch.Index + launch.Length;
            int end = AfterPair(code, start - 1, '(', ')') - 1;
            string argument = code[start..end].Trim();
            var direct = Construction.Match(code, start);
            if (direct.Success && direct.Index < end && code[start..direct.Index].Trim() == ""
                && configured.Contains(direct.Index)) continue;
            if (variables.TryGetValue(argument, out int creation) && creation < launch.Index) continue;
            faults.Add($"Process.Start sans construction conforme à la ligne {Line(code, launch.Index)}");
        }
        return faults;
    }

    private static int AfterPair(string code, int start, char open, char close)
    {
        int depth = 0;
        for (int i = start; i < code.Length; i++)
        {
            if (code[i] == open) depth++;
            if (code[i] == close && --depth == 0) return i + 1;
        }
        return code.Length;
    }

    // On garde les positions et les fins de ligne pour pouvoir citer la source fautive.
    private static string CodeOnly(string source) => Regex.Replace(source,
        "//[^\\r\\n]*|/\\*[\\s\\S]*?\\*/|@\"(?:\"\"|[^\"])*\"|\"(?:\\\\.|[^\"\\\\])*\"|'(?:\\\\.|[^'\\\\])*'",
        match => new string(match.Value.Select(c => c is '\r' or '\n' ? c : ' ').ToArray()));

    private static int Line(string code, int index) => 1 + code[..index].Count(c => c == '\n');

    private static IEnumerable<string> AppFiles(string folder)
    {
        foreach (var file in Directory.EnumerateFiles(folder, "*.cs")) yield return file;
        foreach (var child in Directory.EnumerateDirectories(folder))
        {
            string name = Path.GetFileName(child);
            if (name.StartsWith("DockPad.Tests", StringComparison.OrdinalIgnoreCase)
                || new[] { "tools", "bin", "obj", ".git", "docs", "release" }.Contains(name, StringComparer.OrdinalIgnoreCase)) continue;
            foreach (var file in AppFiles(child)) yield return file;
        }
    }

    private static string RepoRoot([CallerFilePath] string file = "") => Path.GetDirectoryName(Path.GetDirectoryName(file))!;
}
