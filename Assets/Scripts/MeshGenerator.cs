using UnityEngine;
using System.Collections.Generic;
using UnityEditor;
using Unity.Collections;
using System;

public class MeshGenerator : MonoBehaviour
{
	public SquareGrid squareGrid;
	public SquareGrid roofSquareGrid;
	public SquareGrid floorSquareGrid;
	public MeshFilter cave;
	public MeshFilter walls;
	public MeshFilter roof;
	public MeshFilter floor;

	public float wallHeight = 5;
	public int wallParts = 5;
	public float depthDistortion = 0.2f;
	public float heightDistortion = 0.1f;
	public float lateralDistortion = 0.1f;
	public float joinPercentage = 0.3f;
	public bool softDistortion = true;
	public float pushCorner = 0.1f;
	public float domeHeight = 5.0f;
	public Vector3 roofDistortion;
	public Vector3 floorDistortion;
	public int tileAmount = 10;
	public bool smoothWall = true;

	public GameObject crystalObject;
	public float crystalSpawnProb;
	public float roofCrystalSpawnProb;		

	List<Vector3> vertices;
	List<int> triangles;

	Dictionary<int, List<Triangle>> triangleDictionary = new Dictionary<int, List<Triangle>>();
	List<List<int>> outlines = new List<List<int>>();
	HashSet<int> checkedVertices = new HashSet<int>();

	List<Vector3> roofVertices;
	List<int> roofTriangles;
	Dictionary<int, List<Triangle>> roofTriangleDictionary = new Dictionary<int, List<Triangle>>();
	HashSet<int> roofCheckedVertices = new HashSet<int>();

	List<Vector3> floorVertices;
	List<int> floorTriangles;
	Dictionary<int, List<Triangle>> floorTriangleDictionary = new Dictionary<int, List<Triangle>>();
	HashSet<int> floorCheckedVertices = new HashSet<int>();

	int[,] roofDistance;

	List<Vector3> debugGizmos = new();

	public void GenerateMesh(int[,] map, float squareSize)
	{

		triangleDictionary.Clear();
		outlines.Clear();
		checkedVertices.Clear();

		squareGrid = new SquareGrid(map, squareSize, 1);

		vertices = new List<Vector3>();
		triangles = new List<int>();

		for (int x = 0; x < squareGrid.squares.GetLength(0); x++)
		{
			for (int y = 0; y < squareGrid.squares.GetLength(1); y++)
			{
				TriangulateSquare(squareGrid.squares[x, y], vertices, triangles, triangleDictionary, checkedVertices, false);
			}
		}

		Mesh mesh = new Mesh();
		mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
		cave.mesh = mesh;

		mesh.vertices = vertices.ToArray();
		mesh.triangles = triangles.ToArray();
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();

		Vector2[] uvs = new Vector2[vertices.Count];
		for (int i = 0; i < vertices.Count; i++)
		{
			float percentX = Mathf.InverseLerp(-map.GetLength(0) / 2 * squareSize, map.GetLength(0) / 2 * squareSize, vertices[i].x) * tileAmount;
			float percentY = Mathf.InverseLerp(-map.GetLength(1) / 2 * squareSize, map.GetLength(1) / 2 * squareSize, vertices[i].z) * tileAmount;
			uvs[i] = new Vector2(percentX, percentY);
		}
		mesh.uv = uvs;

		CreateWallMesh();
		GenerateRoof(map, squareSize);
		GenerateFloor(map, squareSize);
	}

	public void GenerateRoof(int[,] map, float squareSize)
	{
		float[,] distMap = ComputeRoofDistanceDijkstra(map, squareSize);

		float maxDistance = 0f;
		for (int x = 0; x < distMap.GetLength(0); x++)
			for (int y = 0; y < distMap.GetLength(1); y++)
				if (!float.IsInfinity(distMap[x, y]) && distMap[x, y] > maxDistance) maxDistance = distMap[x, y];
		if (maxDistance <= 0f) maxDistance = Mathf.Max(map.GetLength(0), map.GetLength(1)) * squareSize * 0.5f;

		roofTriangleDictionary.Clear();
		roofCheckedVertices.Clear();
		roofVertices = new List<Vector3>();
		roofTriangles = new List<int>();

		roofSquareGrid = new SquareGrid(map, squareSize, 0);

		for (int x = 0; x < roofSquareGrid.squares.GetLength(0); x++)
			for (int y = 0; y < roofSquareGrid.squares.GetLength(1); y++)
				TriangulateSquare(
					roofSquareGrid.squares[x, y],
					roofVertices, roofTriangles,
					roofTriangleDictionary,
					roofCheckedVertices,
					true
				);

		string seed = Time.time.ToString();
		System.Random prng = new System.Random(seed.GetHashCode());

		for (int i = 0; i < roofVertices.Count; i++)
		{
			Vector3 v = roofVertices[i];
			Vector3 worldPos = roof.transform.TransformPoint(v);
			float d = SampleDistanceBilinear(distMap, distMap.GetLength(0), distMap.GetLength(1), squareSize, worldPos.x, worldPos.z);
			float norm = Mathf.Clamp01(d / maxDistance);
			float h = Mathf.Sin(norm * Mathf.PI * 0.5f) * domeHeight;
			v.y += h;

			if (h != 0)
			{
				float dX = roofDistortion.x * (prng.Next(-100, 100) / 100.0f);
				float dY = roofDistortion.y * (prng.Next(-100, 100) / 100.0f);
				float dZ = roofDistortion.z * (prng.Next(-100, 100) / 100.0f);
				v += new Vector3(dX, dY, dZ);
			}
			roofVertices[i] = v;

			if (prng.Next(0, 1000) / 1000.0f < roofCrystalSpawnProb)
				Instantiate(crystalObject, v, Quaternion.LookRotation(-Vector3.up));
		}

		Mesh mesh = new Mesh();
		mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
		roof.mesh = mesh;
		mesh.vertices = roofVertices.ToArray();
		mesh.triangles = roofTriangles.ToArray();
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();

		Vector2[] uvs = new Vector2[roofVertices.Count];
		for (int i = 0; i < roofVertices.Count; i++)
		{
			float percentX = Mathf.InverseLerp(-map.GetLength(0) / 2f * squareSize, map.GetLength(0) / 2f * squareSize, roofVertices[i].x) * tileAmount;
			float percentY = Mathf.InverseLerp(-map.GetLength(1) / 2f * squareSize, map.GetLength(1) / 2f * squareSize, roofVertices[i].z) * tileAmount;
			uvs[i] = new Vector2(percentX, percentY);
		}
		mesh.uv = uvs;
		
		MeshCollider collider = roof.gameObject.AddComponent<MeshCollider>();
		collider.sharedMesh = mesh;
	}

