using System;
using System.Collections;
using UnityEngine;
using KaziCevheri.Grid;
using KaziCevheri.Merge;

namespace KaziCevheri.Core
{
    public class PlayerCharacter : MonoBehaviour
    {
        public static event Action OnPlayerCrushed;
        public static event Action OnPlayerReachedExit;
        public static event Action<int> OnDiamondsDirectlyCollected;
        public static event Action OnTNTExploded;
        public static event Action OnPlayerAttemptExit;

        [Header("Settings")]
        [SerializeField] private float moveSpeed = 12f;
        public float MoveSpeed => moveSpeed;
        [SerializeField] private Sprite playerSprite;

        private Vector2Int gridPos;
        private Vector3 targetLocalPos;
        private GridSystem gridSystem;
        private SpriteRenderer spriteRenderer;
        private bool isMoving = false;

        private int levelKeys = 0;
        private int gasStepsLeft = 10;
        private bool hasGasTimer = false;
        private bool showContinuePopup = false;
        private GameObject dynamicPopupGo;

        public Vector2Int GridPos => gridPos;
        public bool IsMoving => isMoving;
        public bool HasGasTimer => hasGasTimer;
        public int GasStepsLeft => gasStepsLeft;
        public Sprite PlayerSprite => playerSprite;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }

            if (playerSprite == null)
            {
                var spriteConfig = Resources.Load<GameSpriteConfig>("GameSpriteConfig");
                if (spriteConfig != null)
                {
                    playerSprite = spriteConfig.playerSprite;
                }
            }

