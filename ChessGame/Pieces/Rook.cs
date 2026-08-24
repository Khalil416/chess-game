using ChessGame.Enums;
using ChessGame.Game;
using ChessGame.Interfaces;
using ChessGame.Models;

namespace ChessGame.Pieces;

// Rook — slides horizontally or vertically any number of squares.

// extends Piece, Interface implementation, Override of abstract GetPseudoLegalMoves().
public class Rook : Piece, IFirstMoveTrackable
{
    public bool HasMoved { get; set; }

    public Rook(PieceColor color, Position position)
        : base(color, PieceType.Rook, position) { }

    public override List<Position> GetPseudoLegalMoves(Board board)
    {
        var moves = new List<Position>();

        // 4 straight directions
        moves.AddRange(GetSlidingMoves(board, -1,  0)); // up
        moves.AddRange(GetSlidingMoves(board,  1,  0)); // down
        moves.AddRange(GetSlidingMoves(board,  0, -1)); // left
        moves.AddRange(GetSlidingMoves(board,  0,  1)); // right

        return moves;
    }
}