	public void GenerateFloor(int[,] map, float squareSize)
	{
		floorTriangleDictionary.Clear();
		floorCheckedVertices.Clear();

		int[,] mapDilated = ErodeOnesOnMap(map);
		mapDilated = ErodeOnesOnMap(mapDilated);

		floorSquareGrid = new SquareGrid(mapDilated, squareSize, 0);

		floorVertices = new List<Vector3>();
		floorTriangles = new List<int>();

		for (int x = 0; x < floorSquareGrid.squares.GetLength(0); x++)
		{
			for (int y = 0; y < floorSquareGrid.squares.GetLength(1); y++)
			{
				TriangulateSquare(floorSquareGrid.squares[x, y], floorVertices, floorTriangles, floorTriangleDictionary, floorCheckedVertices, false);
			}
		}

		Mesh mesh = new Mesh();
		mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
		floor.mesh = mesh;

		string seed = Time.time.ToString();
		System.Random prng = new System.Random(seed.GetHashCode());

		for (int i = 0; i < floorVertices.Count; i++)
		{
			Vector3 v = floorVertices[i];
			v -= Vector3.up * wallHeight;

			float dX = floorDistortion.x * (prng.Next(-100, 100) / 100.0f);
			float dY = floorDistortion.y * (prng.Next(-100, 100) / 100.0f);
			float dZ = floorDistortion.z * (prng.Next(-100, 100) / 100.0f);
			v += new Vector3(dX, dY, dZ);
			
			floorVertices[i] = v;
		}

		mesh.vertices = floorVertices.ToArray();
		mesh.triangles = floorTriangles.ToArray();
		mesh.RecalculateNormals();
		mesh.RecalculateBounds();

		Vector2[] uvs = new Vector2[floorVertices.Count];
		for (int i = 0; i < floorVertices.Count; i++)
		{
			float percentX = Mathf.InverseLerp(-map.GetLength(0) / 2 * squareSize, map.GetLength(0) / 2 * squareSize, floorVertices[i].x) * tileAmount;
			float percentY = Mathf.InverseLerp(-map.GetLength(1) / 2 * squareSize, map.GetLength(1) / 2 * squareSize, floorVertices[i].z) * tileAmount;
			uvs[i] = new Vector2(percentX, percentY);
		}
		mesh.uv = uvs;

		MeshCollider collider = floor.gameObject.AddComponent<MeshCollider>();
		collider.sharedMesh = mesh;
	}

