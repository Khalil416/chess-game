namespace ChessGame.Enums;

// Represents the two players / sides in chess.
public enum PieceColor
{
    White,
    Black
}

// Identifies the type (rank) of a chess piece.
public enum PieceType
{
    King,
    Queen,
    Rook,
    Bishop,
    Knight,
    Pawn
}

// Tracks the high-level state of the game.
public enum GameState
{
    Active,
    Check,
    Checkmate,
    Stalemate,
    DrawByRepetition,
    DrawBy50Moves
}