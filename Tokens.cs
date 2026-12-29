namespace Veneer;

public static class Tokens
{
    public enum TokenType 
    {
        // Special
        EndOfFile, Invalid,
        Arrow, ForeignCodeBlock,

        // Identifiers & Literals
        Identifier, IntLiteral, FloatLiteral, CharLiteral, StringLiteral, BoolLiteral,

        // Keywords
        For, While, Break, If, Else, Switch, Case, Return,
        Int, Float, Double, Long, Bool, Char, Void, String, Default,
        Task, Dictionary, List,
        Function, Class, Struct,
        New, This, Base,
        Public, Private, Protected, Internal,
        Static, ReadOnly, Const,
        Async, Virtual, Override, Sealed, Await, Embed,
        Tooth, Language, Import, Library,

        // Operators
        Plus, Minus, Star, Slash, Modulo,
        PlusPlus, MinusMinus,
        Assign, EqualEqual, NotEqual,
        LessThan, LessEqual, GreaterThan, GreaterEqual,
        AmpAmp, PipePipe, Bang,

        // Punctuation
        LeftParen, RightParen, LeftBrace, RightBrace, LeftBracket, RightBracket,
        Comma, SemiColon, Dot, Colon
    }
    
    public record Token(TokenType Type, string Value, bool IsFunctionModifier = false);
}