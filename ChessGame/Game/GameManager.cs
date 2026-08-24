using ChessGame.Enums;
using ChessGame.Interfaces;
using ChessGame.Models;
using ChessGame.Pieces;

namespace ChessGame.Game;

// Central controller that orchestrates the game: turn management,
// move validation, check/checkmate/stalemate detection, and 
// special-move execution (castling, en passant, promotion).

public class GameManager
{
    // Properties
    public Board Board { get; private set; }
    public PieceColor CurrentTurn { get; internal set; }
    public GameState State { get; internal set; }
    public List<Move> MoveHistory { get; } = new();
    public List<Piece> CapturedPieces { get; } = new();

    // Raised when a pawn reaches the last rank.
    public event Func<PieceType>? OnPromotionRequired;

    // Threefold repetition tracking
    private readonly List<long> _positionHashes = new();

    // 50-move rule tracking
    // Half-move clock: resets on pawn move or capture.
    public int HalfMoveClock { get; private set; }

    public GameManager()
    {
        Board = new Board();
        NewGame();
    }

    // Internal constructor used by ChessBot for fast simulation.
    // Creates a GameManager from an existing board state without
    // replaying the entire move history.
    internal GameManager(Board board, PieceColor turn)
    {
        Board = board;
        CurrentTurn = turn;
        State = GameState.Active;
        UpdateGameState();
    }


    public void NewGame()
    {
        Board.Initialize();
        CurrentTurn = PieceColor.White;
        State = GameState.Active;
        MoveHistory.Clear();
        CapturedPieces.Clear();
        _positionHashes.Clear();
        HalfMoveClock = 0;

        // Record the starting position
        _positionHashes.Add(Board.ComputePositionHash(CurrentTurn));
    }

    // Returns only the legal moves for a piece (pseudo-legal moves 
    // filtered so the friendly king is never left in check).
    public List<Position> GetLegalMoves(Piece piece)
    {
        if (piece.Color != CurrentTurn) return new();

        List<Position> pseudoMoves = piece.GetPseudoLegalMoves(Board);
        var legalMoves = new List<Position>();

        foreach (Position target in pseudoMoves)
        {
            if (piece is King king && Math.Abs(target.Col - piece.Position.Col) == 2)
            {
                if (IsCastlingLegal(king, target))
                    legalMoves.Add(target);
                continue;
            }

            if (!WouldLeaveKingInCheck(piece, target))
                legalMoves.Add(target);
        }

        return legalMoves;
    }

    // Attempts to execute a move. Returns true if successful.
    public bool TryMove(Position from, Position to)
    {
        Piece? piece = Board.GetPiece(from);
        if (piece == null || piece.Color != CurrentTurn) return false;

        List<Position> legal = GetLegalMoves(piece);
        if (!legal.Contains(to)) return false;

        ExecuteMove(piece, to);
        return true;
    }

    // Move execution

    private void ExecuteMove(Piece piece, Position to)
    {
        Position from = piece.Position;
        Piece? captured = Board.GetPiece(to);
        bool isCapture = captured != null;
        bool isCastling = piece is King && Math.Abs(to.Col - from.Col) == 2;
        bool isEnPassant = piece is Pawn && to == Board.EnPassantTarget;
        bool isPromotion = false;
        PieceType? promotedTo = null;
        bool isPawnMove = piece is Pawn;

        // Handle en passant capture
        if (isEnPassant)
        {
            var capturedPos = new Position(from.Row, to.Col);
            captured = Board.GetPiece(capturedPos);
            Board.SetPiece(capturedPos, null);
            isCapture = true;
        }

        if (captured != null)
            CapturedPieces.Add(captured);

        // Move the piece
        Board.SetPiece(from, null);
        Board.SetPiece(to, piece);
        piece.Position = to;

        // Handle castling — also move the rook
        if (isCastling)
        {
            bool kingside = to.Col > from.Col;
            int rookFromCol = kingside ? 7 : 0;
            int rookToCol = kingside ? to.Col - 1 : to.Col + 1;

            var rookFrom = new Position(from.Row, rookFromCol);
            var rookTo = new Position(from.Row, rookToCol);

            Piece? rook = Board.GetPiece(rookFrom);
            Board.SetPiece(rookFrom, null);
            Board.SetPiece(rookTo, rook!);
            rook!.Position = rookTo;

            if (rook is IFirstMoveTrackable fmt)
                fmt.HasMoved = true;
        }

        // Update en passant target
        if (piece is Pawn pawn && Math.Abs(to.Row - from.Row) == 2)
        {
            Board.EnPassantTarget = new Position(
                (from.Row + to.Row) / 2, from.Col);
        }
        else
        {
            Board.EnPassantTarget = null;
        }

        // Track first move
        if (piece is IFirstMoveTrackable trackable)
            trackable.HasMoved = true;

        // Handle pawn promotion
        if (piece is Pawn && (to.Row == 0 || to.Row == 7))
        {
            isPromotion = true;
            PieceType chosen = OnPromotionRequired?.Invoke()
                ?? PieceType.Queen;
            promotedTo = chosen;

            Piece promoted = CreatePromotedPiece(chosen, piece.Color, to);
            Board.SetPiece(to, promoted);
        }

        // Record the move
        MoveHistory.Add(new Move
        {
            PieceType = piece.Type,
            PieceColor = piece.Color,
            From = from,
            To = to,
            IsCapture = isCapture,
            IsCastling = isCastling,
            IsEnPassant = isEnPassant,
            IsPromotion = isPromotion,
            PromotedTo = promotedTo
        });

        // Update 50-move clock
        if (isPawnMove || isCapture)
            HalfMoveClock = 0;
        else
            HalfMoveClock++;

        // Switch turn and update game state
        CurrentTurn = CurrentTurn == PieceColor.White
            ? PieceColor.Black
            : PieceColor.White;

        // Record position hash for repetition detection
        _positionHashes.Add(Board.ComputePositionHash(CurrentTurn));

        UpdateGameState();
    }

