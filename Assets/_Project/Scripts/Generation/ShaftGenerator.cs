using System.Collections.Generic;
using UnityEngine;
using KaziCevheri.Grid;

namespace KaziCevheri.Generation
{
    public static class ShaftGenerator
    {
        public static Cell[,] GenerateShaft(int shaftIndex, ShaftConfig config, int rows = 50)
        {
            Debug.Log($"[ShaftGenerator] Generating shaft for index: {shaftIndex}. Columns: {config.columns}");
            // 1. Check if a custom visually-painted level exists in Resources/Levels/level_[index].txt
#if UNITY_EDITOR
            string filePath = System.IO.Path.Combine(Application.dataPath, "_Project", "Resources", "Levels", $"level_{shaftIndex}.txt");
            Debug.Log($"[ShaftGenerator] Editor Mode: Checking file path: {filePath}. Exists: {System.IO.File.Exists(filePath)}");
            if (System.IO.File.Exists(filePath))
            {
                string text = System.IO.File.ReadAllText(filePath);
                Cell[,] loadedGrid = LoadGridFromText(text);
                if (loadedGrid != null)
                {
                    Debug.Log($"[ShaftGenerator] Successfully loaded custom level {shaftIndex} from editor file path. Grid size: {loadedGrid.GetLength(0)}x{loadedGrid.GetLength(1)}");
                    return loadedGrid;
                }
                else
                {
                    Debug.LogWarning($"[ShaftGenerator] Failed to parse custom level {shaftIndex} from text file.");
                }
            }
#else
            TextAsset customLevelText = Resources.Load<TextAsset>($"Levels/level_{shaftIndex}");
            Debug.Log($"[ShaftGenerator] Build Mode: Checking resource Levels/level_{shaftIndex}. Exists: {customLevelText != null}");
            if (customLevelText != null)
            {
                Cell[,] loadedGrid = LoadGridFromText(customLevelText.text);
                if (loadedGrid != null)
                {
                    return loadedGrid;
                }
            }
#endif

            // If levels 1-50 and grid is vertical/small, return hand-crafted puzzles
            if (shaftIndex >= 1 && shaftIndex <= 50 && config.columns <= 10)
            {
                Debug.Log($"[ShaftGenerator] Falling back to CustomLevelDatabase for index {shaftIndex}");
                Cell[,] handmade = CustomLevelDatabase.GetLevel(shaftIndex, config.columns);
                if (handmade != null)
                {
                    return handmade;
                }
            }

            // Procedural: Room-based Generation
            int seed = shaftIndex * 7919;
            Random.InitState(seed);

            int cols = Mathf.Max(config.columns, 40);
            int proceduralRows = Mathf.Max(rows, 40);
            Cell[,] grid = new Cell[proceduralRows, cols];

            // 1. Initialize grid with Walls/Dirt
            for (int r = 0; r < proceduralRows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    grid[r, c] = new Cell
                    {
                        type = CellType.Dirt,
                        gemValue = 0,
                        isFalling = false,
                        gridPos = new Vector2Int(c, r)
                    };
                }
            }

            // Setup boundary frames (Left, Right, Top, Bottom)
            for (int r = 0; r < proceduralRows; r++)
            {
                grid[r, 0].type = CellType.Wall;
                grid[r, cols - 1].type = CellType.Wall;
            }
            for (int c = 0; c < cols; c++)
            {
                grid[0, c].type = CellType.Wall;
                grid[proceduralRows - 1, c].type = CellType.Wall;
            }
 
            // Setup Start & Exit centered within the walls
            int startC = cols / 2;
            grid[1, startC] = new Cell { type = CellType.PlayerStart, gridPos = new Vector2Int(startC, 1) };
            grid[1, startC - 1].type = CellType.Empty;
            grid[1, startC + 1].type = CellType.Empty;
            
            grid[proceduralRows - 2, startC] = new Cell { type = CellType.Exit, gridPos = new Vector2Int(startC, proceduralRows - 2) };
            grid[proceduralRows - 2, startC - 1].type = CellType.Empty;
            grid[proceduralRows - 2, startC + 1].type = CellType.Empty;

