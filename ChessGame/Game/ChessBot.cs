using ChessGame.Enums;
using ChessGame.Interfaces;
using ChessGame.Models;
using ChessGame.Pieces;

namespace ChessGame.Game;

// Chess AI using Minimax with alpha-beta pruning.

// SPEED OPTIMIZATIONS (v2):
//   • Board cloning instead of full game replay — O(64) vs O(n*m)
//   • MVV-LVA move ordering — prunes more branches faster
//   • Opening book — instant first moves, adds variety
//   • Quiescence search — captures-only extension avoids horizon effect

// Difficulty is controlled by search depth:
//   Easy   = depth 2 (fast, weak)
//   Medium = depth 3 (balanced)
//   Hard   = depth 4 (slower, strong)
public class ChessBot
{
    private readonly int _depth;
    private readonly PieceColor _color;
    private readonly Random _rng = new();

    public PieceColor Color => _color;

    public ChessBot(PieceColor color, int difficulty)
    {
        _color = color;
        _depth = difficulty switch
        {
            1 => 2,
            2 => 3,
            3 => 4,
            _ => 3
        };
    }

 
    //  OPENING BOOK — varied first moves
    
    // Common chess openings stored as move sequences.
    // The bot randomly picks one, giving variety each game.
    private static readonly string[][] WhiteOpenings =
    {
        new[] { "e2e4" },                    // King's Pawn
        new[] { "d2d4" },                    // Queen's Pawn
        new[] { "c2c4" },                    // English
        new[] { "g1f3" },                    // Reti
        new[] { "b2b3" },                    // Larsen
        new[] { "e2e4", "g1f3" },            // Italian prep
        new[] { "d2d4", "c2c4" },            // Queen's Gambit prep
        new[] { "e2e4", "f1c4" },            // Bishop's Opening
    };

    private static readonly Dictionary<string, string[][]> BlackResponses = new()
    {
        ["e2e4"] = new[]
        {
            new[] { "e7e5" },                // Open Game
            new[] { "c7c5" },                // Sicilian
            new[] { "e7e6" },                // French
            new[] { "c7c6" },                // Caro-Kann
            new[] { "d7d5" },                // Scandinavian
            new[] { "g7g6" },                // Modern
        },
        ["d2d4"] = new[]
        {
            new[] { "d7d5" },                // Closed Game
            new[] { "g8f6" },                // Indian
            new[] { "e7e6" },                // Queen's Gambit Declined prep
            new[] { "f7f5" },                // Dutch
        },
        ["c2c4"] = new[]
        {
            new[] { "e7e5" },                // Reversed Sicilian
            new[] { "c7c5" },                // Symmetrical
            new[] { "g8f6" },                // Indian setup
        },
        ["g1f3"] = new[]
        {
            new[] { "d7d5" },
            new[] { "g8f6" },
            new[] { "c7c5" },
        },
    };

    private int _bookMoveIndex;
    private string[]? _chosenOpening;

    // Tries to return a book move. Returns null if past the opening.
    private (Position from, Position to)? TryBookMove(GameManager game)
    {
        int moveNumber = game.MoveHistory.Count;

        if (_color == PieceColor.White)
        {
            // White's moves are at index 0, 2, 4, ...
            int whiteMove = moveNumber / 2;

            if (whiteMove == 0 && _chosenOpening == null)
            {
                // Pick a random opening
                _chosenOpening = WhiteOpenings[_rng.Next(WhiteOpenings.Length)];
                _bookMoveIndex = 0;
            }

            if (_chosenOpening != null && _bookMoveIndex < _chosenOpening.Length)
            {
                var move = ParseMove(_chosenOpening[_bookMoveIndex]);
                if (move.HasValue && IsMoveLegal(game, move.Value.from, move.Value.to))
                {
                    _bookMoveIndex++;
                    return move;
                }
            }
        }
        else // Black
        {
            if (moveNumber == 1 && _chosenOpening == null)
            {
                // Find white's first move and pick a response
                string whiteFirst = game.MoveHistory[0].From.ToString()
                                  + game.MoveHistory[0].To.ToString();

                if (BlackResponses.TryGetValue(whiteFirst, out var responses))
                {
                    var chosen = responses[_rng.Next(responses.Length)];
                    _chosenOpening = chosen;
                    _bookMoveIndex = 0;
                }
            }

            if (_chosenOpening != null && _bookMoveIndex < _chosenOpening.Length)
            {
                var move = ParseMove(_chosenOpening[_bookMoveIndex]);
                if (move.HasValue && IsMoveLegal(game, move.Value.from, move.Value.to))
                {
                    _bookMoveIndex++;
                    return move;
                }
            }
        }

        _chosenOpening = null; // Exit book
        return null;
    }

