using System.Text.RegularExpressions;
using OutletIQ.Application.Common.Exceptions;

namespace OutletIQ.Application.Features.Ai;

/// <summary>
/// First line of defence for AI-generated SQL: only a single plain SELECT (or WITH ... SELECT)
/// is allowed. This is deliberately strict; a false "no" is fine, a false "yes" is not.
///
/// It is NOT the only defence. The query also runs in a READ ONLY transaction, with a statement
/// timeout, under a database role that can only read the ai_* views, and those views filter rows
/// to the user's outlets. Even SQL that slipped past this guard could not change data or see
/// other outlets (defence in depth).
/// </summary>
public static partial class SqlGuard
{
    public const int MaxLength = 4000;

    private static readonly HashSet<string> ForbiddenKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "insert", "update", "delete", "merge", "upsert", "drop", "alter", "create", "truncate", "grant", "revoke",
        "copy", "call", "do", "execute", "exec", "prepare", "deallocate", "listen", "notify", "unlisten",
        "vacuum", "analyze", "reindex", "cluster", "lock", "set", "reset", "show", "discard", "load", "import",
        "refresh", "comment", "security", "into", "begin", "commit", "rollback", "savepoint", "checkpoint",
        "information_schema", "set_config", "dblink", "current_user", "session_user"
    };

    /// <summary>Returns the cleaned SQL, or throws <see cref="BadRequestException"/> explaining why it is not allowed.</summary>
    public static string Validate(string? sql)
    {
        if (string.IsNullOrWhiteSpace(sql)) throw Reject("the query is empty");

        var trimmed = sql.Trim();
        if (trimmed.Length > MaxLength) throw Reject("the query is too long");

        // Dollar quoting can hide arbitrary text from the checks below.
        if (trimmed.Contains('$')) throw Reject("dollar-quoted strings are not allowed");

        // Remove string literals so their contents cannot confuse the keyword checks,
        // and turn quoted identifiers ("set_config") into plain words so they ARE checked.
        var code = StringLiteral().Replace(trimmed, "''").Replace('"', ' ');

        if (code.Contains("--") || code.Contains("/*")) throw Reject("comments are not allowed");

        // Allow one trailing semicolon, nothing else: exactly one statement.
        code = code.TrimEnd().TrimEnd(';');
        if (code.Contains(';')) throw Reject("only one statement is allowed");

        var firstWord = Word().Match(code).Value;
        if (!firstWord.Equals("select", StringComparison.OrdinalIgnoreCase) &&
            !firstWord.Equals("with", StringComparison.OrdinalIgnoreCase))
            throw Reject("only SELECT queries are allowed");

        foreach (Match word in Word().Matches(code))
        {
            var w = word.Value;
            if (ForbiddenKeywords.Contains(w)) throw Reject($"'{w}' is not allowed");
            // System catalogs and server functions: pg_catalog, pg_sleep, pg_read_file, lo_import, ...
            if (w.StartsWith("pg_", StringComparison.OrdinalIgnoreCase) || w.StartsWith("lo_", StringComparison.OrdinalIgnoreCase))
                throw Reject($"'{w}' is not allowed");
        }

        // Row-locking clauses (FOR UPDATE / FOR SHARE) take locks; never needed for a report.
        if (LockingClause().IsMatch(code)) throw Reject("locking clauses are not allowed");

        return trimmed.TrimEnd().TrimEnd(';').Trim();
    }

    private static BadRequestException Reject(string reason) =>
        new($"The generated query was blocked for safety: {reason}.");

    [GeneratedRegex(@"'(?:[^']|'')*'")]
    private static partial Regex StringLiteral();

    [GeneratedRegex(@"[A-Za-z_][A-Za-z0-9_]*")]
    private static partial Regex Word();

    [GeneratedRegex(@"\bfor\s+(update|share|no\s+key\s+update|key\s+share)\b", RegexOptions.IgnoreCase)]
    private static partial Regex LockingClause();
}
