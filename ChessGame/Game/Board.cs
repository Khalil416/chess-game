using ChessGame.Enums;
using ChessGame.Interfaces;
using ChessGame.Models;
using ChessGame.Pieces;

namespace ChessGame.Game;

/// Represents the 8×8 chess board — holds piece positions
// and provides square-level queries.
//
// Responsible for piece placement, retrieval, and board-level state 
// (en passant target square).
//
//Encapsulation — the internal Piece[,] grid is 
// private; all access goes through controlled public methods.
public class Board
{
    // Private state
    private readonly Piece?[,] _grid = new Piece?[8, 8];

   
    // If a pawn just advanced two squares, this is the square it 
    // skipped (the target for an en-passant capture). Null otherwise.
    public Position? EnPassantTarget { get; set; }

    // Public accessors

    public Piece? GetPiece(Position pos) => _grid[pos.Row, pos.Col];

    public void SetPiece(Position pos, Piece? piece) => _grid[pos.Row, pos.Col] = piece;

    public bool IsEmpty(Position pos) => _grid[pos.Row, pos.Col] == null;

    // Returns every piece of the given color currently on the board.
    public List<Piece> GetAllPieces(PieceColor color)
    {
        var pieces = new List<Piece>();
        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
            {
                Piece? p = _grid[r, c];
                if (p != null && p.Color == color)
                    pieces.Add(p);
            }
        return pieces;
    }

    //Finds the king of the given color.
    public King FindKing(PieceColor color)
    {
        foreach (Piece p in GetAllPieces(color))
        {
            if (p is King king) return king;
        }
        throw new InvalidOperationException($"{color} king not found!");
    }

    
    // Returns true if any enemy piece can reach the given square.
    // Used for check detection and castling validation.
    public bool IsSquareAttacked(Position target, PieceColor byColor)
    {
        foreach (Piece piece in GetAllPieces(byColor))
        {
            List<Position> attacks = piece.GetPseudoLegalMoves(this);
            if (attacks.Contains(target))
                return true;
        }
        return false;
    }

    // Board initialization

    // Sets up the standard starting position.
    public void Initialize()
    {
        Array.Clear(_grid);
        EnPassantTarget = null;

        PlaceMajorPieces(0, PieceColor.Black);
        PlacePawns(1, PieceColor.Black);
        PlacePawns(6, PieceColor.White);
        PlaceMajorPieces(7, PieceColor.White);
    }

    private void PlaceMajorPieces(int row, PieceColor color)
    {
        SetPiece(new Position(row, 0), new Rook(color, new Position(row, 0)));
        SetPiece(new Position(row, 1), new Knight(color, new Position(row, 1)));
        SetPiece(new Position(row, 2), new Bishop(color, new Position(row, 2)));
        SetPiece(new Position(row, 3), new Queen(color, new Position(row, 3)));
        SetPiece(new Position(row, 4), new King(color, new Position(row, 4)));
        SetPiece(new Position(row, 5), new Bishop(color, new Position(row, 5)));
        SetPiece(new Position(row, 6), new Knight(color, new Position(row, 6)));
        SetPiece(new Position(row, 7), new Rook(color, new Position(row, 7)));
    }

    private void PlacePawns(int row, PieceColor color)
    {
        for (int c = 0; c < 8; c++)
        {
            var pos = new Position(row, c);
            SetPiece(pos, new Pawn(color, pos));
        }
    }

    // Creates a shallow copy for move simulation (check detection).
    public Board Clone()
    {
        var clone = new Board();
        clone.EnPassantTarget = EnPassantTarget;

        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
            {
                clone._grid[r, c] = _grid[r, c];
            }
        return clone;
    }

    // Creates a DEEP copy — every piece is a new object.
    // Used by ChessBot for fast simulation without replaying 
    // the entire move history.
    public Board DeepClone()
    {
        var clone = new Board();
        clone.EnPassantTarget = EnPassantTarget;

        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
            {
                var piece = _grid[r, c];
                if (piece == null) continue;

                var pos = new Position(r, c);
                Piece copy = piece.Type switch
                {
                    PieceType.King => new King(piece.Color, pos),
                    PieceType.Queen => new Queen(piece.Color, pos),
                    PieceType.Rook => new Rook(piece.Color, pos),
                    PieceType.Bishop => new Bishop(piece.Color, pos),
                    PieceType.Knight => new Knight(piece.Color, pos),
                    PieceType.Pawn => new Pawn(piece.Color, pos),
                    _ => throw new InvalidOperationException()
                };

                // Preserve first-move tracking for castling/pawn logic
                if (piece is IFirstMoveTrackable src && copy is IFirstMoveTrackable dst)
                    dst.HasMoved = src.HasMoved;

                clone._grid[r, c] = copy;
            }
        return clone;
    }

    // Computes a hash of the current board position for 
    // threefold repetition detection. Includes piece types,
    // colors, positions, en passant target, and castling rights.   
    public long ComputePositionHash(PieceColor currentTurn)
    {
        long hash = currentTurn == PieceColor.White ? 1L : 0L;

        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
            {
                var piece = _grid[r, c];
                if (piece == null) continue;

                // Encode: position (6 bits) + type (3 bits) + color (1 bit) + hasMoved (1 bit)
                int val = (r * 8 + c) * 24 + (int)piece.Type * 4
                          + (piece.Color == PieceColor.White ? 2 : 0)
                          + (piece is IFirstMoveTrackable t && t.HasMoved ? 1 : 0);

                // Use a prime-based rolling hash
                hash = hash * 31 + val;
            }

        // Include en passant target
        if (EnPassantTarget.HasValue)
            hash = hash * 31 + (EnPassantTarget.Value.Row * 8 + EnPassantTarget.Value.Col + 100);

        return hash;
    }
}