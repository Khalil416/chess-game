using ChessGame.Enums;
using ChessGame.Game;
using ChessGame.Interfaces;
using ChessGame.Models;

namespace ChessGame.Pieces;

// King — moves one square in any direction.

// extends Piece, Interface implementation, Override of abstract GetPseudoLegalMoves().
public class King : Piece, IFirstMoveTrackable
{
    public bool HasMoved { get; set; }

    public King(PieceColor color, Position position)
        : base(color, PieceType.King, position) { }

    public override List<Position> GetPseudoLegalMoves(Board board)
    {
        var moves = new List<Position>();

        // 8 possible one-square moves
        int[] deltas = { -1, 0, 1 };
        foreach (int dr in deltas)
        foreach (int dc in deltas)
        {
            if (dr == 0 && dc == 0) continue;
            var target = new Position(Position.Row + dr, Position.Col + dc);
            if (CanMoveTo(board, target))
                moves.Add(target);
        }

        // Castling
        if (!HasMoved)
        {
            // King-side (short) castling
            TryAddCastlingMove(board, moves, kingside: true);
            // Queen-side (long) castling
            TryAddCastlingMove(board, moves, kingside: false);
        }

        return moves;
    }

    private void TryAddCastlingMove(Board board, List<Position> moves, bool kingside)
    {
        int row = Position.Row;
        int rookCol = kingside ? 7 : 0;
        int direction = kingside ? 1 : -1;

        Piece? rook = board.GetPiece(new Position(row, rookCol));
        if (rook is not Rook r || r.HasMoved) return;

        // Check that all squares between king and rook are empty
        int startCol = Math.Min(Position.Col, rookCol) + 1;
        int endCol   = Math.Max(Position.Col, rookCol);
        for (int c = startCol; c < endCol; c++)
        {
            if (board.GetPiece(new Position(row, c)) != null)
                return;
        }

        // Check that king doesn't pass through or land on an attacked square
        var dest = new Position(row, Position.Col + 2 * direction);
        moves.Add(dest);
    }
}
