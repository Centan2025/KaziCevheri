using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KaziCevheri.Grid
{
    public class SmoothTerrainRenderer : MonoBehaviour
    {
        private class SubRenderer
        {
            public GameObject gameObject;
            public MeshFilter meshFilter;
            public MeshRenderer meshRenderer;
            public PolygonCollider2D polyCollider;
            public Mesh mesh;
        }

        private class Chunk
        {
            public int cx, cy;
            public GameObject chunkObject;
            public Dictionary<CellType, SubRenderer> subRenderers = new Dictionary<CellType, SubRenderer>();
        }

        private class EdgePath
        {
            public List<long> ids = new List<long>();
            public bool isClosed = false;
        }

        [Header("References")]
        [SerializeField] private GridSystem gridSystem;
        [SerializeField] private TerrainStyleConfig styleConfig;
        [SerializeField] private Shader terrainShader;
        [SerializeField] private Material terrainMaterial;

        private const float IsoValue = 0.5f;

        [Header("Settings")]
        [SerializeField] private int chunkSize = 8;
        [SerializeField] private float lerpSpeed = 8f;
        [SerializeField] private int subdivision = 5;

        private int rows;
        private int columns;
        private float cellSize;

        private float[,] cellDensities;
        private float[,] targetDensities;
        private CellType[,] cellTypes;

        private int numChunksX;
        private int numChunksY;
        private Chunk[,] chunks;
        private Material sharedMaterial;

        private HashSet<Vector2Int> dirtyChunks = new HashSet<Vector2Int>();
        private bool isInitialized = false;

        private void Awake()
        {
            if (gridSystem == null) gridSystem = GetComponentInParent<GridSystem>();
            // Use assigned terrain material, or fallback to runtime creation
            if (terrainMaterial != null)
            {
                sharedMaterial = terrainMaterial;
            }
            else
            {
                if (terrainShader == null) terrainShader = Shader.Find("Custom/URP_TerrainShader");
                if (terrainShader != null)
                {
                    sharedMaterial = new Material(terrainShader);
                }
                else
                {
                    sharedMaterial = new Material(Shader.Find("Sprites/Default"));
                }
            }

            // Create CompositeCollider2D and Rigidbody2D on this object
            var rb = GetComponent<Rigidbody2D>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;

            var composite = GetComponent<CompositeCollider2D>();
            if (composite == null) composite = gameObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        }

        public void SetTerrainMaterial(Material mat)
        {
            this.terrainMaterial = mat;
            this.sharedMaterial = mat;
        }

        public void Initialize(int newRows, int newCols, float newCellSize)
        {
            this.rows = newRows;
            this.columns = newCols;
            this.cellSize = newCellSize;

            cellDensities = new float[rows, columns];
            targetDensities = new float[rows, columns];
            cellTypes = new CellType[rows, columns];

            // Clear old chunks
            if (chunks != null)
            {
                for (int cy = 0; cy < numChunksY; cy++)
                {
                    for (int cx = 0; cx < numChunksX; cx++)
                    {
                        if (chunks[cy, cx]?.chunkObject != null)
                        {
                            Destroy(chunks[cy, cx].chunkObject);
                        }
                    }
                }
            }

            numChunksY = Mathf.CeilToInt((float)rows / chunkSize);
            numChunksX = Mathf.CeilToInt((float)columns / chunkSize);
            chunks = new Chunk[numChunksY, numChunksX];

            for (int cy = 0; cy < numChunksY; cy++)
            {
                for (int cx = 0; cx < numChunksX; cx++)
                {
                    GameObject chunkGo = new GameObject($"Chunk_{cy}_{cx}");
                    chunkGo.transform.SetParent(transform);
                    chunkGo.transform.localPosition = Vector3.zero;
                    chunkGo.transform.localScale = Vector3.one;

                    chunks[cy, cx] = new Chunk
                    {
                        cx = cx,
                        cy = cy,
                        chunkObject = chunkGo
                    };
                }
            }

            isInitialized = true;
        }

        public void SyncGrid(Cell[,] grid)
        {
            if (!isInitialized) return;

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    CellType type = grid[r, c].type;
                    cellTypes[r, c] = type;
                    if (type.IsDirt())
                    {
                        cellDensities[r, c] = 1f;
                        targetDensities[r, c] = 1f;
                    }
                    else
                    {
                        cellDensities[r, c] = 0f;
                        targetDensities[r, c] = 0f;
                    }
                }
            }

            // Mark all chunks dirty
            for (int cy = 0; cy < numChunksY; cy++)
            {
                for (int cx = 0; cx < numChunksX; cx++)
                {
                    dirtyChunks.Add(new Vector2Int(cx, cy));
                }
            }
        }

        public void OnCellChanged(int r, int c, CellType newType)
        {
            if (!isInitialized) return;
            if (r < 0 || r >= rows || c < 0 || c >= columns) return;

            CellType oldType = cellTypes[r, c];
            cellTypes[r, c] = newType;

            if (newType.IsDirt())
            {
                targetDensities[r, c] = 1f;
                // If it was completely empty/non-dirt, trigger growth animation by starting density at 0
                if (!oldType.IsDirt())
                {
                    cellDensities[r, c] = 0f;
                }
            }
            else
            {
                // Dig/explosion: disappear instantly for physics responsive gameplay
                cellDensities[r, c] = 0f;
                targetDensities[r, c] = 0f;
            }

            MarkCellDirty(r, c);
        }

        private void MarkCellDirty(int r, int c)
        {
            // A cell at (r, c) affects marching squares TL nodes in a 2x2 neighborhood:
            // (r-1, c-1), (r-1, c), (r, c-1), (r, c)
            for (int dr = -1; dr <= 0; dr++)
            {
                for (int dc = -1; dc <= 0; dc++)
                {
                    int mr = r + dr;
                    int mc = c + dc;
                    if (mr >= -1 && mr < rows && mc >= -1 && mc < columns)
                    {
                        // Map marching square TL node to chunk
                        int cy = Mathf.Clamp((mr == -1) ? 0 : mr / chunkSize, 0, numChunksY - 1);
                        int cx = Mathf.Clamp((mc == -1) ? 0 : mc / chunkSize, 0, numChunksX - 1);
                        dirtyChunks.Add(new Vector2Int(cx, cy));
                    }
                }
            }
        }

        private void Update()
        {
            if (!isInitialized) return;

            bool densitiesChanged = false;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < columns; c++)
                {
                    if (!Mathf.Approximately(cellDensities[r, c], targetDensities[r, c]))
                    {
                        cellDensities[r, c] = Mathf.MoveTowards(cellDensities[r, c], targetDensities[r, c], Time.deltaTime * lerpSpeed);
                        MarkCellDirty(r, c);
                        densitiesChanged = true;
                    }
                }
            }

            if (dirtyChunks.Count > 0)
            {
                foreach (var chunkPos in dirtyChunks)
                {
                    RebuildChunk(chunkPos.y, chunkPos.x);
                }
                dirtyChunks.Clear();

                // Rebuild parent CompositeCollider2D
                var composite = GetComponent<CompositeCollider2D>();
                if (composite != null)
                {
                    composite.GenerateGeometry();
                }
            }
        }

        private void RebuildChunk(int cy, int cx)
        {
            Chunk chunk = chunks[cy, cx];
            if (chunk == null) return;

            // Find all active dirt types in this chunk
            HashSet<CellType> activeTypes = new HashSet<CellType>();
            int rMin = (cy == 0) ? -1 : cy * chunkSize;
            int rMax = (cy == numChunksY - 1) ? rows - 1 : (cy + 1) * chunkSize - 1;
            int cMin = (cx == 0) ? -1 : cx * chunkSize;
            int cMax = (cx == numChunksX - 1) ? columns - 1 : (cx + 1) * chunkSize - 1;

            // Scan the chunk (+1 cell border) to find active dirt types
            for (int r = Mathf.Max(0, rMin); r <= Mathf.Min(rows - 1, rMax + 1); r++)
            {
                for (int c = Mathf.Max(0, cMin); c <= Mathf.Min(columns - 1, cMax + 1); c++)
                {
                    CellType type = cellTypes[r, c];
                    if (type.IsDirt())
                    {
                        activeTypes.Add(type);
                    }
                }
            }

            // Remove subrenderers for dirt types that are no longer active
            List<CellType> toRemove = new List<CellType>();
            foreach (var type in chunk.subRenderers.Keys)
            {
                if (!activeTypes.Contains(type))
                {
                    toRemove.Add(type);
                }
            }
            foreach (var type in toRemove)
            {
                Destroy(chunk.subRenderers[type].gameObject);
                chunk.subRenderers.Remove(type);
            }

            // Rebuild mesh and collider for each active dirt type
            foreach (var type in activeTypes)
            {
                if (!chunk.subRenderers.ContainsKey(type))
                {
                    GameObject subGo = new GameObject($"SubRenderer_{type}");
                    subGo.transform.SetParent(chunk.chunkObject.transform);
                    subGo.transform.localPosition = Vector3.zero;
                    subGo.transform.localScale = Vector3.one;

                    var filter = subGo.AddComponent<MeshFilter>();
                    var renderer = subGo.AddComponent<MeshRenderer>();
                    var collider = subGo.AddComponent<PolygonCollider2D>();
                    collider.usedByComposite = true;

                    // Set material properties
                    renderer.sharedMaterial = sharedMaterial;
                    renderer.sortingOrder = 2; // Background (0) -> Smooth Terrain (2) -> Rocks/Walls/Diamonds (1/3/4)

                    chunk.subRenderers[type] = new SubRenderer
                    {
                        gameObject = subGo,
                        meshFilter = filter,
                        meshRenderer = renderer,
                        polyCollider = collider,
                        mesh = new Mesh()
                    };
                }

                RebuildSubRendererMesh(chunk.subRenderers[type], type, cy, cx, rMin, rMax, cMin, cMax);
            }
        }

        private void RebuildSubRendererMesh(SubRenderer sub, CellType styleType, int cy, int cx, int rMin, int rMax, int cMin, int cMax)
        {
            List<Vector3> builderVerts = new List<Vector3>();
            List<int> builderTris = new List<int>();
            List<Color> builderCols = new List<Color>();
            Dictionary<long, int> edgeVertexIndices = new Dictionary<long, int>();
            List<KeyValuePair<long, long>> edgeSegments = new List<KeyValuePair<long, long>>();

            // Fetch style configuration
            Color fill = new Color(0.12f, 0.08f, 0.05f, 1f);
            Color edge = new Color(0.8f, 0.5f, 0.2f, 1f);
            if (styleConfig != null)
            {
                var style = styleConfig.GetStyleForCellType(styleType);
                if (style != null)
                {
                    fill = style.fillColor;
                    edge = style.edgeColor;
                }
            }

            Color cFill = fill; cFill.a = 0f;
            Color cEdge = edge; cEdge.a = 1f;

            for (int r = rMin; r <= rMax; r++)
            {
                for (int c = cMin; c <= cMax; c++)
                {
                    for (int j = 0; j < subdivision; j++)
                    {
                        for (int i = 0; i < subdivision; i++)
                        {
                            float rf = r + (float)j / subdivision;
                            float cf = c + (float)i / subdivision;
                            float step = 1f / subdivision;

                            int r_sub = r * subdivision + j;
                            int c_sub = c * subdivision + i;

                            long edge0_id = GetEdgeID(true, r_sub + 1, c_sub);
                            long edge1_id = GetEdgeID(false, r_sub, c_sub + 1);
                            long edge2_id = GetEdgeID(true, r_sub, c_sub);
                            long edge3_id = GetEdgeID(false, r_sub, c_sub);

                            float vTL = GetInterpolatedDensity(rf, cf, styleType);
                            float vTR = GetInterpolatedDensity(rf, cf + step, styleType);
                            float vBL = GetInterpolatedDensity(rf + step, cf, styleType);
                            float vBR = GetInterpolatedDensity(rf + step, cf + step, styleType);

                            Vector3 pTL = GetSubNodePos(rf, cf);
                            Vector3 pTR = GetSubNodePos(rf, cf + step);
                            Vector3 pBL = GetSubNodePos(rf + step, cf);
                            Vector3 pBR = GetSubNodePos(rf + step, cf + step);

                            int caseIndex = 0;
                            if (vBL >= IsoValue) caseIndex |= 1;
                            if (vBR >= IsoValue) caseIndex |= 2;
                            if (vTR >= IsoValue) caseIndex |= 4;
                            if (vTL >= IsoValue) caseIndex |= 8;

                            if (caseIndex == 0) continue;

                            // Interpolated edge points
                            Vector3 p0 = Interpolate(pBL, pBR, vBL, vBR);
                            Vector3 p1 = Interpolate(pBR, pTR, vBR, vTR);
                            Vector3 p2 = Interpolate(pTR, pTL, vTR, vTL);
                            Vector3 p3 = Interpolate(pTL, pBL, vTL, vBL);

                            switch (caseIndex)
                            {
                                case 1: // 0001
                                    {
                                        int idxBL = AddInternalVertex(builderVerts, builderCols, pBL, cFill);
                                        int idx0 = GetOrAddEdgeVertex(edge0_id, edgeVertexIndices, builderVerts, builderCols, p0, cEdge);
                                        int idx3 = GetOrAddEdgeVertex(edge3_id, edgeVertexIndices, builderVerts, builderCols, p3, cEdge);
                                        builderTris.Add(idxBL); builderTris.Add(idx0); builderTris.Add(idx3);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge0_id, edge3_id));
                                    }
                                    break;
                                case 2: // 0010
                                    {
                                        int idxBR = AddInternalVertex(builderVerts, builderCols, pBR, cFill);
                                        int idx1 = GetOrAddEdgeVertex(edge1_id, edgeVertexIndices, builderVerts, builderCols, p1, cEdge);
                                        int idx0 = GetOrAddEdgeVertex(edge0_id, edgeVertexIndices, builderVerts, builderCols, p0, cEdge);
                                        builderTris.Add(idxBR); builderTris.Add(idx1); builderTris.Add(idx0);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge1_id, edge0_id));
                                    }
                                    break;
                                case 3: // 0011
                                    {
                                        int idxBL = AddInternalVertex(builderVerts, builderCols, pBL, cFill);
                                        int idxBR = AddInternalVertex(builderVerts, builderCols, pBR, cFill);
                                        int idx1 = GetOrAddEdgeVertex(edge1_id, edgeVertexIndices, builderVerts, builderCols, p1, cEdge);
                                        int idx3 = GetOrAddEdgeVertex(edge3_id, edgeVertexIndices, builderVerts, builderCols, p3, cEdge);
                                        builderTris.Add(idxBL); builderTris.Add(idx1); builderTris.Add(idx3);
                                        builderTris.Add(idxBL); builderTris.Add(idxBR); builderTris.Add(idx1);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge1_id, edge3_id));
                                    }
                                    break;
                                case 4: // 0100
                                    {
                                        int idxTR = AddInternalVertex(builderVerts, builderCols, pTR, cFill);
                                        int idx2 = GetOrAddEdgeVertex(edge2_id, edgeVertexIndices, builderVerts, builderCols, p2, cEdge);
                                        int idx1 = GetOrAddEdgeVertex(edge1_id, edgeVertexIndices, builderVerts, builderCols, p1, cEdge);
                                        builderTris.Add(idxTR); builderTris.Add(idx2); builderTris.Add(idx1);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge2_id, edge1_id));
                                    }
                                    break;
                                case 5: // 0101
                                    {
                                        int idxBL = AddInternalVertex(builderVerts, builderCols, pBL, cFill);
                                        int idxTR = AddInternalVertex(builderVerts, builderCols, pTR, cFill);
                                        int idx0 = GetOrAddEdgeVertex(edge0_id, edgeVertexIndices, builderVerts, builderCols, p0, cEdge);
                                        int idx3 = GetOrAddEdgeVertex(edge3_id, edgeVertexIndices, builderVerts, builderCols, p3, cEdge);
                                        int idx2 = GetOrAddEdgeVertex(edge2_id, edgeVertexIndices, builderVerts, builderCols, p2, cEdge);
                                        int idx1 = GetOrAddEdgeVertex(edge1_id, edgeVertexIndices, builderVerts, builderCols, p1, cEdge);
                                        builderTris.Add(idxBL); builderTris.Add(idx0); builderTris.Add(idx3);
                                        builderTris.Add(idxTR); builderTris.Add(idx2); builderTris.Add(idx1);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge0_id, edge3_id));
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge2_id, edge1_id));
                                    }
                                    break;
                                case 6: // 0110
                                    {
                                        int idxBR = AddInternalVertex(builderVerts, builderCols, pBR, cFill);
                                        int idxTR = AddInternalVertex(builderVerts, builderCols, pTR, cFill);
                                        int idx2 = GetOrAddEdgeVertex(edge2_id, edgeVertexIndices, builderVerts, builderCols, p2, cEdge);
                                        int idx0 = GetOrAddEdgeVertex(edge0_id, edgeVertexIndices, builderVerts, builderCols, p0, cEdge);
                                        builderTris.Add(idxBR); builderTris.Add(idx2); builderTris.Add(idx0);
                                        builderTris.Add(idxBR); builderTris.Add(idxTR); builderTris.Add(idx2);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge2_id, edge0_id));
                                    }
                                    break;
                                case 7: // 0111
                                    {
                                        int idxBL = AddInternalVertex(builderVerts, builderCols, pBL, cFill);
                                        int idxBR = AddInternalVertex(builderVerts, builderCols, pBR, cFill);
                                        int idxTR = AddInternalVertex(builderVerts, builderCols, pTR, cFill);
                                        int idx2 = GetOrAddEdgeVertex(edge2_id, edgeVertexIndices, builderVerts, builderCols, p2, cEdge);
                                        int idx3 = GetOrAddEdgeVertex(edge3_id, edgeVertexIndices, builderVerts, builderCols, p3, cEdge);
                                        builderTris.Add(idxBL); builderTris.Add(idx2); builderTris.Add(idx3);
                                        builderTris.Add(idxBL); builderTris.Add(idxTR); builderTris.Add(idx2);
                                        builderTris.Add(idxBL); builderTris.Add(idxBR); builderTris.Add(idxTR);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge2_id, edge3_id));
                                    }
                                    break;
                                case 8: // 1000
                                    {
                                        int idxTL = AddInternalVertex(builderVerts, builderCols, pTL, cFill);
                                        int idx3 = GetOrAddEdgeVertex(edge3_id, edgeVertexIndices, builderVerts, builderCols, p3, cEdge);
                                        int idx2 = GetOrAddEdgeVertex(edge2_id, edgeVertexIndices, builderVerts, builderCols, p2, cEdge);
                                        builderTris.Add(idxTL); builderTris.Add(idx3); builderTris.Add(idx2);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge3_id, edge2_id));
                                    }
                                    break;
                                case 9: // 1001
                                    {
                                        int idxBL = AddInternalVertex(builderVerts, builderCols, pBL, cFill);
                                        int idxTL = AddInternalVertex(builderVerts, builderCols, pTL, cFill);
                                        int idx2 = GetOrAddEdgeVertex(edge2_id, edgeVertexIndices, builderVerts, builderCols, p2, cEdge);
                                        int idx0 = GetOrAddEdgeVertex(edge0_id, edgeVertexIndices, builderVerts, builderCols, p0, cEdge);
                                        builderTris.Add(idxBL); builderTris.Add(idxTL); builderTris.Add(idx2);
                                        builderTris.Add(idxBL); builderTris.Add(idx2); builderTris.Add(idx0);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge0_id, edge2_id));
                                    }
                                    break;
                                case 10: // 1010
                                    {
                                        int idxBR = AddInternalVertex(builderVerts, builderCols, pBR, cFill);
                                        int idxTL = AddInternalVertex(builderVerts, builderCols, pTL, cFill);
                                        int idx1 = GetOrAddEdgeVertex(edge1_id, edgeVertexIndices, builderVerts, builderCols, p1, cEdge);
                                        int idx0 = GetOrAddEdgeVertex(edge0_id, edgeVertexIndices, builderVerts, builderCols, p0, cEdge);
                                        int idx3 = GetOrAddEdgeVertex(edge3_id, edgeVertexIndices, builderVerts, builderCols, p3, cEdge);
                                        int idx2 = GetOrAddEdgeVertex(edge2_id, edgeVertexIndices, builderVerts, builderCols, p2, cEdge);
                                        builderTris.Add(idxBR); builderTris.Add(idx1); builderTris.Add(idx0);
                                        builderTris.Add(idxTL); builderTris.Add(idx3); builderTris.Add(idx2);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge1_id, edge0_id));
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge3_id, edge2_id));
                                    }
                                    break;
                                case 11: // 1011
                                    {
                                        int idxBL = AddInternalVertex(builderVerts, builderCols, pBL, cFill);
                                        int idxTL = AddInternalVertex(builderVerts, builderCols, pTL, cFill);
                                        int idxBR = AddInternalVertex(builderVerts, builderCols, pBR, cFill);
                                        int idx1 = GetOrAddEdgeVertex(edge1_id, edgeVertexIndices, builderVerts, builderCols, p1, cEdge);
                                        int idx2 = GetOrAddEdgeVertex(edge2_id, edgeVertexIndices, builderVerts, builderCols, p2, cEdge);
                                        builderTris.Add(idxBL); builderTris.Add(idxTL); builderTris.Add(idx2);
                                        builderTris.Add(idxBL); builderTris.Add(idx2); builderTris.Add(idx1);
                                        builderTris.Add(idxBL); builderTris.Add(idx1); builderTris.Add(idxBR);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge1_id, edge2_id));
                                    }
                                    break;
                                case 12: // 1100
                                    {
                                        int idxTL = AddInternalVertex(builderVerts, builderCols, pTL, cFill);
                                        int idxTR = AddInternalVertex(builderVerts, builderCols, pTR, cFill);
                                        int idx1 = GetOrAddEdgeVertex(edge1_id, edgeVertexIndices, builderVerts, builderCols, p1, cEdge);
                                        int idx3 = GetOrAddEdgeVertex(edge3_id, edgeVertexIndices, builderVerts, builderCols, p3, cEdge);
                                        builderTris.Add(idxTL); builderTris.Add(idxTR); builderTris.Add(idx1);
                                        builderTris.Add(idxTL); builderTris.Add(idx1); builderTris.Add(idx3);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge3_id, edge1_id));
                                    }
                                    break;
                                case 13: // 1101
                                    {
                                        int idxBL = AddInternalVertex(builderVerts, builderCols, pBL, cFill);
                                        int idxTL = AddInternalVertex(builderVerts, builderCols, pTL, cFill);
                                        int idxTR = AddInternalVertex(builderVerts, builderCols, pTR, cFill);
                                        int idx1 = GetOrAddEdgeVertex(edge1_id, edgeVertexIndices, builderVerts, builderCols, p1, cEdge);
                                        int idx0 = GetOrAddEdgeVertex(edge0_id, edgeVertexIndices, builderVerts, builderCols, p0, cEdge);
                                        builderTris.Add(idxBL); builderTris.Add(idxTL); builderTris.Add(idxTR);
                                        builderTris.Add(idxBL); builderTris.Add(idxTR); builderTris.Add(idx1);
                                        builderTris.Add(idxBL); builderTris.Add(idx1); builderTris.Add(idx0);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge0_id, edge1_id));
                                    }
                                    break;
                                case 14: // 1110
                                    {
                                        int idxBR = AddInternalVertex(builderVerts, builderCols, pBR, cFill);
                                        int idxTR = AddInternalVertex(builderVerts, builderCols, pTR, cFill);
                                        int idxTL = AddInternalVertex(builderVerts, builderCols, pTL, cFill);
                                        int idx3 = GetOrAddEdgeVertex(edge3_id, edgeVertexIndices, builderVerts, builderCols, p3, cEdge);
                                        int idx0 = GetOrAddEdgeVertex(edge0_id, edgeVertexIndices, builderVerts, builderCols, p0, cEdge);
                                        builderTris.Add(idxBR); builderTris.Add(idxTR); builderTris.Add(idxTL);
                                        builderTris.Add(idxBR); builderTris.Add(idxTL); builderTris.Add(idx3);
                                        builderTris.Add(idxBR); builderTris.Add(idx3); builderTris.Add(idx0);
                                        edgeSegments.Add(new KeyValuePair<long, long>(edge3_id, edge0_id));
                                    }
                                    break;
                                case 15: // 1111
                                    {
                                        int idxBL = AddInternalVertex(builderVerts, builderCols, pBL, cFill);
                                        int idxTL = AddInternalVertex(builderVerts, builderCols, pTL, cFill);
                                        int idxTR = AddInternalVertex(builderVerts, builderCols, pTR, cFill);
                                        int idxBR = AddInternalVertex(builderVerts, builderCols, pBR, cFill);
                                        builderTris.Add(idxBL); builderTris.Add(idxTL); builderTris.Add(idxTR);
                                        builderTris.Add(idxBL); builderTris.Add(idxTR); builderTris.Add(idxBR);
                                    }
                                    break;
                            }
                        }
                    }
                }
            }

            // Chain boundary segments into closed loops or open paths
            List<EdgePath> loops = ChainEdgeSegments(edgeSegments);

            // Apply Laplacian corner relaxation (distinguishes open/closed paths to fix border stretching)
            int smoothIterations = 3;
            float beta = 0.25f;
            for (int iter = 0; iter < smoothIterations; iter++)
            {
                Vector3[] smoothedPos = new Vector3[builderVerts.Count];
                for (int idx = 0; idx < builderVerts.Count; idx++) smoothedPos[idx] = builderVerts[idx];

                foreach (var loop in loops)
                {
                    int n = loop.ids.Count;
                    if (n < 3) continue;

                    if (loop.isClosed)
                    {
                        for (int i = 0; i < n; i++)
                        {
                            long prevID = loop.ids[(i - 1 + n) % n];
                            long currID = loop.ids[i];
                            long nextID = loop.ids[(i + 1) % n];

                            int prevIdx = edgeVertexIndices[prevID];
                            int currIdx = edgeVertexIndices[currID];
                            int nextIdx = edgeVertexIndices[nextID];

                            smoothedPos[currIdx] = builderVerts[currIdx] * (1f - 2f * beta)
                                                 + builderVerts[prevIdx] * beta
                                                 + builderVerts[nextIdx] * beta;
                        }
                    }
                    else
                    {
                        // Open path: keep endpoints fixed on chunk borders, only smooth inner vertices
                        for (int i = 1; i < n - 1; i++)
                        {
                            long prevID = loop.ids[i - 1];
                            long currID = loop.ids[i];
                            long nextID = loop.ids[i + 1];

                            int prevIdx = edgeVertexIndices[prevID];
                            int currIdx = edgeVertexIndices[currID];
                            int nextIdx = edgeVertexIndices[nextID];

                            smoothedPos[currIdx] = builderVerts[currIdx] * (1f - 2f * beta)
                                                 + builderVerts[prevIdx] * beta
                                                 + builderVerts[nextIdx] * beta;
                        }
                    }
                }

                for (int idx = 0; idx < builderVerts.Count; idx++)
                {
                    builderVerts[idx] = smoothedPos[idx];
                }
            }

            // Generate smoothed segments for PolygonCollider2D mapping
            List<KeyValuePair<Vector2, Vector2>> smoothedSegments = new List<KeyValuePair<Vector2, Vector2>>();
            foreach (var loop in loops)
            {
                int n = loop.ids.Count;
                if (loop.isClosed)
                {
                    if (n >= 2)
                    {
                        for (int i = 0; i < n; i++)
                        {
                            long currID = loop.ids[i];
                            long nextID = loop.ids[(i + 1) % n];

                            Vector3 pCurr = builderVerts[edgeVertexIndices[currID]];
                            Vector3 pNext = builderVerts[edgeVertexIndices[nextID]];

                            smoothedSegments.Add(new KeyValuePair<Vector2, Vector2>(pCurr, pNext));
                        }
                    }
                }
                else
                {
                    if (n >= 2)
                    {
                        for (int i = 0; i < n - 1; i++)
                        {
                            long currID = loop.ids[i];
                            long nextID = loop.ids[i + 1];

                            Vector3 pCurr = builderVerts[edgeVertexIndices[currID]];
                            Vector3 pNext = builderVerts[edgeVertexIndices[nextID]];

                            smoothedSegments.Add(new KeyValuePair<Vector2, Vector2>(pCurr, pNext));
                        }
                    }
                }
            }

            sub.mesh.Clear();
            sub.mesh.vertices = builderVerts.ToArray();
            sub.mesh.triangles = builderTris.ToArray();
            sub.mesh.colors = builderCols.ToArray();

            // Standard UV generation
            Vector2[] uvs = new Vector2[builderVerts.Count];
            for (int i = 0; i < builderVerts.Count; i++)
            {
                uvs[i] = new Vector2(builderVerts[i].x / cellSize, builderVerts[i].y / cellSize);
            }
            sub.mesh.uv = uvs;

            sub.mesh.RecalculateNormals();
            sub.mesh.RecalculateBounds();

            sub.meshFilter.sharedMesh = sub.mesh;

            // Update PolygonCollider2D paths
            TerrainColliderBuilder.BuildCollider(sub.polyCollider, smoothedSegments);
        }

        private int AddInternalVertex(List<Vector3> verts, List<Color> cols, Vector3 pos, Color cFill)
        {
            int idx = verts.Count;
            verts.Add(pos);
            cols.Add(cFill);
            return idx;
        }

        private int GetOrAddEdgeVertex(long edgeId, Dictionary<long, int> edgeVertexIndices, List<Vector3> verts, List<Color> cols, Vector3 pos, Color cEdge)
        {
            if (edgeVertexIndices.TryGetValue(edgeId, out int idx)) return idx;
            idx = verts.Count;
            verts.Add(pos);
            cols.Add(cEdge);
            edgeVertexIndices[edgeId] = idx;
            return idx;
        }

        private long GetEdgeID(bool isHorizontal, int r, int c)
        {
            long ro = r + 1000L;
            long co = c + 1000L;
            return (isHorizontal ? 1L : 0L) | (ro << 1) | (co << 32);
        }

        private List<EdgePath> ChainEdgeSegments(List<KeyValuePair<long, long>> segments)
        {
            List<EdgePath> loops = new List<EdgePath>();
            List<KeyValuePair<long, long>> remaining = new List<KeyValuePair<long, long>>(segments);

            while (remaining.Count > 0)
            {
                List<long> currentPath = new List<long>();
                var first = remaining[0];
                remaining.RemoveAt(0);

                currentPath.Add(first.Key);
                currentPath.Add(first.Value);

                bool added = true;
                while (added)
                {
                    added = false;
                    long end = currentPath[currentPath.Count - 1];
                    long start = currentPath[0];

                    for (int i = 0; i < remaining.Count; i++)
                    {
                        var s = remaining[i];
                        if (s.Key == end)
                        {
                            currentPath.Add(s.Value);
                            remaining.RemoveAt(i);
                            added = true;
                            break;
                        }
                        else if (s.Value == end)
                        {
                            currentPath.Add(s.Key);
                            remaining.RemoveAt(i);
                            added = true;
                            break;
                        }
                        else if (s.Value == start)
                        {
                            currentPath.Insert(0, s.Key);
                            remaining.RemoveAt(i);
                            added = true;
                            break;
                        }
                        else if (s.Key == start)
                        {
                            currentPath.Insert(0, s.Value);
                            remaining.RemoveAt(i);
                            added = true;
                            break;
                        }
                    }
                }

                if (currentPath.Count >= 2)
                {
                    bool isClosed = (currentPath[0] == currentPath[currentPath.Count - 1]);
                    if (isClosed)
                    {
                        currentPath.RemoveAt(currentPath.Count - 1);
                    }
                    loops.Add(new EdgePath { ids = currentPath, isClosed = isClosed });
                }
            }
            return loops;
        }

        private float GetInterpolatedDensity(float r_frac, float c_frac, CellType styleType)
        {
            int r0 = Mathf.FloorToInt(r_frac);
            int r1 = r0 + 1;
            int c0 = Mathf.FloorToInt(c_frac);
            int c1 = c0 + 1;

            float dTL = GetBlurredSDF(r0, c0, styleType);
            float dTR = GetBlurredSDF(r0, c1, styleType);
            float dBL = GetBlurredSDF(r1, c0, styleType);
            float dBR = GetBlurredSDF(r1, c1, styleType);

            float tx = Mathf.Clamp01(c_frac - c0);
            float ty = Mathf.Clamp01(r_frac - r0);

            float blended = Mathf.Lerp(
                Mathf.Lerp(dTL, dTR, tx),
                Mathf.Lerp(dBL, dBR, tx),
                ty
            );

            if (blended > 0.05f && blended < 0.95f)
            {
                float wobbleScale = 1.3f;
                float noiseVal = Mathf.PerlinNoise(c_frac * wobbleScale + 10.3f, r_frac * wobbleScale + 17.7f) * 2f - 1f;
                blended += noiseVal * 0.08f;
            }

            return Mathf.Clamp01(blended);
        }

        private float GetBlurredSDF(int r, int c, CellType styleType)
        {
            float sum = 0f;
            float totalWeight = 0f;

            for (int dr = -1; dr <= 1; dr++)
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    int nr = r + dr;
                    int nc = c + dc;
                    float w = (dr == 0 && dc == 0) ? 4f : 1f;

                    float val = -1f; // Out of bounds is empty space (-1)
                    if (nr >= 0 && nr < rows && nc >= 0 && nc < columns)
                    {
                        val = (cellTypes[nr, nc] == styleType) ? (cellDensities[nr, nc] * 2f - 1f) : -1f;
                    }

                    sum += val * w;
                    totalWeight += w;
                }
            }

            float sdf = sum / totalWeight;
            return (sdf + 1f) * 0.5f;
        }

        private float GetCellDensity(int r, int c, CellType styleType)
        {
            if (r < 0 || r >= rows || c < 0 || c >= columns) return 0f;
            return (cellTypes[r, c] == styleType) ? cellDensities[r, c] : 0f;
        }

        private Vector3 GetSubNodePos(float rf, float cf)
        {
            float x = (cf - (columns - 1) / 2.0f) * cellSize;
            float y = -rf * cellSize;
            return new Vector3(x, y, 0f);
        }

        private Vector3 Interpolate(Vector3 pA, Vector3 pB, float valA, float valB)
        {
            if (Mathf.Abs(valA - valB) < 0.0001f)
                return (pA + pB) * 0.5f;

            float t = (IsoValue - valA) / (valB - valA);
            return Vector3.Lerp(pA, pB, Mathf.Clamp01(t));
        }

        private void AddTriangle(Vector3 v1, float a1, Vector3 v2, float a2, Vector3 v3, float a3, Color fill, Color edge, List<Vector3> verts, List<int> tris, List<Color> colorsList)
        {
            int baseIdx = verts.Count;
            verts.Add(v1);
            verts.Add(v2);
            verts.Add(v3);

            Color c1 = Color.Lerp(fill, edge, a1); c1.a = a1;
            Color c2 = Color.Lerp(fill, edge, a2); c2.a = a2;
            Color c3 = Color.Lerp(fill, edge, a3); c3.a = a3;

            colorsList.Add(c1);
            colorsList.Add(c2);
            colorsList.Add(c3);

            tris.Add(baseIdx);
            tris.Add(baseIdx + 1);
            tris.Add(baseIdx + 2);
        }
    }
}
