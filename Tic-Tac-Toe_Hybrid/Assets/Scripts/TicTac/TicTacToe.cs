using System.Collections.Generic;

public enum GameResult
{
    None,
    Win,
    Draw
}

public class TicTacToeGame
{
    private int[] board = new int[9];
    private int moveCount;

    // 1 = Player X, 2 = AI O
    public int CurrentPlayer { get; private set; } = 1;

    public void Reset()
    {
        board = new int[9];
        moveCount = 0;
        CurrentPlayer = 1;
    }

    public bool MakeMove(int index)
    {
        if (board[index] != 0)
            return false;

        board[index] = CurrentPlayer;
        moveCount++;
        return true;
    }

    public int MakeAIMove()
    {
        // Try to win
        int winMove = FindWinningMove(2);
        if (winMove != -1)
        {
            board[winMove] = CurrentPlayer;
            moveCount++;
            return winMove;
        }

        // Block player from winning
        int blockMove = FindWinningMove(1);
        if (blockMove != -1)
        {
            board[blockMove] = CurrentPlayer;
            moveCount++;
            return blockMove;
        }

        // Try to place near player's X moves
        int nearbyMove = FindNearbyMove();
        if (nearbyMove != -1)
        {
            board[nearbyMove] = CurrentPlayer;
            moveCount++;
            return nearbyMove;
        }

        // Take any available space
        for (int i = 0; i < 9; i++)
        {
            if (board[i] == 0)
            {
                board[i] = CurrentPlayer;
                moveCount++;
                return i;
            }
        }
        return -1;
    }

    private int FindWinningMove(int player)
    {
        int[,] lines =
        {
            {0,1,2},{3,4,5},{6,7,8},
            {0,3,6},{1,4,7},{2,5,8},
            {0,4,8},{2,4,6}
        };

        for (int i = 0; i < 8; i++)
        {
            int a = lines[i,0];
            int b = lines[i,1];
            int c = lines[i,2];

            int count = 0;
            int emptyIndex = -1;

            if (board[a] == player) count++;
            else if (board[a] == 0) emptyIndex = a;

            if (board[b] == player) count++;
            else if (board[b] == 0) emptyIndex = b;

            if (board[c] == player) count++;
            else if (board[c] == 0) emptyIndex = c;

            if (count == 2 && emptyIndex != -1)
                return emptyIndex;
        }
        return -1;
    }

    private int FindNearbyMove()
    {
        // Adjacent positions for each board index
        int[][] adjacency = new int[][]
        {
            new int[] {1, 3, 4},           // 0: adjacent to 1, 3, 4
            new int[] {0, 2, 3, 4, 5},     // 1: adjacent to 0, 2, 3, 4, 5
            new int[] {1, 4, 5},           // 2: adjacent to 1, 4, 5
            new int[] {0, 1, 4, 6, 7},     // 3: adjacent to 0, 1, 4, 6, 7
            new int[] {0, 1, 2, 3, 5, 6, 7, 8}, // 4: adjacent to all
            new int[] {1, 2, 4, 7, 8},     // 5: adjacent to 1, 2, 4, 7, 8
            new int[] {3, 4, 7},           // 6: adjacent to 3, 4, 7
            new int[] {3, 4, 5, 6, 8},     // 7: adjacent to 3, 4, 5, 6, 8
            new int[] {4, 5, 7}            // 8: adjacent to 4, 5, 7
        };

        // Simple version without List<int> - returns first adjacent empty space found
        for (int i = 0; i < 9; i++)
        {
            if (board[i] == 1)
            {
                foreach (int adj in adjacency[i])
                {
                    if (board[adj] == 0)
                        return adj;
                }
            }
        }
        return -1;
        

        // Simple version without List<int>:
        // for (int i = 0; i < 9; i++)
        // {
        //     if (board[i] == 1)
        //     {
        //         foreach (int adj in adjacency[i])
        //         {
        //             if (board[adj] == 0)
        //                 return adj;
        //         }
        //     }
        // }
        // return -1;
    }

    public void SwitchPlayer()
    {
        CurrentPlayer = CurrentPlayer == 1 ? 2 : 1;
    }

    public GameResult Evaluate()
    {
        int[,] lines =
        {
            {0,1,2},{3,4,5},{6,7,8},
            {0,3,6},{1,4,7},{2,5,8},
            {0,4,8},{2,4,6}
        };

        for (int i = 0; i < 8; i++)
        {
            int a = lines[i,0];
            int b = lines[i,1];
            int c = lines[i,2];

            if (board[a] != 0 &&
                board[a] == board[b] &&
                board[b] == board[c])
                return GameResult.Win;
        }

        return moveCount == 9 ? GameResult.Draw : GameResult.None;
    }
}
