using ChessGame.Enums;
using ChessGame.Game;
using ChessGame.Models;

namespace ChessGame.Pieces;

// Knight — jumps in an L-shape (2+1 squares). Can leap over pieces.

// extends Piece
public class Knight : Piece
{
    // All 8 possible L-shaped offsets
    private static readonly (int dr, int dc)[] Offsets =
    {
        (-2, -1), (-2,  1),
        (-1, -2), (-1,  2),
        ( 1, -2), ( 1,  2),
        ( 2, -1), ( 2,  1)
    };

    public Knight(PieceColor color, Position position)
        : base(color, PieceType.Knight, position) { }

    public override List<Position> GetPseudoLegalMoves(Board board)
    {
        var moves = new List<Position>();

        foreach (var (dr, dc) in Offsets)
        {
            var target = new Position(Position.Row + dr, Position.Col + dc);
            if (CanMoveTo(board, target))
                moves.Add(target);
        }

        return moves;
    }
}
