# SQLSetupTools C# Style Guide

This guide tells Gemini Code Assist exactly how to review your C# (.cs) and project files (.csproj/.sln) in this repo.

---

## Core Principles

1. **Readability**: Write code so that another developer (or future you) can understand it at a glance.  
2. **Consistency**: Stick to the same conventions throughout the repo.  
3. **Maintainability**: Organize code into small, single-purpose methods and classes.  
4. **Performance**: Be efficient—but not at the expense of clarity.

---

## Formatting

- **Indentation**: 4 spaces (no tabs).  
- **Line length**: Max 120 characters.  
- **Braces**: Allman style (opening brace on its own line):

  ```csharp
  public class Example
  {
      public void DoSomething()
      {
          if (condition)
          {
              // ...
          }
      }
  }
  ```

- **Spacing**:  
  - One space after keywords (`if`, `for`, `while`).  
  - No space before method-call parentheses.  
  - Blank lines between methods and logical sections.

---

## Naming

| Identifier Type                              | Style                                    |
|----------------------------------------------|------------------------------------------|
| **Namespaces, Classes, Methods, Properties** | PascalCase (e.g. `UserManager`, `Get()`) |
| **Interfaces**                               | Prefix with `I` (e.g. `IProductService`) |
| **Local variables & parameters**             | camelCase (e.g. `itemCount`)             |
| **Private fields**                           | `_camelCase` (e.g. `_cache`)             |
| **Constants & static readonly fields**       | PascalCase                              |

---

## Language Features

- Use `var` only when the type is obvious from the right-hand side:  
  ```csharp
  var list = new List<string>(); // OK
  ```
  Otherwise, declare the type explicitly.  
- Prefer `foreach` for collections.  
- Avoid “magic numbers”—use named constants instead.

---

## Error Handling & Documentation

- Catch **specific** exceptions, not `catch (Exception)`.  
- Public APIs must have XML doc comments:

  ```csharp
  /// <summary>
  /// Computes the total price.
  /// </summary>
  /// <param name="items">Items to sum.</param>
  /// <returns>Total price.</returns>
  /// <exception cref="ArgumentNullException">Thrown if `items` is null.</exception>
  public decimal CalculateTotal(IEnumerable<Item> items)
  {
      if (items == null) throw new ArgumentNullException(nameof(items));
      // ...
  }
  ```

---

## Project & XML Files

- Ensure `.csproj` and `.sln` XML is well-formed and indented with 2 spaces.  
- Keep package references and versions up to date.

---

## GitHub Commit Suggestions

When suggesting code changes, **always** use GitHub’s suggestion block so you can apply them with one click:

```suggestion
- var oldName = GetValue();
+ var newName = GetValue();
```

Include a one- or two-sentence rationale **before** each suggestion.

