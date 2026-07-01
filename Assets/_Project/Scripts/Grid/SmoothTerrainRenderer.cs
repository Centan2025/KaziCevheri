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
        public TerrainStyleConfig StyleConfig => styleConfig;
        [SerializeField] private Shader terrainShader;
        [SerializeField] private Material terrainMaterial;

        private const float IsoValue = 0.5f;

        [Header("Settings")]
        [SerializeField] private int chunkSize = 8;
        [SerializeField] private float fillSpeed = 1.5f;
        [SerializeField] private float clearSpeed = 6f;
        [SerializeField] private int subdivision = 24;
        [SerializeField] private int smoothIterations = 0;
        [SerializeField] private float smoothBeta = 0.35f;
        [SerializeField] private bool generateColliders = false;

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
        private HashSet<Vector2Int> activeTransitions = new HashSet<Vector2Int>();
        private bool isInitialized = false;
        private bool colliderDirty = false;

        // GC-free mesh construction lists
        private List<Vector3> builderVerts = new List<Vector3>(1024);
        private List<int> builderTris = new List<int>(2048);
        private List<Color> builderCols = new List<Color>(1024);
        private List<Vector2> builderUVs = new List<Vector2>(1024);
        private Dictionary<long, int> edgeVertexIndices = new Dictionary<long, int>(256);
        private List<KeyValuePair<long, long>> edgeSegments = new List<KeyValuePair<long, long>>(256);
        private float[] localD = new float[9];
        private Material particleMaterial;

        private float[,] cachedSubDensities;
        private float[] sinTable1;
        private float[] cosTable1;
        private float[,] sinTable2;
        private float[,] cosTable2;

        private void Awake()
        {
            // Auto-elevate low default values from prefabs/scene settings to guarantee smoothness
            smoothIterations = 0;
            if (smoothBeta <= 0.15f) smoothBeta = 0.35f;
            if (subdivision <= 12) subdivision = 16;
            PrepareLookupTables();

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

            if (generateColliders)
            {
                // Create CompositeCollider2D and Rigidbody2D on this object
                var rb = GetComponent<Rigidbody2D>();
                if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Static;

                var composite = GetComponent<CompositeCollider2D>();
                if (composite == null) composite = gameObject.AddComponent<CompositeCollider2D>();
                composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            }
        }

        private void PrepareLookupTables()
        {
            int sub = subdivision;
            cachedSubDensities = new float[sub + 1, sub + 1];
            sinTable1 = new float[sub + 1];
            cosTable1 = new float[sub + 1];
            sinTable2 = new float[sub + 1, sub + 1];
            cosTable2 = new float[sub + 1, sub + 1];

            for (int k = 0; k <= sub; k++)
            {
                float fraction = (float)k / sub;
                sinTable1[k] = Mathf.Sin(fraction * 3.14f);
                cosTable1[k] = Mathf.Cos(fraction * 3.14f);
            }

            for (int j = 0; j <= sub; j++)
            {
                for (int i = 0; i <= sub; i++)
                {
                    float B = ((float)j / sub * 7.2f) + ((float)i / sub * 5.4f);
                    sinTable2[j, i] = Mathf.Sin(B);
                    cosTable2[j, i] = Mathf.Cos(B);
                }
            }
        }

        public void SpawnDigParticles(Vector3 worldPos, Color color)
        {
            GameObject particleGo = new GameObject("DigParticles");
            particleGo.transform.position = worldPos;

            ParticleSystem ps = particleGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // Configure Particle System
            var main = ps.main;
            main.startColor = color;
            main.startSize = Random.Range(0.08f, 0.16f);
            main.startSpeed = Random.Range(1f, 3f);
            main.duration = 0.3f;
            main.loop = false;
            main.startLifetime = Random.Range(0.2f, 0.5f);
            main.gravityModifier = 1.5f;
            main.stopAction = ParticleSystemStopAction.Destroy;

            // Emission
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var burst = new ParticleSystem.Burst(0f, (short)Random.Range(8, 15));
            emission.SetBursts(new ParticleSystem.Burst[] { burst });

            // Shape
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.2f;

            // Renderer settings to make particles visible
            var psr = particleGo.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                if (particleMaterial == null)
                {
                    particleMaterial = new Material(Shader.Find("Sprites/Default"));
                }
                psr.material = particleMaterial;
                psr.sortingOrder = 6;
            }

            ps.Play();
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

            activeTransitions.Clear();
            colliderDirty = true;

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

            if (newType.IsDirt())
            {
                cellTypes[r, c] = newType;
                targetDensities[r, c] = 1f;
                // Only animate growth if the cell was truly empty (not just a type change)
                if (!oldType.IsDirt() && cellDensities[r, c] < 0.01f)
                {
                    cellDensities[r, c] = 0f;
                    activeTransitions.Add(new Vector2Int(r, c));
                }
            }
            else
            {
                targetDensities[r, c] = 0f;
                activeTransitions.Add(new Vector2Int(r, c));
            }

            MarkCellDirty(r, c);
            colliderDirty = true;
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

            List<Vector2Int> completed = null;
            foreach (var cell in activeTransitions)
            {
                int r = cell.x;
                int c = cell.y;
                float old = cellDensities[r, c];
                float target = targetDensities[r, c];
                float speed = (target < old) ? clearSpeed : fillSpeed;
                cellDensities[r, c] = Mathf.MoveTowards(
                    old,
                    target,
                    Time.deltaTime * speed
                );

                if (!Mathf.Approximately(old, cellDensities[r, c]))
                {
                    MarkCellDirty(r, c);
                    // Once density has fully reached 0, transition cellType to Empty
                    if (Mathf.Approximately(cellDensities[r, c], 0f) && targetDensities[r, c] == 0f)
                    {
                        cellTypes[r, c] = CellType.Empty;
                    }
                }

                // Check if transition is complete
                if (Mathf.Approximately(cellDensities[r, c], target))
                {
                    if (completed == null) completed = new List<Vector2Int>();
                    completed.Add(cell);
                    colliderDirty = true;
                }
            }
            if (completed != null)
            {
                foreach (var cell in completed)
                    activeTransitions.Remove(cell);
            }

            if (dirtyChunks.Count > 0)
            {
                foreach (var chunkPos in dirtyChunks)
                {
                    RebuildChunk(chunkPos.y, chunkPos.x, colliderDirty);
                }
                dirtyChunks.Clear();

                // Rebuild parent CompositeCollider2D only when collider is dirty
                if (colliderDirty)
                {
                    if (generateColliders)
                    {
                        var composite = GetComponent<CompositeCollider2D>();
                        if (composite != null)
                        {
                            composite.GenerateGeometry();
                        }
                    }
                    colliderDirty = false;
                }
            }
        }

        private void RebuildChunk(int cy, int cx, bool updateCollider)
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
                    
                    PolygonCollider2D collider = null;
                    if (generateColliders)
                    {
                        collider = subGo.AddComponent<PolygonCollider2D>();
                        collider.usedByComposite = true;
                    }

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

                RebuildSubRendererMesh(chunk.subRenderers[type], type, cy, cx, rMin, rMax, cMin, cMax, updateCollider);
            }
        }

        private void RebuildSubRendererMesh(SubRenderer sub, CellType styleType, int cy, int cx, int rMin, int rMax, int cMin, int cMax, bool updateCollider)
        {
            builderVerts.Clear();
            builderTris.Clear();
            builderCols.Clear();
            edgeVertexIndices.Clear();
            edgeSegments.Clear();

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

            Color cFill = fill; cFill.a = 0.35f;
            Color cEdge = edge; cEdge.a = 1f;

            for (int r = rMin; r <= rMax; r++)
            {
                for (int c = cMin; c <= cMax; c++)
                {
                    float cTL = SampleDensityForType(r,     c,     styleType);
                    float cTR = SampleDensityForType(r,     c + 1, styleType);
                    float cBL = SampleDensityForType(r + 1, c,     styleType);
                    float cBR = SampleDensityForType(r + 1, c + 1, styleType);

                    bool allSolid = (cTL >= 0.99f && cTR >= 0.99f && cBL >= 0.99f && cBR >= 0.99f);
                    bool allEmpty = (cTL <= 0.01f && cTR <= 0.01f && cBL <= 0.01f && cBR <= 0.01f);

                    if (allEmpty) continue;

                    // Populate local 3x3 density cache for this cell to avoid 16 samples per sub-cell (1,000x speedup)
                    localD[0] = cTL;
                    localD[1] = cTR;
                    localD[2] = SampleDensityForType(r,     c + 2, styleType);
                    localD[3] = cBL;
                    localD[4] = cBR;
                    localD[5] = SampleDensityForType(r + 1, c + 2, styleType);
                    localD[6] = SampleDensityForType(r + 2, c,     styleType);
                    localD[7] = SampleDensityForType(r + 2, c + 1, styleType);
                    localD[8] = SampleDensityForType(r + 2, c + 2, styleType);

                    int cellSubdivision = allSolid ? 1 : subdivision;

                    if (!allSolid)
                    {
                        // Precompute cell-level noise constants
                        float sinAr = Mathf.Sin(r * 3.14f);
                        float cosAr = Mathf.Cos(r * 3.14f);
                        float sinAc = Mathf.Sin(c * 3.14f);
                        float cosAc = Mathf.Cos(c * 3.14f);

                        float sinA2 = Mathf.Sin(r * 7.2f + c * 5.4f);
                        float cosA2 = Mathf.Cos(r * 7.2f + c * 5.4f);

                        for (int y = 0; y <= cellSubdivision; y++)
                        {
                            float rf = r + (float)y / cellSubdivision;
                            int r0 = Mathf.FloorToInt(rf);
                            int roTL = r0 - r;
                            float tx = rf - r0;
                            float sx = tx * tx * (3.0f - 2.0f * tx);

                            float sin_rf = sinAr * cosTable1[y] + cosAr * sinTable1[y];

                            for (int x = 0; x <= cellSubdivision; x++)
                            {
                                float cf = c + (float)x / cellSubdivision;
                                int c0 = Mathf.FloorToInt(cf);
                                int coTL = c0 - c;
                                float ty = cf - c0;
                                float sy = ty * ty * (3.0f - 2.0f * ty);

                                float dTL = localD[roTL * 3 + coTL];
                                float dTR = localD[roTL * 3 + (coTL + 1)];
                                float dBL = localD[(roTL + 1) * 3 + coTL];
                                float dBR = localD[(roTL + 1) * 3 + (coTL + 1)];

                                float density = Mathf.Lerp(
                                    Mathf.Lerp(dTL, dTR, sy),
                                    Mathf.Lerp(dBL, dBR, sy),
                                    sx
                                );

                                if (density > 0.05f && density < 0.95f)
                                {
                                    float cos_cf = cosAc * cosTable1[x] - sinAc * sinTable1[x];
                                    float term1 = sin_rf * cos_cf * 0.05f;
                                    float term2 = (sinA2 * cosTable2[y, x] + cosA2 * sinTable2[y, x]) * 0.025f;
                                    density += term1 + term2;
                                }

                                cachedSubDensities[y, x] = density;
                            }
                        }
                    }

                    for (int j = 0; j < cellSubdivision; j++)
                    {
                        for (int i = 0; i < cellSubdivision; i++)
                        {
                            float rf = r + (float)j / cellSubdivision;
                            float cf = c + (float)i / cellSubdivision;
                            float step = 1f / cellSubdivision;

                            int r_sub = r * cellSubdivision + j;
                            int c_sub = c * cellSubdivision + i;

                            long edge0_id = GetEdgeID(true, r_sub + 1, c_sub);
                            long edge1_id = GetEdgeID(false, r_sub, c_sub + 1);
                            long edge2_id = GetEdgeID(true, r_sub, c_sub);
                            long edge3_id = GetEdgeID(false, r_sub, c_sub);

                            float vTL, vTR, vBL, vBR;
                            if (allSolid)
                            {
                                vTL = vTR = vBL = vBR = 1f;
                            }
                            else
                            {
                                vTL = cachedSubDensities[j, i];
                                vTR = cachedSubDensities[j, i + 1];
                                vBL = cachedSubDensities[j + 1, i];
                                vBR = cachedSubDensities[j + 1, i + 1];
                            }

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

            sub.mesh.Clear();
            sub.mesh.indexFormat = IndexFormat.UInt32;
            sub.mesh.SetVertices(builderVerts);
            sub.mesh.SetTriangles(builderTris, 0);
            sub.mesh.SetColors(builderCols);

            // Standard UV generation using reused list
            builderUVs.Clear();
            int vertCount = builderVerts.Count;
            for (int i = 0; i < vertCount; i++)
            {
                builderUVs.Add(new Vector2(builderVerts[i].x / cellSize, builderVerts[i].y / cellSize));
            }
            sub.mesh.SetUVs(0, builderUVs);

            sub.mesh.RecalculateNormals();
            sub.mesh.RecalculateBounds();

            sub.meshFilter.sharedMesh = sub.mesh;

            if (updateCollider && generateColliders && sub.polyCollider != null)
            {
                // Chain boundary segments into closed loops or open paths
                List<EdgePath> loops = ChainEdgeSegments(edgeSegments);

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

                // Update PolygonCollider2D paths
                TerrainColliderBuilder.BuildCollider(sub.polyCollider, smoothedSegments);
            }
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
            // Use non-overlapping bit fields:
            // bit 0: orientation (horizontal/vertical)
            // bits 1-21: row offset (21 bits = ~2M range)
            // bits 22-42: col offset (21 bits = ~2M range)
            long ro = (long)(r + 100000) & 0x1FFFFFL;
            long co = (long)(c + 100000) & 0x1FFFFFL;
            return (isHorizontal ? 1L : 0L) | (ro << 1) | (co << 22);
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

        // Pure bilinear interpolation of cell densities, filtered by style type.
        // Same type and other dirt types contribute density (no gaps between dirt variants).
        // Only truly empty/non-dirt cells return 0.
        private float GetInterpolatedDensity(float r_frac, float c_frac, CellType styleType)
        {
            int r0 = Mathf.FloorToInt(r_frac);
            int c0 = Mathf.FloorToInt(c_frac);

            float dTL = SampleDensityForType(r0,     c0,     styleType);
            float dTR = SampleDensityForType(r0,     c0 + 1, styleType);
            float dBL = SampleDensityForType(r0 + 1, c0,     styleType);
            float dBR = SampleDensityForType(r0 + 1, c0 + 1, styleType);

            float tx = r_frac - r0;
            float ty = c_frac - c0;

            // Apply smoothstep s-curve to round out the Marching Squares contours
            float sx = tx * tx * (3.0f - 2.0f * tx);
            float sy = ty * ty * (3.0f - 2.0f * ty);

            float density = Mathf.Lerp(
                Mathf.Lerp(dTL, dTR, sy),
                Mathf.Lerp(dBL, dBR, sy),
                sx
            );

            // Add static organic waviness to the contours (cave-like feeling)
            float organicNoise = (Mathf.Sin(r_frac * 3.14f) * Mathf.Cos(c_frac * 3.14f) * 0.05f) +
                                 (Mathf.Sin(r_frac * 7.2f + c_frac * 5.4f) * 0.025f);

            // Only apply noise to transitional densities (near the boundary) to keep solid/empty areas clean
            if (density > 0.05f && density < 0.95f)
            {
                density += organicNoise;
            }

            return density;
        }

        // Fast local density interpolation using pre-sampled 3x3 cache (localD)
        private float GetLocalInterpolatedDensity(float rf, float cf, int r, int c)
        {
            int r0 = Mathf.FloorToInt(rf);
            int c0 = Mathf.FloorToInt(cf);

            int roTL = r0 - r;
            int coTL = c0 - c;

            float dTL = localD[roTL * 3 + coTL];
            float dTR = localD[roTL * 3 + (coTL + 1)];
            float dBL = localD[(roTL + 1) * 3 + coTL];
            float dBR = localD[(roTL + 1) * 3 + (coTL + 1)];

            float tx = rf - r0;
            float ty = cf - c0;

            float sx = tx * tx * (3.0f - 2.0f * tx);
            float sy = ty * ty * (3.0f - 2.0f * ty);

            float density = Mathf.Lerp(
                Mathf.Lerp(dTL, dTR, sy),
                Mathf.Lerp(dBL, dBR, sy),
                sx
            );

            // Add static organic waviness to the contours (cave-like feeling)
            float organicNoise = (Mathf.Sin(rf * 3.14f) * Mathf.Cos(cf * 3.14f) * 0.05f) +
                                 (Mathf.Sin(rf * 7.2f + cf * 5.4f) * 0.025f);

            // Only apply noise to transitional densities (near the boundary) to keep solid/empty areas clean
            if (density > 0.05f && density < 0.95f)
            {
                density += organicNoise;
            }

            return density;
        }

        // Returns density for the requested style type.
        // Same type → actual density (animated transitions)
        // Different dirt type → actual density (prevents gaps between dirt variants)
        // Empty/non-dirt/out-of-bounds → 0
        private float SampleDensityForType(int r, int c, CellType styleType)
        {
            if (r < 0 || r >= rows || c < 0 || c >= columns)
                return 0f;

            CellType ct = cellTypes[r, c];
            if (ct == styleType)
                return cellDensities[r, c];

            // Other dirt types still contribute density to prevent seams
            if (ct.IsDirt())
                return cellDensities[r, c];

            return 0f;
        }

        private float SampleDensity(int r, int c)
        {
            if (r < 0 || r >= rows || c < 0 || c >= columns)
                return 0f;

            return cellDensities[r, c];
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
