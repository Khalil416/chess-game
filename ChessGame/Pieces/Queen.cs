using ChessGame.Enums;
using ChessGame.Game;
using ChessGame.Models;

namespace ChessGame.Pieces;


// Queen — slides any number of squares in all 8 directions (combines Rook and Bishop movement).

// extends Piece, Override of abstract GetPseudoLegalMoves().
public class Queen : Piece
{
    public Queen(PieceColor color, Position position)
        : base(color, PieceType.Queen, position) { }

    public override List<Position> GetPseudoLegalMoves(Board board)
    {
        var moves = new List<Position>();

        // All 8 directions (horizontal, vertical, diagonal)
        int[] deltas = { -1, 0, 1 };
        foreach (int dr in deltas)
        foreach (int dc in deltas)
        {
            if (dr == 0 && dc == 0) continue;
            moves.AddRange(GetSlidingMoves(board, dr, dc));
        }

        return moves;
    }
}
