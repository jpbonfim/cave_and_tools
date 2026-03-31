    using UnityEngine;
using System;
using System.Collections.Generic;

public class MapGenerator : MonoBehaviour
{
    [Range(0, 100)]
    public int randomFillPercentage;
    public int height, width;
    [Range(0, 100)]
    public int finalRandomFillPercentage;
    public int finalHeight, finalWidth;
    public int squareSize = 1;
    public int borderSize = 1;
    public string seed;
    public bool useRandomSeed;

    public int smoothLevel = 5;
    public int neightborsRange = 3;

    public bool shouldProcessMap;
    public int wallThresholdSize = 50;
    public int roomThresholdSize = 50;
    public int passageRadius = 3;

    [Header("Spawn Configuration")]
    public float spawnEdgesMinDistance = 2.0f;
    public float goalStartMinDistance = 20f;
    public float goalEdgesMinDistance = 2.0f;

    public int[,] map;
    
    // Spawn positions calculated during map generation
    private Vector3 calculatedPlayerSpawnPosition;
    private Vector3 calculatedGoalSpawnPosition;
    
    public Vector3 PlayerSpawnPosition => calculatedPlayerSpawnPosition;
    public Vector3 GoalSpawnPosition => calculatedGoalSpawnPosition;

    void Start()
    {
        // Generation now controlled by ProceduralMapManager
        // GenerateMap();
    }

    void Update()
    {

    }

    /// <summary>
    /// Public method to trigger map generation externally (called by ProceduralMapManager)
    /// </summary>
    public void GenerateMapExternal()
    {
        if (SettingsManager.Instance.GetStage() > 3)
        {
            randomFillPercentage = finalRandomFillPercentage;
            height = finalHeight;
            width = finalWidth;
        }

        GenerateMap();
    }

    void GenerateMap()
    {
        map = new int[width, height];
        RandomFillMap();

        for (int i = 0; i < smoothLevel; i++) SmoothMap();

        if (shouldProcessMap) ProcessMap();

        int[,] borderedMap = new int[width + borderSize * 2, height + borderSize * 2];

        for (int x = 0; x < borderedMap.GetLength(0); x++)
            for (int y = 0; y < borderedMap.GetLength(1); y++)
            {
                if (x >= borderSize && x < width + borderSize && y >= borderSize && y < height + borderSize)
                {
                    borderedMap[x, y] = map[x - borderSize, y - borderSize];
                }
                else
                {
                    borderedMap[x, y] = 1;
                }
            }

        MeshGenerator meshGen = GetComponent<MeshGenerator>();
        meshGen.GenerateMesh(borderedMap, squareSize);
    }

