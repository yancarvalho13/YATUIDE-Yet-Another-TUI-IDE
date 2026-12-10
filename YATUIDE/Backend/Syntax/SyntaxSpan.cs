namespace YATUIDE.Backend.Syntax;

internal readonly record struct SyntaxSpan(int Start, int Length, SyntaxStyle Style)
{
    public int End => Start + Length;
}
