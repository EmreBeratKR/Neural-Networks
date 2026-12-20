using System.Collections.Generic;
using UnityEngine;

namespace DonkeyKong
{
    public class DonkeyKongPathProgress
    {
        private const float FloorClusterGapY = 0.55f;

        private readonly List<Vector2> m_Nodes = new();
        private readonly List<List<int>> m_Floors = new();
        private readonly Dictionary<DonkeyKongLadder, (int bottom, int top)> m_LadderNodes = new();
        private readonly float[] m_DistToGoal;
        private readonly int[] m_NextToGoal;
        private readonly float[] m_SplitYs;
        private readonly float m_Floor0MinY;
        private readonly float m_StartDistance;


        public DonkeyKongPathProgress(Vector2 startPosition, Vector2 princessPosition, DonkeyKongLadder[] ladders)
        {
            const int startIndex = 0;
            const int princessIndex = 1;

            m_Nodes.Add(startPosition);
            m_Nodes.Add(princessPosition);

            foreach (var ladder in ladders)
            {
                if (ladder.IsBroken()) continue;

                var bottomIndex = m_Nodes.Count;
                m_Nodes.Add(ladder.GetBottomRectCenter());

                var topIndex = m_Nodes.Count;
                m_Nodes.Add(ladder.GetTopRectCenter());

                m_LadderNodes[ladder] = (bottomIndex, topIndex);
            }

            // Cluster nodes into floors by Y coordinate.
            var sortedIndices = new List<int>(m_Nodes.Count);
            for (var i = 0; i < m_Nodes.Count; i++)
            {
                sortedIndices.Add(i);
            }

            sortedIndices.Sort((a, b) => m_Nodes[a].y.CompareTo(m_Nodes[b].y));

            var currentFloor = new List<int> { sortedIndices[0] };
            for (var i = 1; i < sortedIndices.Count; i++)
            {
                var prevIndex = sortedIndices[i - 1];
                var currIndex = sortedIndices[i];

                if (m_Nodes[currIndex].y - m_Nodes[prevIndex].y > FloorClusterGapY)
                {
                    m_Floors.Add(currentFloor);
                    currentFloor = new List<int>();
                }

                currentFloor.Add(currIndex);
            }

            m_Floors.Add(currentFloor);

            m_Floor0MinY = m_Nodes[m_Floors[0][0]].y;
            m_SplitYs = new float[Mathf.Max(0, m_Floors.Count - 1)];

            for (var f = 0; f < m_SplitYs.Length; f++)
            {
                var lowerMaxY = m_Nodes[m_Floors[f][^1]].y;
                var upperMinY = m_Nodes[m_Floors[f + 1][0]].y;
                m_SplitYs[f] = 0.5f * (lowerMaxY + upperMinY);
            }

            // Build weighted adjacency list (horizontal floor edges + unbroken ladder edges).
            var nodeCount = m_Nodes.Count;
            var adjacency = new List<(int to, float weight)>[nodeCount];
            for (var i = 0; i < nodeCount; i++)
            {
                adjacency[i] = new List<(int to, float weight)>();
            }

            foreach (var floor in m_Floors)
            {
                for (var i = 0; i < floor.Count; i++)
                {
                    var a = floor[i];
                    for (var j = i + 1; j < floor.Count; j++)
                    {
                        var b = floor[j];
                        var dist = Mathf.Abs(m_Nodes[a].x - m_Nodes[b].x);
                        adjacency[a].Add((b, dist));
                        adjacency[b].Add((a, dist));
                    }
                }
            }

            foreach (var pair in m_LadderNodes.Values)
            {
                var dist = Mathf.Abs(m_Nodes[pair.top].y - m_Nodes[pair.bottom].y);
                adjacency[pair.bottom].Add((pair.top, dist));
                adjacency[pair.top].Add((pair.bottom, dist));
            }

            // Dijkstra from Princess node to compute shortest path distance to goal for every node.
            m_DistToGoal = new float[nodeCount];
            m_NextToGoal = new int[nodeCount];
            var visited = new bool[nodeCount];
            for (var i = 0; i < nodeCount; i++)
            {
                m_DistToGoal[i] = float.PositiveInfinity;
                m_NextToGoal[i] = -1;
            }

            m_DistToGoal[princessIndex] = 0f;

            for (var iter = 0; iter < nodeCount; iter++)
            {
                var u = -1;
                var best = float.PositiveInfinity;

                for (var i = 0; i < nodeCount; i++)
                {
                    if (!visited[i] && m_DistToGoal[i] < best)
                    {
                        best = m_DistToGoal[i];
                        u = i;
                    }
                }

                if (u == -1) break;
                visited[u] = true;

                foreach (var edge in adjacency[u])
                {
                    var candidate = m_DistToGoal[u] + edge.weight;
                    if (candidate < m_DistToGoal[edge.to])
                    {
                        m_DistToGoal[edge.to] = candidate;
                        m_NextToGoal[edge.to] = u;
                    }
                }
            }

            m_StartDistance = float.IsInfinity(m_DistToGoal[startIndex]) ? 0f : m_DistToGoal[startIndex];
        }