    // Game state detection

    private void UpdateGameState()
    {
        bool inCheck = IsKingInCheck(CurrentTurn);
        bool hasLegalMoves = HasAnyLegalMove(CurrentTurn);

        if (inCheck && !hasLegalMoves)
            State = GameState.Checkmate;
        else if (!inCheck && !hasLegalMoves)
            State = GameState.Stalemate;
        else if (IsThreefoldRepetition())
            State = GameState.DrawByRepetition;
        else if (HalfMoveClock >= 100) // 50 full moves = 100 half moves
            State = GameState.DrawBy50Moves;
        else if (inCheck)
            State = GameState.Check;
        else
            State = GameState.Active;
    }

    // Checks if the current position has occurred 3 times.
    // Uses board position hashes for efficient comparison.
    private bool IsThreefoldRepetition()
    {
        if (_positionHashes.Count < 5) return false; // Need at least 5 positions

        long currentHash = _positionHashes[^1];
        int count = 0;
        foreach (long hash in _positionHashes)
        {
            if (hash == currentHash)
            {
                count++;
                if (count >= 3) return true;
            }
        }
        return false;
    }

    public bool IsKingInCheck(PieceColor color)
    {
        King king = Board.FindKing(color);
        PieceColor enemy = color == PieceColor.White
            ? PieceColor.Black : PieceColor.White;
        return Board.IsSquareAttacked(king.Position, enemy);
    }

    private bool HasAnyLegalMove(PieceColor color)
    {
        foreach (Piece piece in Board.GetAllPieces(color))
        {
            if (GetLegalMoves(piece).Count > 0)
                return true;
        }
        return false;
    }

    // Simulation helpers

    private bool WouldLeaveKingInCheck(Piece piece, Position to)
    {
        Board clone = Board.Clone();

        if (piece is Pawn && to == Board.EnPassantTarget)
        {
            var epCapture = new Position(piece.Position.Row, to.Col);
            clone.SetPiece(epCapture, null);
        }

        Piece? movingPiece = clone.GetPiece(piece.Position);
        clone.SetPiece(piece.Position, null);
        clone.SetPiece(to, movingPiece);

        Position kingPos;
        if (piece.Type == PieceType.King)
            kingPos = to;
        else
            kingPos = clone.FindKing(piece.Color).Position;

        PieceColor enemy = piece.Color == PieceColor.White
            ? PieceColor.Black : PieceColor.White;
        return clone.IsSquareAttacked(kingPos, enemy);
    }

    private bool IsCastlingLegal(King king, Position to)
    {
        PieceColor enemy = king.Color == PieceColor.White
            ? PieceColor.Black : PieceColor.White;

        if (Board.IsSquareAttacked(king.Position, enemy))
            return false;

        int dir = to.Col > king.Position.Col ? 1 : -1;
        var intermediate = new Position(king.Position.Row, king.Position.Col + dir);
        if (Board.IsSquareAttacked(intermediate, enemy))
            return false;

        if (Board.IsSquareAttacked(to, enemy))
            return false;

        return true;
    }

    // Promotion helper

    private Piece CreatePromotedPiece(PieceType type, PieceColor color, Position pos)
    {
        return type switch
        {
            PieceType.Queen => new Queen(color, pos),
            PieceType.Rook => new Rook(color, pos),
            PieceType.Bishop => new Bishop(color, pos),
            PieceType.Knight => new Knight(color, pos),
            _ => new Queen(color, pos)
        };
    }
}