            if (playerSprite != null)
            {
                spriteRenderer.sprite = playerSprite;
            }
            else
            {
                spriteRenderer.sprite = CreatePlayerSprite();
                spriteRenderer.color = Color.yellow; // Distinct yellow character fallback
            }
            spriteRenderer.sortingOrder = 5;
        }

        public void Initialize(GridSystem grid, Vector2Int startPos)
        {
            gridSystem = grid;
            gridPos = startPos;
            targetLocalPos = gridSystem.GridToLocalPosition(gridPos.y, gridPos.x);
            transform.localPosition = targetLocalPos;

            // Grid hücre boyutuna göre oyuncu karakterini otomatik ölçeklendiriyoruz
            if (spriteRenderer != null && spriteRenderer.sprite != null)
            {
                Sprite s = spriteRenderer.sprite;
                float spriteWidth = s.rect.width / s.pixelsPerUnit;
                float spriteHeight = s.rect.height / s.pixelsPerUnit;

                float scaleX = (spriteWidth > 0f) ? (gridSystem.CellSize / spriteWidth) : 1f;
                float scaleY = (spriteHeight > 0f) ? (gridSystem.CellSize / spriteHeight) : 1f;

                transform.localScale = new Vector3(scaleX, scaleY, 1f);
            }
            else
            {
                float scaleFactor = gridSystem.CellSize / 0.5f;
                transform.localScale = new Vector3(scaleFactor, scaleFactor, 1f);
            }

            isMoving = false;
            gameObject.SetActive(true);
            if (spriteRenderer != null) spriteRenderer.enabled = true;
            levelKeys = 0;
            showContinuePopup = false;
            if (dynamicPopupGo != null) Destroy(dynamicPopupGo);
            Time.timeScale = 1f;

            int currentLevel = SaveManager.Instance.Progress.currentShaftIndex;
            if (currentLevel >= 71 && currentLevel <= 80)
            {
                hasGasTimer = true;
                gasStepsLeft = 10;
            }
            else
            {
                hasGasTimer = false;
            }
        }

        private void Update()
        {
            // Sabit hızda hareket için MoveTowards kullanıyoruz (Lerp'in yavaşlama kıvrımı yok)
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, targetLocalPos, Time.deltaTime * moveSpeed);
            
            if (Vector3.Distance(transform.localPosition, targetLocalPos) < 0.001f)
            {
                transform.localPosition = targetLocalPos;
                isMoving = false;
            }
            else
            {
                isMoving = true;
            }
        }

        public bool TryMoveOrDig(int dirX, int dirY, out bool dug)
        {
            dug = false;
            if (gridSystem == null || !spriteRenderer.enabled || showContinuePopup) return false;

            Vector2Int targetPos = gridPos + new Vector2Int(dirX, dirY);

            if (!gridSystem.IsValidCoords(targetPos.y, targetPos.x))
                return false;

            Cell targetCell = gridSystem.GetCell(targetPos.y, targetPos.x);

            // Cannot move through Walls, Ice, closed Doors/MetalDoors, TimedBlocks, or MovingBlocks
            if (targetCell.type.IsWall() || targetCell.type == CellType.Ice || targetCell.type == CellType.MetalDoor || targetCell.type == CellType.TimedBlock || targetCell.type == CellType.MovingBlock)
                return false;

            // Boulder & CoolingStone Pushing: only horizontal if space behind is Empty
            if (targetCell.type.IsBoulder() || targetCell.type == CellType.CoolingStone)
            {
                if (dirX != 0 && dirY == 0) // Horizontal push
                {
                    Vector2Int behindPos = targetPos + new Vector2Int(dirX, 0);
                    if (gridSystem.IsValidCoords(behindPos.y, behindPos.x))
                    {
                        Cell behindCell = gridSystem.GetCell(behindPos.y, behindPos.x);
                        if (behindCell.type == CellType.Empty)
                        {
                            // Animate boulder/coolingstone movement
                            gridSystem.AnimateCellMove(targetPos.y, targetPos.x, behindPos.y, behindPos.x);
                            // Move cell type in grid
                            gridSystem.SetCellType(behindPos.y, behindPos.x, targetCell.type);
                            gridSystem.SetCellType(targetPos.y, targetPos.x, CellType.Empty);
                            
                            // Target position is now Empty, player can move in
                            targetCell = gridSystem.GetCell(targetPos.y, targetPos.x);
                            dug = false;
                        }
                        else return false;
                    }
                    else return false;
                }
                else return false;
            }

            int moveDir = (dirY == 1) ? 0 : (dirY == -1) ? 1 : (dirX == -1) ? 2 : 3;

            // OneWayGate entering restriction
            if (targetCell.type == CellType.OneWayGate)
            {
                if (targetCell.metadata != moveDir) return false;
            }

            // OneWayGate exiting restriction
            Cell currentCell = gridSystem.GetCell(gridPos.y, gridPos.x);
            if (currentCell.type == CellType.OneWayGate)
            {
                if (currentCell.metadata != moveDir) return false;
            }

            if (targetCell.type == CellType.Door)
            {
                if (levelKeys > 0)
                {
                    levelKeys--;
                    gridSystem.SetCellType(targetPos.y, targetPos.x, CellType.Empty);
                    dug = true;
                }
                else
                {
                    return false;
                }
            }

            // Gas timer step count
            if (hasGasTimer)
            {
                gasStepsLeft--;
                Debug.Log($"Gas steps remaining: {gasStepsLeft}");
                if (gasStepsLeft <= 0)
                {
                    Crush();
                    return false;
                }
            }

            if (targetCell.type.IsDirt() || targetCell.type.IsDiamond() || targetCell.type == CellType.VaultKey || 
                targetCell.type == CellType.Key || targetCell.type == CellType.Crystal || targetCell.type == CellType.TNT ||
                targetCell.type == CellType.CrystalEnergy || targetCell.type == CellType.AncientPart || 
                targetCell.type == CellType.SecretCapsule || targetCell.type == CellType.RadioactiveCrystal)
            {
                dug = true;

                if (targetCell.type.IsDirt())
                {
                    var terrainRenderer = gridSystem.SmoothTerrainRenderer;
                    if (terrainRenderer != null)
                    {
                        var config = terrainRenderer.StyleConfig;
                        var style = config != null ? config.GetStyleForCellType(targetCell.type) : null;
                        Vector3 dirV = new Vector3(dirX, -dirY, 0f);
                        Vector3 spawnPos = transform.position + dirV * (gridSystem.CellSize * 0.5f);

                        if (style != null && style.destructionEffect != null)
                        {
                            GameObject effectGo = Instantiate(style.destructionEffect, spawnPos, Quaternion.identity);
                            Destroy(effectGo, 2f);
                        }
                        else
                        {
                            Color pColor = style != null ? style.fillColor : new Color(0.45f, 0.3f, 0.15f, 1f);
                            terrainRenderer.SpawnDigParticles(spawnPos, pColor);
                        }
                    }

                    // Try spawning loot in adjacent empty or dirt cell
                    TrySpawnExcavationLoot(targetPos);
                }
                
                if (targetCell.type.IsDiamond())
                {
                    OnDiamondsDirectlyCollected?.Invoke(1);
                }
                else if (targetCell.type == CellType.Crystal)
                {
                    OnDiamondsDirectlyCollected?.Invoke(2);
                }
                else if (targetCell.type == CellType.VaultKey)
                {
                    SaveManager.Instance.Progress.totalKeys += 1;
                    SaveManager.Instance.SaveProgress();
                }
                else if (targetCell.type == CellType.Key)
                {
                    levelKeys++;
                }
                else if (targetCell.type == CellType.TNT)
                {
                    gridSystem.SetCellType(targetPos.y, targetPos.x, CellType.Empty);
                    ExplodeTNTAt(targetPos.y, targetPos.x);
                    OnTNTExploded?.Invoke();
                    return true;
                }
                else if (targetCell.type == CellType.CrystalEnergy)
                {
                    SaveManager.Instance.Progress.totalGems += 2;
                    SaveManager.Instance.SaveProgress();
                }
                else if (targetCell.type == CellType.AncientPart)
                {
                    SaveManager.Instance.Progress.collectedAncientParts++;
                    if (SaveManager.Instance.Progress.collectedAncientParts >= 3)
                    {
                        SaveManager.Instance.Progress.collectedAncientParts = 0;
                        if (UnityEngine.Random.value < 0.5f)
                        {
                            SaveManager.Instance.Progress.magnetForceUpgradeLevel++;
                            Debug.Log($"Magnet Upgrade Level Up! Now Level: {SaveManager.Instance.Progress.magnetForceUpgradeLevel}");
                        }
                        else
                        {
                            SaveManager.Instance.Progress.laserCapacityUpgradeLevel++;
                            Debug.Log($"Laser Capacity Level Up! Now Level: {SaveManager.Instance.Progress.laserCapacityUpgradeLevel}");
                        }
                    }
                    SaveManager.Instance.SaveProgress();
                }
                else if (targetCell.type == CellType.SecretCapsule)
                {
                    OpenSecretCapsule(targetPos.y, targetPos.x);
                }
                else if (targetCell.type == CellType.RadioactiveCrystal)
                {
                    SaveManager.Instance.Progress.totalGems += 5;
                    SaveManager.Instance.SaveProgress();
                }

                gridSystem.SetCellType(targetPos.y, targetPos.x, CellType.Empty);
            }

            // Portal teleportation check — re-read cell (struct copy may be stale after dig)
            Cell freshTargetCell = gridSystem.GetCell(targetPos.y, targetPos.x);
            if (freshTargetCell.type == CellType.Portal)
            {
                Vector2Int portalDest = targetPos;
                bool foundPortal = false;
                for (int r = 0; r < gridSystem.Rows; r++)
                {
                    for (int c = 0; c < gridSystem.Columns; c++)
                    {
                        if ((r != targetPos.y || c != targetPos.x))
                        {
                            Cell candidate = gridSystem.GetCell(r, c);
                            if (candidate.type == CellType.Portal
                                && candidate.portalId == freshTargetCell.portalId)
                            {
                                portalDest = new Vector2Int(c, r);
                                foundPortal = true;
                                break;
                            }
                        }
                    }
                    if (foundPortal) break;
                }
                targetPos = portalDest;
            }

            // Lava collision check
            if (targetCell.type == CellType.Lava)
            {
                Crush();
                return false;
            }

            // Check if former cell was FallingFloor
            Cell currentCellBeforeMove = gridSystem.GetCell(gridPos.y, gridPos.x);
            bool wasOnFallingFloor = (currentCellBeforeMove.type == CellType.FallingFloor);
            Vector2Int formerPos = gridPos;

            // Move player to target empty cell
            gridPos = targetPos;
            targetLocalPos = gridSystem.GridToLocalPosition(gridPos.y, gridPos.x);
            isMoving = true;

            // Crumble FallingFloor behind player immediately
            if (wasOnFallingFloor)
            {
                gridSystem.SetCellType(formerPos.y, formerPos.x, CellType.Empty);
            }

            // --- Phase 2: Magnet Passive ---
            if (MergeBoard.Instance != null && MergeBoard.Instance.HasMasterMagnet())
            {
                int magnetCollectedCount = 0;
                int radius = 2; // Auto-collect diamonds in 2-cell radius (Magnet Tier 5)

                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (dx == 0 && dy == 0) continue; // Skip own cell

                        Vector2Int checkPos = gridPos + new Vector2Int(dx, dy);
                        if (gridSystem.IsValidCoords(checkPos.y, checkPos.x))
                        {
                            Cell c = gridSystem.GetCell(checkPos.y, checkPos.x);
                            if (c.type.IsDiamond())
                            {
                                gridSystem.SetCellType(checkPos.y, checkPos.x, CellType.Empty);
                                magnetCollectedCount++;
                            }
                        }
                    }
                }

                if (magnetCollectedCount > 0)
                {
                    OnDiamondsDirectlyCollected?.Invoke(magnetCollectedCount);
                    Debug.Log($"Magnet auto-collected {magnetCollectedCount} diamonds in 2-cell radius.");
                }
            }

            // Check if player is at exit — controller decides if allowed
            if (targetCell.type == CellType.Exit)
            {
                OnPlayerAttemptExit?.Invoke();
            }

            return true;
        }

        public void ExplodeTNTAt(int r, int c)
        {
            int radius = 1;
            gridSystem.SetCellType(r, c, CellType.Empty);
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    Vector2Int targetPos = new Vector2Int(c + dx, r + dy);
                    if (gridSystem.IsValidCoords(targetPos.y, targetPos.x))
                    {
                        Cell cell = gridSystem.GetCell(targetPos.y, targetPos.x);
                        if (cell.type.IsDirt() || cell.type.IsBoulder() || cell.type == CellType.Ice)
                        {
                            gridSystem.SetCellType(targetPos.y, targetPos.x, CellType.Empty);
                        }
                        else if (cell.type == CellType.TNT)
                        {
                            ExplodeTNTAt(targetPos.y, targetPos.x);
                        }
                        else if (cell.type == CellType.Crystal)
                        {
                            gridSystem.SetCellType(targetPos.y, targetPos.x, CellType.Empty);
                            OnDiamondsDirectlyCollected?.Invoke(2);
                        }
                    }
                }
            }
        }

        // --- Phase 2: TNT Explosion Gameplay ---
        public bool UseTNT()
        {
            if (gridSystem == null) return false;

            if (MergeBoard.Instance == null || !MergeBoard.Instance.HasTNT())
            {
                Debug.LogWarning("No TNT available on merge board!");
                return false;
            }

            // Consume TNT
            MergeBoard.Instance.ConsumeTNT();

            // Determine radius (Master TNT gets radius 2, normal gets radius 1)
            int radius = MergeBoard.Instance.HasMasterTNT() ? 2 : 1;
            Debug.Log($"<color=orange>TNT Exploding! Radius: {radius}</color>");

            int clearedCount = 0;

            // Clear dirt & boulders around player
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    Vector2Int targetPos = gridPos + new Vector2Int(dx, dy);
                    if (gridSystem.IsValidCoords(targetPos.y, targetPos.x))
                    {
                        Cell cell = gridSystem.GetCell(targetPos.y, targetPos.x);
                        if (cell.type.IsDirt() || cell.type.IsBoulder())
                        {
                            gridSystem.SetCellType(targetPos.y, targetPos.x, CellType.Empty);
                            clearedCount++;
                        }
                    }
                }
            }

            Debug.Log($"TNT cleared {clearedCount} dirt/boulder cells.");

            // Notify PrototypeController to run gravity resolver
            OnTNTExploded?.Invoke();

            return true;
        }

        // Trigger crush behavior
        public void Crush()
        {
            Debug.Log("<color=red><b>Player Crushed!</b></color>");
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            isMoving = false;
            
            if (KaziCevheri.Monetization.AdManager.Instance != null)
            {
                showContinuePopup = true;
                Time.timeScale = 0f;
                ShowUIDeathPopup();
            }
            else
            {
                OnPlayerCrushed?.Invoke();
            }
        }

        private void ShowUIDeathPopup()
        {
            if (dynamicPopupGo != null) Destroy(dynamicPopupGo);

            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasGo = new GameObject("Canvas");
                canvas = canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
                canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }

            dynamicPopupGo = new GameObject("DeathPopupPanel");
            dynamicPopupGo.transform.SetParent(canvas.transform, false);
            
            var rect = dynamicPopupGo.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(340, 180);

            var bgImage = dynamicPopupGo.AddComponent<UnityEngine.UI.Image>();
            bgImage.color = new Color(0.15f, 0.12f, 0.2f, 0.95f);

            GameObject titleGo = new GameObject("Title");
            titleGo.transform.SetParent(dynamicPopupGo.transform, false);
            var titleTxt = titleGo.AddComponent<UnityEngine.UI.Text>();
            titleTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleTxt.text = "BÖLÜM BAŞARISIZ!";
            titleTxt.fontSize = 20;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.color = Color.red;
            var titleRect = titleGo.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.5f, 1f);
            titleRect.anchorMax = new Vector2(0.5f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0, -15);
            titleRect.sizeDelta = new Vector2(300, 30);

            GameObject descGo = new GameObject("Desc");
            descGo.transform.SetParent(dynamicPopupGo.transform, false);
            var descTxt = descGo.AddComponent<UnityEngine.UI.Text>();
            descTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            descTxt.text = "Karakteriniz ezildi veya lavda yandı.\nDevam etmek ister misiniz?";
            descTxt.fontSize = 14;
            descTxt.alignment = TextAnchor.MiddleCenter;
            descTxt.color = Color.white;
            var descRect = descGo.GetComponent<RectTransform>();
            descRect.anchorMin = new Vector2(0.5f, 0.5f);
            descRect.anchorMax = new Vector2(0.5f, 0.5f);
            descRect.pivot = new Vector2(0.5f, 0.5f);
            descRect.anchoredPosition = new Vector2(0, -10);
            descRect.sizeDelta = new Vector2(320, 50);

            GameObject btnReviveGo = new GameObject("ButtonRevive");
            btnReviveGo.transform.SetParent(dynamicPopupGo.transform, false);
            var btnReviveImg = btnReviveGo.AddComponent<UnityEngine.UI.Image>();
            btnReviveImg.color = new Color(0.3f, 0.25f, 0.4f);
            var btnRevive = btnReviveGo.AddComponent<UnityEngine.UI.Button>();
            var btnReviveRect = btnReviveGo.GetComponent<RectTransform>();
            btnReviveRect.anchorMin = new Vector2(0.5f, 0f);
            btnReviveRect.anchorMax = new Vector2(0.5f, 0f);
            btnReviveRect.pivot = new Vector2(0.5f, 0f);
            btnReviveRect.anchoredPosition = new Vector2(0, 45);
            btnReviveRect.sizeDelta = new Vector2(260, 32);

            GameObject btnReviveTxtGo = new GameObject("Text");
            btnReviveTxtGo.transform.SetParent(btnReviveGo.transform, false);
            var btnReviveTxt = btnReviveTxtGo.AddComponent<UnityEngine.UI.Text>();
            btnReviveTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            btnReviveTxt.text = "🎬 Reklam İzle ve Devam Et";
            btnReviveTxt.fontSize = 14;
            btnReviveTxt.fontStyle = FontStyle.Bold;
            btnReviveTxt.alignment = TextAnchor.MiddleCenter;
            btnReviveTxt.color = Color.yellow;
            var btnReviveTxtRect = btnReviveTxtGo.GetComponent<RectTransform>();
            btnReviveTxtRect.anchorMin = Vector2.zero;
            btnReviveTxtRect.anchorMax = Vector2.one;
            btnReviveTxtRect.sizeDelta = Vector2.zero;

            btnRevive.onClick.AddListener(() =>
            {
                Destroy(dynamicPopupGo);
                showContinuePopup = false;
                KaziCevheri.Monetization.AdManager.Instance.ShowRewardedAd(
                    KaziCevheri.Monetization.AdPlacement.RewardedContinue,
                    onCompleted: () =>
                    {
                        Time.timeScale = 1f;
                        if (spriteRenderer != null) spriteRenderer.enabled = true;
                        if (gridSystem != null)
                        {
                            gridSystem.SetCellType(gridPos.y, gridPos.x, CellType.Empty);
                        }
                        Debug.Log("<color=green><b>Player Revived via Rewarded Continue!</b></color>");
                    },
                    onFailed: () =>
                    {
                        Time.timeScale = 1f;
                        OnPlayerCrushed?.Invoke();
                    }
                );
            });

            GameObject btnRestartGo = new GameObject("ButtonRestart");
            btnRestartGo.transform.SetParent(dynamicPopupGo.transform, false);
            var btnRestartImg = btnRestartGo.AddComponent<UnityEngine.UI.Image>();
            btnRestartImg.color = new Color(0.4f, 0.15f, 0.15f);
            var btnRestart = btnRestartGo.AddComponent<UnityEngine.UI.Button>();
            var btnRestartRect = btnRestartGo.GetComponent<RectTransform>();
            btnRestartRect.anchorMin = new Vector2(0.5f, 0f);
            btnRestartRect.anchorMax = new Vector2(0.5f, 0f);
            btnRestartRect.pivot = new Vector2(0.5f, 0f);
            btnRestartRect.anchoredPosition = new Vector2(0, 10);
            btnRestartRect.sizeDelta = new Vector2(260, 28);

            GameObject btnRestartTxtGo = new GameObject("Text");
            btnRestartTxtGo.transform.SetParent(btnRestartGo.transform, false);
            var btnRestartTxt = btnRestartTxtGo.AddComponent<UnityEngine.UI.Text>();
            btnRestartTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            btnRestartTxt.text = "❌ Yeniden Başla";
            btnRestartTxt.fontSize = 13;
            btnRestartTxt.alignment = TextAnchor.MiddleCenter;
            btnRestartTxt.color = Color.white;
            var btnRestartTxtRect = btnRestartTxtGo.GetComponent<RectTransform>();
            btnRestartTxtRect.anchorMin = Vector2.zero;
            btnRestartTxtRect.anchorMax = Vector2.one;
            btnRestartTxtRect.sizeDelta = Vector2.zero;

            btnRestart.onClick.AddListener(() =>
            {
                Destroy(dynamicPopupGo);
                Time.timeScale = 1f;
                showContinuePopup = false;
                OnPlayerCrushed?.Invoke();
            });

            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        private void OpenMetalDoorsOnBoard()
        {
            if (gridSystem == null) return;
            for (int r = 0; r < gridSystem.Rows; r++)
            {
                for (int c = 0; c < gridSystem.Columns; c++)
                {
                    if (gridSystem.GetCell(r, c).type == CellType.MetalDoor)
                    {
                        gridSystem.SetCellType(r, c, CellType.Empty);
                    }
                }
            }
        }

        private Sprite CreatePlayerSprite()
        {
            Texture2D tex = new Texture2D(32, 32);
            tex.filterMode = FilterMode.Point;
            float center = 15.5f;
            float radius = 13.0f;
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float distSqr = dx * dx + dy * dy;
                    if (distSqr <= radius * radius)
                    {
                        if (distSqr > 11.0f * 11.0f)
                            tex.SetPixel(x, y, Color.black);
                        else
                            tex.SetPixel(x, y, new Color(1.0f, 0.85f, 0.0f)); // Bright Yellow
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 64f);
        }

        private void TrySpawnExcavationLoot(Vector2Int dugPos)
        {
            if (UnityEngine.Random.value > 0.15f) return; // 15% chance to spawn loot

            CellType lootType;
            float r = UnityEngine.Random.value;
            if (r < 0.50f) lootType = CellType.CrystalEnergy;
            else if (r < 0.75f) lootType = CellType.AncientPart;
            else if (r < 0.90f) lootType = CellType.SecretCapsule;
            else lootType = CellType.RadioactiveCrystal;

            Vector2Int[] spawnOffsets = {
                new Vector2Int(-1, 0), // Above
                new Vector2Int(1, 0),  // Below
                new Vector2Int(0, -1), // Left
                new Vector2Int(0, 1)   // Right
            };

            // Shuffle offsets
            for (int i = 0; i < spawnOffsets.Length; i++)
            {
                int rnd = UnityEngine.Random.Range(0, spawnOffsets.Length);
                var temp = spawnOffsets[i];
                spawnOffsets[i] = spawnOffsets[rnd];
                spawnOffsets[rnd] = temp;
            }

            foreach (var offset in spawnOffsets)
            {
                Vector2Int spawnPos = dugPos + offset;
                if (gridSystem.IsValidCoords(spawnPos.y, spawnPos.x))
                {
                    Cell cell = gridSystem.GetCell(spawnPos.y, spawnPos.x);
                    if (cell.type == CellType.Empty)
                    {
                        Cell lootCell = new Cell
                        {
                            type = lootType,
                            gemValue = (lootType == CellType.RadioactiveCrystal) ? 10 : 0,
                            isFalling = false,
                            gridPos = spawnPos,
                            metadata = (lootType == CellType.RadioactiveCrystal) ? 10 : 0
                        };
                        gridSystem.SetCell(spawnPos.y, spawnPos.x, lootCell);
                        break;
                    }
                }
            }
        }

        private void OpenSecretCapsule(int r, int c)
        {
            float rand = UnityEngine.Random.value;
            if (rand < 0.33f)
            {
                Debug.Log("Secret Capsule: Mini Bomb exploded!");
                ExplodeTNTAt(r, c);
            }
            else if (rand < 0.66f)
            {
                Debug.Log("Secret Capsule: Found 10 Extra Gems!");
                SaveManager.Instance.Progress.totalGems += 10;
                SaveManager.Instance.SaveProgress();
            }
            else
            {
                Debug.Log("Secret Capsule: Unlocked a random skin!");
                SaveManager.Instance.Progress.unlockedCosmetics.Add("SecretSkin_" + UnityEngine.Random.Range(1, 5));
                SaveManager.Instance.SaveProgress();
            }
        }
    }
}