            // Define progressive thematic setups for 1-50 and standard setups for 51-100
            bool hasBoulders = shaftIndex >= 2;
            bool hasTNT = (shaftIndex >= 4 && shaftIndex <= 50) || (shaftIndex >= 91);
            bool hasKeys = (shaftIndex >= 6 && shaftIndex <= 50) || (shaftIndex >= 91);
            bool hasIce = (shaftIndex >= 11 && shaftIndex <= 50) || (shaftIndex >= 91);
            bool hasMagnets = (shaftIndex >= 16 && shaftIndex <= 50) || (shaftIndex >= 91);
            bool hasLava = (shaftIndex >= 21 && shaftIndex <= 50) || (shaftIndex >= 91);
            bool hasPortals = (shaftIndex >= 26 && shaftIndex <= 30) || (shaftIndex >= 51 && shaftIndex <= 60) || shaftIndex >= 91;
            bool hasMovingBlocks = (shaftIndex >= 31 && shaftIndex <= 35) || (shaftIndex >= 61 && shaftIndex <= 70) || shaftIndex >= 91;
            bool hasPressurePlates = (shaftIndex >= 36 && shaftIndex <= 50) || (shaftIndex >= 91);
            bool hasFallingFloors = (shaftIndex >= 41 && shaftIndex <= 50) || (shaftIndex >= 91);
            bool hasTimedBlocks = (shaftIndex >= 46 && shaftIndex <= 50) || (shaftIndex >= 91);
            
            bool hasGas = (shaftIndex >= 71 && shaftIndex <= 80) || shaftIndex >= 91;
            bool hasDarkness = (shaftIndex >= 81 && shaftIndex <= 90) || shaftIndex >= 91;
            bool isMixed = shaftIndex >= 91 && shaftIndex <= 100;

            float difficultyScale = Mathf.InverseLerp(1, 100, shaftIndex);
            float boulderChance = hasBoulders ? (0.08f + difficultyScale * 0.15f) : 0f;
            float diamondChance = Mathf.Max(0.06f, 0.16f - difficultyScale * 0.06f);

            // 2. Generate distinct rooms/chambers with random connections
            int startRoomRow = 1;
            int roomHeight = 4;
            while (startRoomRow < proceduralRows - 2)
            {
                int endRoomRow = Mathf.Min(startRoomRow + roomHeight, proceduralRows - 2);
                
                // CARVE out path corridors & empty zones
                int connectorCol = Random.Range(1, cols - 1);
                for (int r = startRoomRow; r <= endRoomRow; r++)
                {
                    grid[r, connectorCol].type = CellType.Empty;
                }
 
                // Place mechanics & features inside the room
                for (int r = startRoomRow; r <= endRoomRow; r++)
                {
                    for (int c = 1; c < cols - 1; c++)
                    {
                        if (grid[r, c].type == CellType.Empty) continue;

                        float roll = Random.value;
                        if (roll < diamondChance)
                        {
                            if (hasIce && Random.value < 0.25f)
                            {
                                grid[r, c].type = CellType.Crystal;
                                grid[r, c].gemValue = 20;
                            }
                            else
                            {
                                grid[r, c].type = CellType.Diamond;
                                grid[r, c].gemValue = 10;
                            }
                        }
                        else if (hasBoulders && roll < diamondChance + boulderChance)
                        {
                            if (hasLava && Random.value < 0.2f)
                            {
                                grid[r, c].type = CellType.CoolingStone;
                            }
                            else
                            {
                                grid[r, c].type = CellType.Boulder;
                            }
                        }
                        else
                        {
                            grid[r, c].type = CellType.Dirt;
                        }

                        // Add Special Theme/Progressive Elements
                        float specRoll = Random.value;
                        if (specRoll < 0.07f)
                        {
                            if (hasPortals && Random.value < 0.25f) grid[r, c].type = CellType.Portal;
                            else if (hasMovingBlocks && Random.value < 0.25f) grid[r, c].type = CellType.MovingBlock;
                            else if (hasGas && Random.value < 0.25f) grid[r, c].type = CellType.Gas;
                            else if (hasTNT && Random.value < 0.2f) grid[r, c].type = CellType.TNT;
                            else if (hasKeys && Random.value < 0.15f)
                            {
                                grid[r, c].type = CellType.Key;
                                // Place a door next to it or in the room
                                int doorCol = Mathf.Clamp(c + Random.Range(-2, 3), 1, cols - 2);
                                grid[r, doorCol].type = CellType.Door;
                            }
                            else if (hasMagnets && Random.value < 0.2f) grid[r, c].type = CellType.Magnet;
                            else if (hasLava && Random.value < 0.15f) grid[r, c].type = CellType.Lava;
                            else if (hasPressurePlates && Random.value < 0.15f)
                            {
                                grid[r, c].type = CellType.PressurePlate;
                                // Spawn metal door elsewhere
                                int doorR = Mathf.Clamp(r + Random.Range(-2, 3), 1, proceduralRows - 2);
                                int doorC = Mathf.Clamp(c + Random.Range(-2, 3), 1, cols - 2);
                                grid[doorR, doorC].type = CellType.MetalDoor;
                            }
                            else if (hasFallingFloors && Random.value < 0.2f) grid[r, c].type = CellType.FallingFloor;
                            else if (hasTimedBlocks && Random.value < 0.2f) grid[r, c].type = CellType.TimedBlock;
                        }
                    }
                }
                startRoomRow = endRoomRow + 1;
            }