    private static (Position from, Position to)? ParseMove(string s)
    {
        if (s.Length != 4) return null;
        int fc = s[0] - 'a', fr = 8 - (s[1] - '0');
        int tc = s[2] - 'a', tr = 8 - (s[3] - '0');
        var from = new Position(fr, fc);
        var to = new Position(tr, tc);
        if (!from.IsValid() || !to.IsValid()) return null;
        return (from, to);
    }

    private static bool IsMoveLegal(GameManager game, Position from, Position to)
    {
        var piece = game.Board.GetPiece(from);
        if (piece == null || piece.Color != game.CurrentTurn) return false;
        return game.GetLegalMoves(piece).Contains(to);
    }

  
    //  BEST MOVE SELECTION


    // Picks the best move for the bot's color.
    // Returns null if no legal moves exist.
    public (Position from, Position to)? GetBestMove(GameManager game)
    {
        // Try opening book first (instant, varied)
        var bookMove = TryBookMove(game);
        if (bookMove.HasValue) return bookMove;

        var allMoves = GetAllLegalMoves(game, _color);
        if (allMoves.Count == 0) return null;

        // Order moves for better pruning: captures first, sorted by MVV-LVA
        OrderMoves(allMoves, game.Board);

        // Add randomness: shuffle moves with equal scores in early game
        if (game.MoveHistory.Count < 10)
            ShuffleEqualBlocks(allMoves, game.Board);

        int bestScore = int.MinValue;
        (Position from, Position to)? bestMove = null;

        foreach (var (from, to) in allMoves)
        {
            var simBoard = SimulateMoveOnBoard(game.Board, from, to, _color);
            if (simBoard == null) continue;

            var simGame = new GameManager(simBoard, Opposite(_color));
            int score = -Minimax(simGame, _depth - 1, -10000000, 10000000,
            Opposite(_color));

            if (score > bestScore)
            {
                bestScore = score;
                bestMove = (from, to);
            }
        }

        return bestMove;
    }

    // Evaluates the current position from the bot's perspective.
    // Positive = good for bot. Used for draw offer decisions.
    public int EvaluatePosition(GameManager game)
    {
        return Evaluate(game.Board, _color);
    }


    //  MINIMAX WITH ALPHA-BETA PRUNING

    private int Minimax(GameManager game, int depth, int alpha, int beta,
        PieceColor color)
    {
        if (game.State == GameState.Checkmate)
            return -100000 - depth;

        if (game.State == GameState.Stalemate
            || game.State == GameState.DrawByRepetition
            || game.State == GameState.DrawBy50Moves)
            return 0;

        if (depth == 0)
            return Quiesce(game, alpha, beta, color, 4);

        var moves = GetAllLegalMoves(game, color);
        if (moves.Count == 0)
            return Evaluate(game.Board, color);

        OrderMoves(moves, game.Board);

        int bestScore = int.MinValue;

        foreach (var (from, to) in moves)
        {
            var simBoard = SimulateMoveOnBoard(game.Board, from, to, color);
            if (simBoard == null) continue;

            var simGame = new GameManager(simBoard, Opposite(color));
            int score = -Minimax(simGame, depth - 1, -beta, -alpha,
                Opposite(color));

            bestScore = Math.Max(bestScore, score);
            alpha = Math.Max(alpha, score);

            if (alpha >= beta)
                break;
        }

        return bestScore;
    }

    //  QUIESCENCE SEARCH — avoids horizon effect

    // At depth 0, instead of just evaluating, this searches all
    // capture moves to avoid stopping mid-exchange. For example,
    // without this, the bot might think trading queens is +900
    // because it only sees "I take queen" but not "they take back".
    private int Quiesce(GameManager game, int alpha, int beta,
        PieceColor color, int maxDepth)
    {
        int stand = Evaluate(game.Board, color);
        if (stand >= beta) return beta;
        if (stand > alpha) alpha = stand;
        if (maxDepth <= 0) return alpha;

        // Only look at captures
        var captures = GetAllLegalMoves(game, color)
            .Where(m => game.Board.GetPiece(m.to) != null)
            .ToList();

        OrderMoves(captures, game.Board);

        foreach (var (from, to) in captures)
        {
            var simBoard = SimulateMoveOnBoard(game.Board, from, to, color);
            if (simBoard == null) continue;

            var simGame = new GameManager(simBoard, Opposite(color));
            int score = -Quiesce(simGame, -beta, -alpha, Opposite(color), maxDepth - 1);

            if (score >= beta) return beta;
            if (score > alpha) alpha = score;
        }

        return alpha;
    }

    //  FAST BOARD SIMULATION — the key speed improvement