	void CreateWallMesh()
	{
		CalculateMeshOutlines();

		foreach (var o in outlines)
		{
			FixConcaveCorners(o, pushCorner);
			if (smoothWall) SmoothOutlineVerticesInPlace(o, vertices, iterations: 3, alpha: 0.6f, preserveAngleDeg: 12f);
		}

		List<Vector3> wallVertices = new List<Vector3>();
		List<int> wallTriangles = new List<int>();
		Mesh wallMesh = new Mesh();
		wallMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

		string seed = Time.time.ToString();
		System.Random prng = new System.Random(seed.GetHashCode());

		float accumulatedDepthOffset = 0;
		foreach (List<int> outline in outlines)
		{
			int[,] prevRightIdx = new int[wallParts, 2];
			int[,] firstLeftIdx = new int[wallParts, 2];
			
			for (int i = 0; i < outline.Count - 1; i++)
			{
				Vector3 dy = Vector3.up * wallHeight * (1 / (float)wallParts);
				Vector3 topLeft = vertices[outline[i]];
				Vector3 topRight = vertices[outline[i + 1]];
				Vector3 bottomLeft = vertices[outline[i]] - (Vector3.up * (1 / (float)wallParts) * wallHeight);
				Vector3 bottomRight = vertices[outline[i + 1]] - (Vector3.up * (1 / (float)wallParts) * wallHeight);

				Vector3 jointReduction = (bottomLeft - bottomRight) * joinPercentage / 2;
				Vector3 lateralDirection = jointReduction.normalized;

				int crystalSpawnIdx = -1;
				bool spawn = ((float)prng.Next(0, 1000) / 1000.0f) < crystalSpawnProb;
				if (spawn) crystalSpawnIdx = prng.Next((int)(wallParts*0.1), (int)(wallParts*0.9));
				for (int j = 0; j < wallParts; j++)
				{
					int startIndex = wallVertices.Count;
					Vector3 edgeDir = (vertices[outline[i + 1]] - vertices[outline[i]]).normalized;
					Vector3 normal = new Vector3(-edgeDir.z, 0, edgeDir.x).normalized;

					float depthOffset = 0, heightOffset = 0, lateralOffset = 0;
					if (j != 0 && j != wallParts - 1)
					{
						if (softDistortion)
						{
							depthOffset = (float)prng.Next(
								(int)(-100 / (float)wallParts),
								(int)(100 / (float)wallParts)
							) / 100f * depthDistortion;
						}
						else
						{
							depthOffset = (float)prng.Next(
								(int)(-100 * Mathf.Abs(accumulatedDepthOffset + depthDistortion)),
								(int)(100 * Mathf.Abs(accumulatedDepthOffset - depthDistortion))
							) / 100f * depthDistortion;
							accumulatedDepthOffset += depthOffset;
						}

						heightOffset = (float)prng.Next(-100, 100) / 100 * heightDistortion;
						lateralOffset = (float)prng.Next(-100, 100) / 100 * lateralDistortion;

						bottomLeft +=
							normal * depthOffset +
							lateralDirection * lateralOffset +
							Vector3.up * heightOffset;
						bottomRight +=
							normal * depthOffset +
							lateralDirection * lateralOffset +
							Vector3.up * heightOffset;
					}
					else if (j == wallParts)
					{
						bottomLeft = vertices[outline[i]] - (Vector3.up * wallHeight);
						bottomRight = vertices[outline[i + 1]] - (Vector3.up * wallHeight);
					}

					int topLeftIdx = wallVertices.Count; wallVertices.Add(topLeft - jointReduction);
					int topRightIdx = wallVertices.Count; wallVertices.Add(topRight + jointReduction);
					int bottomLeftIdx = wallVertices.Count; wallVertices.Add(bottomLeft - jointReduction);
					int bottomRightIdx = wallVertices.Count; wallVertices.Add(bottomRight + jointReduction);

					wallTriangles.Add(startIndex + 0);
					wallTriangles.Add(startIndex + 2);
					wallTriangles.Add(startIndex + 3);

					wallTriangles.Add(startIndex + 3);
					wallTriangles.Add(startIndex + 1);
					wallTriangles.Add(startIndex + 0);

					if (i > 0)
					{
						wallTriangles.Add(prevRightIdx[j, 0]);
						wallTriangles.Add(prevRightIdx[j, 1]);
						wallTriangles.Add(bottomLeftIdx);

						wallTriangles.Add(bottomLeftIdx);
						wallTriangles.Add(topLeftIdx);
						wallTriangles.Add(prevRightIdx[j, 0]);
					}

					prevRightIdx[j, 0] = topRightIdx;
					prevRightIdx[j, 1] = bottomRightIdx;
					if (i == 0)
					{
						firstLeftIdx[j, 0] = topLeftIdx;
						firstLeftIdx[j, 1] = bottomLeftIdx;
					}
					else if (i == outline.Count - 2)
					{
						wallTriangles.Add(topRightIdx);
						wallTriangles.Add(bottomRightIdx);
						wallTriangles.Add(firstLeftIdx[j, 1]);

						wallTriangles.Add(firstLeftIdx[j, 1]);
						wallTriangles.Add(firstLeftIdx[j, 0]);
						wallTriangles.Add(topRightIdx);
					}

					if (crystalSpawnIdx == j)
					{
						Vector3 pos = topLeft;
						Instantiate(crystalObject, pos, Quaternion.LookRotation(normal));
					}
					
					

					Vector3 nextBottomLeft = bottomLeft - dy;
					Vector3 nextBottomRight = bottomRight - dy;
					topLeft = bottomLeft;
					topRight = bottomRight;
					bottomLeft = nextBottomLeft;
					bottomRight = nextBottomRight;
				}
			}
		}
		wallMesh.vertices = wallVertices.ToArray();
		wallMesh.triangles = wallTriangles.ToArray();
		if (smoothWall)
		{
			MergeVertices(wallMesh, 1e-4f);
			ApplySmoothingAngleNormals(wallMesh, 60);
        }
		// wallMesh.RecalculateNormals();
		wallMesh.RecalculateBounds();
		walls.mesh = wallMesh;

		MeshCollider wallCollider = walls.gameObject.AddComponent<MeshCollider>();
		wallCollider.sharedMesh = wallMesh;
	}

