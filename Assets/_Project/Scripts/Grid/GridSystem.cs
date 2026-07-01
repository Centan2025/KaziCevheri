using UnityEngine;
using System.Collections.Generic;

namespace KaziCevheri.Grid
{
    public class GridSystem : MonoBehaviour
    {
        private Cell[,] grid;
        private GameObject[,] visualGrid;
        private SpriteRenderer[,] spriteRenderers;
        [SerializeField] private SmoothTerrainRenderer smoothTerrainRenderer;
        public SmoothTerrainRenderer SmoothTerrainRenderer => smoothTerrainRenderer;
        [SerializeField] private Material terrainMaterial;

        [SerializeField] private float cellSize = 0.5f;
        public float CellSize => cellSize;

        // Smooth animation: each cell has an offset that lerps toward zero
        private Vector3[,] visualOffsets;
        private bool[,] wiggleCells;
        private const float AnimLerpSpeed = 12f;

        private int columns;
        private int rows;
        private System.Collections.Generic.List<Vector2Int> metalDoorPositions = new System.Collections.Generic.List<Vector2Int>();
        public System.Collections.Generic.List<Vector2Int> MetalDoorPositions => metalDoorPositions;

        [SerializeField] private KaziCevheri.Core.GameSpriteConfig spriteConfig;

        // Cached Sprites
        [Header("Cell Sprites")]
        [SerializeField] private Sprite[] dirtSprites = new Sprite[10];
        [SerializeField] private Sprite[] wallSprites = new Sprite[10];
        [SerializeField] private Sprite[] diamondSprites = new Sprite[10];
        [SerializeField] private Sprite[] boulderSprites = new Sprite[10];
        [SerializeField] private Sprite exitSprite;
        [SerializeField] private Sprite vaultKeySprite;
        [SerializeField] private Sprite tntSprite;
        [SerializeField] private Sprite keySprite;
        [SerializeField] private Sprite doorSprite;
        [SerializeField] private Sprite iceSprite;
        [SerializeField] private Sprite crystalSprite;
        [SerializeField] private Sprite magnetSprite;
        [SerializeField] private Sprite metalDoorSprite;
        [SerializeField] private Sprite lavaSprite;
        [SerializeField] private Sprite coolingStoneSprite;
        [SerializeField] private Sprite portalSprite;
        [SerializeField] private Sprite movingBlockSprite;
        [SerializeField] private Sprite gasSprite;
        [SerializeField] private Sprite darknessSprite;
        [SerializeField] private Sprite ancientCrystalSprite;
        [SerializeField] private Sprite pressurePlateSprite;
        [SerializeField] private Sprite fallingFloorSprite;
        [SerializeField] private Sprite oneWayGateSprite;
        [SerializeField] private Sprite timedBlockSprite;

        [Header("Expansion Sprites")]
        [SerializeField] private Sprite metalBoulderSprite;
        [SerializeField] private Sprite ironBallSprite;
        [SerializeField] private Sprite crystalEnergySprite;
        [SerializeField] private Sprite ancientPartSprite;
        [SerializeField] private Sprite secretCapsuleSprite;
        [SerializeField] private Sprite radioactiveCrystalSprite;
        [SerializeField] private Sprite laserSourceSprite;
        [SerializeField] private Sprite mirrorSlashSprite;
        [SerializeField] private Sprite mirrorBackslashSprite;
        [SerializeField] private Sprite goldSprite;

        public int Columns => columns;
        public int Rows => rows;
        public Cell[,] Grid => grid;

        // Exit visual state
        private bool exitOpen = false;
        public void SetExitOpen(bool open)
        {
            if (exitOpen == open) return;
            exitOpen = open;
            UpdateVisuals();
        }

        public Sprite GetSpriteForCellType(CellType type)
        {
            switch (type)
            {
                case CellType.Dirt: return GetDirtSprite(0);
                case CellType.Dirt2: return GetDirtSprite(1);
                case CellType.Dirt3: return GetDirtSprite(2);
                case CellType.Dirt4: return GetDirtSprite(3);
                case CellType.Dirt5: return GetDirtSprite(4);
                case CellType.Dirt6: return GetDirtSprite(5);
                case CellType.Dirt7: return GetDirtSprite(6);
                case CellType.Dirt8: return GetDirtSprite(7);
                case CellType.Dirt9: return GetDirtSprite(8);
                case CellType.Dirt10: return GetDirtSprite(9);

                case CellType.Wall: return GetWallSprite(0);
                case CellType.Wall2: return GetWallSprite(1);
                case CellType.Wall3: return GetWallSprite(2);
                case CellType.Wall4: return GetWallSprite(3);
                case CellType.Wall5: return GetWallSprite(4);
                case CellType.Wall6: return GetWallSprite(5);
                case CellType.Wall7: return GetWallSprite(6);
                case CellType.Wall8: return GetWallSprite(7);
                case CellType.Wall9: return GetWallSprite(8);
                case CellType.Wall10: return GetWallSprite(9);

                case CellType.Diamond: return GetDiamondSprite(0);
                case CellType.Diamond2: return GetDiamondSprite(1);
                case CellType.Diamond3: return GetDiamondSprite(2);
                case CellType.Diamond4: return GetDiamondSprite(3);
                case CellType.Diamond5: return GetDiamondSprite(4);
                case CellType.Diamond6: return GetDiamondSprite(5);
                case CellType.Diamond7: return GetDiamondSprite(6);
                case CellType.Diamond8: return GetDiamondSprite(7);
                case CellType.Diamond9: return GetDiamondSprite(8);
                case CellType.Diamond10: return GetDiamondSprite(9);

                case CellType.Boulder: return GetBoulderSprite(0);
                case CellType.Boulder2: return GetBoulderSprite(1);
                case CellType.Boulder3: return GetBoulderSprite(2);
                case CellType.Boulder4: return GetBoulderSprite(3);
                case CellType.Boulder5: return GetBoulderSprite(4);
                case CellType.Boulder6: return GetBoulderSprite(5);
                case CellType.Boulder7: return GetBoulderSprite(6);
                case CellType.Boulder8: return GetBoulderSprite(7);
                case CellType.Boulder9: return GetBoulderSprite(8);
                case CellType.Boulder10: return GetBoulderSprite(9);

                case CellType.Exit: return exitSprite;
                case CellType.VaultKey: return vaultKeySprite;
                case CellType.TNT: return tntSprite;
                case CellType.Key: return keySprite;
                case CellType.Door: return doorSprite;
                case CellType.Ice: return iceSprite;
                case CellType.Crystal: return crystalSprite;
                case CellType.Magnet: return magnetSprite;
                case CellType.MetalDoor: return metalDoorSprite;
                case CellType.Lava: return lavaSprite;
                case CellType.CoolingStone: return coolingStoneSprite;
                case CellType.Portal: return portalSprite;
                case CellType.MovingBlock: return movingBlockSprite;
                case CellType.Gas: return gasSprite;
                case CellType.Darkness: return darknessSprite;
                case CellType.AncientCrystal: return ancientCrystalSprite;
                case CellType.PressurePlate: return pressurePlateSprite;
                case CellType.FallingFloor: return fallingFloorSprite;
                case CellType.OneWayGate: return oneWayGateSprite;
                case CellType.TimedBlock: return timedBlockSprite;

                case CellType.MetalBoulder: return metalBoulderSprite;
                case CellType.IronBall: return ironBallSprite;
                case CellType.CrystalEnergy: return crystalEnergySprite;
                case CellType.AncientPart: return ancientPartSprite;
                case CellType.SecretCapsule: return secretCapsuleSprite;
                case CellType.RadioactiveCrystal: return radioactiveCrystalSprite;
                case CellType.LaserSource: return laserSourceSprite;
                case CellType.MirrorSlash: return mirrorSlashSprite;
                case CellType.MirrorBackslash: return mirrorBackslashSprite;
                case CellType.Gold: return goldSprite;

                default: return null;
            }
        }