    // Creates a deep clone of the board and applies one move.
    // Returns null if the move leaves the king in check.
    //
    // This replaces the old SimulateMove() that replayed the
    // entire game history for each node. Now it's O(64) constant
    // time instead of O(n * moveCount).
    private static Board? SimulateMoveOnBoard(Board board, Position from, Position to,
        PieceColor movingColor)
    {
        var clone = board.DeepClone();
        var piece = clone.GetPiece(from);
        if (piece == null) return null;

        // En passant capture
        if (piece is Pawn && to == board.EnPassantTarget)
        {
            var epCapture = new Position(from.Row, to.Col);
            clone.SetPiece(epCapture, null);
        }

        // Castling — move the rook too
        if (piece is King && Math.Abs(to.Col - from.Col) == 2)
        {
            bool kingside = to.Col > from.Col;
            int rookFromCol = kingside ? 7 : 0;
            int rookToCol = kingside ? to.Col - 1 : to.Col + 1;
            var rookFrom = new Position(from.Row, rookFromCol);
            var rookTo = new Position(from.Row, rookToCol);
            var rook = clone.GetPiece(rookFrom);
            if (rook != null)
            {
                clone.SetPiece(rookFrom, null);
                clone.SetPiece(rookTo, rook);
                rook.Position = rookTo;
                if (rook is IFirstMoveTrackable rf) rf.HasMoved = true;
            }
        }

        // Move the piece
        clone.SetPiece(from, null);
        clone.SetPiece(to, piece);
        piece.Position = to;

        // Track first move
        if (piece is IFirstMoveTrackable t) t.HasMoved = true;

        // En passant target
        if (piece is Pawn && Math.Abs(to.Row - from.Row) == 2)
            clone.EnPassantTarget = new Position((from.Row + to.Row) / 2, from.Col);
        else
            clone.EnPassantTarget = null;

        // Auto-promote to queen
        if (piece is Pawn && (to.Row == 0 || to.Row == 7))
            clone.SetPiece(to, new Queen(piece.Color, to));

        // Verify king safety
        PieceColor enemy = Opposite(movingColor);
        try
        {
            var king = clone.FindKing(movingColor);
            if (clone.IsSquareAttacked(king.Position, enemy))
                return null; // Illegal — leaves king in check
        }
        catch { return null; }

        return clone;
    }

    
    //  MOVE ORDERING — better ordering = more pruning = faster


    // Orders moves for better alpha-beta pruning:
    // 1. Captures sorted by MVV-LVA (Most Valuable Victim - Least Valuable Attacker)
    // 2. Non-captures
    // This ensures we try the most promising moves first.
    private static void OrderMoves(List<(Position from, Position to)> moves, Board board)
    {
        moves.Sort((a, b) =>
        {
            int aScore = MoveOrderScore(a.from, a.to, board);
            int bScore = MoveOrderScore(b.from, b.to, board);
            return bScore.CompareTo(aScore);
        });
    }

    private static int MoveOrderScore(Position from, Position to, Board board)
    {
        var victim = board.GetPiece(to);
        var attacker = board.GetPiece(from);
        if (victim == null) return 0;

        // MVV-LVA: prioritize capturing expensive pieces with cheap ones
        return PieceValue(victim.Type) * 10 - PieceValue(attacker?.Type ?? PieceType.Pawn);
    }

    // Shuffles blocks of moves that have the same ordering score.
    // This gives variety in the opening without hurting search quality.
    private void ShuffleEqualBlocks(List<(Position from, Position to)> moves, Board board)
    {
        int i = 0;
        while (i < moves.Count)
        {
            int score = MoveOrderScore(moves[i].from, moves[i].to, board);
            int j = i + 1;
            while (j < moves.Count && MoveOrderScore(moves[j].from, moves[j].to, board) == score)
                j++;

            // Shuffle the block [i, j)
            for (int k = j - 1; k > i; k--)
            {
                int swap = _rng.Next(i, k + 1);
                (moves[k], moves[swap]) = (moves[swap], moves[k]);
            }
            i = j;
        }
    }

    //  POSITION EVALUATION

    private static int Evaluate(Board board, PieceColor color)
    {
        int score = 0;
        PieceColor enemy = Opposite(color);

        foreach (var piece in board.GetAllPieces(color))
            score += PieceValue(piece.Type) + GetPositionBonus(piece);

        foreach (var piece in board.GetAllPieces(enemy))
            score -= PieceValue(piece.Type) + GetPositionBonus(piece);

        return score;
    }

