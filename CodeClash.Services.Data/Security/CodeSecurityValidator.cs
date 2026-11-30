using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CodeClash.Services.Data.Security;

public static class CodeSecurityValidator
{
    private const int MaxSourceCodeLength = 32_768;

    private static readonly string[] ForbiddenNamespaces =
    [
        "System.IO",
        "System.Net",
        "System.Diagnostics",
        "System.Reflection",
        "System.Runtime",
        "System.Threading",
        "System.Security",
        "System.CodeDom",
        "Microsoft."
    ];

    private static readonly HashSet<string> ForbiddenIdentifiers = new(StringComparer.Ordinal)
    {
        "File", "Directory", "Path", "FileStream", "StreamReader", "StreamWriter",
        "Process", "ProcessStartInfo", "Environment", "AppDomain", "Assembly",
        "Activator", "Type", "MethodInfo", "FieldInfo", "PropertyInfo",
        "HttpClient", "WebClient", "Socket", "TcpClient", "UdpClient",
        "Thread", "Task", "Parallel", "Timer", "Marshal", "GC", "Unsafe", "DllImport"
    };

    public static (bool IsSafe, string? ErrorMessage) ValidateCSharp(string sourceCode)
    {
        if (string.IsNullOrWhiteSpace(sourceCode))
        {
            return (false, "Изходният код не може да бъде празен.");
        }

        if (sourceCode.Length > MaxSourceCodeLength)
        {
            return (false, $"Изходният код надвишава максималния размер от {MaxSourceCodeLength} символа.");
        }

        var tree = CSharpSyntaxTree.ParseText(sourceCode);
        var root = tree.GetRoot();

        // 1. Блокиране на unsafe код и указатели
        if (root.DescendantNodes().OfType<UnsafeStatementSyntax>().Any() ||
            root.DescendantNodes().OfType<PointerTypeSyntax>().Any() ||
            root.DescendantNodes().OfType<MethodDeclarationSyntax>().Any(m => m.Modifiers.Any(SyntaxKind.UnsafeKeyword)))
        {
            return (false, "Забранена конструкция: unsafe код и указатели не са разрешени в Арената.");
        }

        // 2. Блокиране на забранени using директиви
        foreach (var usingDirective in root.DescendantNodes().OfType<UsingDirectiveSyntax>())
        {
            string? nsName = usingDirective.Name?.ToString();
            if (string.IsNullOrWhiteSpace(nsName))
            {
                continue;
            }

            if (ForbiddenNamespaces.Any(f =>
                nsName.Equals(f.TrimEnd('.'), StringComparison.Ordinal) ||
                nsName.StartsWith(f.TrimEnd('.') + ".", StringComparison.Ordinal)))
            {
                return (false, $"Забранено пространство от имена: 'using {nsName};' не е разрешено в Арената.");
            }
        }

        // 3. Блокиране на пълни имена (напр. System.IO.File.ReadAllText) и забранени класове
        foreach (var qualified in root.DescendantNodes().OfType<QualifiedNameSyntax>())
        {
            string fullName = qualified.ToString();
            if (ForbiddenNamespaces.Any(f => fullName.StartsWith(f.TrimEnd('.') + ".", StringComparison.Ordinal)))
            {
                return (false, $"Забранено обръщение: '{fullName}' не е разрешено в Арената.");
            }
        }

        foreach (var memberAccess in root.DescendantNodes().OfType<MemberAccessExpressionSyntax>())
        {
            string expr = memberAccess.ToString();
            if (ForbiddenNamespaces.Any(f => expr.StartsWith(f.TrimEnd('.') + ".", StringComparison.Ordinal)))
            {
                return (false, $"Забранено обръщение: '{expr}' не е разрешено в Арената.");
            }
        }

        foreach (var identifier in root.DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            string name = identifier.Identifier.Text;
            if (ForbiddenIdentifiers.Contains(name))
            {
                return (false, $"Забранен системен клас или тип: '{name}' не е разрешен в Арената.");
            }
        }

        return (true, null);
    }

    public static (bool IsSafe, string? ErrorMessage) ValidateSql(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
        {
            return (false, "SQL заявката не може да бъде празна.");
        }

        if (sql.Length > 16_384)
        {
            return (false, "SQL заявката надвишава максималния размер от 16 384 символа.");
        }

        string upper = sql.ToUpperInvariant();
        string[] forbiddenSqlKeywords = ["ATTACH ", "DETACH ", "PRAGMA ", "LOAD_EXTENSION"];
        foreach (var kw in forbiddenSqlKeywords)
        {
            if (upper.Contains(kw, StringComparison.Ordinal))
            {
                return (false, $"Забранена SQL директива: {kw.Trim()} не е разрешена в Арената.");
            }
        }

        return (true, null);
    }
}
