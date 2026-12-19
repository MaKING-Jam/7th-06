using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MakingJam.Art;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MakingJam.NPC
{
    // hero_graphic에서 고른 그림을 Unity 설정으로 가져와 Main 씬에 연결한다.
    // 결과(.meta, NpcArtLibrary.asset, Main.unity)를 커밋하므로 깨끗한 체크아웃에서는 다시 실행할 필요가 없다.
    public static class TownArtSetup
    {
        const string Characters = "Assets/Art/Characters/";
        const string Props = "Assets/Art/Props/";
        const string MapPath = "Assets/Art/Map/town_base.png";
        const string FontPath = "Assets/Art/Fonts/NanumSquareNeo-Bold.otf";
        const string LibraryPath = "Assets/Resources/NpcArtLibrary.asset";
        const string ScenePath = "Assets/Scenes/Main.unity";
        static readonly string[] ResidentIds = { "aunt", "clerk", "grandpa", "kid", "schoolgirl", "student", "youth" };
        // 맵 배경 중심. 건물 아랫선(y 3.68)부터 차도 윗선(y -3.94)까지가 걸을 수 있는 곳이다.
        static readonly Vector3 MapCenter = new Vector3(0, 1, 0);
        public static readonly Vector2 CatStop = new Vector2(-10.6f, 1.9f);
        public static readonly Vector2 LadderStop = new Vector2(13.9f, .2f);
        // 상가 구역 오른쪽 아래. 시작 위치(0, 0)에서 떨어지고 동쪽 화분·차도에 닿지 않는다.
        public static readonly Vector2 BalloonStop = new Vector2(4.4f, -2.3f);

        [MenuItem("Tools/NPC/Apply Town Art")]
        public static void Apply()
        {
            ImportAll();
            BuildLibrary();
            SetupScene();
            AssetDatabase.SaveAssets();
            Debug.Log("Town art applied.");
        }

        public static void RunBatch()
        {
            try { Apply(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        // ---- 임포트 ----
        static Vector2Int PngSize(string path)
        {
            using var stream = File.OpenRead(path);
            var header = new byte[24];
            stream.Read(header, 0, header.Length);
            int Read(int offset) => header[offset] << 24 | header[offset + 1] << 16 | header[offset + 2] << 8 | header[offset + 3];
            return new Vector2Int(Read(16), Read(20));
        }

        static void Configure(string path, int columns, int rows, float ppu, Vector2 pivot, FilterMode filter,
            int maxSize, TextureImporterCompression compression)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer) throw new FileNotFoundException(path);
            var size = PngSize(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = filter;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = maxSize;
            importer.textureCompression = compression;
            importer.isReadable = false;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            string name = Path.GetFileNameWithoutExtension(path);
            if (columns * rows == 1)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePivot = pivot;
            }
            else
            {
                importer.spriteImportMode = SpriteImportMode.Multiple;
                int w = size.x / columns, h = size.y / rows;
                var sheet = new List<SpriteMetaData>();
                for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                    sheet.Add(new SpriteMetaData
                    {
                        name = $"{name}_{r * columns + c}",
                        rect = new Rect(c * w, size.y - (r + 1) * h, w, h),
                        alignment = (int)SpriteAlignment.Custom,
                        pivot = pivot
                    });
#pragma warning disable 618
                importer.spritesheet = sheet.ToArray();
#pragma warning restore 618
            }
            importer.SaveAndReimport();
        }

        static (int columns, int rows) Grid(string name)
        {
            if (name.EndsWith("_walk") || name.EndsWith("_run")) return (4, 3);
            if (name.EndsWith("_idle")) return (2, 3);
            if (name.EndsWith("_witness") || name.EndsWith("_stun")) return (1, 1);
            return (2, 1); // clap, slip, inspect, signal, setup
        }

        static void ImportAll()
        {
            AssetDatabase.Refresh();
            // 웹툰형 인물: Bilinear, PPU 384, 발밑 피벗 (0.5, 0.02). 화면에서는 작게 쓰므로 1024로 줄여 압축한다.
            foreach (var file in Directory.GetFiles(Characters, "*.png"))
            {
                string path = file.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(path);
                var (columns, rows) = Grid(name);
                Vector2 pivot = name.EndsWith("_stun") ? new Vector2(.5f, .1f) : new Vector2(.5f, .02f);
                Configure(path, columns, rows, 384, pivot, FilterMode.Bilinear, 1024, TextureImporterCompression.Compressed);
            }
            // 맵: Point, Max 4096, 가로 36유닛(PPU 60.33)
            Configure(MapPath, 1, 1, NpcTuning.PixelsPerUnit, new Vector2(.5f, .5f), FilterMode.Point, 4096,
                TextureImporterCompression.Uncompressed);
            for (int i = 1; i <= 4; i++)
                Configure($"{Props}evidence_{i}.png", 2, 1, 384, new Vector2(.5f, .2f), FilterMode.Bilinear, 512,
                    TextureImporterCompression.Compressed);
            Configure(Props + "tree_states.png", 3, 1, 150, new Vector2(.5f, .06f), FilterMode.Bilinear, 1024,
                TextureImporterCompression.Compressed);
            Configure(Props + "ladder_states.png", 4, 1, 140, new Vector2(.5f, .08f), FilterMode.Bilinear, 1024,
                TextureImporterCompression.Compressed);
            Configure(Props + "stall.png", 1, 1, 140, new Vector2(.5f, .08f), FilterMode.Bilinear, 512,
                TextureImporterCompression.Compressed);
        }

        // ---- 라이브러리 ----
        static Sprite[] Sheet(string path)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            int Index(Sprite s)
            {
                int cut = s.name.LastIndexOf('_');
                return cut >= 0 && int.TryParse(s.name.Substring(cut + 1), out int n) ? n : 0;
            }
            return sprites.OrderBy(Index).ToArray();
        }

        static Sprite[] Optional(string path) => File.Exists(path) ? Sheet(path) : Array.Empty<Sprite>();

        static NpcArtLibrary.Skin Skin(string id, float scale)
        {
            string p = Characters + id;
            return new NpcArtLibrary.Skin
            {
                id = id,
                walk = Optional(p + "_walk.png"),
                run = Optional(p + "_run.png"),
                idle = Optional(p + "_idle.png"),
                clap = Optional(p + "_clap.png"),
                slip = Optional(p + "_slip.png"),
                inspect = Optional(p + "_inspect.png"),
                signal = Optional(p + "_signal.png"),
                setup = Optional(p + "_setup.png"),
                bow = Optional(p + "_bow.png"),
                witness = Optional(p + "_witness.png").FirstOrDefault(),
                stun = Optional(p + "_stun.png").FirstOrDefault(),
                scale = scale
            };
        }

        static void BuildLibrary()
        {
            Directory.CreateDirectory("Assets/Resources");
            var library = AssetDatabase.LoadAssetAtPath<NpcArtLibrary>(LibraryPath);
            if (!library)
            {
                library = ScriptableObject.CreateInstance<NpcArtLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }
            // 원화 키 약 590px → PPU 384에서 1.54유닛. 기획 캐릭터 키 85px(1.41유닛)에 맞춰 줄이고 정의로는 더 크게.
            library.officer = Skin("uiro", 1.0f);
            library.player = Skin("daeyong", .95f);
            library.residents = ResidentIds.Select(id => Skin(id, .9f)).ToArray();
            var evidence = new List<Sprite>();
            for (int i = 1; i <= 4; i++) evidence.AddRange(Sheet($"{Props}evidence_{i}.png"));
            library.evidence = evidence.ToArray();
            library.font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (!library.font) throw new FileNotFoundException(FontPath);
            foreach (var skin in library.residents.Append(library.officer).Append(library.player))
                if (skin.walk.Length != 12 || skin.idle.Length != 6)
                    throw new InvalidDataException("Sprite sheet slicing failed: " + skin.id);
            EditorUtility.SetDirty(library);
        }

        // ---- 씬 ----
        static void SetupScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            GameObject Root(string name) => roots.FirstOrDefault(go => go.name == name);

            // 맵 배경
            var map = Root("Town Map") ?? new GameObject("Town Map");
            map.transform.position = MapCenter;
            var mapRenderer = map.GetComponent<SpriteRenderer>();
            if (!mapRenderer) mapRenderer = map.AddComponent<SpriteRenderer>();
            mapRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MapPath);
            mapRenderer.sortingOrder = -1000;

            // 임시 바닥 도형은 숨기고, 위·아래 경계를 맵의 건물 아랫선과 차도 윗선에 맞춘다.
            foreach (var zone in new[] { "Park", "Shops", "Construction" })
            {
                var root = Root(zone);
                if (!root) continue;
                foreach (Transform child in root.transform)
                {
                    if (child.name == "Floor" || child.name == "Walkway")
                        foreach (var r in child.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = false;
                    if (child.name != "Boundary") continue;
                    foreach (var r in child.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = false;
                    var p = child.position;
                    if (Mathf.Abs(p.y) > 1) child.position = new Vector3(p.x, p.y > 0 ? 4.05f : -4.35f, p.z);
                }
            }

            var limits = Root("Limits");
            if (limits)
                foreach (var r in limits.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = false;

            // 플레이어가 지나갈 수 없는 맵 장애물. 주민 경로는 NpcGameplay.Routes가 피해 간다.
            var obstacles = Root("Town Obstacles");
            if (obstacles) UnityEngine.Object.DestroyImmediate(obstacles);
            obstacles = new GameObject("Town Obstacles");
            void Box(string name, Vector2 center, Vector2 size)
            {
                var go = new GameObject(name);
                go.transform.SetParent(obstacles.transform);
                go.transform.position = center;
                go.AddComponent<BoxCollider2D>().size = size;
            }
            void Circle(string name, Vector2 center, float radius)
            {
                var go = new GameObject(name);
                go.transform.SetParent(obstacles.transform);
                go.transform.position = center;
                go.AddComponent<CircleCollider2D>().radius = radius;
            }
            void Capsule(string name, Vector2 center, Vector2 size)
            {
                var go = new GameObject(name);
                go.transform.SetParent(obstacles.transform);
                go.transform.position = center;
                var capsule = go.AddComponent<CapsuleCollider2D>();
                capsule.direction = CapsuleDirection2D.Horizontal;
                capsule.size = size;
            }
            Capsule("Fountain", new Vector2(-13.6f, -1.5f), new Vector2(2.6f, 1.3f));
            // 점선 공사 현장은 플레이어도 들어갈 수 있게 막지 않는다.
            Circle("Park tree", new Vector2(-15f, 2.55f), .45f);
            Circle("Small tree", new Vector2(-7.8f, 2.55f), .3f);
            Circle("Lower tree west", new Vector2(-8.05f, -3.35f), .3f);
            Circle("Lower tree east", new Vector2(17.1f, -3.35f), .3f);
            Circle("Planter west", new Vector2(-5.15f, -.45f), .25f);
            Circle("Planter east", new Vector2(6.03f, -.45f), .25f);

            // 카메라: 맵 높이 12유닛 전체(건물 간판부터 차도까지)를 보여 준다.
            var cam = Root("Main Camera");
            if (cam)
            {
                var camera = cam.GetComponent<Camera>();
                camera.orthographicSize = 6;
                var p = cam.transform.position;
                cam.transform.position = new Vector3(p.x, MapCenter.y, p.z);
            }

            // 플레이어 걷기 190px/초
            foreach (var player in UnityEngine.Object.FindObjectsByType<MakingJam.Player.PlayerController>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(player);
                so.FindProperty("moveSpeed").floatValue = NpcTuning.PlayerWalk;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 고정 장치: 공원 고양이 나무, 공사장 펜스 앞 사다리, 상가 구역 오른쪽 아래 풍선 가판대
            var traps = UnityEngine.Object.FindObjectsByType<TrapController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var trap in traps)
            {
                float x = trap.transform.position.x;
                int kind = x < -6 ? 0 : x > 6 ? 1 : 2;
                Vector2 stop = kind == 0 ? CatStop : kind == 1 ? LadderStop : BalloonStop;
                trap.transform.position = new Vector3(stop.x, stop.y, trap.transform.position.z);
                // 임시 도형(마름모·점·외곽선)은 모두 숨기고 장치 그림만 남긴다.
                foreach (var r in trap.GetComponentsInChildren<SpriteRenderer>(true))
                    if (r.gameObject.name != "Art") r.enabled = false;
                var found = trap.transform.Find("Art");
                var artObject = found ? found.gameObject : new GameObject("Art");
                artObject.transform.SetParent(trap.transform, false);
                // 장치 그림은 상호작용 지점 바로 뒤(위)에 선다.
                artObject.transform.localPosition = kind == 1 ? new Vector3(.2f, .15f, 0) : new Vector3(0, .25f, 0);
                var renderer = artObject.GetComponent<SpriteRenderer>();
                if (!renderer) renderer = artObject.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = Mathf.RoundToInt(-(stop.y + .25f) * 100);
                var sheet = kind == 0 ? Sheet(Props + "tree_states.png") :
                    kind == 1 ? Sheet(Props + "ladder_states.png") : Sheet(Props + "stall.png");
                renderer.sprite = sheet[0];
                var view = artObject.GetComponent<TrapArt>();
                if (!view) view = artObject.AddComponent<TrapArt>();
                view.Setup(trap, renderer, sheet, kind == 1);
                EditorUtility.SetDirty(view);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
