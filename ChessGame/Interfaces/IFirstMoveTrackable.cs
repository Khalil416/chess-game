namespace ChessGame.Interfaces;

// Implemented by pieces whose first move matters for special rules:
// King  — castling is only legal if the king hasn't moved.
// Rook  — castling is only legal if the rook hasn't moved.
// Pawn  — can advance two squares only on its first move.
public interface IFirstMoveTrackable
{
    bool HasMoved { get; set; }
}