	public static void MergeVertices(Mesh mesh, float tolerance = 1e-4f)
	{
		var verts = mesh.vertices;
		var tris = mesh.triangles;

		var map = new Dictionary<string, int>();
		var newVerts = new List<Vector3>();
		int[] remap = new int[verts.Length];

		for (int i = 0; i < verts.Length; i++)
		{
			Vector3 v = verts[i];
			int xi = Mathf.RoundToInt(v.x / tolerance);
			int yi = Mathf.RoundToInt(v.y / tolerance);
			int zi = Mathf.RoundToInt(v.z / tolerance);
			string key = xi + "_" + yi + "_" + zi;
			if (map.TryGetValue(key, out int idx))
			{
				remap[i] = idx;
			}
			else
			{
				idx = newVerts.Count;
				map[key] = idx;
				newVerts.Add(v);
				remap[i] = idx;
			}
		}

		var newTris = new List<int>(tris.Length);
		for (int i = 0; i < tris.Length; i += 3)
		{
			int a = remap[tris[i + 0]];
			int b = remap[tris[i + 1]];
			int c = remap[tris[i + 2]];

			if (a == b || b == c || c == a) continue;
			newTris.Add(a); newTris.Add(b); newTris.Add(c);
		}

		mesh.Clear();
		mesh.vertices = newVerts.ToArray();
		mesh.triangles = newTris.ToArray();
	}

	public static void ApplySmoothingAngleNormals(Mesh mesh, float smoothingAngleDeg)
	{
		var verts = mesh.vertices;
		var tris = mesh.triangles;
		int vCount = verts.Length;
		int tCount = tris.Length / 3;

		Vector3[] faceNormals = new Vector3[tCount];
		for (int i = 0; i < tCount; i++)
		{
			int ia = tris[i * 3 + 0];
			int ib = tris[i * 3 + 1];
			int ic = tris[i * 3 + 2];
			Vector3 a = verts[ia], b = verts[ib], c = verts[ic];
			Vector3 fn = Vector3.Cross(b - a, c - a);
			faceNormals[i] = fn.normalized;
		}

		var vertAdjacent = new List<int>[vCount];
		for (int i = 0; i < vCount; i++) vertAdjacent[i] = new List<int>();
		for (int i = 0; i < tCount; i++)
		{
			vertAdjacent[tris[i * 3 + 0]].Add(i);
			vertAdjacent[tris[i * 3 + 1]].Add(i);
			vertAdjacent[tris[i * 3 + 2]].Add(i);
		}

		float cosThreshold = Mathf.Cos(smoothingAngleDeg * Mathf.Deg2Rad);
		Vector3[] outNormals = new Vector3[vCount];

		for (int vi = 0; vi < vCount; vi++)
		{
			var adjacentFaces = vertAdjacent[vi];
			if (adjacentFaces.Count == 0) { outNormals[vi] = Vector3.up; continue; }

			Vector3 avg = Vector3.zero;
			foreach (int f in adjacentFaces) avg += faceNormals[f];
			avg.Normalize();

			Vector3 finalSum = Vector3.zero;
			foreach (int f in adjacentFaces)
			{
				if (Vector3.Dot(avg, faceNormals[f]) >= cosThreshold)
					finalSum += faceNormals[f];
			}

			if (finalSum.sqrMagnitude < 1e-6f)
			{
				foreach (int f in adjacentFaces) finalSum += faceNormals[f];
			}

			outNormals[vi] = finalSum.normalized;
		}

		mesh.normals = outNormals;
	}

	void SmoothOutlineVerticesInPlace(List<int> outline, List<Vector3> verts, int iterations = 3, float alpha = 0.5f, float preserveAngleDeg = 10f)
	{
		if (outline == null || outline.Count < 3) return;
		int n = outline.Count;
		float preserveCos = Mathf.Cos(preserveAngleDeg * Mathf.Deg2Rad);

		for (int it = 0; it < iterations; it++)
		{
			var newPositions = new Vector3[n];
			for (int i = 0; i < n; i++)
			{
				int idx = outline[i];
				Vector3 curr = verts[idx];
				Vector3 prev = verts[outline[(i - 1 + n) % n]];
				Vector3 next = verts[outline[(i + 1) % n]];

				// angle test in XZ plane: if very sharp, you may want to skip smoothing (preserve silhouette)
				Vector2 v1 = new Vector2(prev.x - curr.x, prev.z - curr.z).normalized;
				Vector2 v2 = new Vector2(next.x - curr.x, next.z - curr.z).normalized;
				float dot = Vector2.Dot(v1, v2); // 1 = straight, -1 = opposite
				// if dot is very low (sharp corner), dot < cos(180-preserveAngle) ??? simpler: use cos threshold
				if (dot <= -0.999f) // degenerate -> keep
				{
					newPositions[i] = curr;
					continue;
				}

				// Only smooth when angle between edges is not extremely acute:
				// compute local normal direction similarity to detect if it's a spike; use preserveCos to avoid oversmoothing
				if (Vector2.Dot(v1, v2) < preserveCos)
				{
					// corner is sharp enough; apply milder smoothing (or skip)
					// apply a very small smoothing to avoid spikes while preserving feature
					Vector3 avgM = (prev + next) * 0.5f;
					Vector3 tgtM = new Vector3(Mathf.Lerp(curr.x, avgM.x, alpha * 0.25f), curr.y, Mathf.Lerp(curr.z, avgM.z, alpha * 0.25f));
					newPositions[i] = tgtM;
				}
				else
				{
					// normal smoothing
					Vector3 avg = (prev + next) * 0.5f;
					Vector3 tgt = new Vector3(Mathf.Lerp(curr.x, avg.x, alpha), curr.y, Mathf.Lerp(curr.z, avg.z, alpha));
					newPositions[i] = tgt;
				}
			}

			// commit
			for (int i = 0; i < n; i++)
			{
				verts[outline[i]] = newPositions[i];
			}
		}
}

