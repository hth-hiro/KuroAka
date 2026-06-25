using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KuroAka.Editor
{
    [CustomEditor(typeof(AirPathBakeVolume))]
    public sealed class AirPathBakeVolumeEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            GUILayout.Space(8f);
            if (GUILayout.Button("Bake Air Path"))
            {
                AirPathBakeVolume volume = (AirPathBakeVolume)target;
                Bake(volume);
            }
        }

        private static void Bake(AirPathBakeVolume volume)
        {
            if (volume == null)
            {
                return;
            }

            Bounds bounds = volume.WorldBounds;
            float cellSize = volume.CellSize;
            int countX = Mathf.Max(1, Mathf.CeilToInt(bounds.size.x / cellSize));
            int countY = Mathf.Max(1, Mathf.CeilToInt(bounds.size.y / cellSize));
            int countZ = Mathf.Max(1, Mathf.CeilToInt(bounds.size.z / cellSize));
            int cellCount = countX * countY * countZ;

            int[] cellToNode = new int[cellCount];
            for (int i = 0; i < cellToNode.Length; i++)
            {
                cellToNode[i] = -1;
            }

            List<Vector3> nodePositions = new List<Vector3>(cellCount);
            List<int> manualNodeIndices = new List<int>();
            List<AirPathManualNode> manualNodes = new List<AirPathManualNode>();
            Vector3 min = bounds.min;
            for (int z = 0; z < countZ; z++)
            {
                for (int y = 0; y < countY; y++)
                {
                    for (int x = 0; x < countX; x++)
                    {
                        Vector3 center = min + new Vector3(
                            (x + 0.5f) * cellSize,
                            (y + 0.5f) * cellSize,
                            (z + 0.5f) * cellSize);

                        if (!bounds.Contains(center))
                        {
                            continue;
                        }

                        if (Physics.CheckSphere(
                                center,
                                volume.ThreadRadius,
                                volume.ObstacleMask,
                                QueryTriggerInteraction.Ignore))
                        {
                            continue;
                        }

                        int cellIndex = ToCellIndex(x, y, z, countX, countY);
                        cellToNode[cellIndex] = nodePositions.Count;
                        nodePositions.Add(center);
                    }
                }
            }

            if (volume.IncludeManualNodes)
            {
                CollectManualNodes(volume, bounds, nodePositions, manualNodeIndices, manualNodes);
            }

            List<Vector3Int> directions = BuildDirections(volume.NeighborMode);
            List<int>[] neighbors = new List<int>[nodePositions.Count];
            for (int i = 0; i < neighbors.Length; i++)
            {
                neighbors[i] = new List<int>(directions.Count);
            }

            for (int z = 0; z < countZ; z++)
            {
                for (int y = 0; y < countY; y++)
                {
                    for (int x = 0; x < countX; x++)
                    {
                        int nodeIndex = cellToNode[ToCellIndex(x, y, z, countX, countY)];
                        if (nodeIndex < 0)
                        {
                            continue;
                        }

                        Vector3 from = nodePositions[nodeIndex];
                        for (int i = 0; i < directions.Count; i++)
                        {
                            Vector3Int dir = directions[i];
                            int nx = x + dir.x;
                            int ny = y + dir.y;
                            int nz = z + dir.z;
                            if (nx < 0 || ny < 0 || nz < 0 || nx >= countX || ny >= countY || nz >= countZ)
                            {
                                continue;
                            }

                            int neighborIndex = cellToNode[ToCellIndex(nx, ny, nz, countX, countY)];
                            if (neighborIndex < 0)
                            {
                                continue;
                            }

                            Vector3 to = nodePositions[neighborIndex];
                            if (AirPathSmoother.HasClearSegment(from, to, volume.ThreadRadius, volume.ObstacleMask))
                            {
                                neighbors[nodeIndex].Add(neighborIndex);
                            }
                        }
                    }
                }
            }

            ConnectManualNodes(volume, nodePositions, manualNodeIndices, manualNodes, neighbors);

            AirPathBakeData.Node[] bakedNodes = new AirPathBakeData.Node[nodePositions.Count];
            for (int i = 0; i < bakedNodes.Length; i++)
            {
                bakedNodes[i] = new AirPathBakeData.Node
                {
                    Position = nodePositions[i],
                    Neighbors = neighbors[i].ToArray(),
                };
            }

            AirPathBakeData data = volume.BakeData;
            if (data == null)
            {
                data = CreateBakeDataAsset(volume);
                volume.SetBakeData(data);
            }

            Undo.RecordObject(data, "Bake Air Path Data");
            data.SetBakeData(
                bounds,
                cellSize,
                volume.ThreadRadius,
                volume.ObstacleMask,
                volume.NeighborMode,
                bakedNodes);
            EditorUtility.SetDirty(data);
            EditorUtility.SetDirty(volume);
            AssetDatabase.SaveAssets();

            KuLogger.Log($"[AirPath] Baked {bakedNodes.Length} nodes for '{volume.name}'.");
        }

        private static void CollectManualNodes(
            AirPathBakeVolume volume,
            Bounds bounds,
            List<Vector3> nodePositions,
            List<int> manualNodeIndices,
            List<AirPathManualNode> manualNodes)
        {
            AirPathManualNode[] sceneNodes = FindObjectsByType<AirPathManualNode>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            for (int i = 0; i < sceneNodes.Length; i++)
            {
                AirPathManualNode manualNode = sceneNodes[i];
                if (manualNode == null || !manualNode.IncludeInBake)
                {
                    continue;
                }

                Vector3 position = manualNode.Position;
                if (!bounds.Contains(position))
                {
                    continue;
                }

                if (Physics.CheckSphere(
                        position,
                        volume.ThreadRadius,
                        volume.ObstacleMask,
                        QueryTriggerInteraction.Ignore))
                {
                    KuLogger.LogWarning($"[AirPath] Manual node '{manualNode.name}' overlaps an obstacle and was skipped.");
                    continue;
                }

                manualNodeIndices.Add(nodePositions.Count);
                manualNodes.Add(manualNode);
                nodePositions.Add(position);
            }
        }

        private static void ConnectManualNodes(
            AirPathBakeVolume volume,
            List<Vector3> nodePositions,
            List<int> manualNodeIndices,
            List<AirPathManualNode> manualNodes,
            List<int>[] neighbors)
        {
            for (int i = 0; i < manualNodeIndices.Count; i++)
            {
                int manualIndex = manualNodeIndices[i];
                AirPathManualNode manualNode = manualNodes[i];
                Vector3 from = nodePositions[manualIndex];
                float connectRadius = manualNode.GetConnectRadius(volume.DefaultManualConnectRadius);
                float connectRadiusSqr = connectRadius * connectRadius;

                if (connectRadius <= 0f)
                {
                    continue;
                }

                for (int targetIndex = 0; targetIndex < nodePositions.Count; targetIndex++)
                {
                    if (targetIndex == manualIndex)
                    {
                        continue;
                    }

                    Vector3 to = nodePositions[targetIndex];
                    if ((to - from).sqrMagnitude > connectRadiusSqr)
                    {
                        continue;
                    }

                    if (!AirPathSmoother.HasClearSegment(from, to, volume.ThreadRadius, volume.ObstacleMask))
                    {
                        continue;
                    }

                    AddUnique(neighbors[manualIndex], targetIndex);
                    if (manualNode.Bidirectional)
                    {
                        AddUnique(neighbors[targetIndex], manualIndex);
                    }
                }
            }
        }

        private static void AddUnique(List<int> list, int value)
        {
            if (!list.Contains(value))
            {
                list.Add(value);
            }
        }

        private static AirPathBakeData CreateBakeDataAsset(AirPathBakeVolume volume)
        {
            const string rootFolder = "Assets/Project/Data";
            const string airPathFolder = "Assets/Project/Data/AirPath";
            EnsureFolder("Assets/Project", "Data");
            EnsureFolder(rootFolder, "AirPath");

            Scene scene = volume.gameObject.scene;
            string sceneName = scene.IsValid() ? scene.name : "Scene";
            string assetName = $"{sceneName}_{volume.name}_AirPathBakeData.asset";
            string path = AssetDatabase.GenerateUniqueAssetPath($"{airPathFolder}/{assetName}");
            AirPathBakeData data = CreateInstance<AirPathBakeData>();
            AssetDatabase.CreateAsset(data, path);
            AssetDatabase.ImportAsset(path);
            return data;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string fullPath = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(fullPath))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static List<Vector3Int> BuildDirections(AirPathNeighborMode mode)
        {
            List<Vector3Int> directions = new List<Vector3Int>(26);
            for (int z = -1; z <= 1; z++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        if (x == 0 && y == 0 && z == 0)
                        {
                            continue;
                        }

                        int axisCount = 0;
                        axisCount += x != 0 ? 1 : 0;
                        axisCount += y != 0 ? 1 : 0;
                        axisCount += z != 0 ? 1 : 0;

                        if (mode == AirPathNeighborMode.SixDirections && axisCount > 1)
                        {
                            continue;
                        }

                        if (mode == AirPathNeighborMode.EighteenDirections && axisCount > 2)
                        {
                            continue;
                        }

                        directions.Add(new Vector3Int(x, y, z));
                    }
                }
            }

            return directions;
        }

        private static int ToCellIndex(int x, int y, int z, int countX, int countY)
        {
            return x + (y * countX) + (z * countX * countY);
        }
    }
}