            // Level 100 Boss Crystal near bottom
            if (shaftIndex == 100)
            {
                grid[proceduralRows - 2, 3].type = CellType.AncientCrystal;
                grid[proceduralRows - 2, 3].gemValue = 100;
            }

            // Pair portals if any
            EnsurePortalPairs(grid, proceduralRows, cols);

            // 3. Path Validation using BFS.
            // If path from Spawn to Exit is blocked, carve a corridor.
            if (!HasValidPath(grid, proceduralRows, cols))
            {
                // Carve a vertical corridor to guarantee completion
                int centerC = cols / 2;
                for (int r = 2; r < proceduralRows - 2; r++)
                {
                    grid[r, centerC].type = CellType.Empty;
                }
            }

            // 4. Ensure minimum 3 Diamonds/Crystals exist
            int diamondCount = 0;
            for (int r = 0; r < proceduralRows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (grid[r, c].type == CellType.Diamond || grid[r, c].type == CellType.Crystal || grid[r, c].type == CellType.AncientCrystal)
                        diamondCount++;
                }
            }

            if (diamondCount < 3)
            {
                // Force spawn diamonds next to central corridor
                grid[3, 3].type = CellType.Diamond; grid[3, 3].gemValue = 10;
                grid[7, 3].type = CellType.Diamond; grid[7, 3].gemValue = 10;
                grid[12, 3].type = CellType.Diamond; grid[12, 3].gemValue = 10;
            }

