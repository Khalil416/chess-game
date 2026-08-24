using ChessGame.Enums;

namespace ChessGame.Models;

// Immutable record that captures everything about one move.
// Stored in the move-history list and used for  display.
public record Move
{
    public PieceType PieceType   { get; init; }
    public PieceColor PieceColor { get; init; }
    public Position From         { get; init; }
    public Position To           { get; init; }
    public bool IsCapture        { get; init; }
    public bool IsCastling       { get; init; }
    public bool IsEnPassant      { get; init; }
    public bool IsPromotion      { get; init; }
    public PieceType? PromotedTo { get; init; }

    //Compact notation for the move-history panel.
    public override string ToString()
    {
        string piece = PieceType switch
        {
            PieceType.King   => "K",
            PieceType.Queen  => "Q",
            PieceType.Rook   => "R",
            PieceType.Bishop => "B",
            PieceType.Knight => "N",
            PieceType.Pawn   => "",
            _ => ""
        };

        string capture = IsCapture ? "x" : "";
        string promo   = IsPromotion ? $"={PromotedTo}" : "";

        return $"{piece}{From}{capture}{To}{promo}";
    }
}
