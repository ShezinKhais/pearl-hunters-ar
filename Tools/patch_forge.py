"""One-off patch: normal maps, higher-res textures, new materials and meshes in AssetForge."""
import os

p = os.path.join(os.path.dirname(__file__), "..", "Assets", "PearlHunters", "Editor", "AssetForge.cs")
s = open(p, encoding="utf-8").read()

pairs = [
    # Normal-map aware texture import
    ('''            int maxSize = 1024, TextureWrapMode wrap = TextureWrapMode.Repeat)''',
     '''            int maxSize = 1024, TextureWrapMode wrap = TextureWrapMode.Repeat, bool normalMap = false)'''),
    ('''            imp.textureType = TextureImporterType.Default;''',
     '''            imp.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;'''),
    # Lit: optional normal map
    ('''            Color? emission = null, bool emissive = false, bool doubleSided = false, float alpha = 1f, Vector2? tiling = null)
        {
            var m = new Material(LitShader) { name = name };''',
     '''            Color? emission = null, bool emissive = false, bool doubleSided = false, float alpha = 1f, Vector2? tiling = null,
            Texture2D normal = null, float normalScale = 1f)
        {
            var m = new Material(LitShader) { name = name };
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", normalScale);
                if (tiling.HasValue) m.SetTextureScale("_BumpMap", tiling.Value);
                m.EnableKeyword("_NORMALMAP");
            }'''),
    ('''            if (emissive || emission.HasValue) m.EnableKeyword("_EMISSION");
            return Save(m''',
     '''            if (emissive || emission.HasValue) m.EnableKeyword("_EMISSION");
            if (normal != null) m.EnableKeyword("_NORMALMAP");
            return Save(m'''),
    # Library fields
    ('''                coralOrange, coralPink, coralPurple, coralYellow, kelpMat, barnacleMat, sailMat,''',
     '''                coralOrange, coralPink, coralPurple, coralYellow, kelpMat, barnacleMat, sailMat,
                palmMat, windowViewMat, turtleShellMat, turtleSkinMat, rayMat, dugongMat, seagrassMat, spongeMat, anemoneMat,
                tableCoralMat, clayMat, ironMat, mandoosWoodMat, coffeeMat, porcelainMat, smokeMat, surfaceMat, fishHammour, fishSardine,'''),
    ('''                basket, cushion, stone, ropeCoil,''',
     '''                basket, cushion, stone, ropeCoil,
                turtleBody, flipperFront, flipperBack, rayBody, rayWing, dugong, tableCoral, anemone, jar, anchor, bolster,
                mandoos, mandoosBrass, mabkhara, finjan, tray, modelDhow, lateenSail,'''),
    ('''            public Mesh[] rocks, branchCorals, fanCorals, brainCorals;''',
     '''            public Mesh[] rocks, branchCorals, fanCorals, brainCorals, sponges, seagrass, ridges;
            public Texture2D gulfView, palmWeave;'''),
    # Higher-res base textures + real chart
    ('L.sand = SaveTexture(ProcTextures.Sand(512), "Sand");', 'L.sand = SaveTexture(ProcTextures.Sand(1024), "Sand");'),
    ('L.wood = SaveTexture(ProcTextures.WoodPlanks(512), "WoodPlanks");', 'L.wood = SaveTexture(ProcTextures.WoodPlanks(1024), "WoodPlanks");'),
    ('L.woodOld = SaveTexture(ProcTextures.WoodPlanks(512, true), "WoodWeathered");', 'L.woodOld = SaveTexture(ProcTextures.WoodPlanks(1024, true), "WoodWeathered");'),
    ('L.plaster = SaveTexture(ProcTextures.Plaster(256), "Plaster");', 'L.plaster = SaveTexture(ProcTextures.Plaster(512), "Plaster");'),
    ('L.parchment = SaveTexture(ProcTextures.ParchmentMap(512, false), "MapPiece");', 'L.parchment = SaveTexture(ProcTexturesExtra.UaeChart(768, 560, false), "MapPiece");'),
    ('L.parchmentFull = SaveTexture(ProcTextures.ParchmentMap(512, true), "PearlMap");', 'L.parchmentFull = SaveTexture(ProcTexturesExtra.UaeChart(1024, 750, true), "PearlMap");'),
    ('L.rock = SaveTexture(ProcTextures.Rock(256), "Rock");', '''L.rock = SaveTexture(ProcTextures.Rock(512), "Rock");
            Texture2D Nrm(Texture2D src, string n, float k) => SaveTexture(ProcTexturesExtra.NormalFromAlbedo(src, k), n + "_N", linear: true, normalMap: true);
            var sandN = Nrm(L.sand, "Sand", 6f);
            var woodN = Nrm(L.wood, "WoodPlanks", 5f);
            var woodOldN = Nrm(L.woodOld, "WoodWeathered", 6f);
            var plasterN = Nrm(L.plaster, "Plaster", 4f);
            var rockN = Nrm(L.rock, "Rock", 7f);
            var saduN = Nrm(L.sadu, "SaduWeave", 2.5f);
            L.palmWeave = SaveTexture(ProcTexturesExtra.PalmWeave(512), "PalmWeave");
            var palmN = Nrm(L.palmWeave, "PalmWeave", 6f);
            L.gulfView = SaveTexture(ProcTexturesExtra.GulfView(1024, 512), "GulfView", wrap: TextureWrapMode.Clamp);
            var turtleTex = SaveTexture(ProcTexturesExtra.TurtleShell(256), "TurtleShell");
            var skinHammour = SaveTexture(ProcTexturesExtra.FishSkin("hammour"), "Fish_Hammour", wrap: TextureWrapMode.Clamp);
            var skinSnapper = SaveTexture(ProcTexturesExtra.FishSkin("snapper"), "Fish_Snapper", wrap: TextureWrapMode.Clamp);
            var skinTrevally = SaveTexture(ProcTexturesExtra.FishSkin("trevally"), "Fish_Trevally", wrap: TextureWrapMode.Clamp);
            var skinSardine = SaveTexture(ProcTexturesExtra.FishSkin("sardine"), "Fish_Sardine", wrap: TextureWrapMode.Clamp);'''),
    # Materials with relief
    ('L.sandMat = Lit("Sand", Color.white, L.sand, 0.1f, tiling: new Vector2(1, 1));', 'L.sandMat = Lit("Sand", Color.white, L.sand, 0.12f, tiling: new Vector2(1, 1), normal: sandN, normalScale: 0.8f);'),
    ('L.woodMat = Lit("WoodFloor", Color.white, L.wood, 0.35f, tiling: new Vector2(3, 3));', 'L.woodMat = Lit("WoodFloor", Color.white, L.wood, 0.4f, tiling: new Vector2(3, 3), normal: woodN, normalScale: 0.7f);'),
    ('L.woodOldMat = Lit("WreckWood", Color.white, L.woodOld, 0.15f, doubleSided: true, tiling: new Vector2(1, 1));', 'L.woodOldMat = Lit("WreckWood", Color.white, L.woodOld, 0.15f, doubleSided: true, tiling: new Vector2(1, 1), normal: woodOldN, normalScale: 1.2f);'),
    ('L.plasterMat = Lit("Plaster", Color.white, L.plaster, 0.1f, tiling: new Vector2(2, 2));', 'L.plasterMat = Lit("Plaster", Color.white, L.plaster, 0.1f, tiling: new Vector2(2, 2), normal: plasterN, normalScale: 0.6f);'),
    ('L.ceilingMat = Lit("Ceiling", H("#B9A888"), L.plaster, 0.05f);', 'L.ceilingMat = Lit("Ceiling", H("#B9A888"), L.plaster, 0.05f, normal: plasterN);'),
    ('L.rockMat = Lit("Rock", Color.white, L.rock, 0.2f);', 'L.rockMat = Lit("Rock", Color.white, L.rock, 0.25f, normal: rockN, normalScale: 1.2f);'),
    ('L.chestWoodMat = Lit("ChestWood", H("#6B4426"), L.wood, 0.3f, emissive: true, tiling: new Vector2(1, 1));', 'L.chestWoodMat = Lit("ChestWood", H("#6B4426"), L.wood, 0.3f, emissive: true, tiling: new Vector2(1, 1), normal: woodN);'),
    ('L.cushionMat = Lit("MajlisCushion", H("#8E1F1F"), L.sadu, 0.15f);', 'L.cushionMat = Lit("MajlisCushion", Color.white, L.sadu, 0.15f, normal: saduN, normalScale: 0.6f, tiling: new Vector2(1.5f, 1.5f));'),
    ('L.fishYellow = Lit("FishYellow", H("#F2C230"), null, 0.6f, 0.1f);', 'L.fishYellow = Lit("FishYellow", Color.white, skinSnapper, 0.65f, 0.1f);'),
    ('L.fishBlue = Lit("FishBlue", H("#2F6FD6"), null, 0.6f, 0.1f);', 'L.fishBlue = Lit("FishBlue", Color.white, skinTrevally, 0.75f, 0.3f);'),
    ('L.fishSilver = Lit("FishSilver", H("#B8C4CC"), null, 0.8f, 0.5f);', '''L.fishSilver = Lit("FishSilver", Color.white, skinTrevally, 0.85f, 0.5f);
            L.fishHammour = Lit("FishHammour", Color.white, skinHammour, 0.5f);
            L.fishSardine = Lit("FishSardine", Color.white, skinSardine, 0.9f, 0.6f);'''),
    ('L.sailMat = Lit("TornSail", H("#C9BC9A"), L.plaster, 0.05f, doubleSided: true);', '''L.sailMat = Lit("TornSail", H("#C9BC9A"), L.plaster, 0.05f, doubleSided: true, normal: plasterN);
            L.palmMat = Lit("PalmMatting", Color.white, L.palmWeave, 0.1f, tiling: new Vector2(3, 3), normal: palmN);
            var unlit = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "GulfWindowView" };
            unlit.SetTexture("_BaseMap", L.gulfView);
            unlit.SetColor("_BaseColor", Color.white);
            L.windowViewMat = Save(unlit, Gen + "/Materials/GulfWindowView.mat");
            L.turtleShellMat = Lit("TurtleShell", Color.white, turtleTex, 0.6f);
            L.turtleSkinMat = Lit("TurtleSkin", H("#7C8A6A"), null, 0.35f);
            L.rayMat = Lit("Stingray", H("#5E6B6E"), L.sand, 0.4f, doubleSided: true);
            L.dugongMat = Lit("Dugong", H("#8E8B86"), L.plaster, 0.35f, normal: plasterN);
            L.seagrassMat = Lit("Seagrass", H("#6FA14A"), null, 0.3f, doubleSided: true);
            L.spongeMat = Lit("Sponge", H("#E39A3B"), L.rock, 0.15f, doubleSided: true, normal: rockN);
            L.anemoneMat = Lit("Anemone", H("#F0A0C0"), null, 0.5f, emission: H("#5A1F38"));
            L.tableCoralMat = Lit("TableCoral", H("#B9A16A"), L.rock, 0.25f, doubleSided: true, normal: rockN);
            L.clayMat = Lit("Clay", H("#B8724A"), L.plaster, 0.15f, normal: plasterN);
            L.ironMat = Lit("RustyIron", H("#5B3A2A"), L.rock, 0.35f, 0.4f, normal: rockN);
            L.mandoosWoodMat = Lit("MandoosWood", H("#5A341C"), L.wood, 0.45f, normal: woodN);
            L.coffeeMat = Lit("Gahwa", H("#7A5A2A"), null, 0.85f);
            L.porcelainMat = Lit("Porcelain", H("#F4F1EA"), null, 0.85f);
            L.smokeMat = Fx("IncenseSmoke", L.glow, new Color(0.9f, 0.9f, 0.88f, 0.18f), 0);
            L.surfaceMat = Fx("SeaSurface", L.caustics, new Color(0.55f, 0.85f, 0.95f, 0.35f), 2, -20);'''),
    # Meshes
    ('            L.ropeCoil = SaveMesh(RopeCoil(), "RopeCoil");', '''            L.ropeCoil = SaveMesh(RopeCoil(), "RopeCoil");
            L.turtleBody = SaveMesh(ProcCreatures.TurtleBody(), "TurtleBody");
            L.flipperFront = SaveMesh(ProcCreatures.Flipper(0.42f, 0.16f), "FlipperFront");
            L.flipperBack = SaveMesh(ProcCreatures.Flipper(0.2f, 0.12f), "FlipperBack");
            L.rayBody = SaveMesh(ProcCreatures.RayBody(), "RayBody");
            L.rayWing = SaveMesh(ProcCreatures.RayWing(), "RayWing");
            L.dugong = SaveMesh(ProcCreatures.DugongBody(), "Dugong");
            L.tableCoral = SaveMesh(ProcCreatures.TableCoral(3), "TableCoral");
            L.anemone = SaveMesh(ProcCreatures.Anemone(4), "Anemone");
            L.jar = SaveMesh(ProcProps.Jar(), "Jahla");
            L.anchor = SaveMesh(ProcProps.Anchor(), "DhowAnchor");
            L.bolster = SaveMesh(ProcProps.Bolster(), "Masnad");
            L.mandoos = SaveMesh(ProcProps.MandoosBody(), "Mandoos");
            L.mandoosBrass = SaveMesh(ProcProps.MandoosBrass(), "MandoosBrass");
            L.mabkhara = SaveMesh(ProcProps.Mabkhara(), "Mabkhara");
            L.finjan = SaveMesh(ProcProps.Finjan(), "Finjan");
            L.tray = SaveMesh(ProcProps.Tray(), "Tray");
            L.modelDhow = SaveMesh(ProcProps.ModelDhow(), "ModelDhow");
            L.lateenSail = SaveMesh(ProcProps.LateenSail(), "LateenSail");
            L.sponges = new Mesh[3];
            for (int i = 0; i < 3; i++) L.sponges[i] = SaveMesh(ProcCreatures.TubeSponges(60 + i), "TubeSponges" + i);
            L.seagrass = new Mesh[3];
            for (int i = 0; i < 3; i++) L.seagrass[i] = SaveMesh(ProcCreatures.SeagrassPatch(70 + i), "Seagrass" + i);
            L.ridges = new Mesh[3];
            for (int i = 0; i < 3; i++) L.ridges[i] = SaveMesh(ProcCreatures.Ridge(80 + i, 6f + i * 1.5f, 1.4f + i * 0.4f), "ReefRidge" + i);'''),
    ('L.seabed = SaveMesh(ProcMesh.Seabed(44f, 110, 0.9f, 7, seabedFlat, 2.2f), "Seabed");', 'L.seabed = SaveMesh(ProcMesh.Seabed(44f, 160, 0.9f, 7, seabedFlat, 2.2f), "Seabed");'),
]
for a, b in pairs:
    if a not in s:
        raise SystemExit("missing: " + a[:90])
    s = s.replace(a, b, 1)
open(p, "w", encoding="utf-8").write(s)
print("forge patched")
