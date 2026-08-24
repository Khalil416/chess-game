using ChessGame.Enums;
using ChessGame.Game;
using ChessGame.Models;

namespace ChessGame.Pieces;


// Bishop — slides diagonally any number of squares.

// extends Piece, Override of abstract GetPseudoLegalMoves().
public class Bishop : Piece
{
    public Bishop(PieceColor color, Position position)
        : base(color, PieceType.Bishop, position) { }

    public override List<Position> GetPseudoLegalMoves(Board board)
    {
        var moves = new List<Position>();

        // 4 diagonal directions
        moves.AddRange(GetSlidingMoves(board, -1, -1)); // up-left
        moves.AddRange(GetSlidingMoves(board, -1,  1)); // up-right
        moves.AddRange(GetSlidingMoves(board,  1, -1)); // down-left
        moves.AddRange(GetSlidingMoves(board,  1,  1)); // down-right

        return moves;
    }
}