        private Sprite GetDirtSprite(int idx)
        {
            if (dirtSprites != null && idx >= 0 && idx < dirtSprites.Length)
                return dirtSprites[idx];
            return null;
        }

        private Sprite GetWallSprite(int idx)
        {
            if (wallSprites != null && idx >= 0 && idx < wallSprites.Length)
                return wallSprites[idx];
            return null;
        }

        private Sprite GetDiamondSprite(int idx)
        {
            if (diamondSprites != null && idx >= 0 && idx < diamondSprites.Length)
                return diamondSprites[idx];
            return null;
        }

        private Sprite GetBoulderSprite(int idx)
        {
            if (boulderSprites != null && idx >= 0 && idx < boulderSprites.Length)
                return boulderSprites[idx];
            return null;
        }

        private void Awake()
        {
            InitializeSprites();
            if (smoothTerrainRenderer == null)
            {
                smoothTerrainRenderer = GetComponentInChildren<SmoothTerrainRenderer>();
                if (smoothTerrainRenderer == null)
                {
                    GameObject go = new GameObject("SmoothTerrainRenderer");
                    go.transform.SetParent(transform);
                    go.transform.localPosition = Vector3.zero;
                    go.transform.localScale = Vector3.one;
                    smoothTerrainRenderer = go.AddComponent<SmoothTerrainRenderer>();
                }
            }
            if (smoothTerrainRenderer != null && terrainMaterial != null)
            {
                smoothTerrainRenderer.SetTerrainMaterial(terrainMaterial);
            }
        }

