"""One-off patch: fix dressing orientations and hook WorldDressing into both scene builders."""
import os

ED = os.path.join(os.path.dirname(__file__), "..", "Assets", "PearlHunters", "Editor")


def patch(name, pairs):
    p = os.path.join(ED, name)
    s = open(p, encoding="utf-8").read()
    for a, b in pairs:
        if a not in s:
            raise SystemExit(f"missing in {name}: {a[:90]}")
        s = s.replace(a, b, 1)
    open(p, "w", encoding="utf-8").write(s)


patch("WorldDressing.cs", [
    ('Mesh("Gulf View", win.transform, L.quad, L.windowViewMat, new Vector3(0, 0, 0.01f), new Vector3(0, 180, 0), new Vector3(1.3f, 0.75f, 1), false, true);',
     'Mesh("Gulf View", win.transform, L.quad, L.windowViewMat, new Vector3(0, 0, 0.01f), null, new Vector3(1.3f, 0.75f, 1), false, true);'),
    ('Mesh("Vent Shadow", vent.transform, L.quad, L.ironMat, new Vector3(0, 0, 0.02f), new Vector3(0, 180, 0), new Vector3(0.58f, 0.5f, 1), false, true);',
     'Mesh("Vent Shadow", vent.transform, L.quad, L.ironMat, new Vector3(0, 0, 0.02f), null, new Vector3(0.58f, 0.5f, 1), false, true);'),
    ('var mandoos = Go("Mandoos", room, new Vector3(-half + 0.6f, 0, half - 0.45f), new Vector3(0, 180, 0));',
     'var mandoos = Go("Mandoos", room, new Vector3(-half + 0.6f, 0, half - 0.45f));'),
])

patch("UnderwaterSceneBuilder.cs", [
    ('            MomentsBuilder.Build(L, null, Ground, A1, A2, A3, WreckPos, ChestPos);',
     '''            MomentsBuilder.Build(L, null, Ground, A1, A2, A3, WreckPos, ChestPos);
            WorldDressing.Underwater(L, world.transform, envGo.transform, Ground, (x, z, r) => Clear(x, z, r), A1, A2, A3, WreckPos, ChestPos, 77);'''),
])

patch("MainSceneBuilder.cs", [
    ('            BuildGuide(L, content.transform);',
     '''            BuildGuide(L, content.transform);
            WorldDressing.GahwaTray(L, content.transform);'''),
    ('            Mesh("Chart", frame.transform, L.quad, L.mapFullMat, new Vector3(0, 0, -0.02f), new Vector3(0, 180, 0), new Vector3(0.8f, 0.52f, 1f), false, true);',
     '''            var chart = Mesh("Chart", frame.transform, L.quad, L.mapFullMat, new Vector3(0, 0, -0.02f), new Vector3(0, 180, 0), new Vector3(0.8f, 0.52f, 1f), false, true);
            WorldDressing.ChartLabels(chart.transform, Vector2.one, 0.016f, true);
            WorldDressing.Majlis(L, room.transform, half, h);'''),
    ('            var paper = Mesh("Paper", root.transform, L.parchmentFullMesh, L.mapFullMat);',
     '''            var paper = Mesh("Paper", root.transform, L.parchmentFullMesh, L.mapFullMat);
            WorldDressing.ChartLabels(paper.transform, new Vector2(0.3f, 0.22f), 0.0055f, true);'''),
])
print("hooks patched")
