using UnityEditor;
using UnityEngine;
using System.IO;
using KaziCevheri.Grid;
using KaziCevheri.Generation;
using KaziCevheri.Core;

namespace KaziCevheri.EditorTools
{
    public class LevelEditorWindow : EditorWindow
    {
        private const int GridSize = 40;
        private char[,] grid = new char[GridSize, GridSize];
        private char selectedBrush = 'D'; // Default to Dirt
        private int levelIndex = 1;
        private Vector2 scrollPos;
        private Vector2 sidebarScrollPos;
        private int selectedCategoryTab = 0;
        private int brushSize = 1;
        private System.Collections.Generic.Dictionary<Color, Texture2D> roundTextures = new System.Collections.Generic.Dictionary<Color, Texture2D>();

        private Texture2D GetRoundTexture(Color baseColor)
        {
            if (roundTextures == null) roundTextures = new System.Collections.Generic.Dictionary<Color, Texture2D>();
            if (!roundTextures.TryGetValue(baseColor, out Texture2D tex) || tex == null)
            {
                tex = new Texture2D(32, 32);
                for (int y = 0; y < 32; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        float dx = x - 15.5f;
                        float dy = y - 15.5f;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist < 16f)
                        {
                            float alpha = Mathf.Clamp01(16f - dist);
                            tex.SetPixel(x, y, new Color(baseColor.r, baseColor.g, baseColor.b, alpha));
                        }
                        else
                        {
                            tex.SetPixel(x, y, Color.clear);
                        }
                    }
                }
                tex.Apply();
                roundTextures[baseColor] = tex;
            }
            return tex;
        }

        // Brush definitions
        private readonly struct Brush
        {
            public readonly char symbol;
            public readonly string name;
            public readonly Color color;
            public readonly CellType cellType;
            public readonly string category;

            public Brush(char symbol, string name, Color color, CellType cellType, string category)
            {
                this.symbol = symbol;
                this.name = name;
                this.color = color;
                this.cellType = cellType;
                this.category = category;
            }
        }

        private readonly Brush[] brushes = new Brush[]
        {
            // Karakter & Çıkış
            new Brush('P', "Player Start", Color.yellow, CellType.PlayerStart, "Karakter & Çıkış"),
            new Brush('E', "Exit Portal", Color.green, CellType.Exit, "Karakter & Çıkış"),
            new Brush('.', "Empty Space", Color.black, CellType.Empty, "Karakter & Çıkış"),

            // Zemin & Yapılar (Toprak)
            new Brush('D', "Dirt 1", new Color(0.5f, 0.35f, 0.2f), CellType.Dirt, "Zemin & Yapılar (Toprak)"),
            new Brush('2', "Dirt 2", new Color(0.52f, 0.37f, 0.22f), CellType.Dirt2, "Zemin & Yapılar (Toprak)"),
            new Brush('3', "Dirt 3", new Color(0.54f, 0.39f, 0.24f), CellType.Dirt3, "Zemin & Yapılar (Toprak)"),
            new Brush('4', "Dirt 4", new Color(0.56f, 0.41f, 0.26f), CellType.Dirt4, "Zemin & Yapılar (Toprak)"),
            new Brush('5', "Dirt 5", new Color(0.58f, 0.43f, 0.28f), CellType.Dirt5, "Zemin & Yapılar (Toprak)"),
            new Brush('6', "Dirt 6", new Color(0.6f, 0.45f, 0.3f), CellType.Dirt6, "Zemin & Yapılar (Toprak)"),
            new Brush('7', "Dirt 7", new Color(0.62f, 0.47f, 0.32f), CellType.Dirt7, "Zemin & Yapılar (Toprak)"),
            new Brush('8', "Dirt 8", new Color(0.64f, 0.49f, 0.34f), CellType.Dirt8, "Zemin & Yapılar (Toprak)"),
            new Brush('9', "Dirt 9", new Color(0.66f, 0.51f, 0.36f), CellType.Dirt9, "Zemin & Yapılar (Toprak)"),
            new Brush('0', "Dirt 10", new Color(0.68f, 0.53f, 0.38f), CellType.Dirt10, "Zemin & Yapılar (Toprak)"),

            // Zemin & Yapılar (Duvar)
            new Brush('W', "Wall 1", Color.gray, CellType.Wall, "Zemin & Yapılar (Duvar)"),
            new Brush('q', "Wall 2", new Color(0.48f, 0.48f, 0.48f), CellType.Wall2, "Zemin & Yapılar (Duvar)"),
            new Brush('w', "Wall 3", new Color(0.46f, 0.46f, 0.46f), CellType.Wall3, "Zemin & Yapılar (Duvar)"),
            new Brush('e', "Wall 4", new Color(0.44f, 0.44f, 0.44f), CellType.Wall4, "Zemin & Yapılar (Duvar)"),
            new Brush('r', "Wall 5", new Color(0.42f, 0.42f, 0.42f), CellType.Wall5, "Zemin & Yapılar (Duvar)"),
            new Brush('t', "Wall 6", new Color(0.4f, 0.4f, 0.4f), CellType.Wall6, "Zemin & Yapılar (Duvar)"),
            new Brush('y', "Wall 7", new Color(0.38f, 0.38f, 0.38f), CellType.Wall7, "Zemin & Yapılar (Duvar)"),
            new Brush('u', "Wall 8", new Color(0.36f, 0.36f, 0.36f), CellType.Wall8, "Zemin & Yapılar (Duvar)"),
            new Brush('i', "Wall 9", new Color(0.34f, 0.34f, 0.34f), CellType.Wall9, "Zemin & Yapılar (Duvar)"),
            new Brush('o', "Wall 10", new Color(0.32f, 0.32f, 0.32f), CellType.Wall10, "Zemin & Yapılar (Duvar)"),

            // Zemin & Yapılar (Kaya)
            new Brush('B', "Boulder 1", new Color(0.3f, 0.3f, 0.3f), CellType.Boulder, "Zemin & Yapılar (Kaya)"),
            new Brush('!', "Boulder 2", new Color(0.31f, 0.31f, 0.31f), CellType.Boulder2, "Zemin & Yapılar (Kaya)"),
            new Brush('@', "Boulder 3", new Color(0.32f, 0.32f, 0.32f), CellType.Boulder3, "Zemin & Yapılar (Kaya)"),
            new Brush('%', "Boulder 4", new Color(0.33f, 0.33f, 0.33f), CellType.Boulder4, "Zemin & Yapılar (Kaya)"),
            new Brush('&', "Boulder 5", new Color(0.34f, 0.34f, 0.34f), CellType.Boulder5, "Zemin & Yapılar (Kaya)"),
            new Brush('(', "Boulder 6", new Color(0.35f, 0.35f, 0.35f), CellType.Boulder6, "Zemin & Yapılar (Kaya)"),
            new Brush(')', "Boulder 7", new Color(0.36f, 0.36f, 0.36f), CellType.Boulder7, "Zemin & Yapılar (Kaya)"),
            new Brush('_', "Boulder 8", new Color(0.37f, 0.37f, 0.37f), CellType.Boulder8, "Zemin & Yapılar (Kaya)"),
            new Brush('+', "Boulder 9", new Color(0.38f, 0.38f, 0.38f), CellType.Boulder9, "Zemin & Yapılar (Kaya)"),
            new Brush('=', "Boulder 10", new Color(0.39f, 0.39f, 0.39f), CellType.Boulder10, "Zemin & Yapılar (Kaya)"),

            // Zemin & Yapılar (Diğer)
            new Brush('F', "Falling Floor", new Color(0.8f, 0.6f, 0.4f), CellType.FallingFloor, "Zemin & Yapılar (Diğer)"),
            new Brush('#', "Timed Block", new Color(0.7f, 0.7f, 0.3f), CellType.TimedBlock, "Zemin & Yapılar (Diğer)"),
            new Brush('m', "Metal Door", new Color(0.4f, 0.4f, 0.5f), CellType.MetalDoor, "Zemin & Yapılar (Diğer)"),
            new Brush('d', "Door", new Color(0.9f, 0.7f, 0.1f), CellType.Door, "Zemin & Yapılar (Diğer)"),

            // Cevherler (Elmas)
            new Brush('*', "Diamond 1", Color.cyan, CellType.Diamond, "Cevherler (Elmas)"),
            new Brush('a', "Diamond 2", new Color(0.1f, 0.9f, 0.9f), CellType.Diamond2, "Cevherler (Elmas)"),
            new Brush('s', "Diamond 3", new Color(0.2f, 0.8f, 0.9f), CellType.Diamond3, "Cevherler (Elmas)"),
            new Brush('f', "Diamond 4", new Color(0.3f, 0.7f, 0.9f), CellType.Diamond4, "Cevherler (Elmas)"),
            new Brush('g', "Diamond 5", new Color(0.4f, 0.6f, 0.9f), CellType.Diamond5, "Cevherler (Elmas)"),
            new Brush('h', "Diamond 6", new Color(0.5f, 0.5f, 0.9f), CellType.Diamond6, "Cevherler (Elmas)"),
            new Brush('j', "Diamond 7", new Color(0.6f, 0.4f, 0.9f), CellType.Diamond7, "Cevherler (Elmas)"),
            new Brush('x', "Diamond 8", new Color(0.7f, 0.3f, 0.9f), CellType.Diamond8, "Cevherler (Elmas)"),
            new Brush('c', "Diamond 9", new Color(0.8f, 0.2f, 0.9f), CellType.Diamond9, "Cevherler (Elmas)"),
            new Brush('z', "Diamond 10", new Color(0.9f, 0.1f, 0.9f), CellType.Diamond10, "Cevherler (Elmas)"),

            // Cevherler & Eşyalar (Diğer)
            new Brush('C', "Crystal", new Color(0.7f, 0.4f, 1f), CellType.Crystal, "Cevherler & Eşyalar (Diğer)"),
            new Brush('k', "Key", Color.magenta, CellType.Key, "Cevherler & Eşyalar (Diğer)"),
            new Brush('M', "Magnet", new Color(0.2f, 0.6f, 0.8f), CellType.Magnet, "Cevherler & Eşyalar (Diğer)"),
            new Brush('R', "Pressure Plate", new Color(0.1f, 0.8f, 0.6f), CellType.PressurePlate, "Cevherler & Eşyalar (Diğer)"),

            // Tehlikeler & Mekanikler
            new Brush('T', "TNT", Color.red, CellType.TNT, "Tehlikeler & Mekanikler"),
            new Brush('L', "Lava", new Color(1f, 0.3f, 0f), CellType.Lava, "Tehlikeler & Mekanikler"),
            new Brush('S', "Cooling Stone", new Color(0.2f, 0.2f, 0.25f), CellType.CoolingStone, "Tehlikeler & Mekanikler"),
            new Brush('O', "Portal", new Color(0.5f, 0f, 1f), CellType.Portal, "Tehlikeler & Mekanikler")
        };

        [MenuItem("Tools/Level Editor")]
        public static void ShowWindow()
        {
            GetWindow<LevelEditorWindow>("Level Editor");
        }

        private void OnEnable()
        {
            ClearGrid();
        }

        private Sprite GetSpriteForCell(CellType type)
        {
            GameSpriteConfig spriteConfig = Resources.Load<GameSpriteConfig>("GameSpriteConfig");
            if (spriteConfig != null)
            {
                Sprite sprite = spriteConfig.GetSpriteForCellType(type);
                if (sprite != null) return sprite;
            }

            if (type == CellType.PlayerStart)
            {
                PlayerCharacter pc = FindObjectOfType<PlayerCharacter>();
                if (pc != null && pc.PlayerSprite != null)
                {
                    return pc.PlayerSprite;
                }
            }

            GridSystem gridSystem = FindObjectOfType<GridSystem>();
            if (gridSystem != null)
            {
                return gridSystem.GetSpriteForCellType(type);
            }
            return null;
        }

        private CellType GetCellTypeFromSymbol(char symbol)
        {
            switch (symbol)
            {
                case 'P': return CellType.PlayerStart;
                case 'D': return CellType.Dirt;
                case '2': return CellType.Dirt2;
                case '3': return CellType.Dirt3;
                case '4': return CellType.Dirt4;
                case '5': return CellType.Dirt5;
                case '6': return CellType.Dirt6;
                case '7': return CellType.Dirt7;
                case '8': return CellType.Dirt8;
                case '9': return CellType.Dirt9;
                case '0': return CellType.Dirt10;

                case 'W': return CellType.Wall;
                case 'q': return CellType.Wall2;
                case 'w': return CellType.Wall3;
                case 'e': return CellType.Wall4;
                case 'r': return CellType.Wall5;
                case 't': return CellType.Wall6;
                case 'y': return CellType.Wall7;
                case 'u': return CellType.Wall8;
                case 'i': return CellType.Wall9;
                case 'o': return CellType.Wall10;

                case '*': return CellType.Diamond;
                case 'a': return CellType.Diamond2;
                case 's': return CellType.Diamond3;
                case 'f': return CellType.Diamond4;
                case 'g': return CellType.Diamond5;
                case 'h': return CellType.Diamond6;
                case 'j': return CellType.Diamond7;
                case 'x': return CellType.Diamond8;
                case 'c': return CellType.Diamond9;
                case 'z': return CellType.Diamond10;

                case 'B': return CellType.Boulder;
                case '!': return CellType.Boulder2;
                case '@': return CellType.Boulder3;
                case '%': return CellType.Boulder4;
                case '&': return CellType.Boulder5;
                case '(': return CellType.Boulder6;
                case ')': return CellType.Boulder7;
                case '_': return CellType.Boulder8;
                case '+': return CellType.Boulder9;
                case '=': return CellType.Boulder10;

                case 'E': return CellType.Exit;
                case 'V': return CellType.VaultKey;
                case 'T': return CellType.TNT;
                case 'k': return CellType.Key;
                case 'd': return CellType.Door;
                case 'I': return CellType.Ice;
                case 'C': return CellType.Crystal;
                case 'M': return CellType.Magnet;
                case 'm': return CellType.MetalDoor;
                case 'L': return CellType.Lava;
                case 'S': return CellType.CoolingStone;
                case 'O': return CellType.Portal;
                case 'R': return CellType.PressurePlate;
                case 'F': return CellType.FallingFloor;
                case '#': return CellType.TimedBlock;
                default: return CellType.Empty;
            }
        }

        private void OnGUI()
        {
            // Title & Controls Row
            EditorGUILayout.Space(10);
            GUILayout.BeginHorizontal(EditorStyles.helpBox);
            GUILayout.Label("KAZI CEVHERİ — 40x40 LEVEL EDITOR", EditorStyles.boldLabel);
            
            GUILayout.FlexibleSpace();
            
            GUILayout.Label("Level Index:", GUILayout.Width(75));
            levelIndex = EditorGUILayout.IntField(levelIndex, GUILayout.Width(50));
            if (levelIndex < 1) levelIndex = 1;

            if (GUILayout.Button("Load", GUILayout.Width(60)))
            {
                LoadLevel();
            }
            if (GUILayout.Button("Save", GUILayout.Width(60)))
            {
                SaveLevel();
            }
            if (GUILayout.Button("Clear Grid", GUILayout.Width(80)))
            {
                if (EditorUtility.DisplayDialog("Clear Grid", "Are you sure you want to clear the grid?", "Yes", "No"))
                {
                    ClearGrid();
                }
            }
            GUILayout.EndHorizontal();

            // Main Split Panel (Left Sidebar, Right Map)
            GUILayout.BeginHorizontal();

            // ================= LEFT SIDEBAR =================
            GUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(280), GUILayout.ExpandHeight(true));
            GUILayout.Label("PAINTING TOOLS", EditorStyles.boldLabel);
            
            // Tab Selection (Vertical list of categories or tabs to save space)
            string[] categories = new string[] { 
                "Karakter & Çıkış", 
                "Zemin (Toprak)", 
                "Zemin (Duvar)", 
                "Zemin (Kaya)", 
                "Zemin (Diğer)", 
                "Cevherler (Elmas)", 
                "Eşyalar (Diğer)", 
                "Tehlikeler" 
            };
            
            selectedCategoryTab = EditorGUILayout.Popup("Category:", selectedCategoryTab, categories);
            EditorGUILayout.Space(5);

            // Brush Size slider
            brushSize = EditorGUILayout.IntSlider("Brush Size:", brushSize, 1, 10);
            EditorGUILayout.Space(5);

            sidebarScrollPos = EditorGUILayout.BeginScrollView(sidebarScrollPos, GUILayout.ExpandHeight(true));
            
            string activeCategory = categories[selectedCategoryTab];
            
            // Map simple display categories back to full category names from Brush config
            string mappedCategory = activeCategory;
            if (activeCategory == "Zemin (Toprak)") mappedCategory = "Zemin & Yapılar (Toprak)";
            else if (activeCategory == "Zemin (Duvar)") mappedCategory = "Zemin & Yapılar (Duvar)";
            else if (activeCategory == "Zemin (Kaya)") mappedCategory = "Zemin & Yapılar (Kaya)";
            else if (activeCategory == "Zemin (Diğer)") mappedCategory = "Zemin & Yapılar (Diğer)";
            else if (activeCategory == "Eşyalar (Diğer)") mappedCategory = "Cevherler & Eşyalar (Diğer)";
            else if (activeCategory == "Tehlikeler") mappedCategory = "Tehlikeler & Mekanikler";

            var catBrushes = System.Array.FindAll(brushes, b => b.category == mappedCategory);
            
            // Display buttons in a single vertical list to fit perfectly in 280px sidebar
            foreach (var b in catBrushes)
            {
                bool isSelected = selectedBrush == b.symbol;
                
                // Reserve space for custom button layout
                Rect btnRect = GUILayoutUtility.GetRect(250, 36);
                
                // Draw background button
                GUI.backgroundColor = isSelected ? Color.yellow : Color.white;
                if (GUI.Button(btnRect, ""))
                {
                    selectedBrush = b.symbol;
                }
                GUI.backgroundColor = Color.white; // Reset immediately

                // Draw the sliced sprite inside the button
                Sprite sprite = GetSpriteForCell(b.cellType);
                float padding = 4f;
                float spriteSize = 28f;
                Rect spriteRect = new Rect(btnRect.x + padding, btnRect.y + padding, spriteSize, spriteSize);

                if (sprite != null && sprite.texture != null)
                {
                    Rect texCoords = new Rect(
                        sprite.rect.x / sprite.texture.width,
                        sprite.rect.y / sprite.texture.height,
                        sprite.rect.width / sprite.texture.width,
                        sprite.rect.height / sprite.texture.height
                    );
                    GUI.DrawTextureWithTexCoords(spriteRect, sprite.texture, texCoords);
                }
                else
                {
                    // Draw fallback color block if sprite is not assigned yet
                    EditorGUI.DrawRect(spriteRect, b.color);
                }

                // Draw the text label next to the sprite
                Rect labelRect = new Rect(btnRect.x + spriteSize + padding * 2, btnRect.y, btnRect.width - spriteSize - padding * 3, btnRect.height);
                GUIStyle labelStyle = new GUIStyle(EditorStyles.label);
                labelStyle.alignment = TextAnchor.MiddleLeft;
                labelStyle.fontStyle = isSelected ? FontStyle.Bold : FontStyle.Normal;
                
                GUI.Label(labelRect, b.name, labelStyle);
            }
            GUI.backgroundColor = Color.white; // Reset
            
            EditorGUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.Space(10);

            // ================= RIGHT AREA (MAP GRID) =================
            GUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            GUILayout.Label("LEVEL GRID (Click or Drag to Paint):", EditorStyles.boldLabel);

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            
            float cellSize = 18f; // Slightly larger cells for better visibility since we have screen space
            float gridWidth = GridSize * cellSize;
            float gridHeight = GridSize * cellSize;
            
            Rect gridRect = GUILayoutUtility.GetRect(gridWidth, gridHeight);
            
            // Draw grid cells
            Event currentEvent = Event.current;
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    Rect cellRect = new Rect(gridRect.x + c * cellSize, gridRect.y + r * cellSize, cellSize, cellSize);
                    char currentSymbol = grid[r, c];
                    Color cellColor = GetColorForSymbol(currentSymbol);

                    CellType type = GetCellTypeFromSymbol(currentSymbol);
                    Sprite sprite = GetSpriteForCell(type);

                    if (type.IsDirt())
                    {
                        Texture2D roundTex = GetRoundTexture(cellColor);
                        GUI.DrawTexture(cellRect, roundTex);
                    }
                    else if (sprite != null && sprite.texture != null)
                    {
                        // Draw textured preview
                        Rect texCoords = new Rect(
                            sprite.rect.x / sprite.texture.width,
                            sprite.rect.y / sprite.texture.height,
                            sprite.rect.width / sprite.texture.width,
                            sprite.rect.height / sprite.texture.height
                        );
                        GUI.DrawTextureWithTexCoords(cellRect, sprite.texture, texCoords);
                    }
                    else
                    {
                        // Draw colored cell fallback
                        EditorGUI.DrawRect(cellRect, cellColor);
                    }
                    
                    // Draw cell outlines
                    Handles.DrawSolidRectangleWithOutline(cellRect, Color.clear, new Color(0.2f, 0.2f, 0.2f, 0.5f));

                    // Handle mouse paint (Click or Drag)
                    if ((currentEvent.type == EventType.MouseDown || currentEvent.type == EventType.MouseDrag) && 
                        cellRect.Contains(currentEvent.mousePosition))
                    {
                        char symbolToPaint = (currentEvent.button == 1) ? '.' : selectedBrush;
                        
                        int startR = Mathf.Max(0, r - (brushSize - 1) / 2);
                        int endR = Mathf.Min(GridSize - 1, r + brushSize / 2);
                        int startC = Mathf.Max(0, c - (brushSize - 1) / 2);
                        int endC = Mathf.Min(GridSize - 1, c + brushSize / 2);

                        for (int nr = startR; nr <= endR; nr++)
                        {
                            for (int nc = startC; nc <= endC; nc++)
                            {
                                grid[nr, nc] = symbolToPaint;
                            }
                        }

                        currentEvent.Use(); // Consume event
                        Repaint();
                    }
                }
            }
            
            EditorGUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.EndHorizontal(); // End Main Split Panel
        }

        private Color GetColorForSymbol(char symbol)
        {
            foreach (var b in brushes)
            {
                if (b.symbol == symbol) return b.color;
            }
            return Color.black;
        }

        private void ClearGrid()
        {
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    // Default to Dirt, walls on borders
                    if (r == 0 || r == GridSize - 1 || c == 0 || c == GridSize - 1)
                    {
                        grid[r, c] = 'W';
                    }
                    else
                    {
                        grid[r, c] = 'D';
                    }
                }
            }
            // Default Start/Exit positions
            grid[1, GridSize / 2] = 'P';
            grid[GridSize - 2, GridSize / 2] = 'E';
        }

        private void SaveLevel()
        {
            string resourcesDir = Path.Combine(Application.dataPath, "_Project", "Resources", "Levels");
            if (!Directory.Exists(resourcesDir))
            {
                Directory.CreateDirectory(resourcesDir);
            }

            string filePath = Path.Combine(resourcesDir, $"level_{levelIndex}.txt");
            
            using (StreamWriter writer = new StreamWriter(filePath))
            {
                for (int r = 0; r < GridSize; r++)
                {
                    string line = "";
                    for (int c = 0; c < GridSize; c++)
                    {
                        line += grid[r, c];
                    }
                    writer.WriteLine(line);
                }
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Save Level", $"Level {levelIndex} saved successfully to Resources/Levels/level_{levelIndex}.txt!", "OK");
        }

        private void LoadLevel()
        {
            string resourcesDir = Path.Combine(Application.dataPath, "_Project", "Resources", "Levels");
            string filePath = Path.Combine(resourcesDir, $"level_{levelIndex}.txt");

            if (File.Exists(filePath))
            {
                string[] lines = File.ReadAllLines(filePath);
                for (int r = 0; r < GridSize; r++)
                {
                    if (r >= lines.Length) break;
                    string line = lines[r];
                    for (int c = 0; c < GridSize; c++)
                    {
                        if (c >= line.Length) break;
                        grid[r, c] = line[c];
                    }
                }
                Repaint();
                EditorUtility.DisplayDialog("Load Level", $"Level {levelIndex} loaded successfully from file!", "OK");
            }
            else
            {
                // If no file exists, load the default procedurally generated level or handmade level!
                ShaftConfig config = AssetDatabase.LoadAssetAtPath<ShaftConfig>("Assets/_Project/ScriptableObjects/DefaultShaftConfig.asset");
                if (config == null)
                {
                    string[] guids = AssetDatabase.FindAssets("t:ShaftConfig");
                    if (guids.Length > 0)
                    {
                        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                        config = AssetDatabase.LoadAssetAtPath<ShaftConfig>(path);
                    }
                }

                if (config != null)
                {
                    Cell[,] generated = ShaftGenerator.GenerateShaft(levelIndex, config, GridSize);
                    int genRows = generated.GetLength(0);
                    int genCols = generated.GetLength(1);

                    for (int r = 0; r < GridSize; r++)
                    {
                        for (int c = 0; c < GridSize; c++)
                        {
                            if (r < genRows && c < genCols)
                            {
                                grid[r, c] = GetSymbolFromCellType(generated[r, c].type, generated[r, c].metadata);
                            }
                            else
                            {
                                // Harita dışındaki alanları duvarla kapatıyoruz
                                grid[r, c] = 'W';
                            }
                        }
                    }
                    Repaint();
                    EditorUtility.DisplayDialog("Load Level", $"Level {levelIndex} loaded from default Procedural/Database generation template (since no saved file existed yet). You can now edit and Save it!", "OK");
                }
                else
                {
                    EditorUtility.DisplayDialog("Load Level", "No saved file found, and DefaultShaftConfig.asset could not be found to generate default template. Showing blank level.", "OK");
                }
            }
        }

        private char GetSymbolFromCellType(CellType type, int metadata)
        {
            switch (type)
            {
                case CellType.PlayerStart: return 'P';
                case CellType.Dirt: return 'D';
                case CellType.Dirt2: return '2';
                case CellType.Dirt3: return '3';
                case CellType.Dirt4: return '4';
                case CellType.Dirt5: return '5';
                case CellType.Dirt6: return '6';
                case CellType.Dirt7: return '7';
                case CellType.Dirt8: return '8';
                case CellType.Dirt9: return '9';
                case CellType.Dirt10: return '0';

                case CellType.Wall: return 'W';
                case CellType.Wall2: return 'q';
                case CellType.Wall3: return 'w';
                case CellType.Wall4: return 'e';
                case CellType.Wall5: return 'r';
                case CellType.Wall6: return 't';
                case CellType.Wall7: return 'y';
                case CellType.Wall8: return 'u';
                case CellType.Wall9: return 'i';
                case CellType.Wall10: return 'o';

                case CellType.Diamond: return '*';
                case CellType.Diamond2: return 'a';
                case CellType.Diamond3: return 's';
                case CellType.Diamond4: return 'f';
                case CellType.Diamond5: return 'g';
                case CellType.Diamond6: return 'h';
                case CellType.Diamond7: return 'j';
                case CellType.Diamond8: return 'x';
                case CellType.Diamond9: return 'c';
                case CellType.Diamond10: return 'z';

                case CellType.Boulder: return 'B';
                case CellType.Boulder2: return '!';
                case CellType.Boulder3: return '@';
                case CellType.Boulder4: return '%';
                case CellType.Boulder5: return '&';
                case CellType.Boulder6: return '(';
                case CellType.Boulder7: return ')';
                case CellType.Boulder8: return '_';
                case CellType.Boulder9: return '+';
                case CellType.Boulder10: return '=';

                case CellType.Exit: return 'E';
                case CellType.VaultKey: return 'V';
                case CellType.TNT: return 'T';
                case CellType.Key: return 'k';
                case CellType.Door: return 'd';
                case CellType.Ice: return 'I';
                case CellType.Crystal: return 'C';
                case CellType.Magnet: return 'M';
                case CellType.MetalDoor: return 'm';
                case CellType.Lava: return 'L';
                case CellType.CoolingStone: return 'S';
                case CellType.Portal: return 'O';
                case CellType.PressurePlate: return 'R';
                case CellType.FallingFloor: return 'F';
                case CellType.OneWayGate:
                    if (metadata == 0) return 'v';
                    if (metadata == 1) return '^';
                    if (metadata == 2) return '<';
                    if (metadata == 3) return '>';
                    break;
                case CellType.TimedBlock: return '#';
            }
            return '.';
        }
    }
}