	void TriangulateSquare(Square square, List<Vector3> v, List<int> t, Dictionary<int, List<Triangle>> tDictionary, HashSet<int> cVertices, bool invert = false)
	{
		switch (square.configuration)
		{
			case 0:
				break;

			// 1 points:
			case 1:
				MeshFromPoints(v, t, tDictionary, invert, square.centreLeft, square.centreBottom, square.bottomLeft);
				break;
			case 2:
				MeshFromPoints(v, t, tDictionary, invert, square.bottomRight, square.centreBottom, square.centreRight);
				break;
			case 4:
				MeshFromPoints(v, t, tDictionary, invert, square.topRight, square.centreRight, square.centreTop);
				break;
			case 8:
				MeshFromPoints(v, t, tDictionary, invert, square.topLeft, square.centreTop, square.centreLeft);
				break;

			// 2 points:
			case 3:
				MeshFromPoints(v, t, tDictionary, invert, square.centreRight, square.bottomRight, square.bottomLeft, square.centreLeft);
				break;
			case 6:
				MeshFromPoints(v, t, tDictionary, invert, square.centreTop, square.topRight, square.bottomRight, square.centreBottom);
				break;
			case 9:
				MeshFromPoints(v, t, tDictionary, invert, square.topLeft, square.centreTop, square.centreBottom, square.bottomLeft);
				break;
			case 12:
				MeshFromPoints(v, t, tDictionary, invert, square.topLeft, square.topRight, square.centreRight, square.centreLeft);
				break;
			case 5:
				MeshFromPoints(v, t, tDictionary, invert, square.centreTop, square.topRight, square.centreRight, square.centreBottom, square.bottomLeft, square.centreLeft);
				break;
			case 10:
				MeshFromPoints(v, t, tDictionary, invert, square.topLeft, square.centreTop, square.centreRight, square.bottomRight, square.centreBottom, square.centreLeft);
				break;

			// 3 point:
			case 7:
				MeshFromPoints(v, t, tDictionary, invert, square.centreTop, square.topRight, square.bottomRight, square.bottomLeft, square.centreLeft);
				break;
			case 11:
				MeshFromPoints(v, t, tDictionary, invert, square.topLeft, square.centreTop, square.centreRight, square.bottomRight, square.bottomLeft);
				break;
			case 13:
				MeshFromPoints(v, t, tDictionary, invert, square.topLeft, square.topRight, square.centreRight, square.centreBottom, square.bottomLeft);
				break;
			case 14:
				MeshFromPoints(v, t, tDictionary, invert, square.topLeft, square.topRight, square.bottomRight, square.centreBottom, square.centreLeft);
				break;

			// 4 point:
			case 15:
				MeshFromPoints(v, t, tDictionary, invert, square.topLeft, square.topRight, square.bottomRight, square.bottomLeft);
				cVertices.Add(square.topLeft.vertexIndex);
				cVertices.Add(square.topRight.vertexIndex);
				cVertices.Add(square.bottomRight.vertexIndex);
				cVertices.Add(square.bottomLeft.vertexIndex);
				break;
		}

	}

	void MeshFromPoints(List<Vector3> v, List<int> t, Dictionary<int, List<Triangle>> tDictionary, bool invert, params Node[] points)
	{
		AssignVertices(points, v);

		if (points.Length >= 3)
			CreateTriangle(points[0], points[1], points[2], t, tDictionary, invert);
		if (points.Length >= 4)
			CreateTriangle(points[0], points[2], points[3], t, tDictionary, invert);
		if (points.Length >= 5)
			CreateTriangle(points[0], points[3], points[4], t, tDictionary, invert);
		if (points.Length >= 6)
			CreateTriangle(points[0], points[4], points[5], t, tDictionary, invert);

	}

	void AssignVertices(Node[] points, List<Vector3> v)
	{
		for (int i = 0; i < points.Length; i++)
		{
			if (points[i].vertexIndex == -1)
			{
				points[i].vertexIndex = v.Count;
				v.Add(points[i].position);
			}
		}
	}

	void CreateTriangle(Node a, Node b, Node c, List<int> t, Dictionary<int, List<Triangle>> tDictionary, bool invert = false)
	{
		t.Add(invert ? c.vertexIndex : a.vertexIndex);
		t.Add(b.vertexIndex);
		t.Add(invert ? a.vertexIndex : c.vertexIndex);

		Triangle triangle = new Triangle(a.vertexIndex, b.vertexIndex, c.vertexIndex);
		AddTriangleToDictionary(invert ? triangle.vertexIndexC : triangle.vertexIndexA, triangle, tDictionary);
		AddTriangleToDictionary(triangle.vertexIndexB, triangle, tDictionary);
		AddTriangleToDictionary(invert ? triangle.vertexIndexA : triangle.vertexIndexC, triangle, tDictionary);
	}

