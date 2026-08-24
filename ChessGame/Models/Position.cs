namespace ChessGame.Models;

//Immutable value type representing a square on the 8×8 board.
// Row 0 = rank 8 (top), Row 7 = rank 1 (bottom).
// Col 0 = file 'a' (left), Col 7 = file 'h' (right).
public struct Position : IEquatable<Position>
{
    public int Row { get; }
    public int Col { get; }

    public Position(int row, int col)
    {
        Row = row;
        Col = col;
    }

    //Returns true if the position is inside the 8×8 board.
    public bool IsValid() => Row >= 0 && Row < 8 && Col >= 0 && Col < 8;

    //Chess notation, example: "e4".
    public override string ToString() => $"{(char)('a' + Col)}{8 - Row}";

    public bool Equals(Position other) => Row == other.Row && Col == other.Col;
    public override bool Equals(object? obj) => obj is Position p && Equals(p);
    public override int GetHashCode() => HashCode.Combine(Row, Col);
    public static bool operator ==(Position a, Position b) => a.Equals(b);
    public static bool operator !=(Position a, Position b) => !a.Equals(b);
}