    private static int PieceValue(PieceType type) => type switch
    {
        PieceType.Pawn => 100,
        PieceType.Knight => 320,
        PieceType.Bishop => 330,
        PieceType.Rook => 500,
        PieceType.Queen => 900,
        PieceType.King => 20000,
        _ => 0
    };

    private static int GetPositionBonus(Piece piece)
    {
        int r = piece.Position.Row;
        int c = piece.Position.Col;
        int row = piece.Color == PieceColor.White ? r : 7 - r;

        return piece.Type switch
        {
            PieceType.Pawn => PawnTable[row, c],
            PieceType.Knight => KnightTable[row, c],
            PieceType.Bishop => BishopTable[row, c],
            PieceType.Rook => RookTable[row, c],
            PieceType.Queen => QueenTable[row, c],
            PieceType.King => KingTable[row, c],
            _ => 0
        };
    }

    // Piece-Square Tables (from white's perspective, row 0 = rank 8)

    private static readonly int[,] PawnTable = {
        {  0,  0,  0,  0,  0,  0,  0,  0 },
        { 50, 50, 50, 50, 50, 50, 50, 50 },
        { 10, 10, 20, 30, 30, 20, 10, 10 },
        {  5,  5, 10, 25, 25, 10,  5,  5 },
        {  0,  0,  0, 20, 20,  0,  0,  0 },
        {  5, -5,-10,  0,  0,-10, -5,  5 },
        {  5, 10, 10,-20,-20, 10, 10,  5 },
        {  0,  0,  0,  0,  0,  0,  0,  0 }
    };

    private static readonly int[,] KnightTable = {
        {-50,-40,-30,-30,-30,-30,-40,-50 },
        {-40,-20,  0,  0,  0,  0,-20,-40 },
        {-30,  0, 10, 15, 15, 10,  0,-30 },
        {-30,  5, 15, 20, 20, 15,  5,-30 },
        {-30,  0, 15, 20, 20, 15,  0,-30 },
        {-30,  5, 10, 15, 15, 10,  5,-30 },
        {-40,-20,  0,  5,  5,  0,-20,-40 },
        {-50,-40,-30,-30,-30,-30,-40,-50 }
    };

    private static readonly int[,] BishopTable = {
        {-20,-10,-10,-10,-10,-10,-10,-20 },
        {-10,  0,  0,  0,  0,  0,  0,-10 },
        {-10,  0, 10, 10, 10, 10,  0,-10 },
        {-10,  5,  5, 10, 10,  5,  5,-10 },
        {-10,  0, 10, 10, 10, 10,  0,-10 },
        {-10, 10, 10, 10, 10, 10, 10,-10 },
        {-10,  5,  0,  0,  0,  0,  5,-10 },
        {-20,-10,-10,-10,-10,-10,-10,-20 }
    };

    private static readonly int[,] RookTable = {
        {  0,  0,  0,  0,  0,  0,  0,  0 },
        {  5, 10, 10, 10, 10, 10, 10,  5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        {  0,  0,  0,  5,  5,  0,  0,  0 }
    };

    private static readonly int[,] QueenTable = {
        {-20,-10,-10, -5, -5,-10,-10,-20 },
        {-10,  0,  0,  0,  0,  0,  0,-10 },
        {-10,  0,  5,  5,  5,  5,  0,-10 },
        { -5,  0,  5,  5,  5,  5,  0, -5 },
        {  0,  0,  5,  5,  5,  5,  0, -5 },
        {-10,  5,  5,  5,  5,  5,  0,-10 },
        {-10,  0,  5,  0,  0,  0,  0,-10 },
        {-20,-10,-10, -5, -5,-10,-10,-20 }
    };

    private static readonly int[,] KingTable = {
        {-30,-40,-40,-50,-50,-40,-40,-30 },
        {-30,-40,-40,-50,-50,-40,-40,-30 },
        {-30,-40,-40,-50,-50,-40,-40,-30 },
        {-30,-40,-40,-50,-50,-40,-40,-30 },
        {-20,-30,-30,-40,-40,-30,-30,-20 },
        {-10,-20,-20,-20,-20,-20,-20,-10 },
        { 20, 20,  0,  0,  0,  0, 20, 20 },
        { 20, 30, 10,  0,  0, 10, 30, 20 }
    };

    //  UTILITY

    private static List<(Position from, Position to)> GetAllLegalMoves(
        GameManager game, PieceColor color)
    {
        var result = new List<(Position, Position)>();
        foreach (var piece in game.Board.GetAllPieces(color))
        {
            var moves = game.GetLegalMoves(piece);
            foreach (var to in moves)
                result.Add((piece.Position, to));
        }
        return result;
    }

    private static PieceColor Opposite(PieceColor c) =>
        c == PieceColor.White ? PieceColor.Black : PieceColor.White;
}