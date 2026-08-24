using ChessGame.Enums;
using ChessGame.Game;
using ChessGame.Models;

namespace ChessGame.Pieces;

// Abstract base class for every chess piece.
public abstract class Piece
{
    // Encapsulated properties
    public PieceColor Color { get; }
    public PieceType  Type  { get; }
    public Position   Position { get; set; }

    protected Piece(PieceColor color, PieceType type, Position position)
    {
        Color    = color;
        Type     = type;
        Position = position;
    }

    //Abstract method
    // Returns every square this piece could move to, ignoring
    // whether the move leaves the friendly king in check.
    public abstract List<Position> GetPseudoLegalMoves(Board board);

    // Returns every square this piece genuinely attacks/defends (used for
    // check and castling-safety detection). For most pieces this is the
    // same as GetPseudoLegalMoves; pawns override this since their forward
    // moves are not captures.
    public virtual List<Position> GetAttackedSquares(Board board) => GetPseudoLegalMoves(board);

    // Unicode symbol used to render the piece on the board.
    public virtual char Symbol
    {
        get
        {
            return (Color, Type) switch
            {
                (PieceColor.White, PieceType.King) => '♔',
                (PieceColor.White, PieceType.Queen) => '♕',
                (PieceColor.White, PieceType.Rook) => '♖',
                (PieceColor.White, PieceType.Bishop) => '♗',
                (PieceColor.White, PieceType.Knight) => '♘',
                (PieceColor.White, PieceType.Pawn) => '♙',
                (PieceColor.Black, PieceType.King) => '♚',
                (PieceColor.Black, PieceType.Queen) => '♛',
                (PieceColor.Black, PieceType.Rook) => '♜',
                (PieceColor.Black, PieceType.Bishop) => '♝',
                (PieceColor.Black, PieceType.Knight) => '♞',
                (PieceColor.Black, PieceType.Pawn) => '♟',
                _ => '?'
            };
        }
    }

    // Walks in a straight line (used by Queen, Rook, Bishop) and 
    // collects every reachable square until the edge or a piece.
    protected List<Position> GetSlidingMoves(Board board, int dRow, int dCol)
    {
        var moves = new List<Position>();
        int r = Position.Row + dRow;
        int c = Position.Col + dCol;

        while (r >= 0 && r < 8 && c >= 0 && c < 8)
        {
            var target = new Position(r, c);
            Piece? occupant = board.GetPiece(target);

            if (occupant == null)
            {
                moves.Add(target);            // empty square — keep going
            }
            else
            {
                if (occupant.Color != Color)
                    moves.Add(target);         // enemy — can capture but stop
                break;                         // friendly or captured — stop
            }

            r += dRow;
            c += dCol;
        }

        return moves;
    }

    // Checks whether a single target square is a legal destination 
    // (inside the board AND not occupied by a friendly piece).
    protected bool CanMoveTo(Board board, Position target)
    {
        if (!target.IsValid()) return false;
        Piece? occupant = board.GetPiece(target);
        return occupant == null || occupant.Color != Color;
    }

    public override string ToString() => $"{Color} {Type} at {Position}";
}
