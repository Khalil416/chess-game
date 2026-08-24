using ChessGame.Enums;
using ChessGame.Game;
using ChessGame.Interfaces;
using ChessGame.Models;

namespace ChessGame.Pieces;

// Pawn
//   • Moves forward 1 square (or 2 on first move)
//   • Captures diagonally
//   • En passant capture
//   • Promotion on reaching the last rank

// extends Piece, Interface implementation, Override of abstract GetPseudoLegalMoves().
public class Pawn : Piece, IFirstMoveTrackable
{
    public bool HasMoved { get; set; }

    public Pawn(PieceColor color, Position position)
        : base(color, PieceType.Pawn, position) { }

    // Direction the pawn moves: white goes up (−1), black goes down (+1).
    public int Direction => Color == PieceColor.White ? -1 : 1;

    public override List<Position> GetPseudoLegalMoves(Board board)
    {
        var moves = new List<Position>();
        int row = Position.Row;
        int col = Position.Col;

        //Forward one square
        var oneStep = new Position(row + Direction, col);
        if (oneStep.IsValid() && board.GetPiece(oneStep) == null)
        {
            moves.Add(oneStep);

            //Forward two squares (first move only)
            if (!HasMoved)
            {
                var twoStep = new Position(row + 2 * Direction, col);
                if (twoStep.IsValid() && board.GetPiece(twoStep) == null)
                    moves.Add(twoStep);
            }
        }

        //Diagonal captures
        foreach (int dc in new[] { -1, 1 })
        {
            var diag = new Position(row + Direction, col + dc);
            if (!diag.IsValid()) continue;

            Piece? target = board.GetPiece(diag);
            if (target != null && target.Color != Color)
                moves.Add(diag);
        }

        //En passant
        if (board.EnPassantTarget.HasValue)
        {
            var ep = board.EnPassantTarget.Value;
            if (ep.Row == row + Direction && Math.Abs(ep.Col - col) == 1)
                moves.Add(ep);
        }

        return moves;
    }

    // A pawn only attacks the two diagonal squares in front of it —
    // it does not attack the square(s) it can move forward into.
    public override List<Position> GetAttackedSquares(Board board)
    {
        var attacks = new List<Position>();
        int row = Position.Row;
        int col = Position.Col;

        foreach (int dc in new[] { -1, 1 })
        {
            var diag = new Position(row + Direction, col + dc);
            if (diag.IsValid())
                attacks.Add(diag);
        }

        return attacks;
    }
}