    void RandomFillMap()
    {
        if (useRandomSeed) seed = Time.time.ToString();

        System.Random prng = new System.Random(seed.GetHashCode());

        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                if (x == 0 || x == width - 1 || y == 0 || y == height - 1) map[x, y] = 1;
                else map[x, y] = (prng.Next(0, 100) < randomFillPercentage) ? 1 : 0;
            }
    }

    void SmoothMap()
    {
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                int neighbourWallTiles = GetSurroundingWallCount(x, y);

                if (neighbourWallTiles > (neightborsRange * neightborsRange - 1) / 2) map[x, y] = 1;
                else if (neighbourWallTiles < (neightborsRange * neightborsRange - 1) / 2) map[x, y] = 0;
            }
    }

    int GetSurroundingWallCount(int x, int y)
    {
        int range = (neightborsRange - 1) / 2;
        int wallCounter = 0;
        for (int dx = -range; dx <= range; dx++)
            for (int dy = -range; dy <= range; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                if (IsInMapRange(x + dx, y + dy))
                    wallCounter += map[x + dx, y + dy];
                else wallCounter++;
            }

        return wallCounter;
    }

    bool IsInMapRange(int x, int y)
    {
        return x >= 0 && x < width && y >= 0 && y < height;
    }

    List<Coord> GetRegionTiles(int startX, int startY)
    {
        List<Coord> tiles = new List<Coord>();
        int[,] mapFlags = new int[width, height];
        int tileType = map[startX, startY];

        Queue<Coord> queue = new();
        queue.Enqueue(new Coord(startX, startY));
        mapFlags[startX, startY] = 1;

        while (queue.Count > 0)
        {
            Coord tile = queue.Dequeue();
            tiles.Add(tile);

            for (int x = tile.tileX - 1; x <= tile.tileX + 1; x++)
                for (int y = tile.tileY - 1; y <= tile.tileY + 1; y++)
                {
                    if (IsInMapRange(x, y) && (y == tile.tileY || x == tile.tileX) && mapFlags[x, y] == 0 && map[x, y] == tileType)
                    {
                        mapFlags[x, y] = 1;
                        queue.Enqueue(new Coord(x, y));
                    }
                }
        }

        return tiles;
    }

    List<List<Coord>> GetRegions(int tileType)
    {
        List<List<Coord>> regions = new();
        int[,] mapFlags = new int[width, height];

        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                if (mapFlags[x, y] == 0 && map[x, y] == tileType)
                {
                    List<Coord> newRegion = GetRegionTiles(x, y);
                    regions.Add(newRegion);

                    foreach (Coord tile in newRegion)
                    {
                        mapFlags[tile.tileX, tile.tileY] = 1;
                    }
                }
            }

        return regions;
    }

    void ProcessMap()
    {
        List<List<Coord>> wallRegions = GetRegions(1);
        foreach (List<Coord> wallRegion in wallRegions)
        {
            if (wallRegion.Count < wallThresholdSize)
            {
                foreach (Coord tile in wallRegion)
                {
                    map[tile.tileX, tile.tileY] = 0;
                }
            }
        }

        List<List<Coord>> roomRegions = GetRegions(0);
        List<Room> survivingRooms = new();
        foreach (List<Coord> roomRegion in roomRegions)
        {
            if (roomRegion.Count < roomThresholdSize)
            {
                foreach (Coord tile in roomRegion)
                {
                    map[tile.tileX, tile.tileY] = 1;
                }
            }
            else
            {
                survivingRooms.Add(new Room(roomRegion, map));
            }
        }

        survivingRooms.Sort();
        survivingRooms[0].isMainRoom = true;
        survivingRooms[0].SetAccessibleFromMainRoom();
        ConnectClosestRooms(survivingRooms);

        // Spawn Room
        Debug.Log("Spanw Player");
        System.Random prng = new System.Random((int)(Time.realtimeSinceStartup * 1000));
        int startRoomIdx = prng.Next(survivingRooms.Count);
        Room startRoom = survivingRooms[startRoomIdx];
        int tileIdx = -1;
        for (int i = 0; i < startRoom.tiles.Count * 10; i++)
        {
            tileIdx = prng.Next(startRoom.tiles.Count);
            Coord tile = startRoom.tiles[tileIdx];

            float minDistance = 100;
            foreach (Coord edge in startRoom.edgeTiles)
            {
                float distance =
                    Mathf.Pow(tile.tileX - edge.tileX, 2) +
                    Mathf.Pow(tile.tileY - edge.tileY, 2);

                if (distance < minDistance) minDistance = distance;
            }

            if (minDistance <= spawnEdgesMinDistance) break;
        }

        Coord spawnTile = startRoom.tiles[tileIdx];
        float mapHeight = height * squareSize;
        float mapWidth = width * squareSize;
        Vector3 spawnPosition = new Vector3(
            (-mapWidth / 2) + spawnTile.tileX * squareSize + squareSize / 2,
            0,
            (-mapHeight / 2) + spawnTile.tileY * squareSize + squareSize / 2);

        Debug.Log($"[MapGenerator] Player Spawn Position (Tile): ({spawnTile.tileX},{spawnTile.tileY})");
        Debug.Log($"[MapGenerator] Player Spawn Position (World): {spawnPosition}");
        
        // Store the calculated spawn position
        calculatedPlayerSpawnPosition = spawnPosition;

        // Spawn Goal
        int goalRoomIdx = -1, goalTileIdx = -1;
        float goalStartDistance = 0, localGoalEdgesMinDistance = float.MaxValue;
        Coord goalTile;
        do
        {
            goalRoomIdx = prng.Next(survivingRooms.Count);
            if (goalRoomIdx == startRoomIdx) continue;

            Room goalRoom = survivingRooms[goalRoomIdx];
            goalTileIdx = prng.Next(goalRoom.tiles.Count);
            goalTile = goalRoom.tiles[goalTileIdx];
            goalStartDistance =
                Mathf.Pow(goalTile.tileX - spawnTile.tileX, 2) +
                Mathf.Pow(goalTile.tileY - spawnTile.tileY, 2);

            foreach (Coord edge in goalRoom.edgeTiles)
            {
                float distance =
                    Mathf.Pow(goalTile.tileX - edge.tileX, 2) +
                    Mathf.Pow(goalTile.tileY - edge.tileY, 2);

                if (distance < localGoalEdgesMinDistance) localGoalEdgesMinDistance = distance;
            }
        } while (goalRoomIdx == startRoomIdx || goalStartDistance < goalStartMinDistance && localGoalEdgesMinDistance < goalEdgesMinDistance);

        goalTile = survivingRooms[goalRoomIdx].tiles[goalTileIdx];
        Vector3 goalPosition = new Vector3(
            (-mapWidth / 2) + goalTile.tileX * squareSize + squareSize / 2,
            0,
            (-mapHeight / 2) + goalTile.tileY * squareSize + squareSize / 2);

        Debug.Log($"[MapGenerator] Goal Spawn Position (Tile): ({goalTile.tileX},{goalTile.tileY})");
        Debug.Log($"[MapGenerator] Goal Spawn Position (World): {goalPosition}");
        
        // Store the calculated goal position
        calculatedGoalSpawnPosition = goalPosition;
    }    

    void ConnectClosestRooms(List<Room> allRooms, bool forceAccessibilityFromMainRoom = false)
    {
        List<Room> roomListA = new List<Room>();
        List<Room> roomListB = new List<Room>();

        if (forceAccessibilityFromMainRoom)
        {
            foreach (Room room in allRooms)
            {
                if (room.isAccessibleFromMainRoom)
                {
                    roomListB.Add(room);
                }
                else
                {
                    roomListA.Add(room);
                }
            }
        }
        else
        {
            roomListA = allRooms;
            roomListB = allRooms;
        }

        int bestDistance = 0;
        Coord bestTileA = new Coord();
        Coord bestTileB = new Coord();
        Room bestRoomA = new Room();
        Room bestRoomB = new Room();
        bool possibleConnectionFound = false;

        foreach (Room roomA in roomListA)
        {
            if (!forceAccessibilityFromMainRoom)
            {
                possibleConnectionFound = false;

                if (roomA.connectedRooms.Count > 0)
                {
                    continue;
                }
            } 
            foreach (Room roomB in roomListB)
            {
                if (roomA == roomB || roomA.IsConnected(roomB)) continue;

                for (int tileIndexA = 0; tileIndexA < roomA.edgeTiles.Count; tileIndexA++)
                {
                    Coord tileA = roomA.edgeTiles[tileIndexA];
                    for (int tileIndexB = 0; tileIndexB < roomB.edgeTiles.Count; tileIndexB++)
                    {
                        Coord tileB = roomB.edgeTiles[tileIndexB];

                        int distance = (int)(Mathf.Pow(tileA.tileX - tileB.tileX, 2) + Math.Pow(tileA.tileY - tileB.tileY, 2));
                        if (distance < bestDistance || !possibleConnectionFound)
                        {
                            bestDistance = distance;
                            possibleConnectionFound = true;
                            bestTileA = tileA;
                            bestTileB = tileB;
                            bestRoomA = roomA;
                            bestRoomB = roomB;
                        }
                    }
                }
            }

            if (possibleConnectionFound && !forceAccessibilityFromMainRoom) CreatePassage(bestRoomA, bestRoomB, bestTileA, bestTileB);
        }

        if (possibleConnectionFound && forceAccessibilityFromMainRoom)
        {
            CreatePassage(bestRoomA, bestRoomB, bestTileA, bestTileB);
            ConnectClosestRooms(allRooms, true);
        }

        if (!forceAccessibilityFromMainRoom)
            {
                ConnectClosestRooms(allRooms, true);
            }
    }

    void CreatePassage(Room roomA, Room roomB, Coord tileA, Coord tileB)
    {
        Room.ConnectRooms(roomA, roomB);
        Debug.DrawLine(CoordToWorldPoint(tileA), CoordToWorldPoint(tileB), Color.green, 100);

        List<Coord> line = GetLine(tileA, tileB);
        foreach (Coord c in line)
        {
            DrawCircle(c, passageRadius);
        }
    }

    void DrawCircle(Coord c, int r)
    {
        for (int x = -r; x <= r; x++)
            for (int y = -r; y <= r; y++)
            {
                if (x * x + y * y <= r * r)
                {
                    int realX = c.tileX + x;
                    int realY = c.tileY + y;

                    if (IsInMapRange(realX, realY))
                    {
                        map[realX, realY] = 0;
                    }
                }
            }
    }

    List<Coord> GetLine(Coord from, Coord to)
    {
        List<Coord> line = new();
        int x = from.tileX;
        int y = from.tileY;

        bool inverted = false;
        int dx = to.tileX - from.tileX;
        int dy = to.tileY - from.tileY;

        int step = Math.Sign(dx);
        int gradientStep = Math.Sign(dy);

        int longest = Mathf.Abs(dx);
        int shortest = Mathf.Abs(dy);

        if (longest < shortest)
        {
            inverted = true;
            longest = Mathf.Abs(dy);
            shortest = Mathf.Abs(dx);

            step = Math.Sign(dy);
            gradientStep = Math.Sign(dx);
        }

        int gradientAccumulation = longest / 2;
        for (int i = 0; i < longest; i++)
        {
            line.Add(new Coord(x, y));
            if (inverted) y += step;
            else x += step;

            gradientAccumulation += shortest;
            if (gradientAccumulation >= longest)
            {
                if (inverted) x += gradientStep;
                else y += gradientStep;
            }
            gradientAccumulation -= longest;
        }

        return line;
    }

    Vector3 CoordToWorldPoint(Coord tile)
    {
        return new Vector3(-width / 2 + 0.5f + tile.tileX, 2, -height / 2 + 0.5f + tile.tileY);
    }

    void OnGizmos()
    {
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                if (map[x, y] == 0) Gizmos.color = Color.white;
                else Gizmos.color = Color.black;

                Gizmos.DrawCube(new Vector3(x, 0, y) * squareSize, new Vector3(0.3f,0.3f,0.3f));      
            }
    }

    struct Coord
    {
        public int tileX, tileY;
        public Coord(int x, int y)
        {
            tileX = x;
            tileY = y;
        }
    }

    class Room : IComparable<Room>
    {
        public List<Coord> tiles;
        public List<Coord> edgeTiles;
        public List<Room> connectedRooms;
        public int roomSize;
        public bool isMainRoom;
        public bool isAccessibleFromMainRoom;

        public Room() { }

        public Room(List<Coord> roomTiles, int[,] map)
        {
            tiles = roomTiles;
            roomSize = roomTiles.Count;
            connectedRooms = new List<Room>();

            edgeTiles = new List<Coord>();
            foreach (Coord tile in tiles)
            {
                for (int x = tile.tileX - 1; x <= tile.tileX + 1; x++)
                    for (int y = tile.tileY - 1; y <= tile.tileY + 1; y++)
                    {
                        if (
                            (x == tile.tileX || y == tile.tileY) &&
                            x >= 0 && y >= 0 &&
                            x < map.GetLength(0) && y < map.GetLength(1) &&
                            map[x, y] == 1
                        )
                            edgeTiles.Add(tile);
                    }
            }
        }

        public static void ConnectRooms(Room roomA, Room roomB)
        {
            roomA.connectedRooms.Add(roomB);
            roomB.connectedRooms.Add(roomA);

            if (roomA.isAccessibleFromMainRoom) roomB.SetAccessibleFromMainRoom();
            else if (roomB.isAccessibleFromMainRoom) roomA.SetAccessibleFromMainRoom();
        }

        public bool IsConnected(Room otherRoom)
        {
            return connectedRooms.Contains(otherRoom);
        }

        public int CompareTo(Room otherRoom)
        {
            return otherRoom.roomSize.CompareTo(roomSize);
        }

        public void SetAccessibleFromMainRoom()
        {
            if (!isAccessibleFromMainRoom)
            {
                isAccessibleFromMainRoom = true;
                foreach (Room connectedRoom in connectedRooms)
                {
                    connectedRoom.SetAccessibleFromMainRoom();
                }
            }
        }
    }
}