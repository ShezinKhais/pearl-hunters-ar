"""One-off patch: rounded majlis furniture and colliders so clue placement can avoid it."""
import os

p = os.path.join(os.path.dirname(__file__), "..", "Assets", "PearlHunters", "Editor", "MainSceneBuilder.cs")
s = open(p, encoding="utf-8").read()

pairs = [
    ('            var wallMesh = AssetForge.SaveMesh(ProcMesh.Box(Vector3.one), "UnitBox");',
     '''            var wallMesh = AssetForge.SaveMesh(ProcMesh.Box(Vector3.one), "UnitBox");
            var backrestMesh = AssetForge.SaveMesh(ProcMesh.RoundedBox(new Vector3(0.18f, 0.42f, 1.5f), 0.07f, 12, "Backrest"), "Backrest");
            var tableTopMesh = AssetForge.SaveMesh(ProcMesh.RoundedBox(new Vector3(0.8f, 0.05f, 0.5f), 0.018f, 8, "TableTop"), "TableTop");
            var legMesh = AssetForge.SaveMesh(ProcMesh.Lathe(new[] { new Vector2(0.001f, 0f), new Vector2(0.03f, 0f), new Vector2(0.022f, 0.08f),
                new Vector2(0.026f, 0.16f), new Vector2(0.02f, 0.24f), new Vector2(0.028f, 0.26f), new Vector2(0.001f, 0.26f) }, 24, "TableLeg"), "TableLeg");'''),
    ('Mesh("Wall N", room.transform, wallMesh, L.plasterMat, new Vector3(0, h / 2, half), null, new Vector3(half * 2, h, 0.1f), false, true);',
     'Solid(Mesh("Wall N", room.transform, wallMesh, L.plasterMat, new Vector3(0, h / 2, half), null, new Vector3(half * 2, h, 0.1f), false, true));'),
    ('Mesh("Wall S", room.transform, wallMesh, L.plasterMat, new Vector3(0, h / 2, -half), null, new Vector3(half * 2, h, 0.1f), false, true);',
     'Solid(Mesh("Wall S", room.transform, wallMesh, L.plasterMat, new Vector3(0, h / 2, -half), null, new Vector3(half * 2, h, 0.1f), false, true));'),
    ('Mesh("Wall E", room.transform, wallMesh, L.plasterMat, new Vector3(half, h / 2, 0), null, new Vector3(0.1f, h, half * 2), false, true);',
     'Solid(Mesh("Wall E", room.transform, wallMesh, L.plasterMat, new Vector3(half, h / 2, 0), null, new Vector3(0.1f, h, half * 2), false, true));'),
    ('Mesh("Wall W", room.transform, wallMesh, L.plasterMat, new Vector3(-half, h / 2, 0), null, new Vector3(0.1f, h, half * 2), false, true);',
     'Solid(Mesh("Wall W", room.transform, wallMesh, L.plasterMat, new Vector3(-half, h / 2, 0), null, new Vector3(0.1f, h, half * 2), false, true));'),
    ('Mesh("Cushion W", room.transform, L.cushion, L.cushionMat, new Vector3(-half + 0.3f, 0.09f, i * 1.6f), new Vector3(0, 90, 0), null, false, true);',
     'Solid(Mesh("Cushion W", room.transform, L.cushion, L.cushionMat, new Vector3(-half + 0.3f, 0.09f, i * 1.6f), new Vector3(0, 90, 0), null, false, true));'),
    ('Mesh("Backrest W", room.transform, wallMesh, L.cushionMat, new Vector3(-half + 0.1f, 0.35f, i * 1.6f), null, new Vector3(0.15f, 0.4f, 1.5f), false, true);',
     'Solid(Mesh("Backrest W", room.transform, backrestMesh, L.cushionMat, new Vector3(-half + 0.12f, 0.39f, i * 1.6f), null, null, false, true));'),
    ('Mesh("Cushion E", room.transform, L.cushion, L.cushionMat, new Vector3(half - 0.3f, 0.09f, i * 1.6f), new Vector3(0, 90, 0), null, false, true);',
     'Solid(Mesh("Cushion E", room.transform, L.cushion, L.cushionMat, new Vector3(half - 0.3f, 0.09f, i * 1.6f), new Vector3(0, 90, 0), null, false, true));'),
    ('Mesh("Backrest E", room.transform, wallMesh, L.cushionMat, new Vector3(half - 0.1f, 0.35f, i * 1.6f), null, new Vector3(0.15f, 0.4f, 1.5f), false, true);',
     'Solid(Mesh("Backrest E", room.transform, backrestMesh, L.cushionMat, new Vector3(half - 0.12f, 0.39f, i * 1.6f), null, null, false, true));'),
    ('Mesh("Cushion S", room.transform, L.cushion, L.cushionMat, new Vector3(i * 1.4f, 0.09f, -half + 0.3f), null, null, false, true);',
     'Solid(Mesh("Cushion S", room.transform, L.cushion, L.cushionMat, new Vector3(i * 1.4f, 0.09f, -half + 0.3f), null, null, false, true));'),
    ('Mesh("Backrest S", room.transform, wallMesh, L.cushionMat, new Vector3(i * 1.4f, 0.35f, -half + 0.1f), null, new Vector3(1.5f, 0.4f, 0.15f), false, true);',
     'Solid(Mesh("Backrest S", room.transform, backrestMesh, L.cushionMat, new Vector3(i * 1.4f, 0.39f, -half + 0.12f), new Vector3(0, 90, 0), null, false, true));'),
    ('Mesh("Top", table.transform, wallMesh, L.woodMat, new Vector3(0, 0.28f, 0), null, new Vector3(0.8f, 0.05f, 0.5f), false, true);',
     'Solid(Mesh("Top", table.transform, tableTopMesh, L.woodMat, new Vector3(0, 0.28f, 0), null, null, false, true));'),
    ('Mesh("Leg", table.transform, wallMesh, L.woodMat, new Vector3(p.x, 0.13f, p.y), null, new Vector3(0.05f, 0.26f, 0.05f), false, true);',
     'Mesh("Leg", table.transform, legMesh, L.woodMat, new Vector3(p.x, 0f, p.y), null, null, false, true);'),
    ('Mesh("Dallah", table.transform, L.dallah, L.brassMat, new Vector3(-0.15f, 0.305f, 0), null, null, false, true);',
     'Solid(Mesh("Dallah", table.transform, L.dallah, L.brassMat, new Vector3(-0.15f, 0.305f, 0), null, null, false, true));'),
    ('Mesh("Body", lan.transform, L.lantern, L.brassMat, Vector3.zero, null, Vector3.one * 1.3f, false, true);',
     'Solid(Mesh("Body", lan.transform, L.lantern, L.brassMat, Vector3.zero, null, Vector3.one * 1.3f, false, true));'),
    ('        public static Transform FindDeep(Transform t, string name)',
     '''        /// <summary>Adds a box collider so clue placement (and dropped items) can't end up inside furniture.</summary>
        static MeshRenderer Solid(MeshRenderer r)
        {
            if (r.GetComponent<Collider>() == null) r.gameObject.AddComponent<BoxCollider>();
            return r;
        }

        public static Transform FindDeep(Transform t, string name)'''),
]
for a, b in pairs:
    if a not in s:
        raise SystemExit("missing: " + a[:90])
    s = s.replace(a, b)
open(p, "w", encoding="utf-8").write(s)
print("patched room")