	void AddTriangleToDictionary(int vertexIndexKey, Triangle triangle, Dictionary<int, List<Triangle>> tDictionary)
	{
		if (tDictionary.ContainsKey(vertexIndexKey))
		{
			tDictionary[vertexIndexKey].Add(triangle);
		}
		else
		{
			List<Triangle> triangleList = new List<Triangle> { triangle };
			tDictionary.Add(vertexIndexKey, triangleList);
		}
	}

	void CalculateMeshOutlines()
	{
		for (int vertexIndex = 0; vertexIndex < vertices.Count; vertexIndex++)
		{
			if (!triangleDictionary.ContainsKey(vertexIndex)) continue;

			if (!checkedVertices.Contains(vertexIndex))
			{
				int newOutlineVertex = GetConnectedOutlineVertex(vertexIndex);
				if (newOutlineVertex != -1)
				{
					checkedVertices.Add(vertexIndex);

					List<int> newOutline = new List<int>();
					newOutline.Add(vertexIndex);
					outlines.Add(newOutline);
					FollowOutline(newOutlineVertex, outlines.Count - 1);
					outlines[outlines.Count - 1].Add(vertexIndex);
				}
			}
		}
	}

	void FollowOutline(int vertexIndex, int outlineIndex)
	{
		outlines[outlineIndex].Add(vertexIndex);
		checkedVertices.Add(vertexIndex);
		int nextVertexIndex = GetConnectedOutlineVertex(vertexIndex);

		if (nextVertexIndex != -1)
		{
			FollowOutline(nextVertexIndex, outlineIndex);
		}
	}

	int GetConnectedOutlineVertex(int vertexIndex)
	{
		if (!triangleDictionary.ContainsKey(vertexIndex)) return -1;
		List<Triangle> trianglesContainingVertex = triangleDictionary[vertexIndex];

		for (int i = 0; i < trianglesContainingVertex.Count; i++)
		{
			Triangle triangle = trianglesContainingVertex[i];

			for (int j = 0; j < 3; j++)
			{
				int vertexB = triangle[j];
				if (vertexB != vertexIndex && !checkedVertices.Contains(vertexB))
				{
					if (IsOutlineEdge(vertexIndex, vertexB))
					{
						return vertexB;
					}
				}
			}
		}

		return -1;
	}

	bool IsOutlineEdge(int vertexA, int vertexB)
	{
		List<Triangle> trianglesContainingVertexA = triangleDictionary[vertexA];
		int sharedTriangleCount = 0;

		for (int i = 0; i < trianglesContainingVertexA.Count; i++)
		{
			if (trianglesContainingVertexA[i].Contains(vertexB))
			{
				sharedTriangleCount++;
				if (sharedTriangleCount > 1)
				{
					break;
				}
			}
		}
		return sharedTriangleCount == 1;
	}

	public void FixConcaveCorners(List<int> outlineIdx, float pushAmount)
	{
		if (outlineIdx.Count < 3) return;

		Vector3 centroid = Vector3.zero;
		foreach (var idx in outlineIdx) centroid += vertices[idx];
		centroid /= outlineIdx.Count;

		for (int i = 0; i < outlineIdx.Count; i++)
		{
			Vector3 prev = vertices[outlineIdx[(i - 1 + outlineIdx.Count) % outlineIdx.Count]];
			Vector3 curr = vertices[outlineIdx[i]];
			Vector3 next = vertices[outlineIdx[(i + 1) % outlineIdx.Count]];

			Vector2 v1 = new Vector2(prev.x - curr.x, prev.z - curr.z).normalized;
			Vector2 v2 = new Vector2(next.x - curr.x, next.z - curr.z).normalized;

			float angle = Vector2.SignedAngle(v1, v2); // [-180,180]

			if (angle > 0f && angle < 180)
			{
				Vector2 bis = (v1 + v2).normalized;
				if (bis.magnitude < 1e-4f)
					bis = (new Vector2(curr.x - centroid.x, curr.z - centroid.z)).normalized;

				Vector2 moveDir = -bis;
				curr.x += moveDir.x * pushAmount;
				curr.z += moveDir.y * pushAmount;

				vertices[outlineIdx[i]] = curr;
			}
		}
	}