        public void DrawGizmos()
        {
            // Draw floor split boundaries.
            Gizmos.color = new Color(1f, 1f, 1f, 0.25f);
            for (var i = 0; i < m_SplitYs.Length; i++)
            {
                var y = m_SplitYs[i];
                Gizmos.DrawLine(new Vector3(-4.5f, y, 0f), new Vector3(4.5f, y, 0f));
            }

            // Draw horizontal floor connections (between adjacent nodes on each floor).
            Gizmos.color = new Color(0f, 0.8f, 1f, 0.35f);
            for (var f = 0; f < m_Floors.Count; f++)
            {
                var floor = new List<int>(m_Floors[f]);
                floor.Sort((a, b) => m_Nodes[a].x.CompareTo(m_Nodes[b].x));
                for (var i = 0; i < floor.Count - 1; i++)
                {
                    Gizmos.DrawLine(m_Nodes[floor[i]], m_Nodes[floor[i + 1]]);
                }
            }

            // Draw unbroken ladder climb edges.
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.6f);
            foreach (var pair in m_LadderNodes.Values)
            {
                Gizmos.DrawLine(m_Nodes[pair.bottom], m_Nodes[pair.top]);
            }

            // Highlight shortest path from Start (0) to Princess (1).
            var curr = 0;
            var guard = 0;
            while (curr != -1 && m_NextToGoal[curr] != -1 && guard++ < m_Nodes.Count)
            {
                var next = m_NextToGoal[curr];
#if UNITY_EDITOR
                UnityEditor.Handles.color = Color.yellow;
                UnityEditor.Handles.DrawAAPolyLine(4f, m_Nodes[curr], m_Nodes[next]);
#else
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(m_Nodes[curr], m_Nodes[next]);
#endif
                curr = next;
            }

            // Draw nodes colored by progress gradient (red -> green) with progress labels.
            for (var i = 0; i < m_Nodes.Count; i++)
            {
                var progress = float.IsInfinity(m_DistToGoal[i])
                    ? 0f
                    : Mathf.Max(0f, m_StartDistance - m_DistToGoal[i]);
                var t = m_StartDistance > 0f ? Mathf.Clamp01(progress / m_StartDistance) : 0f;

                Gizmos.color = Color.Lerp(Color.red, Color.green, t);
                Gizmos.DrawSphere(m_Nodes[i], 0.09f);

#if UNITY_EDITOR
                UnityEditor.Handles.Label(m_Nodes[i] + Vector2.up * 0.14f, $"{progress:F1}");
#endif
            }
        }


        public float EvaluateProgress(Vector2 position, DonkeyKongLadder climbingLadder)
        {
            if (climbingLadder != null)
            {
                if (!climbingLadder.IsBroken() && m_LadderNodes.TryGetValue(climbingLadder, out var pair))
                {
                    var bottomY = m_Nodes[pair.bottom].y;
                    var topY = m_Nodes[pair.top].y;
                    var clampedY = Mathf.Clamp(position.y, Mathf.Min(bottomY, topY), Mathf.Max(bottomY, topY));

                    var distViaBottom = Mathf.Abs(clampedY - bottomY) + m_DistToGoal[pair.bottom];
                    var distViaTop = Mathf.Abs(topY - clampedY) + m_DistToGoal[pair.top];
                    var remaining = Mathf.Min(distViaBottom, distViaTop);

                    return Mathf.Max(0f, m_StartDistance - remaining);
                }

                // Ignore height gained on broken ladders by evaluating at the ladder's base.
                position = climbingLadder.GetBottomRectCenter();
            }

            var floorIndex = 0;
            while (floorIndex < m_SplitYs.Length && position.y > m_SplitYs[floorIndex])
            {
                floorIndex++;
            }

            var bestRemaining = float.PositiveInfinity;
            var floor = m_Floors[floorIndex];

            for (var i = 0; i < floor.Count; i++)
            {
                var nodeIndex = floor[i];
                var candidate = Mathf.Abs(position.x - m_Nodes[nodeIndex].x) + m_DistToGoal[nodeIndex];
                if (candidate < bestRemaining)
                {
                    bestRemaining = candidate;
                }
            }

            if (floorIndex == 0 && position.y < m_Floor0MinY - 0.5f)
            {
                bestRemaining += m_Floor0MinY - position.y;
            }

            return Mathf.Max(0f, m_StartDistance - bestRemaining);
        }
    }
}