            return grid;
        }

        private static bool HasValidPath(Cell[,] grid, int rows, int cols)
        {
            int centerC = cols / 2;
            Vector2Int start = new Vector2Int(centerC, 1);
            Vector2Int end = new Vector2Int(centerC, rows - 2);

            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

            queue.Enqueue(start);
            visited.Add(start);

            int[] dr = { -1, 1, 0, 0 };
            int[] dc = { 0, 0, -1, 1 };

            while (queue.Count > 0)
            {
                Vector2Int curr = queue.Dequeue();
                if (curr == end) return true;

                for (int i = 0; i < 4; i++)
                {
                    int nr = curr.y + dr[i];
                    int nc = curr.x + dc[i];
                    Vector2Int next = new Vector2Int(nc, nr);

                    if (nr >= 0 && nr < rows && nc >= 0 && nc < cols && !visited.Contains(next))
                    {
                        CellType t = grid[nr, nc].type;
                        // Player can pass: Empty, Dirt, Diamond, Key, Crystal, VaultKey, Portal, PressurePlate, FallingFloor, OneWayGate
                        // Blocked by: Wall, Boulder, Ice, MetalDoor, Door (unless key available, BFS plays safe), Lava
                        if (!t.IsWall() && !t.IsBoulder() && t != CellType.Ice && t != CellType.MetalDoor && t != CellType.Door && t != CellType.Lava)
                        {
                            visited.Add(next);
                            queue.Enqueue(next);
                        }
                    }
                }
            }

            return false;
        }

        private static void EnsurePortalPairs(Cell[,] grid, int rows, int cols)
        {
            List<Vector2Int> portalPositions = new List<Vector2Int>();
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (grid[r, c].type == CellType.Portal)
                    {
                        portalPositions.Add(new Vector2Int(c, r));
                    }
                }
            }

            int pairId = 0;
            for (int i = 0; i + 1 < portalPositions.Count; i += 2)
            {
                Vector2Int a = portalPositions[i];
                Vector2Int b = portalPositions[i + 1];

                Cell cellA = grid[a.y, a.x];
                cellA.portalId = pairId;
                grid[a.y, a.x] = cellA;

                Cell cellB = grid[b.y, b.x];
                cellB.portalId = pairId;
                grid[b.y, b.x] = cellB;

                pairId++;
            }

            if (portalPositions.Count % 2 != 0)
            {
                Vector2Int last = portalPositions[portalPositions.Count - 1];
                grid[last.y, last.x].type = CellType.Dirt;
            }
        }

        private static Cell[,] LoadGridFromText(string text)
        {
            string[] lines = text.Split(new[] { "\r\n", "\r", "\n" }, System.StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0) return null;

            int rows = lines.Length;
            int cols = lines[0].Length;

            Cell[,] grid = new Cell[rows, cols];

            for (int r = 0; r < rows; r++)
            {
                string line = lines[r];
                for (int c = 0; c < cols; c++)
                {
                    char ch = c < line.Length ? line[c] : '.';
                    
                    CellType type = CellType.Empty;
                    int gemVal = 0;
                    int metadata = 0;

                    switch (ch)
                    {
                        case 'P': type = CellType.PlayerStart; break;
                        case 'D': type = CellType.Dirt; break;
                        case '2': type = CellType.Dirt2; break;
                        case '3': type = CellType.Dirt3; break;
                        case '4': type = CellType.Dirt4; break;
                        case '5': type = CellType.Dirt5; break;
                        case '6': type = CellType.Dirt6; break;
                        case '7': type = CellType.Dirt7; break;
                        case '8': type = CellType.Dirt8; break;
                        case '9': type = CellType.Dirt9; break;
                        case '0': type = CellType.Dirt10; break;

                        case 'B': case 'b': type = CellType.Boulder; break;
                        case '!': type = CellType.Boulder2; break;
                        case '@': type = CellType.Boulder3; break;
                        case '%': type = CellType.Boulder4; break;
                        case '&': type = CellType.Boulder5; break;
                        case '(': type = CellType.Boulder6; break;
                        case ')': type = CellType.Boulder7; break;
                        case '_': type = CellType.Boulder8; break;
                        case '+': type = CellType.Boulder9; break;
                        case '=': type = CellType.Boulder10; break;

                        case '*': type = CellType.Diamond; gemVal = 10; break;
                        case 'a': type = CellType.Diamond2; gemVal = 10; break;
                        case 's': type = CellType.Diamond3; gemVal = 10; break;
                        case 'f': type = CellType.Diamond4; gemVal = 10; break;
                        case 'g': type = CellType.Diamond5; gemVal = 10; break;
                        case 'h': type = CellType.Diamond6; gemVal = 10; break;
                        case 'j': type = CellType.Diamond7; gemVal = 10; break;
                        case 'x': type = CellType.Diamond8; gemVal = 10; break;
                        case 'c': type = CellType.Diamond9; gemVal = 10; break;
                        case 'z': type = CellType.Diamond10; gemVal = 10; break;

                        case 'W': type = CellType.Wall; break;
                        case 'q': type = CellType.Wall2; break;
                        case 'w': type = CellType.Wall3; break;
                        case 'e': type = CellType.Wall4; break;
                        case 'r': type = CellType.Wall5; break;
                        case 't': type = CellType.Wall6; break;
                        case 'y': type = CellType.Wall7; break;
                        case 'u': type = CellType.Wall8; break;
                        case 'i': type = CellType.Wall9; break;
                        case 'o': type = CellType.Wall10; break;

                        case 'E': type = CellType.Exit; break;
                        case 'V': type = CellType.VaultKey; break;
                        case 'T': type = CellType.TNT; break;
                        case 'k': type = CellType.Key; break;
                        case 'd': type = CellType.Door; break;
                        case 'I': type = CellType.Ice; break;
                        case 'C': type = CellType.Crystal; gemVal = 20; break;
                        case 'M': type = CellType.Magnet; break;
                        case 'm': type = CellType.MetalDoor; break;
                        case 'L': type = CellType.Lava; break;
                        case 'S': type = CellType.CoolingStone; break;
                        case 'O': type = CellType.Portal; break;
                        case 'R': type = CellType.PressurePlate; break;
                        case 'F': type = CellType.FallingFloor; break;
                        case 'v': type = CellType.OneWayGate; break; // down
                        case '^': type = CellType.OneWayGate; break; // up
                        case '<': type = CellType.OneWayGate; break; // left
                        case '>': type = CellType.OneWayGate; break; // right
                        case '#': type = CellType.TimedBlock; break; 
                    }

                    if (ch == 'v') metadata = 0;
                    else if (ch == '^') metadata = 1;
                    else if (ch == '<') metadata = 2;
                    else if (ch == '>') metadata = 3;
                    else if (ch == '#') metadata = 6;

                    grid[r, c] = new Cell
                    {
                        type = type,
                        gemValue = gemVal,
                        isFalling = false,
                        gridPos = new Vector2Int(c, r),
                        metadata = metadata
                    };
                }
            }

            EnsurePortalPairs(grid, rows, cols);

            return grid;
        }
    }
}