	public static int[,] ComputeRoofDistanceBFS(int[,] map)
	{
		int w = map.GetLength(0);
		int h = map.GetLength(1);
		int[,] dist = new int[w, h];

		// init -1 (não visitado)
		for (int x = 0; x < w; x++)
			for (int y = 0; y < h; y++)
				dist[x, y] = -1;

		var q = new Queue<(int x, int y)>();
		bool[,] visited = new bool[w, h];

		// enfileira todas as paredes com distancia 0
		for (int x = 0; x < w; x++)
		{
			for (int y = 0; y < h; y++)
			{
				if (map[x, y] == 1)
				{
					dist[x, y] = 0;
					visited[x, y] = true;
					q.Enqueue((x, y));
				}
			}
		}

		// 8-vizinhança (diagonais permitidas)
		int[] dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
		int[] dy = { 0, 0, 1, -1, 1, -1, 1, -1 };

		while (q.Count > 0)
		{
			var cur = q.Dequeue();
			int cx = cur.x, cy = cur.y;
			int cd = dist[cx, cy];

			for (int k = 0; k < dx.Length; k++)
			{
				int nx = cx + dx[k], ny = cy + dy[k];
				if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;

				// nunca sobrescreve um tile que já foi visitado (inclui paredes enfileiradas)
				if (visited[nx, ny]) continue;

				// marca e propaga
				visited[nx, ny] = true;
				dist[nx, ny] = cd + 1;
				q.Enqueue((nx, ny));
			}
		}

		// diagnóstico: verificar se existem paredes com dist != 0 (inconsistência)
		var mismatches = new List<(int x, int y, int dist)>();
		for (int x = 0; x < w; x++)
			for (int y = 0; y < h; y++)
				if (map[x, y] == 1 && dist[x, y] != 0)
					mismatches.Add((x, y, dist[x, y]));

		if (mismatches.Count > 0)
		{
			// mostra só alguns pontos para não poluir o console
			int show = Mathf.Min(10, mismatches.Count);
			Debug.LogWarning($"ComputeRoofDistanceBFS: {mismatches.Count} wall-cells com dist != 0. Exemplo(s):");
			for (int i = 0; i < show; i++)
			{
				var m = mismatches[i];
				Debug.LogWarning($"  wall at ({m.x},{m.y}) -> dist = {m.dist}");
			}
			// Força consistência: garante que todas as paredes tenham dist = 0
			for (int i = 0; i < mismatches.Count; i++)
				dist[mismatches[i].x, mismatches[i].y] = 0;
		}

		return dist;
	}

	public static float[,] ComputeRoofDistanceDijkstra(int[,] map, float squareSize)
	{
		int w = map.GetLength(0), h = map.GetLength(1);
		const float INF = 1e9f;
		float[,] dist = new float[w, h];

		for (int x = 0; x < w; x++)
			for (int y = 0; y < h; y++)
				dist[x, y] = INF;

		var pq = new List<HeapNode>();
		Action<HeapNode> Push = (node) =>
		{
			pq.Add(node);
			int i = pq.Count - 1;
			while (i > 0)
			{
				int p = (i - 1) / 2;
				if (pq[p].dist <= pq[i].dist) break;

				var tmp = pq[p];
				pq[p] = pq[i];
				pq[i] = tmp;
				i = p;
		}
		};
		Func<HeapNode> Pop = () =>
		{
			var ret = pq[0];
			int last = pq.Count - 1;
			pq[0] = pq[last];
			pq.RemoveAt(last);
			int i = 0;
			while (true)
			{
				int l = 2 * i + 1; if (l >= pq.Count) break;
				int s = l;
				int r = 2 * i + 2;
				if (r < pq.Count && pq[r].dist < pq[l].dist) s = r;
				if (pq[i].dist <= pq[s].dist) break;
				var tmp = pq[i]; pq[i] = pq[s]; pq[s] = tmp; i = s;
			}
			return ret;
		};

		for (int x = 0; x < w; x++)
			for (int y = 0; y < h; y++)
				if (map[x, y] == 1)
				{
					dist[x, y] = 0f;
					Push(new HeapNode(x, y, 0f));
				}

		int[] ox = { 1, -1, 0, 0, 1, 1, -1, -1 };
		int[] oy = { 0, 0, 1, -1, 1, -1, 1, -1 };
		float[] cost = { 1f, 1f, 1f, 1f, Mathf.Sqrt(2f), Mathf.Sqrt(2f), Mathf.Sqrt(2f), Mathf.Sqrt(2f) };

		while (pq.Count > 0)
		{
			var n = Pop();
			if (n.dist > dist[n.x, n.y]) continue;
			for (int k = 0; k < 8; k++)
			{
				int nx = n.x + ox[k], ny = n.y + oy[k];
				if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
				float nd = n.dist + cost[k];
				if (nd < dist[nx, ny])
				{
					dist[nx, ny] = nd;
					Push(new HeapNode(nx, ny, nd));
				}
			}
		}

		for (int x = 0; x < w; x++)
			for (int y = 0; y < h; y++)
				if (dist[x, y] < INF / 2f)
					dist[x, y] *= squareSize;
				else
					dist[x, y] = float.PositiveInfinity;

		return dist;
	}

	static float SampleDistanceBilinear(float[,] distMap, int mapW, int mapH, float squareSize, float worldX, float worldZ)
	{
		// converte world pos -> coords de grid (0..w-1)
		float fx = worldX / squareSize + (mapW / 2f) - 0.5f;
		float fy = worldZ / squareSize + (mapH / 2f) - 0.5f;

		fx = Mathf.Clamp(fx, 0f, mapW - 1f);
		fy = Mathf.Clamp(fy, 0f, mapH - 1f);

		int x0 = Mathf.FloorToInt(fx);
		int y0 = Mathf.FloorToInt(fy);
		int x1 = Mathf.Min(x0 + 1, mapW - 1);
		int y1 = Mathf.Min(y0 + 1, mapH - 1);
		float sx = fx - x0;
		float sy = fy - y0;

		float d00 = distMap[x0, y0];
		float d10 = distMap[x1, y0];
		float d01 = distMap[x0, y1];
		float d11 = distMap[x1, y1];

		// Se qualquer das células de amostra for parede (dist == 0) devolve 0 imediatamente.
		// (às vezes distMap pode usar INF para longe; testamos ==0 com tolerância se for float)
		if (d00 == 0f || d10 == 0f || d01 == 0f || d11 == 0f)
			return 0f;

		// caso algum seja infinito, substituímos por valor grande para não distorcer interp.
		float big = 1e6f;
		if (float.IsInfinity(d00)) d00 = big;
		if (float.IsInfinity(d10)) d10 = big;
		if (float.IsInfinity(d01)) d01 = big;
		if (float.IsInfinity(d11)) d11 = big;

		float dx0 = Mathf.Lerp(d00, d10, sx);
		float dx1 = Mathf.Lerp(d01, d11, sx);
		return Mathf.Lerp(dx0, dx1, sy);
	}

