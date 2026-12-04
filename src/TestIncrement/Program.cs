using Kusto.Language;
using Kusto.Language.Syntax;
using Kusto.Language.Parsing;

// Helper to print syntax tree
void PrintSyntaxTree(SyntaxElement element, int indent = 0)
{
    var indentStr = new string(' ', indent * 2);
    if (element is SyntaxToken token)
    {
        Console.WriteLine($"{indentStr}Token: {token.Kind} = '{token.Text}'");
    }
    else if (element is SyntaxNode node)
    {
        Console.WriteLine($"{indentStr}{node.GetType().Name} ({node.Kind})");
        for (int i = 0; i < node.ChildCount; i++)
        {
            var child = node.GetChild(i);
            if (child != null)
            {
                PrintSyntaxTree(child, indent + 1);
            }
        }
    }
}

// Test 0: Check what tokens the lexer produces for ++
Console.WriteLine("=== Test 0: Lexer output for '++5' ===");
var tokens = TokenParser.ParseTokens("++5");
foreach (var token in tokens)
{
    Console.WriteLine($"  Token: Kind={token.Kind}, Text='{token.Text}'");
}
Console.WriteLine();

// Test 1: Parse a simple increment expression and show tree
Console.WriteLine("=== Test 1: 'print x = ++5' ===");
var code1 = KustoCode.Parse("print x = ++5");
Console.WriteLine($"Has syntax errors: {code1.Syntax.ContainsSyntaxDiagnostics}");
Console.WriteLine("\nSyntax Tree:");
PrintSyntaxTree(code1.Syntax);
Console.WriteLine();

// Test 2: Simpler expression tree
Console.WriteLine("=== Test 2: Just '++5' expression ===");
var code2 = KustoCode.Parse("++5");
PrintSyntaxTree(code2.Syntax);
Console.WriteLine();

// Test 3: Compare with minus
Console.WriteLine("=== Test 3: Compare '-5' vs '++5' ===");
Console.WriteLine("\n-5:");
var codeMinus = KustoCode.Parse("-5");
PrintSyntaxTree(codeMinus.Syntax);
Console.WriteLine("\n++5:");
var codeIncr = KustoCode.Parse("++5");
PrintSyntaxTree(codeIncr.Syntax);