        private void LateUpdate()
        {
            // Smooth animate all cell visuals toward their target positions
            if (visualGrid == null || visualOffsets == null) return;

            float speed = 12f;
            var player = FindFirstObjectByType<KaziCevheri.Core.PlayerCharacter>();
            if (player != null)
            {
                speed = player.MoveSpeed;
            }

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    if (visualGrid[r, c] == null) continue;

                    bool hasOffset = visualOffsets[r, c].sqrMagnitude > 0.0001f;
                    bool isWiggling = wiggleCells != null && wiggleCells[r, c];

                    if (!hasOffset && !isWiggling)
                    {
                        visualOffsets[r, c] = Vector3.zero;
                        visualGrid[r, c].transform.localRotation = Quaternion.identity;
                        visualGrid[r, c].transform.localPosition = GridToLocalPosition(r, c);
                        continue;
                    }

                    if (!hasOffset)
                    {
                        visualOffsets[r, c] = Vector3.zero;
                        visualGrid[r, c].transform.localRotation = Quaternion.identity;
                    }
                    else
                    {
                        // Rotate towards identity dynamically to match movement duration
                        float remainingDistance = visualOffsets[r, c].magnitude;
                        float angleRemaining = Quaternion.Angle(visualGrid[r, c].transform.localRotation, Quaternion.identity);
                        if (angleRemaining > 0.01f && remainingDistance > 0.001f)
                        {
                            float timeRemaining = remainingDistance / speed;
                            float angularSpeed = (timeRemaining > 0.001f) ? (angleRemaining / timeRemaining) : 1000f;
                            visualGrid[r, c].transform.localRotation = Quaternion.RotateTowards(visualGrid[r, c].transform.localRotation, Quaternion.identity, Time.deltaTime * angularSpeed);
                        }
                        else if (angleRemaining <= 0.01f)
                        {
                            visualGrid[r, c].transform.localRotation = Quaternion.identity;
                        }

                        visualOffsets[r, c] = Vector3.MoveTowards(visualOffsets[r, c], Vector3.zero, Time.deltaTime * speed);
                    }

                    Vector3 wiggleOffset = Vector3.zero;
                    if (isWiggling)
                    {
                        float wiggleAmount = 0.04f * cellSize;
                        float wiggleX = Mathf.Sin(Time.time * 50f) * wiggleAmount;
                        wiggleOffset = new Vector3(wiggleX, 0f, 0f);
                    }

                    visualGrid[r, c].transform.localPosition = GridToLocalPosition(r, c) + visualOffsets[r, c] + wiggleOffset;
                }
            }
        }

        /// <summary>
        /// Set an animation offset so the visual at (toR, toC) appears to slide from (fromR, fromC).
        /// </summary>
        public void AnimateCellMove(int fromR, int fromC, int toR, int toC)
        {
            if (visualOffsets == null) return;
            if (!IsValidCoords(toR, toC) || !IsValidCoords(fromR, fromC)) return;

            Vector3 fromPos = GridToLocalPosition(fromR, fromC);
            Vector3 toPos = GridToLocalPosition(toR, toC);

            // Inherit the remaining offset from the source cell to keep the motion perfectly continuous
            Vector3 remainingOffset = visualOffsets[fromR, fromC];
            visualOffsets[toR, toC] = (fromPos - toPos) + remainingOffset;
            visualOffsets[fromR, fromC] = Vector3.zero;

            // Inherit the rotation as well to prevent snap if it was already rotating
            Quaternion remainingRotation = visualGrid[fromR, fromC] != null ? visualGrid[fromR, fromC].transform.localRotation : Quaternion.identity;
            if (visualGrid[fromR, fromC] != null) visualGrid[fromR, fromC].transform.localRotation = Quaternion.identity;

            if (visualGrid[toR, toC] != null)
            {
                visualGrid[toR, toC].transform.localPosition = toPos + visualOffsets[toR, toC];
                
                // If it is a horizontal slide, apply starting roll rotation
                if (fromR == toR && fromC != toC)
                {
                    float rollAngle = (toC > fromC) ? 90f : -90f;
                    visualGrid[toR, toC].transform.localRotation = Quaternion.Euler(0, 0, rollAngle) * remainingRotation;
                }
                else
                {
                    visualGrid[toR, toC].transform.localRotation = remainingRotation;
                }
            }
        }

        public void SetWiggle(int r, int c, bool wiggle)
        {
            if (wiggleCells != null && IsValidCoords(r, c))
            {
                wiggleCells[r, c] = wiggle;
            }
        }

        private void InitializeSprites()
        {
            if (spriteConfig == null)
            {
                spriteConfig = Resources.Load<KaziCevheri.Core.GameSpriteConfig>("GameSpriteConfig");
            }

            if (spriteConfig != null)
            {
                if (spriteConfig.dirtSprites != null)
                {
                    for (int i = 0; i < Mathf.Min(dirtSprites.Length, spriteConfig.dirtSprites.Length); i++)
                    {
                        if (dirtSprites[i] == null) dirtSprites[i] = spriteConfig.dirtSprites[i];
                    }
                }
                if (spriteConfig.wallSprites != null)
                {
                    for (int i = 0; i < Mathf.Min(wallSprites.Length, spriteConfig.wallSprites.Length); i++)
                    {
                        if (wallSprites[i] == null) wallSprites[i] = spriteConfig.wallSprites[i];
                    }
                }
                if (spriteConfig.diamondSprites != null)
                {
                    for (int i = 0; i < Mathf.Min(diamondSprites.Length, spriteConfig.diamondSprites.Length); i++)
                    {
                        if (diamondSprites[i] == null) diamondSprites[i] = spriteConfig.diamondSprites[i];
                    }
                }
                if (spriteConfig.boulderSprites != null)
                {
                    for (int i = 0; i < Mathf.Min(boulderSprites.Length, spriteConfig.boulderSprites.Length); i++)
                    {
                        if (boulderSprites[i] == null) boulderSprites[i] = spriteConfig.boulderSprites[i];
                    }
                }
                if (exitSprite == null) exitSprite = spriteConfig.exitSprite;
                if (vaultKeySprite == null) vaultKeySprite = spriteConfig.vaultKeySprite;
                if (tntSprite == null) tntSprite = spriteConfig.tntSprite;
                if (keySprite == null) keySprite = spriteConfig.keySprite;
                if (doorSprite == null) doorSprite = spriteConfig.doorSprite;
                if (iceSprite == null) iceSprite = spriteConfig.iceSprite;
                if (crystalSprite == null) crystalSprite = spriteConfig.crystalSprite;
                if (magnetSprite == null) magnetSprite = spriteConfig.magnetSprite;
                if (metalDoorSprite == null) metalDoorSprite = spriteConfig.metalDoorSprite;
                if (lavaSprite == null) lavaSprite = spriteConfig.lavaSprite;
                if (coolingStoneSprite == null) coolingStoneSprite = spriteConfig.coolingStoneSprite;
                if (portalSprite == null) portalSprite = spriteConfig.portalSprite;
                if (movingBlockSprite == null) movingBlockSprite = spriteConfig.movingBlockSprite;
                if (gasSprite == null) gasSprite = spriteConfig.gasSprite;
                if (darknessSprite == null) darknessSprite = spriteConfig.darknessSprite;
                if (ancientCrystalSprite == null) ancientCrystalSprite = spriteConfig.ancientCrystalSprite;
                if (pressurePlateSprite == null) pressurePlateSprite = spriteConfig.pressurePlateSprite;
                if (fallingFloorSprite == null) fallingFloorSprite = spriteConfig.fallingFloorSprite;
                if (oneWayGateSprite == null) oneWayGateSprite = spriteConfig.oneWayGateSprite;
                if (timedBlockSprite == null) timedBlockSprite = spriteConfig.timedBlockSprite;

                if (metalBoulderSprite == null) metalBoulderSprite = spriteConfig.metalBoulderSprite;
                if (ironBallSprite == null) ironBallSprite = spriteConfig.ironBallSprite;
                if (crystalEnergySprite == null) crystalEnergySprite = spriteConfig.crystalEnergySprite;
                if (ancientPartSprite == null) ancientPartSprite = spriteConfig.ancientPartSprite;
                if (secretCapsuleSprite == null) secretCapsuleSprite = spriteConfig.secretCapsuleSprite;
                if (radioactiveCrystalSprite == null) radioactiveCrystalSprite = spriteConfig.radioactiveCrystalSprite;
                if (laserSourceSprite == null) laserSourceSprite = spriteConfig.laserSourceSprite;
                if (mirrorSlashSprite == null) mirrorSlashSprite = spriteConfig.mirrorSlashSprite;
                if (mirrorBackslashSprite == null) mirrorBackslashSprite = spriteConfig.mirrorBackslashSprite;
                if (goldSprite == null) goldSprite = spriteConfig.goldSprite;
            }

            for (int i = 0; i < dirtSprites.Length; i++)
            {
                if (dirtSprites[i] == null) dirtSprites[i] = CreateProceduralSprite(CellType.Dirt);
            }
            for (int i = 0; i < wallSprites.Length; i++)
            {
                if (wallSprites[i] == null) wallSprites[i] = CreateProceduralSprite(CellType.Wall);
            }
            for (int i = 0; i < diamondSprites.Length; i++)
            {
                if (diamondSprites[i] == null) diamondSprites[i] = CreateProceduralSprite(CellType.Diamond);
            }
            for (int i = 0; i < boulderSprites.Length; i++)
            {
                if (boulderSprites[i] == null) boulderSprites[i] = CreateProceduralSprite(CellType.Boulder);
            }
            if (exitSprite == null) exitSprite = CreateProceduralSprite(CellType.Exit);
            if (vaultKeySprite == null) vaultKeySprite = CreateProceduralSprite(CellType.VaultKey);
            if (tntSprite == null) tntSprite = CreateProceduralSprite(CellType.TNT);
            if (keySprite == null) keySprite = CreateProceduralSprite(CellType.Key);
            if (doorSprite == null) doorSprite = CreateProceduralSprite(CellType.Door);
            if (iceSprite == null) iceSprite = CreateProceduralSprite(CellType.Ice);
            if (crystalSprite == null) crystalSprite = CreateProceduralSprite(CellType.Crystal);
            if (magnetSprite == null) magnetSprite = CreateProceduralSprite(CellType.Magnet);
            if (metalDoorSprite == null) metalDoorSprite = CreateProceduralSprite(CellType.MetalDoor);
            if (lavaSprite == null) lavaSprite = CreateProceduralSprite(CellType.Lava);
            if (coolingStoneSprite == null) coolingStoneSprite = CreateProceduralSprite(CellType.CoolingStone);
            if (portalSprite == null) portalSprite = CreateProceduralSprite(CellType.Portal);
            if (movingBlockSprite == null) movingBlockSprite = CreateProceduralSprite(CellType.MovingBlock);
            if (gasSprite == null) gasSprite = CreateProceduralSprite(CellType.Gas);
            if (darknessSprite == null) darknessSprite = CreateProceduralSprite(CellType.Darkness);
            if (ancientCrystalSprite == null) ancientCrystalSprite = CreateProceduralSprite(CellType.AncientCrystal);
            if (pressurePlateSprite == null) pressurePlateSprite = CreateProceduralSprite(CellType.PressurePlate);
            if (fallingFloorSprite == null) fallingFloorSprite = CreateProceduralSprite(CellType.FallingFloor);
            if (oneWayGateSprite == null) oneWayGateSprite = CreateProceduralSprite(CellType.OneWayGate);
            if (timedBlockSprite == null) timedBlockSprite = CreateProceduralSprite(CellType.TimedBlock);

            if (metalBoulderSprite == null) metalBoulderSprite = CreateProceduralSprite(CellType.MetalBoulder);
            if (ironBallSprite == null) ironBallSprite = CreateProceduralSprite(CellType.IronBall);
            if (crystalEnergySprite == null) crystalEnergySprite = CreateProceduralSprite(CellType.CrystalEnergy);
            if (ancientPartSprite == null) ancientPartSprite = CreateProceduralSprite(CellType.AncientPart);
            if (secretCapsuleSprite == null) secretCapsuleSprite = CreateProceduralSprite(CellType.SecretCapsule);
            if (radioactiveCrystalSprite == null) radioactiveCrystalSprite = CreateProceduralSprite(CellType.RadioactiveCrystal);
            if (laserSourceSprite == null) laserSourceSprite = CreateProceduralSprite(CellType.LaserSource);
            if (mirrorSlashSprite == null) mirrorSlashSprite = CreateProceduralSprite(CellType.MirrorSlash);
            if (mirrorBackslashSprite == null) mirrorBackslashSprite = CreateProceduralSprite(CellType.MirrorBackslash);
            if (goldSprite == null) goldSprite = CreateProceduralSprite(CellType.Gold);
        }

        public void InitializeGrid(int cols, int newRows)
        {
            this.columns = cols;
            this.rows = newRows;

            // Clear old visuals
            if (visualGrid != null)
            {
                for (int r = 0; r < visualGrid.GetLength(0); r++)
                {
                    for (int c = 0; c < visualGrid.GetLength(1); c++)
                    {
                        if (visualGrid[r, c] != null)
                        {
                            Destroy(visualGrid[r, c]);
                        }
                    }
                }
            }

            grid = new Cell[newRows, cols];
            visualGrid = new GameObject[newRows, cols];
            spriteRenderers = new SpriteRenderer[newRows, cols];
            visualOffsets = new Vector3[newRows, cols];
            wiggleCells = new bool[newRows, cols];

            for (int r = 0; r < newRows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    GameObject cellObj = new GameObject($"Cell_{r}_{c}");
                    cellObj.transform.SetParent(transform);
                    cellObj.transform.localPosition = GridToLocalPosition(r, c);

                    // Scale the cell GameObject dynamically to match the cellSize (default base size is 0.5f)
                    float scaleFactor = cellSize / 0.5f;
                    cellObj.transform.localScale = new Vector3(scaleFactor, scaleFactor, 1f);

                    SpriteRenderer sr = cellObj.AddComponent<SpriteRenderer>();
                    sr.sortingOrder = 1;

                    visualGrid[r, c] = cellObj;
                    spriteRenderers[r, c] = sr;
                    visualOffsets[r, c] = Vector3.zero;

                    grid[r, c] = new Cell
                    {
                        type = CellType.Empty,
                        gemValue = 0,
                        isFalling = false,
                        gridPos = new Vector2Int(c, r)
                    };
                }
            }

            if (smoothTerrainRenderer != null)
            {
                smoothTerrainRenderer.Initialize(newRows, cols, cellSize);
            }

            UpdateVisuals();
        }

        public void SetGrid(Cell[,] newGrid)
        {
            int newRows = newGrid.GetLength(0);
            int newCols = newGrid.GetLength(1);

            if (newRows != rows || newCols != columns)
            {
                InitializeGrid(newCols, newRows);
            }

            metalDoorPositions.Clear();
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    grid[r, c] = newGrid[r, c];
                    visualOffsets[r, c] = Vector3.zero; // Reset animation on level load
                    if (newGrid[r, c].type == CellType.MetalDoor)
                    {
                        metalDoorPositions.Add(new Vector2Int(c, r));
                    }
                }
            }

            if (smoothTerrainRenderer != null)
            {
                smoothTerrainRenderer.SyncGrid(grid);
            }

            UpdateVisuals();
        }

        public Cell GetCell(int r, int c)
        {
            if (IsValidCoords(r, c))
                return grid[r, c];
            return default;
        }

        public void OnTerrainChanged(int r, int c, CellType type)
        {
            if (smoothTerrainRenderer != null)
            {
                smoothTerrainRenderer.OnCellChanged(r, c, type);
            }
        }

        public void SetCell(int r, int c, Cell cell)
        {
            if (IsValidCoords(r, c))
            {
                grid[r, c] = cell;
                OnTerrainChanged(r, c, cell.type);
                UpdateCellVisual(r, c);

                if (cell.type == CellType.RadioactiveCrystal)
                {
                    EnsureRadioactiveTickerRunning();
                }
            }
        }

        public void SetCellType(int r, int c, CellType type)
        {
            if (IsValidCoords(r, c))
            {
                grid[r, c].type = type;
                int gv = 0;
                if (type == CellType.Diamond) gv = 10;
                else if (type == CellType.Crystal) gv = 20;
                else if (type == CellType.AncientCrystal) gv = 100;
                grid[r, c].gemValue = gv;
                if (type == CellType.Empty)
                {
                    grid[r, c].isFalling = false;
                }
                OnTerrainChanged(r, c, type);
                UpdateCellVisual(r, c);

                if (type == CellType.RadioactiveCrystal)
                {
                    EnsureRadioactiveTickerRunning();
                }
            }
        }

        public bool IsValidCoords(int r, int c)
        {
            return r >= 0 && r < rows && c >= 0 && c < columns;
        }

        public Vector3 GridToLocalPosition(int r, int c)
        {
            float x = (c - (columns - 1) / 2.0f) * cellSize;
            float y = -r * cellSize;
            return new Vector3(x, y, 0);
        }

        // Darkness mechanic (levels 81-90)
        private bool darknessEnabled = false;
        private Vector2Int playerGridPos;

        public void SetDarknessEnabled(bool enabled)
        {
            darknessEnabled = enabled;
        }

        public void SetPlayerPosition(Vector2Int pos)
        {
            playerGridPos = pos;
            if (darknessEnabled)
            {
                UpdateVisuals();
            }
        }

        public void UpdateVisuals()
        {
            if (grid == null) return;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    UpdateCellVisual(r, c);

                    // Reset visual position (no animation on full refresh)
                    if (visualGrid[r, c] != null)
                    {
                        visualGrid[r, c].transform.localPosition = GridToLocalPosition(r, c);
                        if (visualOffsets != null) visualOffsets[r, c] = Vector3.zero;
                    }

                    // Apply darkness mask
                    if (darknessEnabled && spriteRenderers[r, c] != null)
                    {
                        int dist = Mathf.Abs(r - playerGridPos.y) + Mathf.Abs(c - playerGridPos.x);
                        if (dist > 2)
                        {
                            spriteRenderers[r, c].enabled = false;
                        }
                    }
                }
            }
            RenderLasers();
        }

        private void UpdateCellVisual(int r, int c)
        {
            if (spriteRenderers == null || spriteRenderers[r, c] == null) return;

            SpriteRenderer sr = spriteRenderers[r, c];
            CellType type = grid[r, c].type;
            sr.color = Color.white; // Default reset color

            Sprite spriteToUse = null;
            if (spriteConfig != null)
            {
                spriteToUse = spriteConfig.GetSpriteForCellType(type);
            }

            if (spriteToUse == null)
            {
                spriteToUse = GetCachedSpriteFallback(type);
            }

            if (type == CellType.Exit)
            {
                sr.color = exitOpen ? Color.green : new Color(0.6f, 0.15f, 0.15f);
            }
            else if (type == CellType.TimedBlock)
            {
                int turnsLeft = grid[r, c].metadata;
                if (turnsLeft <= 1) sr.color = new Color(0.9f, 0.2f, 0.2f); // Red
                else if (turnsLeft == 2) sr.color = new Color(0.9f, 0.5f, 0.1f); // Orange
                else if (turnsLeft == 3) sr.color = new Color(0.9f, 0.9f, 0.1f); // Yellow
                else sr.color = new Color(0.2f, 0.6f, 0.9f); // Blue
            }
            else if (type == CellType.OneWayGate)
            {
                int gateDir = grid[r, c].metadata;
                if (gateDir == 0) sr.transform.localRotation = Quaternion.Euler(0, 0, 180); // Down
                else if (gateDir == 1) sr.transform.localRotation = Quaternion.identity; // Up
                else if (gateDir == 2) sr.transform.localRotation = Quaternion.Euler(0, 0, 90); // Left
                else if (gateDir == 3) sr.transform.localRotation = Quaternion.Euler(0, 0, 270); // Right
            }
            else
            {
                if (visualOffsets == null || visualOffsets[r, c] == Vector3.zero)
                {
                    sr.transform.localRotation = Quaternion.identity;
                }
            }

            if (type != CellType.Empty && spriteToUse != null && !type.IsDirt())
            {
                sr.sprite = spriteToUse;
                sr.enabled = true;

                // Adjust scale dynamically to match the grid cell size (cellSize)
                float spriteWidth = spriteToUse.rect.width / spriteToUse.pixelsPerUnit;
                float spriteHeight = spriteToUse.rect.height / spriteToUse.pixelsPerUnit;
                float scaleX = (spriteWidth > 0f) ? (cellSize / spriteWidth) : 1f;
                float scaleY = (spriteHeight > 0f) ? (cellSize / spriteHeight) : 1f;
                sr.transform.localScale = new Vector3(scaleX, scaleY, 1f);
            }
            else
            {
                sr.sprite = null;
                sr.enabled = false;
                float defaultScale = cellSize / 0.5f;
                sr.transform.localScale = new Vector3(defaultScale, defaultScale, 1f);
            }
        }

        private Sprite GetCachedSpriteFallback(CellType type)
        {
            switch (type)
            {
                case CellType.Dirt: return GetDirtSprite(0);
                case CellType.Dirt2: return GetDirtSprite(1);
                case CellType.Dirt3: return GetDirtSprite(2);
                case CellType.Dirt4: return GetDirtSprite(3);
                case CellType.Dirt5: return GetDirtSprite(4);
                case CellType.Dirt6: return GetDirtSprite(5);
                case CellType.Dirt7: return GetDirtSprite(6);
                case CellType.Dirt8: return GetDirtSprite(7);
                case CellType.Dirt9: return GetDirtSprite(8);
                case CellType.Dirt10: return GetDirtSprite(9);

                case CellType.Wall: return GetWallSprite(0);
                case CellType.Wall2: return GetWallSprite(1);
                case CellType.Wall3: return GetWallSprite(2);
                case CellType.Wall4: return GetWallSprite(3);
                case CellType.Wall5: return GetWallSprite(4);
                case CellType.Wall6: return GetWallSprite(5);
                case CellType.Wall7: return GetWallSprite(6);
                case CellType.Wall8: return GetWallSprite(7);
                case CellType.Wall9: return GetWallSprite(8);
                case CellType.Wall10: return GetWallSprite(9);

                case CellType.Diamond: return GetDiamondSprite(0);
                case CellType.Diamond2: return GetDiamondSprite(1);
                case CellType.Diamond3: return GetDiamondSprite(2);
                case CellType.Diamond4: return GetDiamondSprite(3);
                case CellType.Diamond5: return GetDiamondSprite(4);
                case CellType.Diamond6: return GetDiamondSprite(5);
                case CellType.Diamond7: return GetDiamondSprite(6);
                case CellType.Diamond8: return GetDiamondSprite(7);
                case CellType.Diamond9: return GetDiamondSprite(8);
                case CellType.Diamond10: return GetDiamondSprite(9);

                case CellType.Boulder: return GetBoulderSprite(0);
                case CellType.Boulder2: return GetBoulderSprite(1);
                case CellType.Boulder3: return GetBoulderSprite(2);
                case CellType.Boulder4: return GetBoulderSprite(3);
                case CellType.Boulder5: return GetBoulderSprite(4);
                case CellType.Boulder6: return GetBoulderSprite(5);
                case CellType.Boulder7: return GetBoulderSprite(6);
                case CellType.Boulder8: return GetBoulderSprite(7);
                case CellType.Boulder9: return GetBoulderSprite(8);
                case CellType.Boulder10: return GetBoulderSprite(9);

                case CellType.Exit: return exitSprite;
                case CellType.VaultKey: return vaultKeySprite;
                case CellType.TNT: return tntSprite;
                case CellType.Key: return keySprite;
                case CellType.Door: return doorSprite;
                case CellType.Ice: return iceSprite;
                case CellType.Crystal: return crystalSprite;
                case CellType.Magnet: return magnetSprite;
                case CellType.MetalDoor: return metalDoorSprite;
                case CellType.Lava: return lavaSprite;
                case CellType.CoolingStone: return coolingStoneSprite;
                case CellType.Portal: return portalSprite;
                case CellType.MovingBlock: return movingBlockSprite;
                case CellType.Gas: return gasSprite;
                case CellType.Darkness: return darknessSprite;
                case CellType.AncientCrystal: return ancientCrystalSprite;
                case CellType.PressurePlate: return pressurePlateSprite;
                case CellType.FallingFloor: return fallingFloorSprite;
                case CellType.OneWayGate: return oneWayGateSprite;
                case CellType.TimedBlock: return timedBlockSprite;
                default: return null;
            }
        }

        // Texture creation helpers
        // Texture creation helpers
        private Sprite CreateProceduralSprite(CellType type)
        {
            Texture2D tex = new Texture2D(32, 32);
            tex.filterMode = FilterMode.Point;
            Color[] colors = new Color[32 * 32];

            // Default clear (transparent)
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.clear;

            switch (type)
            {
                case CellType.Dirt:
                    // Dirt texture
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            Color c = new Color(0.42f, 0.26f, 0.12f); // Base brown
                            // Pebbles & sand noise
                            if ((x * 17 + y * 23) % 29 == 0) c = new Color(0.28f, 0.16f, 0.05f); // Dark pebble
                            else if ((x * 11 + y * 7) % 19 == 0) c = new Color(0.53f, 0.38f, 0.22f); // Light spec
                            else if ((x + y) % 13 == 0) c = new Color(0.35f, 0.22f, 0.08f); // Soil line
                            
                            // 1px dark border
                            if (x == 0 || x == 31 || y == 0 || y == 31)
                                c = new Color(0.2f, 0.12f, 0.04f);

                            colors[y * 32 + x] = c;
                        }
                    }
                    break;

                case CellType.Boulder:
                    // Shaded round rock
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            float dx = x - 15.5f;
                            float dy = y - 15.5f;
                            float dist = Mathf.Sqrt(dx * dx + dy * dy);
                            if (dist <= 14.5f)
                            {
                                if (dist > 13.5f)
                                {
                                    colors[y * 32 + x] = new Color(0.15f, 0.15f, 0.15f); // Dark border
                                }
                                else
                                {
                                    // 3D sphere lighting
                                    float lx = dx + 6f;
                                    float ly = dy - 6f;
                                    float ldist = Mathf.Sqrt(lx * lx + ly * ly);
                                    float factor = Mathf.Clamp01(1f - ldist / 20f); // Brightness at top-left
                                    Color c = Color.Lerp(new Color(0.3f, 0.3f, 0.3f), new Color(0.7f, 0.7f, 0.7f), factor);

                                    // Cracks
                                    if ((x * 5 + y * 3) % 27 == 0 && dist > 4f)
                                        c *= 0.6f;

                                    colors[y * 32 + x] = c;
                                }
                            }
                        }
                    }
                    break;

                case CellType.Diamond:
                    // Shiny blue gem
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            float dx = Mathf.Abs(x - 15.5f);
                            float dy = Mathf.Abs(y - 15.5f);
                            float dist = dx + dy;
                            if (dist <= 14f)
                            {
                                if (dist > 12.5f)
                                {
                                    colors[y * 32 + x] = new Color(0.0f, 0.3f, 0.3f); // Dark outline
                                }
                                else
                                {
                                    Color c = new Color(0.0f, 0.75f, 0.75f); // Cyan
                                    if (dx + dy < 4f && x < 15.5f && y > 15.5f)
                                    {
                                        c = Color.white; // Sparkle highlight
                                    }
                                    else if (x > 15.5f || y < 15.5f)
                                    {
                                        c = new Color(0.0f, 0.55f, 0.55f); // Shadow side
                                    }
                                    colors[y * 32 + x] = c;
                                }
                            }
                        }
                    }
                    break;

                case CellType.Wall:
                    // Dark brick wall
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            Color c = new Color(0.28f, 0.28f, 0.28f); // Brick base
                            
                            // Mortar lines (running bond)
                            if (y == 0 || y == 15 || y == 16 || y == 31 || x == 0 || x == 31 ||
                                (y < 16 && (x == 15 || x == 16)) ||
                                (y >= 16 && (x == 7 || x == 8 || x == 23 || x == 24)))
                            {
                                c = new Color(0.12f, 0.12f, 0.12f); // Mortar
                            }
                            else
                            {
                                // Brick texture & top light highlight
                                if ((y == 1 || y == 17) && x > 1 && x < 30)
                                    c = new Color(0.42f, 0.42f, 0.42f); // Highlight
                                else if ((x * 13 + y * 7) % 17 == 0)
                                    c *= 0.8f; // Noise
                            }
                            colors[y * 32 + x] = c;
                        }
                    }
                    break;

                case CellType.Exit:
                    // Portal gate archway
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            if (x < 5 || x > 26 || y < 4)
                            {
                                // Stone archway
                                colors[y * 32 + x] = new Color(0.3f, 0.3f, 0.3f);
                                if (x == 4 || x == 27 || y == 3)
                                    colors[y * 32 + x] = new Color(0.15f, 0.15f, 0.15f); // Border
                            }
                            else
                            {
                                // Green portal swirl
                                float dx = x - 15.5f;
                                float dy = y - 17.5f;
                                float d = Mathf.Sqrt(dx * dx + dy * dy);
                                float val = Mathf.Sin(d * 0.7f);
                                colors[y * 32 + x] = Color.Lerp(new Color(0.0f, 0.2f, 0.0f), new Color(0.2f, 0.9f, 0.2f), (val + 1f) * 0.5f);
                            }
                        }
                    }
                    break;

                case CellType.VaultKey:
                    // Golden key
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            // Draw key ring head at top-left
                            float ringDx = x - 9f;
                            float ringDy = y - 22f;
                            float ringD = Mathf.Sqrt(ringDx * ringDx + ringDy * ringDy);
                            bool isRing = ringD <= 5f && ringD >= 2f;

                            // Draw key shaft down-right
                            bool isShaft = (x - y == -13) && x >= 9 && x <= 22;

                            // Draw key teeth at bottom-right
                            bool isTeeth = (x >= 20 && x <= 22 && y >= 7 && y <= 9 && (x == 22 || y == 7 || y == 9));

                            if (isRing || isShaft || isTeeth)
                            {
                                Color gold = new Color(1.0f, 0.8f, 0.0f);
                                if (x - y == -13 && x == 15) gold = Color.white; // Golden shine
                                colors[y * 32 + x] = gold;
                            }
                        }
                    }
                    break;

                case CellType.TNT:
                    // Red dynamite bundles
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            if (x >= 5 && x <= 26 && y >= 4 && y <= 27)
                            {
                                Color c = new Color(0.85f, 0.15f, 0.15f); // Red
                                // Vertical cylinder borders
                                if (x == 5 || x == 12 || x == 19 || x == 26)
                                    c = Color.black;
                                // Yellow rope bands
                                else if (y == 8 || y == 9 || y == 22 || y == 23)
                                    c = new Color(0.9f, 0.9f, 0.1f);
                                // "TNT" text in the center
                                else if (y >= 13 && y <= 17)
                                {
                                    // Hardcoded text pixels for 'TNT'
                                    int relativeY = y - 13;
                                    int relativeX = x - 7;
                                    bool drawText = false;
                                    if (relativeX >= 0 && relativeX < 18)
                                    {
                                        if (relativeX < 5) drawText = (relativeY == 0 || relativeX == 2);
                                        else if (relativeX >= 6 && relativeX < 11) drawText = (relativeX == 6 || relativeX == 10 || relativeX - 6 == relativeY);
                                        else if (relativeX >= 12 && relativeX < 17) drawText = (relativeY == 0 || relativeX == 14);
                                    }
                                    if (drawText) c = Color.black;
                                }
                                colors[y * 32 + x] = c;
                            }
                            else if (x == 15 && y > 27)
                            {
                                colors[y * 32 + x] = new Color(0.9f, 0.9f, 0.1f); // Fuse
                            }
                        }
                    }
                    break;

                case CellType.Key:
                    // Small brass key
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            float headDx = x - 8f;
                            float headDy = y - 15.5f;
                            float headD = Mathf.Sqrt(headDx * headDx + headDy * headDy);
                            bool isHead = headD <= 4f && headD >= 1.5f;
                            bool isShaft = y == 15 && x >= 12 && x <= 24;
                            bool isTeeth = x >= 20 && x <= 24 && y >= 11 && y <= 14 && (x == 20 || x == 23 || y == 11);

                            if (isHead || isShaft || isTeeth)
                            {
                                colors[y * 32 + x] = new Color(0.95f, 0.75f, 0.2f); // Brass
                            }
                        }
                    }
                    break;

                case CellType.Door:
                    // Wooden planks door with metal fittings
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            Color c = new Color(0.48f, 0.32f, 0.15f); // Wood brown
                            // Plank borders
                            if (x == 0 || x == 31 || y == 0 || y == 31 || x == 10 || x == 21)
                            {
                                c = new Color(0.22f, 0.13f, 0.05f);
                            }
                            // Iron bands
                            else if ((y >= 5 && y <= 7) || (y >= 24 && y <= 26))
                            {
                                c = new Color(0.35f, 0.35f, 0.35f); // Metal grey
                                if (x == 6 || x == 16 || x == 25)
                                    c = Color.white; // Rivet dot
                            }
                            else if ((x * 7 + y * 13) % 15 == 0)
                            {
                                c *= 0.9f; // Wood grain noise
                            }
                            colors[y * 32 + x] = c;
                        }
                    }
                    break;

                case CellType.Ice:
                    // Shiny ice block
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            Color c = new Color(0.6f, 0.85f, 1.0f, 0.8f); // Base translucent blue
                            
                            // Highlight border
                            if (x == 1 || y == 30) c = new Color(0.9f, 0.95f, 1f, 0.9f);
                            else if (x == 30 || y == 1) c = new Color(0.4f, 0.7f, 0.9f, 0.8f);
                            // Diagonal shine
                            else if (Mathf.Abs((x - y) - 6) <= 1 || Mathf.Abs((x - y) + 8) <= 1)
                            {
                                c = new Color(1.0f, 1.0f, 1.0f, 0.95f); // White shine
                            }
                            colors[y * 32 + x] = c;
                        }
                    }
                    break;

                case CellType.Crystal:
                    // Purple crystal spikes
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            bool sp1 = y >= 4 && Mathf.Abs(x - 16f) <= (y - 4f) * 0.5f && x >= 8 && x <= 24;
                            bool sp2 = y >= 11 && Mathf.Abs(x - 9f) <= (y - 11f) * 0.4f && x >= 3 && x <= 15;
                            bool sp3 = y >= 9 && Mathf.Abs(x - 23f) <= (y - 9f) * 0.4f && x >= 17 && x <= 29;

                            if (sp1 || sp2 || sp3)
                            {
                                Color c = new Color(0.8f, 0.15f, 0.8f); // Violet
                                if (x == 16 || x == 9 || x == 23) c = Color.white; // Crystal ridge
                                else if (x < 16 && sp1) c = new Color(0.95f, 0.35f, 0.95f);
                                else if (x < 9 && sp2) c = new Color(0.95f, 0.35f, 0.95f);
                                else if (x < 23 && sp3) c = new Color(0.95f, 0.35f, 0.95f);
                                else c = new Color(0.55f, 0.05f, 0.55f); // Shadow side

                                colors[y * 32 + x] = c;
                            }
                        }
                    }
                    break;

                case CellType.Magnet:
                    // Horseshoe magnet
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            float dx = x - 15.5f;
                            float dy = y - 13.5f;
                            float dist = Mathf.Sqrt(dx * dx + dy * dy);
                            if (dist <= 12f && dist >= 5f && y <= 25)
                            {
                                Color c = new Color(0.8f, 0.1f, 0.1f); // Red
                                if (dx > 0 && y > 13)
                                    c = new Color(0.1f, 0.3f, 0.8f); // Blue
                                if (y >= 22)
                                    c = new Color(0.75f, 0.75f, 0.75f); // Silver

                                colors[y * 32 + x] = c;
                            }
                        }
                    }
                    break;

                case CellType.MetalDoor:
                    // Steel door with bolts and bars
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            Color c = new Color(0.38f, 0.38f, 0.42f); // Steel grey
                            if (x == 0 || x == 31 || y == 0 || y == 31)
                            {
                                c = new Color(0.2f, 0.2f, 0.22f); // Dark border
                            }
                            else if (Mathf.Abs(x - y) <= 1 || Mathf.Abs((31 - x) - y) <= 1)
                            {
                                c = new Color(0.5f, 0.5f, 0.55f); // Light metal bar
                            }
                            else if ((x == 4 || x == 27) && (y == 4 || y == 27))
                            {
                                c = Color.white; // Bolt sparkle
                            }
                            colors[y * 32 + x] = c;
                        }
                    }
                    break;

                case CellType.Lava:
                    // Flowing hot magma
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            float noise = Mathf.Sin(x * 0.4f) * Mathf.Cos(y * 0.4f);
                            Color c = Color.Lerp(new Color(0.8f, 0.1f, 0.0f), new Color(1.0f, 0.45f, 0.0f), (noise + 1f) * 0.5f);
                            if ((x * 9 + y * 17) % 23 == 0)
                                c = new Color(1.0f, 0.85f, 0.0f);
                            colors[y * 32 + x] = c;
                        }
                    }
                    break;

                case CellType.CoolingStone:
                    // Frozen obsidian
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            float dx = x - 15.5f;
                            float dy = y - 15.5f;
                            float dist = Mathf.Sqrt(dx * dx + dy * dy);
                            if (dist <= 14.5f)
                            {
                                Color c = new Color(0.18f, 0.18f, 0.22f); // Obsidian base
                                if ((x * 7 - y * 3) % 19 == 0 || dist < 3f)
                                {
                                    c = new Color(0.4f, 0.8f, 1.0f); // Ice veins
                                }
                                else if (dist > 13f)
                                {
                                    c = new Color(0.1f, 0.1f, 0.12f); // Border
                                }
                                colors[y * 32 + x] = c;
                            }
                        }
                    }
                    break;

                case CellType.Portal:
                    // Vortex spiral
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            float dx = x - 15.5f;
                            float dy = y - 15.5f;
                            float dist = Mathf.Sqrt(dx * dx + dy * dy);
                            if (dist <= 15f)
                            {
                                float angle = Mathf.Atan2(dy, dx);
                                float spiral = Mathf.Sin(angle * 3f + dist * 0.5f);
                                Color c = Color.Lerp(new Color(0.15f, 0.0f, 0.3f), new Color(0.8f, 0.0f, 0.8f), (spiral + 1f) * 0.5f);
                                if (dist < 4f) c = Color.white; // Portal center
                                colors[y * 32 + x] = c;
                            }
                        }
                    }
                    break;

                case CellType.MovingBlock:
                    // Wood crate with arrows
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            Color c = new Color(0.55f, 0.4f, 0.2f); // Dark wood
                            if (x == 0 || x == 31 || y == 0 || y == 31)
                            {
                                c = new Color(0.3f, 0.2f, 0.1f);
                            }
                            else if (Mathf.Abs(x - y) <= 1 || Mathf.Abs((31 - x) - y) <= 1)
                            {
                                c = new Color(0.42f, 0.3f, 0.15f);
                            }
                            colors[y * 32 + x] = c;
                        }
                    }
                    break;

                case CellType.Gas:
                    // Toxic green cloud
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            float dx = x - 15.5f;
                            float dy = y - 15.5f;
                            float dist = Mathf.Sqrt(dx * dx + dy * dy);
                            if (dist <= 14f)
                            {
                                float gVal = Mathf.Sin(x * 0.5f) * Mathf.Cos(y * 0.5f);
                                if (gVal > -0.2f)
                                {
                                    colors[y * 32 + x] = new Color(0.0f, 0.85f, 0.2f, 0.5f);
                                    if (gVal > 0.4f) colors[y * 32 + x] = new Color(0.8f, 1.0f, 0.4f, 0.7f); // Toxic highlights
                                }
                            }
                        }
                    }
                    break;

                case CellType.Darkness:
                    // Solid black
                    for (int i = 0; i < colors.Length; i++) colors[i] = Color.black;
                    break;

                case CellType.AncientCrystal:
                    // Golden ancient crystal
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            bool crown = y >= 6 && Mathf.Abs(x - 16f) <= (y - 6f) * 0.6f && x >= 6 && x <= 26;
                            if (crown)
                            {
                                Color gold = new Color(1.0f, 0.84f, 0.0f); // Gold
                                if (x == 16 || x == 10 || x == 22)
                                    gold = Color.white; // Gold shimmer
                                else if (x > 16)
                                    gold = new Color(0.8f, 0.6f, 0.0f); // Gold shadow
                                colors[y * 32 + x] = gold;
                            }
                        }
                    }
                    break;

                case CellType.PressurePlate:
                    // Pressure plate base + button
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            if (x >= 4 && x <= 27 && y >= 4 && y <= 27)
                            {
                                colors[y * 32 + x] = new Color(0.5f, 0.5f, 0.5f); // Plate grey
                                if (x == 4 || x == 27 || y == 4 || y == 27)
                                    colors[y * 32 + x] = new Color(0.3f, 0.3f, 0.3f); // Dark rim

                                float btnDx = x - 15.5f;
                                float btnDy = y - 15.5f;
                                float btnD = Mathf.Sqrt(btnDx * btnDx + btnDy * btnDy);
                                if (btnD <= 5f)
                                {
                                    colors[y * 32 + x] = new Color(0.9f, 0.15f, 0.15f); // Red button
                                    if (btnD <= 2f) colors[y * 32 + x] = Color.white; // Sparkle
                                }
                            }
                        }
                    }
                    break;

                case CellType.FallingFloor:
                    // Crumbling planks
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            Color c = new Color(0.5f, 0.3f, 0.12f); // Old wood brown
                            if (y == 0 || y == 31 || y == 10 || y == 21)
                            {
                                c = new Color(0.2f, 0.1f, 0.05f);
                            }
                            else if (Mathf.Abs(x - y) == 5 || (x + y == 20 && x > 5 && x < 15))
                            {
                                c = Color.clear; // Hole
                            }
                            colors[y * 32 + x] = c;
                        }
                    }
                    break;

                case CellType.OneWayGate:
                    // Arrow Gate base + Ok
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            if (x < 4 || x > 27 || y < 4 || y > 27)
                            {
                                colors[y * 32 + x] = new Color(0.7f, 0.4f, 0.0f); // Orange framework
                            }
                            else
                            {
                                bool isShaft = x >= 14 && x <= 18 && y >= 6 && y <= 21;
                                bool isHead = y >= 17 && y <= 24 && Mathf.Abs(x - 16f) <= (24f - y);
                                if (isShaft || isHead)
                                {
                                    colors[y * 32 + x] = new Color(1.0f, 0.95f, 0.0f); // Yellow
                                }
                            }
                        }
                    }
                    break;

                case CellType.TimedBlock:
                    // Purplish block with hourglass
                    for (int y = 0; y < 32; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            Color c = new Color(0.38f, 0.38f, 0.58f); // Purplish blue base
                            if (x == 0 || x == 31 || y == 0 || y == 31)
                            {
                                c = new Color(0.2f, 0.2f, 0.3f);
                            }
                            else
                            {
                                float hx = Mathf.Abs(x - 15.5f);
                                float hy = Mathf.Abs(y - 15.5f);
                                if (hy <= 8f && hx <= (9f - hy) * 0.8f && hy >= 2f)
                                {
                                    c = new Color(0.9f, 0.9f, 0.9f); // Sand
                                }
                            }
                            colors[y * 32 + x] = c;
                        }
                    }
                    break;

                default:
                    for (int i = 0; i < colors.Length; i++) colors[i] = Color.black;
                    break;
            }

            tex.SetPixels(colors);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 64f);
        }

        private Coroutine radioactiveTickerCoroutine;

        public void EnsureRadioactiveTickerRunning()
        {
            if (radioactiveTickerCoroutine == null)
            {
                radioactiveTickerCoroutine = StartCoroutine(RadioactiveTicker());
            }
        }

        private System.Collections.IEnumerator RadioactiveTicker()
        {
            while (true)
            {
                bool anyCrystals = false;
                int rows = Rows;
                int cols = Columns;

                var crystals = new System.Collections.Generic.List<Vector2Int>();
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        if (GetCell(r, c).type == CellType.RadioactiveCrystal)
                        {
                            crystals.Add(new Vector2Int(c, r));
                            anyCrystals = true;
                        }
                    }
                }

                if (!anyCrystals)
                {
                    radioactiveTickerCoroutine = null;
                    yield break;
                }

                foreach (var pos in crystals)
                {
                    Cell cell = GetCell(pos.y, pos.x);
                    if (cell.type == CellType.RadioactiveCrystal)
                    {
                        cell.metadata--;
                        if (cell.metadata <= 0)
                        {
                            ChainReactionSolver.ExplodeRadioactive(this, pos.y, pos.x);
                        }
                        else
                        {
                            // Trigger the base SetCell directly to avoid infinite recursive EnsureRadioactiveTickerRunning checks
                            grid[pos.y, pos.x] = cell;
                            OnTerrainChanged(pos.y, pos.x, cell.type);
                            UpdateCellVisual(pos.y, pos.x);
                        }
                    }
                }

                UpdateVisuals();
                yield return new UnityEngine.WaitForSeconds(1.0f);
            }
        }

        private List<LineRenderer> laserLineRenderers = new List<LineRenderer>();

        public void RenderLasers()
        {
            var paths = LaserSolver.ActiveLaserPaths;
            var colors = LaserSolver.ActiveLaserColors;

            while (laserLineRenderers.Count < paths.Count)
            {
                GameObject go = new GameObject("LaserBeam_" + laserLineRenderers.Count);
                go.transform.SetParent(transform);
                go.transform.localPosition = Vector3.zero;
                go.transform.localScale = Vector3.one;

                LineRenderer lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.startWidth = cellSize * 0.15f;
                lr.endWidth = cellSize * 0.15f;
                lr.positionCount = 0;
                lr.sortingOrder = 10; // Draw on top of cells

                lr.material = new Material(Shader.Find("Sprites/Default"));
                laserLineRenderers.Add(lr);
            }

            for (int i = 0; i < laserLineRenderers.Count; i++)
            {
                if (i < paths.Count)
                {
                    laserLineRenderers[i].gameObject.SetActive(true);
                    var path = paths[i];
                    laserLineRenderers[i].positionCount = path.Count;
                    laserLineRenderers[i].SetPositions(path.ToArray());

                    Color col = Color.red;
                    if (colors[i] == LaserColor.Blue) col = Color.cyan;
                    else if (colors[i] == LaserColor.Green) col = Color.green;

                    laserLineRenderers[i].startColor = col;
                    laserLineRenderers[i].endColor = col;
                }
                else
                {
                    laserLineRenderers[i].gameObject.SetActive(false);
                }
            }
        }
    }
}