	int[,] ErodeOnesOnMap(int[,] map)
	{
		int[,] tempMap = (int[,])map.Clone();
		int width = map.GetLength(0), height = map.GetLength(1);
		for (int x = 0; x < width; x++)
			for (int y = 0; y < height; y++)
			{
				int neighbourWallTiles = GetSurroundingWallCount(map, x, y, width, height);

				if (neighbourWallTiles > 5) tempMap[x, y] = 1;
				else if (neighbourWallTiles <= 5) tempMap[x, y] = 0;
			}

		return tempMap;
    }

    int GetSurroundingWallCount(int[,] map, int x, int y, int width, int height)
    {
        int wallCounter = 0;
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                if (x + dx >= 0 && x + dx < width && y + dy >= 0 && y + dy < height)
                    wallCounter += map[x + dx, y + dy];
                else wallCounter++;
            }

        return wallCounter;
    }

	class HeapNode
	{
		public int x, y;
		public float dist;
		public HeapNode(int x, int y, float d)
		{
			this.x = x;
			this.y = y;
			this.dist = d;
		}
	}

	struct Triangle
	{
		public int vertexIndexA;
		public int vertexIndexB;
		public int vertexIndexC;
		int[] vertices;

		public Triangle(int a, int b, int c)
		{
			vertexIndexA = a;
			vertexIndexB = b;
			vertexIndexC = c;

			vertices = new int[3];
			vertices[0] = a;
			vertices[1] = b;
			vertices[2] = c;
		}

		public int this[int i]
		{
			get
			{
				return vertices[i];
			}
		}

		public bool Contains(int vertexIndex)
		{
			return vertexIndex == vertexIndexA || vertexIndex == vertexIndexB || vertexIndex == vertexIndexC;
		}
	}
	public class SquareGrid
	{
		public Square[,] squares;

		public SquareGrid(int[,] map, float squareSize, int mapTileType = 1)
		{
			int nodeCountX = map.GetLength(0);
			int nodeCountY = map.GetLength(1);
			float mapWidth = nodeCountX * squareSize;
			float mapHeight = nodeCountY * squareSize;

			ControlNode[,] controlNodes = new ControlNode[nodeCountX, nodeCountY];

			for (int x = 0; x < nodeCountX; x++)
			{
				for (int y = 0; y < nodeCountY; y++)
				{
					Vector3 pos = new Vector3(
						-mapWidth / 2 + x * squareSize + squareSize / 2,
						0,
						-mapHeight / 2 + y * squareSize + squareSize / 2
					);
					controlNodes[x, y] = new ControlNode(pos, map[x, y] == mapTileType, squareSize);
				}
			}

			squares = new Square[nodeCountX - 1, nodeCountY - 1];
			for (int x = 0; x < nodeCountX - 1; x++)
			{
				for (int y = 0; y < nodeCountY - 1; y++)
				{
					squares[x, y] = new Square(controlNodes[x, y + 1], controlNodes[x + 1, y + 1], controlNodes[x + 1, y], controlNodes[x, y]);
				}
			}
		}
	}

	public class Square
	{
		public ControlNode topLeft, topRight, bottomRight, bottomLeft;
		public Node centreTop, centreRight, centreBottom, centreLeft;
		public int configuration;

		public Square(ControlNode _topLeft, ControlNode _topRight, ControlNode _bottomRight, ControlNode _bottomLeft)
		{
			topLeft = _topLeft;
			topRight = _topRight;
			bottomRight = _bottomRight;
			bottomLeft = _bottomLeft;

			centreTop = topLeft.right;
			centreRight = bottomRight.above;
			centreBottom = bottomLeft.right;
			centreLeft = bottomLeft.above;

			if (topLeft.active)
				configuration += 8;
			if (topRight.active)
				configuration += 4;
			if (bottomRight.active)
				configuration += 2;
			if (bottomLeft.active)
				configuration += 1;
		}

	}

	public class Node
	{
		public Vector3 position;
		public int vertexIndex = -1;

		public Node(Vector3 _pos)
		{
			position = _pos;
		}
	}

	public class ControlNode : Node
	{

		public bool active;
		public Node above, right;

		public ControlNode(Vector3 _pos, bool _active, float squareSize) : base(_pos)
		{
			active = _active;
			above = new Node(position + Vector3.forward * squareSize / 2f);
			right = new Node(position + Vector3.right * squareSize / 2f);
		}

	}
}