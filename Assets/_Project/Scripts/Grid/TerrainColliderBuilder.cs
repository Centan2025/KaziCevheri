using System.Collections.Generic;
using UnityEngine;

namespace KaziCevheri.Grid
{
    public static class TerrainColliderBuilder
    {
        public static void BuildCollider(PolygonCollider2D polyCollider, List<KeyValuePair<Vector2, Vector2>> segments)
        {
            polyCollider.pathCount = 0;
            if (segments == null || segments.Count == 0) return;

            List<List<Vector2>> paths = new List<List<Vector2>>();
            List<KeyValuePair<Vector2, Vector2>> remainingSegments = new List<KeyValuePair<Vector2, Vector2>>(segments);

            const float tolerance = 0.005f;
            const float toleranceSq = tolerance * tolerance;

            while (remainingSegments.Count > 0)
            {
                List<Vector2> currentPath = new List<Vector2>();
                var first = remainingSegments[0];
                remainingSegments.RemoveAt(0);

                currentPath.Add(first.Key);
                currentPath.Add(first.Value);

                bool added = true;
                while (added)
                {
                    added = false;
                    Vector2 end = currentPath[currentPath.Count - 1];
                    Vector2 start = currentPath[0];

                    for (int i = 0; i < remainingSegments.Count; i++)
                    {
                        var s = remainingSegments[i];
                        
                        // Check if s.Key connects to end
                        if (Vector2.SqrMagnitude(s.Key - end) < toleranceSq)
                        {
                            currentPath.Add(s.Value);
                            remainingSegments.RemoveAt(i);
                            added = true;
                            break;
                        }
                        // Check if s.Value connects to end
                        else if (Vector2.SqrMagnitude(s.Value - end) < toleranceSq)
                        {
                            currentPath.Add(s.Key);
                            remainingSegments.RemoveAt(i);
                            added = true;
                            break;
                        }
                        // Check if s.Value connects to start
                        else if (Vector2.SqrMagnitude(s.Value - start) < toleranceSq)
                        {
                            currentPath.Insert(0, s.Key);
                            remainingSegments.RemoveAt(i);
                            added = true;
                            break;
                        }
                        // Check if s.Key connects to start
                        else if (Vector2.SqrMagnitude(s.Key - start) < toleranceSq)
                        {
                            currentPath.Insert(0, s.Value);
                            remainingSegments.RemoveAt(i);
                            added = true;
                            break;
                        }
                    }
                }

                if (currentPath.Count >= 2)
                {
                    // Close the path if start and end are not already closed
                    if (Vector2.SqrMagnitude(currentPath[0] - currentPath[currentPath.Count - 1]) > toleranceSq)
                    {
                        currentPath.Add(currentPath[0]);
                    }
                    paths.Add(currentPath);
                }
            }

            polyCollider.pathCount = paths.Count;
            for (int i = 0; i < paths.Count; i++)
            {
                polyCollider.SetPath(i, paths[i].ToArray());
            }
        }
    }
}
