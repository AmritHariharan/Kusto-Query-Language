# Summary: Adding the `++` Prefix Increment Operator to KQL

## Files Modified

| # | File | Purpose |
|---|------|---------|
| 1 | `Symbols/OperatorKind.cs` | Semantic operator type |
| 2 | `Syntax/SyntaxKind.cs` | Token & expression type identifiers |
| 3 | `Syntax/SyntaxFacts.cs` | Mapping kinds to text & metadata |
| 4 | `Operators.cs` | Type signatures & semantics |
| 5 | `Parser/TokenParser.cs` | Lexer - tokenizes `++` |
| 6 | `Parser/QueryGrammar.cs` | Parser combinator grammar rules |
| 7 | `Parser/QueryParser.cs` | Hand-written parser fallback |
| 8 | `Binder/Binder_Operators.cs` | Semantic binding |

---

## Detailed Explanation

### 1. **OperatorKind.cs** — Define the semantic operator
```csharp
Increment, // ++ prefix increment
```
Added `Increment` to the `OperatorKind` enum. This identifies the operator type at the semantic level, used by the binder to look up type signatures.

---

### 2. **SyntaxKind.cs** — Define token and expression kinds
```csharp
PlusPlusToken,              // The ++ token
PrefixIncrementExpression,  // The ++expr syntax node
```
Added two enum values:
- `PlusPlusToken` — identifies the `++` lexical token
- `PrefixIncrementExpression` — identifies the AST node type for `++x`

---

### 3. **SyntaxFacts.cs** — Map kinds to text and metadata
```csharp
new SyntaxData(SyntaxKind.PlusPlusToken, "++", SyntaxCategory.Operator, OperatorKind.Increment),
new SyntaxData(SyntaxKind.PrefixIncrementExpression, "", SyntaxCategory.Node),
```
This static data table maps:
- `PlusPlusToken` → text `"++"`, category `Operator`, linked to `OperatorKind.Increment`
- `PrefixIncrementExpression` → a syntax node (no text representation)

Used by `SyntaxFacts.GetText()`, `SyntaxFacts.GetKind()`, etc.

---

### 4. **Operators.cs** — Define type signatures
```csharp
public static readonly OperatorSymbol Increment =
    new OperatorSymbol(OperatorKind.Increment,
        new Signature(UnaryReturnType, Tabularity.Scalar, new Parameter("operand", ParameterTypeKind.Summable)),
        new Signature(ScalarTypes.Dynamic, new Parameter("operand", ScalarTypes.Dynamic)));
```
Also added `Increment` to the `Operators.All` list.

This defines what types `++` accepts and returns:
- Takes a `Summable` type (int, long, real, etc.) → returns same type
- Takes `dynamic` → returns `dynamic`

---

### 5. **TokenParser.cs** — Lexer recognizes `++`
```csharp
case '+':
    if (Peek(text, pos + 1) == '+')
        return PlusPlusTokenInfo;
    return PlusTokenInfo;
```
Also added the static field:
```csharp
private static readonly TokenInfo PlusPlusTokenInfo = s_kindToTokenInfoMap[SyntaxKind.PlusPlusToken];
```

The lexer now checks if `+` is followed by another `+`. If so, it returns a `PlusPlusToken` (2 chars) instead of a `PlusToken` (1 char). Order matters — must check `++` before `+`.

---

### 6. **QueryGrammar.cs** — Parser combinator rules
Added `++` handling in two places:

**InvocationExpression** (for function call contexts):
```csharp
Rule(
    Token(SyntaxKind.PlusPlusToken).Hide(),
    FunctionCallOrPath,
    (op, expr) => (Expression)new PrefixUnaryExpression(SyntaxKind.PrefixIncrementExpression, op, expr)),
```

**UnaryPlusOrMinus** (for general expressions):
```csharp
Rule(
    Token(SyntaxKind.PlusPlusToken).Hide(),
    RequiredFunctionCallOrPath,
    (op, expr) => (Expression)new PrefixUnaryExpression(SyntaxKind.PrefixIncrementExpression, op, expr)),
```

These rules say: "If you see `++` followed by an expression, create a `PrefixUnaryExpression` node with kind `PrefixIncrementExpression`."

---

### 7. **QueryParser.cs** — Hand-written parser
```csharp
case SyntaxKind.PlusPlusToken:
    return new PrefixUnaryExpression(SyntaxKind.PrefixIncrementExpression, ParseToken(), ParseFunctionCallOrPath() ?? CreateMissingExpression());
```

This is the imperative-style parser (alternative to the combinator grammar). Added the same logic to `ParseUnaryPlusOrMinusExpression()`.

---

### 8. **Binder_Operators.cs** — Semantic binding
```csharp
case SyntaxKind.PrefixIncrementExpression:
    return OperatorKind.Increment;
```

In the `GetOperatorKind()` switch statement. When the binder encounters a `PrefixIncrementExpression` node, it maps it to `OperatorKind.Increment` so it can look up the correct type signatures from `Operators.cs`.

---

## Data Flow Summary

```
Source: "++5"
    ↓
[TokenParser.cs] Lexer
    ↓
Tokens: [PlusPlusToken:"++", LongLiteralToken:"5"]
    ↓
[QueryGrammar.cs / QueryParser.cs] Parser
    ↓
AST: PrefixUnaryExpression(PrefixIncrementExpression)
         ├── Operator: PlusPlusToken
         └── Expression: LiteralExpression(5)
    ↓
[Binder_Operators.cs] Maps PrefixIncrementExpression → OperatorKind.Increment
    ↓
[Operators.cs] Looks up Increment signatures → returns Long type
    ↓
Result: Typed expression with no errors
```

## Testing

Run the test project to verify the operator works:

```powershell
cd src/TestIncrement
dotnet run
```

This will show:
- Lexer output (tokens produced for `++5`)
- Full syntax trees for various expressions
- Comparison between `-5` and `++5` parsing
