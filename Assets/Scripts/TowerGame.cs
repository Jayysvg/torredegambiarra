using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TorreDeGambiarra
{
    internal sealed class TowerGame : MonoBehaviour
    {
        private const float Unit = 86;
        private const int StageTop = 84;
        private const int DeckHeight = 94;
        private const float MaxDesktopScale = 1.14f;
        private const float AimLimit = 2.55f;
        private const float AlignmentRange = 0.20f;
        private const int Platform = 5;
        private const int SupportSamples = 21;
        private const float SharedContactDepth = 0.075f;
        private static readonly float[] ProbeOffsets = { 0.3f, 0.55f, 0.8f };
        private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");
        private static readonly Color Ink = new Color32(43, 33, 31, 255);
        private static readonly Color Cream = new Color32(255, 246, 225, 255);
        private static readonly Color Yellow = new Color32(250, 195, 107, 255);
        private static readonly Color Red = new Color32(185, 83, 61, 255);
        private static readonly Color Dark = new Color32(23, 22, 29, 255);
        private static readonly Color Deck = new Color32(19, 23, 38, 255);
        private static readonly Color Surface = new Color32(35, 42, 63, 255);
        private static readonly Color Border = new Color32(61, 68, 88, 255);
        private static readonly Color Tile = new Color32(30, 36, 54, 247);
        private static readonly Color Muted = new Color32(182, 192, 213, 255);
        private static readonly Color Warning = new Color32(255, 151, 131, 255);
        private static readonly Color Mint = new Color32(151, 237, 175, 255);
        private static readonly Color SkyBlue = new Color32(159, 216, 255, 255);
        private static readonly Color Lilac = new Color32(218, 191, 255, 255);
        private static readonly Color Edge = new Color32(86, 70, 81, 255);
        private static readonly Color Quiet = new Color32(214, 198, 184, 255);

        [Serializable]
        private sealed class Piece
        {
            public string name;
            public float width;
            public float height;
            public float mass;
            public float grip;
            public float bias;
            public string color;
            public bool round;
            public bool cushions;
            public string help;
            public string sideHelp;
            public string sound;
            public Support[] supports;
            public Vector2[] outline;
        }

        [Serializable]
        private sealed class Support { public float x, y, w, h; }

        [Serializable]
        private sealed class Catalog { public Piece[] pieces; }

        [Serializable]
        private sealed class Crop { public int x, y, w, h, width, height; public string texture; }

        [Serializable]
        private sealed class Atlas { public int width, height; public Crop[] crops; }

        [Serializable]
        private sealed class QueueData
        {
            public List<RankingApi.Submission> runs = new List<RankingApi.Submission>();
        }

        private sealed class Placed
        {
            public int index;
            public Rigidbody2D body;
            public Collider2D[] shapes;
            public RectTransform art;
        }

        private struct Pose
        {
            public int index;
            public Vector2 position;
            public float angle;
        }

        private struct Placement
        {
            public float x, y;
            public RaycastHit2D contact;
            public float coverage;
            public bool balanced, aligned;
        }

        private sealed class Spark
        {
            public RectTransform art;
            public Image image;
            public Vector2 position;
            public Vector2 velocity;
            public float remaining;
            public Color color;
        }

        private readonly List<Placed> placed = new List<Placed>();
        private readonly List<Pose> recordTower = new List<Pose>();
        private readonly Spark[] sparks = new Spark[36];
        private readonly List<PhysicsMaterial2D> materials = new List<PhysicsMaterial2D>();
        private readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, AudioClip> impactSounds = new Dictionary<string, AudioClip>();
        private Piece[] pieces;
        private Atlas atlas;
        private AudioSource impactSource;
        private AudioSource menuMusic;
        private AudioSource gameMusic;
        private bool menuOpen;
        private Texture2D menuShade;
        private AudioClip achievementSound;
        private float nextImpactAt;
        private bool alignedDrop;
        private RectTransform frame;
        private RectTransform backdrop;
        private RawImage backdropImage;
        private RawImage skyImage;
        private RawImage spaceImage;
        private RectTransform hudBand;
        private RectTransform hudFrame;
        private RectTransform hudStats;
        private RectTransform deckBand;
        private RectTransform deckTrim;
        private RectTransform stageTrim;
        private RectTransform deckFrame;
        private RectTransform deckActions;
        private RectTransform cardsFrame;
        private RectTransform stage;
        private RectTransform platformArt;
        private RectTransform guide;
        private RectTransform landingMark;
        private readonly RectTransform[] supportBands = new RectTransform[SupportSamples];
        private readonly float[] footprint = new float[SupportSamples];
        private readonly RaycastHit2D[] supportHits = new RaycastHit2D[SupportSamples];
        private readonly float[] travel = new float[SupportSamples];
        private readonly bool[] supported = new bool[SupportSamples];
        private float sampleWidth;
        private int footprintSamples;
        private RectTransform bestLine;
        private RectTransform ghost;
        private RectTransform nextArt;
        private RectTransform reserveArt;
        private RectTransform overlay;
        private RawImage overlayCover;
        private RawImage overlayShade;
        private RectTransform menuSoundButton;
        private RectTransform stability;
        private RectTransform stableFill;
        private Text stabilityLabel;
        private bool confirmingStability;
        private Button rotate;
        private Button drop;
        private Button reserve;
        private Button saveRun;
        private Text record;
        private Text scoreDisplay;
        private Text pieceDisplay;
        private Sprite roundedCard;
        private Text region;
        private Text lives;
        private readonly Image[] lifePips = new Image[TowerRules.StartingLives];
        private Text nextName;
        private Text reserveName;
        private Text reserveButtonText;
        private Text soundButtonText;
        private Text menuSoundText;
        private Image followButton;
        private readonly RectTransform[] marks = new RectTransform[24];
        private readonly Text[] markLabels = new Text[24];
        private int firstMarkShown = -1;
        private Text tip;
        private Text challenge;
        private Text achievement;
        private CanvasGroup achievementGroup;
        private float achievementUntil;
        private Text onlineStatus;
        private Text results;
        private Font font;
        private Font boldFont;
        private Font displayFont;
        private TowerRules rules;
        private int seed;
        private float shift;
        private float? cameraLock;
        private float layoutWidth = 960;
        private float layoutHeight = 640;
        private float deckSize = DeckHeight;
        private float FloorY => layoutHeight - StageTop - deckSize - 38;
        private float CenterX => layoutWidth / 2;
        private float aim;
        private bool quarterTurn;
        private int pointer = int.MinValue;
        private int width;
        private int height;
        private string nickname;
        private RankingApi api;
        private QueueData pending;
        private RankingApi.Entry[] ranking;
        private string networkError;
        private bool syncing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartGame()
        {
            new GameObject("Torre de Gambiarra").AddComponent<TowerGame>();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Time.fixedDeltaTime = 1f / 60;
            Physics2D.positionIterations = 12;
            Physics2D.velocityIterations = 12;
            pieces = JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Pecas").text).pieces;
            TextAsset cropData = Resources.Load<TextAsset>("Atlas");
            atlas = cropData == null ? null : JsonUtility.FromJson<Atlas>(cropData.text);
            textures.Add("Objetos", Resources.Load<Texture2D>("Objetos"));
            textures.Add("Banquinho", Resources.Load<Texture2D>("Banquinho"));
            textures.Add("Formas", Resources.Load<Texture2D>("Formas"));
            textures.Add("ObjetosDaLaje", Resources.Load<Texture2D>("ObjetosDaLaje"));
            textures.Add("NovosObjetos", Resources.Load<Texture2D>("NovosObjetos"));
            impactSource = gameObject.AddComponent<AudioSource>();
            impactSource.playOnAwake = false;
            menuMusic = CreateMusic("Sons/menu");
            gameMusic = CreateMusic("Sons/partida");
            achievementSound = Resources.Load<AudioClip>("Sons/conquista");
            for (int index = 0; index < pieces.Length; index++)
            {
                materials.Add(new PhysicsMaterial2D(pieces[index].name)
                    { friction = Mathf.Min(0.98f, pieces[index].grip + 0.11f), bounciness = 0 });
                string sound = pieces[index].sound;
                if (!string.IsNullOrEmpty(sound) && !impactSounds.ContainsKey(sound))
                    impactSounds.Add(sound, Resources.Load<AudioClip>("Sons/" + sound));
            }

            api = new RankingApi();
            pending = JsonUtility.FromJson<QueueData>(PlayerPrefs.GetString("gambiarra.pending", "{}")) ?? new QueueData();
            if (pending.runs == null)
                pending.runs = new List<RankingApi.Submission>();
            nickname = PlayerPrefs.GetString("gambiarra.nickname", "Empilhador");
            font = Resources.Load<Font>("Fontes/Barlow-Medium") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            boldFont = Resources.Load<Font>("Fontes/Barlow-Bold") ?? font;
            displayFont = Resources.Load<Font>("Fontes/BarlowCondensed-Black") ?? boldFont;
            roundedCard = CreateCardSprite();
            BuildInterface();
            CreatePlatform();
            ShowStart();
            if (api.Ready && pending.runs.Count > 0)
                Sync();
        }

        private void OnDestroy()
        {
            if (roundedCard != null)
            {
                Destroy(roundedCard.texture);
                Destroy(roundedCard);
            }
            foreach (PhysicsMaterial2D material in materials)
                Destroy(material);
            if (menuShade != null)
                Destroy(menuShade);
        }

        private void BuildInterface()
        {
            Camera camera = new GameObject("Fundo", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Dark;
            camera.cullingMask = 0;
            var canvas = new GameObject("Interface", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster))
                .GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            new GameObject("Eventos", typeof(EventSystem), typeof(StandaloneInputModule));
            frame = Rect("Tela", (RectTransform)canvas.transform, 0, 0, 960, 640);
            frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);

            backdrop = Panel(frame, "Laje", 0, StageTop, 960, 447, new Color32(38, 55, 156, 255));
            Texture2D scenery = Resources.Load<Texture2D>("Laje");
            if (scenery != null)
            {
                backdropImage = Rect("Cenário", backdrop, 0, 0, 960, 640).gameObject.AddComponent<RawImage>();
                backdropImage.texture = scenery;
                backdropImage.raycastTarget = false;
            }
            skyImage = AddArtwork(backdrop, "Céu", 960, 447, Resources.Load<Texture2D>("Ceu"));
            spaceImage = AddArtwork(backdrop, "Espaço", 960, 447, Resources.Load<Texture2D>("Espaco"));

            stage = Panel(frame, "Área de empilhamento", 0, StageTop, 960, 447, Color.clear);
            stage.GetComponent<Image>().raycastTarget = true;
            stage.gameObject.AddComponent<RectMask2D>();
            stage.gameObject.AddComponent<TowerPointer>().Game = this;
            guide = Panel(stage, "Guia de queda", 0, 0, 2, 1, Yellow);
            landingMark = Panel(stage, "Largura da peça", 0, 0, 50, 7, new Color32(19, 23, 38, 230));
            for (int index = 0; index < SupportSamples; index++)
                supportBands[index] = Panel(landingMark, "Faixa de apoio", 0, 1, 1, 5, Mint);
            bestLine = Panel(stage, "Linha do recorde", 137, 0, 686, 2, new Color(1f, 0.8f, 0.28f, 0.82f));
            platformArt = Art(stage, Platform, pieces[Platform].width * Unit, pieces[Platform].height * Unit);
            for (int index = 0; index < marks.Length; index++)
            {
                marks[index] = Panel(stage, "Escala", 16, 0, 48, 18, Dark);
                markLabels[index] = Label(marks[index], "", 5, 0, 41, 18, 13, Cream, true);
                marks[index].gameObject.SetActive(false);
            }
            for (int index = 0; index < sparks.Length; index++)
            {
                RectTransform dot = Panel(stage, "Partícula de impacto", 0, 0, 4, 4, Yellow);
                sparks[index] = new Spark { art = dot, image = dot.GetComponent<Image>() };
                dot.gameObject.SetActive(false);
            }

            hudBand = Panel(frame, "Faixa superior", 0, 0, 960, StageTop, Deck);
            stageTrim = Panel(hudBand, "Divisória", 0, StageTop - 1, 960, 1, Border);
            hudFrame = Rect("Cabeçalho", hudBand, 0, 0, 960, StageTop);
            hudStats = Rect("Indicadores", hudBand, 0, 0, 960, StageTop);
            Display(hudFrame, "TORRE DE GAMBIARRA", 24, 14, 340, 36, 32, Cream);
            region = Label(hudFrame, "LAJE", 25, 49, 140, 19, 14, Yellow, true);
            scoreDisplay = Stat("PONTUAÇÃO", "0", 366, 140, Yellow);
            record = Stat("ALTURA", Metres(0), 514, 106, Cream);
            pieceDisplay = Stat("PEÇAS", "0", 628, 69, Cream);
            lives = Stat("VIDAS", "", 705, 117, Cream);
            lives.fontSize = 20;
            RectTransform lifeCard = (RectTransform)lives.transform.parent;
            for (int index = 0; index < lifePips.Length; index++)
                lifePips[index] = Card(lifeCard, "Vida", 10 + 24 * index, 48, 21, 4, Mint).GetComponent<Image>();
            UpdateLives(TowerRules.StartingLives);
            Button sound = MakeButton(hudStats, "Som ligado", 830, 15, 106, 54, ToggleSound, Surface);
            ShapeCard(sound.GetComponent<Image>());
            soundButtonText = sound.GetComponentInChildren<Text>();
            soundButtonText.fontSize = 16;

            cardsFrame = Rect("Peças da fila", frame, 0, 0, 960, 400);
            RectTransform preview = Card(cardsFrame, "Próxima peça", 820, StageTop + 18, 116, 107, Tile);
            Label(preview, "PRÓXIMA", 8, 6, 100, 19, 12, Yellow, true, TextAnchor.MiddleCenter);
            nextName = Label(preview, "", 5, 81, 106, 20, 14, Cream, true, TextAnchor.MiddleCenter);
            RectTransform reservePanel = Card(cardsFrame, "Reserva", 820, StageTop + 133, 116, 107, Tile);
            Label(reservePanel, "RESERVA", 8, 6, 100, 19, 12, Muted, true, TextAnchor.MiddleCenter);
            reserveName = Label(reservePanel, "Vazia", 5, 81, 106, 20, 14, Cream, true, TextAnchor.MiddleCenter);

            stability = Panel(stage, "Estabilidade da torre", 0, 0, 140, 31, Dark);
            stabilityLabel = Label(stability, "EM MOVIMENTO", 0, 1, 140, 18, 12, Cream, true, TextAnchor.MiddleCenter);
            Panel(stability, "Trilho", 8, 21, 124, 4, new Color32(115, 90, 77, 255));
            stableFill = Panel(stability, "Progresso", 8, 21, 124, 4, Yellow);
            stability.gameObject.SetActive(false);
            RectTransform toast = Card(hudFrame, "Conquista", 329, StageTop + 76, 302, 42, Tile);
            achievement = Label(toast, "", 8, 0, 286, 42, 17, Yellow, true, TextAnchor.MiddleCenter);
            achievementGroup = toast.gameObject.AddComponent<CanvasGroup>();
            achievementGroup.alpha = 0;
            deckBand = Panel(frame, "Faixa inferior", 0, 545, 960, DeckHeight, Deck);
            deckTrim = Panel(deckBand, "Divisória", 0, 0, 960, 1, Border);
            deckFrame = Rect("Controles de empilhamento", deckBand, 0, 0, 960, DeckHeight);
            deckActions = Rect("Botões de empilhamento", deckFrame, 0, 0, 960, DeckHeight);
            tip = Label(deckFrame, "", 24, 14, 350, 26, 17, Cream, true);
            challenge = Label(deckFrame, "", 24, 39, 350, 21, 14, Yellow, true);
            Label(deckFrame, "Setas movem · R gira · G guarda · Espaço solta", 24, 63, 350, 18, 12, Muted);
            rotate = HudButton(deckActions, "Girar 90°", 408, 19, 146, 56, Rotate, Surface);
            reserve = HudButton(deckActions, "Guardar · 3", 566, 19, 166, 56, UseReserve, Surface);
            drop = HudButton(deckActions, "Soltar peça", 744, 19, 192, 56, Drop, Yellow);
            reserveButtonText = reserve.GetComponentInChildren<Text>();

            RectTransform rail = Card(frame, "Câmera", 24, StageTop + 18, 267, 50, Tile);
            HudButton(rail, "Base", 7, 7, 54, 36, CameraBase, Surface);
            HudButton(rail, "Descer", 66, 7, 64, 36, () => PanCamera(-0.95f), Surface);
            HudButton(rail, "Subir", 135, 7, 52, 36, () => PanCamera(0.95f), Surface);
            followButton = HudButton(rail, "Topo", 192, 7, 67, 36, CameraTop, Surface).GetComponent<Image>();
            saveRun = HudButton(frame, "Salvar e encerrar", 303, StageTop + 22, 165, 42, FinishEarly, Yellow);
            saveRun.gameObject.SetActive(false);
            Fit();
        }

        private Text Stat(string title, string value, int x, int width, Color color)
        {
            RectTransform card = Card(hudStats, title, x, 11, width, 62, Tile);
            Label(card, title, 10, 7, width - 18, 15, 12, Muted, true);
            return Display(card, value, 10, 22, width - 18, 32, 29, color);
        }

        private static Sprite CreateCardSprite()
        {
            const int size = 32;
            const int radius = 10;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float dy = y + 0.5f - Mathf.Clamp(y + 0.5f, radius, size - radius);
                    byte alpha = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy)));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                100, 0, SpriteMeshType.FullRect, Vector4.one * radius);
        }

        private RectTransform Card(RectTransform parent, string name, int x, int y, int width, int height, Color color)
        {
            RectTransform card = Panel(parent, name, x, y, width, height, color);
            ShapeCard(card.GetComponent<Image>());
            return card;
        }

        private void ShapeCard(Image image)
        {
            image.sprite = roundedCard;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1.2f;
        }

        private Button HudButton(RectTransform parent, string title, int x, int y, int w, int h, Action action, Color color)
        {
            Button button = MakeButton(parent, title, x, y, w, h, action, color);
            ShapeCard(button.GetComponent<Image>());
            button.GetComponentInChildren<Text>().fontSize = h < 50 ? 16 : 19;
            return button;
        }

        private void CreatePlatform()
        {
            Piece shape = pieces[Platform];
            var platform = new GameObject(shape.name);
            platform.transform.position = new Vector3(0, -shape.height / 2, 0);
            var collider = platform.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(shape.width, shape.height);
            collider.sharedMaterial = materials[Platform];
            Present(platformArt, platform.transform.position, 0);
        }

        private void Update()
        {
            if (width != Screen.width || height != Screen.height)
                Fit();
            float fade = Mathf.Clamp01((achievementUntil - Time.unscaledTime) / 0.18f);
            achievementGroup.alpha = fade * (2 - fade);
            // A trilha acompanha o estado da partida, inclusive durante a física das peças.
            UpdateMusic(menuMusic, menuOpen, 0.32f);
            UpdateMusic(gameMusic, rules != null && !rules.Ended && !menuOpen, 0.38f);
            UpdateSparks();
            if (rules == null || rules.Ended)
                return;
            float cameraDelta = Input.mouseScrollDelta.y;
            if (cameraDelta != 0 && RectTransformUtility.RectangleContainsScreenPoint(stage, Input.mousePosition))
                PanCamera(cameraDelta * 5);
            if (Input.GetKey(KeyCode.UpArrow))
                PanCamera(3.8f * Time.unscaledDeltaTime);
            if (Input.GetKey(KeyCode.DownArrow))
                PanCamera(-3.8f * Time.unscaledDeltaTime);
            if (Input.GetKeyDown(KeyCode.Home))
                CameraBase();
            if (Input.GetKeyDown(KeyCode.End))
                CameraTop();
            if (!rules.Settling)
            {
                if (Input.GetKey(KeyCode.LeftArrow))
                    aim = Mathf.Max(-AimLimit, aim - 2.4f * Time.unscaledDeltaTime);
                if (Input.GetKey(KeyCode.RightArrow))
                    aim = Mathf.Min(AimLimit, aim + 2.4f * Time.unscaledDeltaTime);
                if (Input.GetKeyDown(KeyCode.R))
                    Rotate();
                if (Input.GetKeyDown(KeyCode.G))
                    UseReserve();
                if (Input.GetKeyDown(KeyCode.Space))
                    Drop();
            }
            RefreshBoard();
        }

        private void FixedUpdate()
        {
            if (rules == null || !rules.Settling)
                return;
            bool fell = false;
            bool still = true;
            for (int index = placed.Count - 1; index >= 0; index--)
            {
                Placed item = placed[index];
                if (item.body.position.y < -1.55f || Mathf.Abs(item.body.position.x) > 7f)
                {
                    Destroy(item.body.gameObject);
                    Destroy(item.art.gameObject);
                    placed.RemoveAt(index);
                    fell = true;
                    continue;
                }
                if (item.body.linearVelocity.sqrMagnitude > 0.0064f || Mathf.Abs(item.body.angularVelocity) > 7f)
                    still = false;
            }
            int previousBest = rules.Best;
            long previousScore = rules.BestScore;
            int previousScoringHeight = rules.ScoringHeight;
            int previousReserves = rules.ReservesLeft;
            bool qualifies = still && !fell && rules.StableFraction >= 0.98f && FulfilsChallenge();
            if (!rules.Evaluate(Time.fixedDeltaTime, still, fell, Height(), qualifies, placed.Count))
                return;
            if (rules.BestScore > previousScore || rules.ScoringHeight > previousScoringHeight)
            {
                recordTower.Clear();
                foreach (Placed item in placed)
                    recordTower.Add(new Pose { index = item.index, position = item.body.position, angle = item.body.rotation });
            }
            foreach (Placed item in placed)
                item.body.Sleep();
            UpdateScore();
            UpdateLives(rules.Lives);
            if (rules.EarnedChallenge && achievementSound != null)
                impactSource.PlayOneShot(achievementSound, 0.52f);
            if (rules.Ended)
                Finish();
            else
            {
                bool firstMilestone = previousBest < TowerRules.FirstMilestone && rules.Best >= TowerRules.FirstMilestone;
                int milestone = rules.Best / 1000 * 10;
                bool laterMilestone = milestone >= 20 && previousBest / 1000 < rules.Best / 1000;
                bool celebration = firstMilestone || laterMilestone || rules.EarnedChallenge;
                if (celebration)
                {
                    achievement.text = firstMilestone ? "12 m · Agora você pode salvar"
                        : laterMilestone ? milestone + " m · Novo marco!" 
                        : rules.ReservesLeft > previousReserves ? "Encaixe perfeito! +1 reserva" : "Encaixe perfeito!";
                    achievement.color = rules.EarnedChallenge && !firstMilestone && !laterMilestone ? Mint : Yellow;
                    achievementUntil = Time.unscaledTime + 2.6f;
                    if (achievementSound != null && !rules.EarnedChallenge)
                        impactSource.PlayOneShot(achievementSound, 0.52f);
                }
                if (placed.Count > 0 && (celebration || alignedDrop && rules.Best > previousBest))
                {
                    Vector2 top = placed[placed.Count - 1].body.position;
                    SpawnSparks(top, celebration ? 18 : 5, celebration ? 4.5f : 1.9f,
                        celebration ? Yellow : Mint, celebration ? 0.65f : 0.34f);
                }
                PreparePiece();
            }
        }

        private bool FulfilsChallenge()
        {
            int active = rules.ActiveChallenge;
            if (active < 0 || placed.Count < 1)
                return false;
            Placed item = placed[placed.Count - 1];
            if (item.index != active)
                return false;
            float angle = item.body.rotation * Mathf.Deg2Rad;
            if (active == TowerRules.Fridge)
                return Mathf.Abs(Mathf.Sin(angle)) > 0.96f;
            float cos = Mathf.Cos(angle);
            if (Mathf.Abs(cos) < 0.98f)
                return false;

            bool left = false;
            bool right = false;
            for (int index = 0; index < placed.Count - 1; index++)
            {
                Placed support = placed[index];
                bool leftHere = SupportsPlank(support, item, -1, Mathf.Sign(cos));
                bool rightHere = SupportsPlank(support, item, 1, Mathf.Sign(cos));
                if (leftHere && rightHere)
                    return false;
                left |= leftHere;
                right |= rightHere;
            }
            return left && right;
        }

        private bool SupportsPlank(Placed support, Placed plank, int side, float direction)
        {
            Piece size = pieces[TowerRules.Plank];
            foreach (float offset in ProbeOffsets)
            {
                Vector2 point = plank.body.transform.TransformPoint(new Vector3(
                    side * size.width * offset / 2, -direction * (size.height / 2 + 0.045f), 0));
                foreach (Collider2D shape in support.shapes)
                    if (shape.OverlapPoint(point))
                        return true;
            }
            return false;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                pointer = int.MinValue;
        }

        public void TouchDown(PointerEventData data)
        {
            if (rules == null || rules.Ended || rules.Settling || pointer != int.MinValue)
                return;
            pointer = data.pointerId;
            TouchMove(data);
        }

        public void TouchMove(PointerEventData data)
        {
            if (pointer != data.pointerId)
                return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(stage, data.position, null, out Vector2 local))
                aim = Mathf.Clamp((local.x - CenterX) / Unit, -AimLimit, AimLimit);
        }

        public void TouchUp(PointerEventData data)
        {
            if (data.pointerId != pointer)
                return;
            TouchMove(data);
            pointer = int.MinValue;
            if (RectTransformUtility.RectangleContainsScreenPoint(stage, data.position))
                Drop();
        }

        private void Rotate()
        {
            if (rules == null || rules.Ended || rules.Settling)
                return;
            quarterTurn = !quarterTurn;
            UpdateFootprint();
        }

        private void UseReserve()
        {
            if (pointer != int.MinValue || rules == null || !rules.UseReserve())
                return;
            PreparePiece();
        }

        private void UpdateScore()
        {
            scoreDisplay.text = Points(rules.BestScore);
            record.text = Metres(rules.ScoringHeight);
            pieceDisplay.text = rules.ScoringPieces.ToString(Portuguese);
        }

        private static string Points(long score) => score.ToString("N0", Portuguese);

        private void UpdateLives(int count)
        {
            lives.text = count + " / " + TowerRules.StartingLives;
            lives.color = count <= 1 ? new Color32(255, 153, 129, 255) : Cream;
            for (int index = 0; index < lifePips.Length; index++)
                lifePips[index].color = index < count ? count <= 1 ? lives.color : Mint : Border;
        }

        private void ToggleSound()
        {
            impactSource.mute = !impactSource.mute;
            soundButtonText.text = impactSource.mute ? "Sem som" : "Som ligado";
            if (menuSoundText != null)
                menuSoundText.text = impactSource.mute ? "Ativar som" : "Silenciar";
        }

        private AudioSource CreateMusic(string resource)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.volume = 0;
            source.clip = Resources.Load<AudioClip>(resource);
            return source;
        }

        private void UpdateMusic(AudioSource source, bool playing, float volume)
        {
            if (source.clip == null)
                return;
            bool audible = playing && !impactSource.mute;
            if (audible && !source.isPlaying)
                source.Play();
            source.volume = Mathf.MoveTowards(source.volume, audible ? volume : 0, Time.unscaledDeltaTime * 1.45f);
            if (!audible && source.volume == 0 && source.isPlaying)
                source.Stop();
        }

        public bool CanCushion(Rigidbody2D body) => rules != null && rules.Settling
            && placed.Count > 0 && placed[placed.Count - 1].body == body;

        public void PlayCushion(AudioClip clip, Vector2 point)
        {
            nextImpactAt = Time.unscaledTime + 0.08f;
            if (!impactSource.mute && clip != null)
                impactSource.PlayOneShot(clip, 0.36f);
            challenge.text = "Travesseiro amorteceu a queda.";
            SpawnSparks(point, 6, 1.6f, Mint, 0.34f);
        }

        public void PlayImpact(AudioClip clip, float speed, Vector2 point)
        {
            if (rules == null || !rules.Settling || speed < 0.84f || Time.unscaledTime < nextImpactAt)
                return;
            nextImpactAt = Time.unscaledTime + 0.08f;
            if (!impactSource.mute)
                impactSource.PlayOneShot(clip, Mathf.Min(0.72f, speed * 0.15f));
            if (speed < 1.35f)
                return;

            SpawnSparks(point, Mathf.Min(8, Mathf.FloorToInt(speed + 3)), Mathf.Min(3.2f, speed * 0.55f), Yellow, 0.3f);
        }

        private void SpawnSparks(Vector2 point, int count, float strength, Color color, float duration)
        {
            foreach (Spark spark in sparks)
            {
                if (spark.remaining > 0)
                    continue;
                spark.remaining = duration * UnityEngine.Random.Range(0.75f, 1.15f);
                spark.position = point;
                spark.color = color;
                spark.velocity = new Vector2(UnityEngine.Random.Range(-0.7f, 0.7f),
                    UnityEngine.Random.Range(0.35f, 1f)) * strength;
                spark.image.color = color;
                Present(spark.art, spark.position, 0);
                spark.art.SetAsLastSibling();
                spark.art.gameObject.SetActive(true);
                if (--count == 0)
                    break;
            }
        }

        private void UpdateSparks()
        {
            float delta = Time.unscaledDeltaTime;
            foreach (Spark spark in sparks)
            {
                if (spark.remaining <= 0)
                    continue;
                spark.remaining -= delta;
                if (spark.remaining <= 0)
                {
                    spark.art.gameObject.SetActive(false);
                    continue;
                }
                spark.velocity.y -= 8 * delta;
                spark.position += spark.velocity * delta;
                Present(spark.art, spark.position, 0);
                Color color = spark.color;
                color.a = Mathf.Clamp01(spark.remaining * 5);
                spark.image.color = color;
            }
        }

        private void Drop()
        {
            if (rules == null || rules.Ended || rules.Settling)
                return;
            if (!TryPlacement(out Placement placement))
                return;
            alignedDrop = placement.aligned && placement.balanced && placement.coverage >= 0.55f;
            pointer = int.MinValue;
            int kind = rules.Current;
            Piece piece = pieces[kind];
            float angle = quarterTurn ? 90 : 0;
            var instance = new GameObject(piece.name);
            instance.transform.SetPositionAndRotation(new Vector3(placement.x, placement.y, 0), Quaternion.Euler(0, 0, angle));
            var body = instance.AddComponent<Rigidbody2D>();
            body.mass = piece.mass;
            body.linearDamping = 0.24f;
            body.angularDamping = piece.round ? 1.6f : 0.62f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            if (piece.supports != null && piece.supports.Length > 0)
            {
                foreach (Support support in piece.supports)
                {
                    var foot = instance.AddComponent<BoxCollider2D>();
                    foot.size = new Vector2(support.w, support.h);
                    foot.offset = new Vector2(support.x, support.y);
                }
            }
            else if (piece.outline != null && piece.outline.Length > 2)
            {
                var polygon = instance.AddComponent<PolygonCollider2D>();
                polygon.SetPath(0, piece.outline);
            }
            else if (piece.round)
            {
                var circle = instance.AddComponent<CircleCollider2D>();
                circle.radius = piece.width / 2;
            }
            else
            {
                var box = instance.AddComponent<BoxCollider2D>();
                box.size = new Vector2(piece.width, piece.height);
            }
            Collider2D[] shapes = instance.GetComponents<Collider2D>();
            foreach (Collider2D shape in shapes)
                shape.sharedMaterial = materials[kind];
            body.centerOfMass = new Vector2(piece.bias, 0);
            var impact = instance.AddComponent<TowerImpact>();
            impact.Game = this;
            impact.Clip = impactSounds[piece.sound];
            impact.Cushions = piece.cushions;
            RectTransform art = Art(stage, kind, piece.width * Unit, piece.height * Unit);
            Present(art, body.position, body.rotation);
            placed.Add(new Placed { index = kind, body = body, shapes = shapes, art = art });
            rules.Drop();
            ghost.gameObject.SetActive(false);
            guide.gameObject.SetActive(false);
            landingMark.gameObject.SetActive(false);
            saveRun.gameObject.SetActive(false);
            rotate.interactable = drop.interactable = reserve.interactable = false;
            confirmingStability = false;
            stabilityLabel.text = "EM MOVIMENTO";
            challenge.text = "";
            stability.SetAsLastSibling();
            stability.gameObject.SetActive(true);
            tip.color = Cream;
            tip.text = "A torre ainda está em movimento.";
        }

        private void NewSequence() => NewRound(Guid.NewGuid().GetHashCode());

        private void NewRound(int roundSeed)
        {
            menuOpen = false;
            ClearOverlay();
            foreach (Placed item in placed)
            {
                item.body.simulated = false;
                Destroy(item.body.gameObject);
                Destroy(item.art.gameObject);
            }
            placed.Clear();
            foreach (Spark spark in sparks)
            {
                spark.remaining = 0;
                spark.art.gameObject.SetActive(false);
            }
            recordTower.Clear();
            seed = roundSeed;
            rules = new TowerRules(seed);
            achievementUntil = 0;
            pointer = int.MinValue;
            shift = 0;
            cameraLock = null;
            saveRun.gameObject.SetActive(false);
            aim = 0;
            UpdateScore();
            UpdateLives(TowerRules.StartingLives);
            PreparePiece();
            RefreshBoard();
        }

        private void PreparePiece()
        {
            if (ghost != null)
                Destroy(ghost.gameObject);
            if (nextArt != null)
                Destroy(nextArt.gameObject);
            if (reserveArt != null)
                Destroy(reserveArt.gameObject);
            stability.gameObject.SetActive(false);
            quarterTurn = false;
            Piece current = pieces[rules.Current];
            UpdateFootprint();
            ghost = Art(stage, rules.Current, current.width * Unit, current.height * Unit);
            guide.gameObject.SetActive(true);
            nextArt = Miniature(rules.Next, StageTop + 70);
            nextName.text = pieces[rules.Next].name;
            reserveArt = rules.Reserved < 0 ? null : Miniature(rules.Reserved, StageTop + 185);
            reserveName.text = rules.Reserved < 0 ? "Vazia" : pieces[rules.Reserved].name;
            reserveButtonText.text = (rules.Reserved < 0 ? "Guardar" : "Trocar") + " · " + rules.ReservesLeft;
            reserve.interactable = rules.CanReserve;
            rotate.interactable = !current.round;
            drop.interactable = true;
            landingMark.SetAsLastSibling();
        }

        private RectTransform Miniature(int index, int y)
        {
            Piece piece = pieces[index];
            float scale = Mathf.Min(94 / piece.width, 51 / piece.height);
            RectTransform art = Art(cardsFrame, index, piece.width * scale, piece.height * scale);
            art.anchoredPosition = new Vector2(878, -y);
            return art;
        }

        private float Height()
        {
            float highest = 0;
            foreach (Placed item in placed)
            {
                foreach (Collider2D shape in item.shapes)
                    highest = Mathf.Max(highest, shape.bounds.max.y);
            }
            return highest;
        }

        private void CameraBase()
        {
            if (rules == null || rules.Ended)
                return;
            cameraLock = 0;
            shift = 0;
        }

        private void CameraTop() => cameraLock = null;

        private void PanCamera(float delta)
        {
            if (rules == null || rules.Ended)
                return;
            cameraLock = Mathf.Clamp((cameraLock ?? shift) + delta, 0, Height());
        }

        private bool TryGetReleaseY(float x, out float y)
        {
            Piece piece = pieces[rules.Current];
            float halfHeight = (quarterTurn ? piece.width : piece.height) / 2;
            if (!cameraLock.HasValue)
            {
                y = Height() + halfHeight + TowerRules.DropClearance;
                return true;
            }

            float halfWidth = (quarterTurn ? piece.height : piece.width) / 2;
            y = shift + TowerRules.DropClearance + halfHeight;
            float maxCenter = shift + (FloorY - 28) / Unit - halfHeight;
            const float padding = 0.025f;
            while (y <= maxCenter)
            {
                float raised = y;
                foreach (Placed item in placed)
                {
                    foreach (Collider2D shape in item.shapes)
                    {
                        Bounds bounds = shape.bounds;
                        if (x + halfWidth + padding > bounds.min.x && x - halfWidth - padding < bounds.max.x
                            && y + halfHeight + padding > bounds.min.y && y - halfHeight - padding < bounds.max.y)
                            raised = Mathf.Max(raised, bounds.max.y + halfHeight + padding + 0.01f);
                    }
                }
                if (raised == y)
                    return true;
                y = raised;
            }
            return false;
        }

        private void UpdateFootprint()
        {
            Piece piece = pieces[rules.Current];
            sampleWidth = (quarterTurn ? piece.height : piece.width) / SupportSamples;
            footprintSamples = 0;
            for (int index = 0; index < SupportSamples; index++)
            {
                float x = SampleX(index);
                footprint[index] = BottomAt(piece, x, quarterTurn);
                if (!float.IsPositiveInfinity(footprint[index]))
                    footprintSamples++;
            }

            challenge.text = rules.ActiveChallenge == TowerRules.Fridge ? "Desafio · Estabilize a geladeira deitada."
                : rules.ActiveChallenge == TowerRules.Plank ? "Desafio · Apoie a prancha entre duas peças."
                : quarterTurn && !string.IsNullOrEmpty(piece.sideHelp) ? piece.sideHelp : piece.help ?? "";
        }

        private float SampleX(int index) => (index - (SupportSamples - 1) / 2f) * sampleWidth;

        private static float BottomAt(Piece piece, float x, bool turned)
        {
            if (piece.round)
            {
                float radius = piece.width / 2;
                return -Mathf.Sqrt(Mathf.Max(0, radius * radius - x * x));
            }

            if (piece.supports != null && piece.supports.Length > 0)
            {
                float bottom = float.PositiveInfinity;
                foreach (Support box in piece.supports)
                {
                    float center = turned ? -box.y : box.x;
                    float width = turned ? box.h : box.w;
                    if (Mathf.Abs(x - center) <= width / 2)
                        bottom = Mathf.Min(bottom, turned ? box.x - box.w / 2 : box.y - box.h / 2);
                }
                return bottom;
            }

            if (piece.outline == null || piece.outline.Length < 3)
                return -(turned ? piece.width : piece.height) / 2;

            float edgeBottom = float.PositiveInfinity;
            for (int index = 0; index < piece.outline.Length; index++)
            {
                Vector2 a = piece.outline[index];
                Vector2 b = piece.outline[(index + 1) % piece.outline.Length];
                if (turned)
                {
                    a = new Vector2(-a.y, a.x);
                    b = new Vector2(-b.y, b.x);
                }
                if (x < Mathf.Min(a.x, b.x) || x > Mathf.Max(a.x, b.x) || Mathf.Abs(a.x - b.x) < 0.0001f)
                    continue;
                edgeBottom = Mathf.Min(edgeBottom, Mathf.Lerp(a.y, b.y, (x - a.x) / (b.x - a.x)));
            }
            return edgeBottom;
        }

        private bool TryPlacement(out Placement placement)
        {
            placement = new Placement { x = aim };
            if (!TryGetReleaseY(aim, out placement.y))
                return false;

            Piece piece = pieces[rules.Current];
            float massOffset = quarterTurn ? 0 : piece.bias;
            float centerBottom = footprint[SupportSamples / 2];
            if (!float.IsPositiveInfinity(centerBottom))
            {
                RaycastHit2D center = FindLanding(aim, placement.y + centerBottom - 0.005f);
                if (center.collider != null && center.normal.y >= 0.94f && center.collider.bounds.size.x >= 0.25f)
                {
                    float target = center.collider.bounds.center.x - massOffset;
                    if (Mathf.Abs(target - aim) <= AlignmentRange && Mathf.Abs(target) <= AimLimit
                        && TryGetReleaseY(target, out float assistedY))
                    {
                        placement.x = target;
                        placement.y = assistedY;
                        placement.aligned = true;
                    }
                }
            }

            // Compare queda vertical até o primeiro toque. Faces em níveis diferentes
            // só contam juntas quando conseguem encostar quase ao mesmo tempo.
            float first = float.PositiveInfinity;
            for (int index = 0; index < SupportSamples; index++)
            {
                travel[index] = float.PositiveInfinity;
                supported[index] = false;
                if (float.IsPositiveInfinity(footprint[index]))
                    continue;
                float y = placement.y + footprint[index] - 0.005f;
                RaycastHit2D hit = FindLanding(placement.x + SampleX(index), y);
                if (hit.collider == null)
                    continue;
                supportHits[index] = hit;
                travel[index] = hit.distance;
                if (hit.distance < first)
                {
                    first = hit.distance;
                    placement.contact = hit;
                }
            }
            if (placement.contact.collider == null)
                return true;

            int count = 0;
            float left = float.PositiveInfinity;
            float right = float.NegativeInfinity;
            for (int index = 0; index < SupportSamples; index++)
            {
                if (travel[index] > first + SharedContactDepth || supportHits[index].normal.y < 0.9f)
                    continue;
                supported[index] = true;
                count++;
                left = Mathf.Min(left, SampleX(index) - sampleWidth / 2);
                right = Mathf.Max(right, SampleX(index) + sampleWidth / 2);
            }

            placement.coverage = count / (float)Mathf.Max(1, footprintSamples);
            placement.balanced = massOffset >= left - 0.005f && massOffset <= right + 0.005f;
            return true;
        }

        private static RaycastHit2D FindLanding(float x, float y)
        {
            return Physics2D.Raycast(new Vector2(x, y), Vector2.down, Mathf.Max(0.4f, y + 0.76f));
        }

        private void FinishEarly()
        {
            if (rules == null || !rules.FinishRun())
                return;
            Finish();
        }

        private void RefreshBoard()
        {
            float height = Height();
            float desiredShift = Mathf.Max(0, height - (FloorY - 66) / Unit);
            if (cameraLock.HasValue)
            {
                cameraLock = Mathf.Min(cameraLock.Value, height);
                desiredShift = cameraLock.Value;
            }
            else if (!rules.Settling && !rules.Ended)
            {
                Piece current = pieces[rules.Current];
                float verticalSize = quarterTurn ? current.width : current.height;
                desiredShift = Mathf.Max(desiredShift, height + TowerRules.DropClearance + verticalSize - (FloorY - 68) / Unit);
            }
            shift = Mathf.Lerp(shift, desiredShift, Mathf.Clamp01(Time.unscaledDeltaTime / 0.058f));
            UpdateScenery();
            followButton.color = cameraLock.HasValue ? Surface : new Color32(92, 73, 61, 255);
            Present(platformArt, new Vector2(0, -pieces[Platform].height / 2), 0);
            foreach (Placed item in placed)
                Present(item.art, item.body.position, item.body.rotation);
            float marker = FloorY - (rules.Best / 100f - shift) * Unit;
            bestLine.anchoredPosition = new Vector2(CenterX - 343, -marker);
            bestLine.gameObject.SetActive(rules.Best > 0 && marker >= 0 && marker < stage.rect.height - 5);
            int startMeter = Mathf.Max(0, Mathf.FloorToInt(shift));
            for (int index = 0; index < marks.Length; index++)
            {
                int meter = startMeter + index;
                if (startMeter != firstMarkShown)
                    markLabels[index].text = meter + " m";
                float y = FloorY - (meter - shift) * Unit;
                bool visible = y >= 70 && y < stage.rect.height - 20;
                marks[index].gameObject.SetActive(visible);
                if (visible)
                    marks[index].anchoredPosition = new Vector2(16, -y);
            }
            firstMarkShown = startMeter;
            if (rules.Settling)
            {
                float y = Mathf.Max(10, FloorY - (height - shift) * Unit - 39);
                stability.anchoredPosition = new Vector2(CenterX - 70, -y);
                stableFill.localScale = new Vector3(rules.StableFraction, 1, 1);
                bool steady = rules.StableFraction > 0;
                if (steady != confirmingStability)
                {
                    confirmingStability = steady;
                    stabilityLabel.text = steady ? "ESTABILIZANDO" : "EM MOVIMENTO";
                    tip.text = steady ? "Confirmando estabilidade…" : "A torre ainda está em movimento.";
                }
            }
            if (rules.Settling || rules.Ended)
                return;
            bool room = TryPlacement(out Placement placement);
            ghost.gameObject.SetActive(room);
            guide.gameObject.SetActive(room);
            bool hasLanding = room && placement.contact.collider != null;
            landingMark.gameObject.SetActive(hasLanding);
            drop.interactable = room;
            saveRun.gameObject.SetActive(rules.CanFinish);
            Piece currentPiece = pieces[rules.Current];
            int percent = Mathf.RoundToInt(100 * placement.coverage);
            bool secure = placement.balanced && placement.coverage >= 0.55f;
            string supportText = !hasLanding ? "Sem apoio" : !placement.balanced ? "Risco de tombar"
                : secure ? "Bom apoio" : "Apoio parcial";
            tip.text = room ? currentPiece.name + " · " + (hasLanding ? percent + "% · " : "") + supportText
                : "Espaço ocupado. Ajuste a peça ou a câmera.";
            tip.color = !room || !hasLanding || !placement.balanced ? Warning : secure ? Mint : Yellow;
            if (!room)
                return;
            Present(ghost, new Vector2(placement.x, placement.y), quarterTurn ? 90 : 0);
            float contactY = hasLanding ? placement.contact.point.y : shift - 1;
            float end = Mathf.Clamp(FloorY - (contactY - shift) * Unit, 0, stage.rect.height - 3);
            float start = Mathf.Clamp(-ghost.anchoredPosition.y, 0, end);
            float x = CenterX + placement.x * Unit;
            guide.anchoredPosition = new Vector2(x - 1, -start);
            guide.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, end - start);
            Color indicator = !hasLanding || !placement.balanced ? Warning : secure ? Mint : Yellow;
            guide.GetComponent<Image>().color = indicator;
            if (hasLanding)
            {
                float band = sampleWidth * Unit;
                float span = band * SupportSamples;
                landingMark.anchoredPosition = new Vector2(x - span / 2, -end + 9);
                landingMark.sizeDelta = new Vector2(span, 7);
                for (int index = 0; index < SupportSamples; index++)
                {
                    RectTransform segment = supportBands[index];
                    segment.anchoredPosition = new Vector2(index * band, -1);
                    segment.sizeDelta = new Vector2(band + 0.1f, 5);
                    segment.GetComponent<Image>().color = supported[index] ? indicator : new Color32(204, 212, 223, 85);
                }
            }
        }

        private void UpdateScenery()
        {
            float sky = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.8f, 7f, shift));
            float space = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(8.5f, 14.5f, shift));
            if (backdropImage != null)
                backdropImage.rectTransform.anchoredPosition = new Vector2(0,
                    -Mathf.Min(layoutHeight * 0.25f, shift * Unit * 0.43f));
            if (skyImage != null)
                skyImage.color = new Color(1, 1, 1, sky);
            if (spaceImage != null)
                spaceImage.color = new Color(1, 1, 1, space);
            string currentRegion = space >= 0.5f ? "ESPAÇO" : sky >= 0.5f ? "CÉU" : "LAJE";
            if (region.text != currentRegion)
            {
                region.text = currentRegion;
                region.color = currentRegion == "ESPAÇO" ? Lilac : currentRegion == "CÉU" ? SkyBlue : Yellow;
            }
        }

        private void Present(RectTransform rect, Vector2 position, float angle)
        {
            rect.anchoredPosition = new Vector2(CenterX + position.x * Unit, -FloorY + (position.y - shift) * Unit);
            rect.localRotation = Quaternion.Euler(0, 0, angle);
        }

        private void Fit()
        {
            width = Screen.width;
            height = Screen.height;
            Rect safe = Screen.safeArea;
            float scale = Mathf.Max(0.001f, Mathf.Min(MaxDesktopScale, safe.width / 960, safe.height / 670));
            frame.anchoredPosition = safe.center - new Vector2(width / 2f, height / 2f);
            frame.localScale = new Vector3(scale, scale, 1);
            layoutWidth = safe.width / scale;
            layoutHeight = safe.height / scale;
            float deckScale = Mathf.Clamp(0.68f / scale, 1f, 1.65f);
            deckSize = DeckHeight * deckScale;
            frame.sizeDelta = new Vector2(layoutWidth, layoutHeight);
            Vector2 stageSize = new Vector2(layoutWidth, layoutHeight - StageTop - deckSize);
            backdrop.sizeDelta = stageSize;
            FitScenery(backdropImage, stageSize, 0);
            FitScenery(skyImage, stageSize, 0.45f);
            FitScenery(spaceImage, stageSize, 0.5f);
            stage.sizeDelta = stageSize;
            hudBand.sizeDelta = new Vector2(layoutWidth, StageTop);
            float extraWidth = Mathf.Max(0, layoutWidth - 960);
            hudStats.anchoredPosition = new Vector2(extraWidth, 0);
            stageTrim.sizeDelta = deckTrim.sizeDelta = new Vector2(layoutWidth, 1);
            achievementGroup.GetComponent<RectTransform>().anchoredPosition = new Vector2(CenterX - 151, -(StageTop + 76));
            cardsFrame.anchoredPosition = new Vector2(layoutWidth - 960, 0);
            deckBand.sizeDelta = new Vector2(layoutWidth, deckSize);
            deckBand.anchoredPosition = new Vector2(0, -(layoutHeight - deckSize));
            deckActions.anchoredPosition = new Vector2(extraWidth, 0);
            deckFrame.localScale = new Vector3(1, deckScale, 1);
            if (overlay != null)
            {
                ((RectTransform)overlay.parent).sizeDelta = frame.sizeDelta;
                PositionOverlay();
            }
        }

        private static void FitScenery(RawImage image, Vector2 size, float center)
        {
            if (image == null)
                return;
            image.rectTransform.sizeDelta = size;
            Texture art = image.texture;
            float ratio = size.x / Mathf.Max(1, size.y);
            float textureRatio = (float)art.width / art.height;
            float cropWidth = Mathf.Min(1, ratio / textureRatio);
            float cropHeight = Mathf.Lerp(Mathf.Min(1, textureRatio / ratio), 1, 0.25f);
            image.uvRect = new Rect((1 - cropWidth) / 2, (1 - cropHeight) * center, cropWidth, cropHeight);
        }

        private void ShowStart()
        {
            menuOpen = true;
            MakeOverlay(640, 960, true);
            Display(overlay, "TORRE DE", 57, 80, 567, 96, 94, Cream);
            Display(overlay, "GAMBIARRA", 57, 167, 618, 98, 97, Yellow);
            Label(overlay, "Da laje ao espaço. Chegue aos 12 m\ne escolha salvar ou continuar subindo.", 61, 278, 490, 68, 24, Quiet);
            Label(overlay, "APELIDO NO RANKING", 62, 368, 350, 23, 15, Quiet, true);
            var border = Panel(overlay, "Caixa do apelido", 61, 396, 355, 53, Edge);
            var inputBox = Panel(border, "Apelido", 1, 1, 353, 51, Dark);
            inputBox.GetComponent<Image>().raycastTarget = true;
            var input = inputBox.gameObject.AddComponent<InputField>();
            input.targetGraphic = inputBox.GetComponent<Image>();
            input.textComponent = Label(inputBox, "", 12, 2, 329, 46, 22, Cream);
            input.textComponent.supportRichText = false;
            input.characterLimit = 16;
            input.text = nickname;
            var error = Label(overlay, "", 62, 451, 406, 25, 15, Yellow, true);
            MakeButton(overlay, "Jogar", 61, 482, 173, 52, () =>
            {
                string chosen = input.text.Trim();
                if (!RankingApi.ValidNickname(chosen))
                {
                    error.text = "Use 2 a 16 caracteres e comece com letra ou número.";
                    return;
                }
                nickname = chosen;
                PlayerPrefs.SetString("gambiarra.nickname", chosen);
                PlayerPrefs.Save();
                NewSequence();
            }, Yellow);
            MakeButton(overlay, "Ranking global", 246, 482, 170, 52, () => ShowRanking(false), Deck);
            MakeButton(overlay, "Como jogar", 61, 549, 173, 45, ShowHelp, Deck);
            var sound = MakeButton((RectTransform)overlay.parent, !impactSource.mute ? "Silenciar" : "Ativar som",
                0, 22, 134, 43, ToggleSound, Deck);
            menuSoundText = sound.GetComponentInChildren<Text>();
            menuSoundButton = (RectTransform)sound.transform;
            PositionOverlay();
            rotate.interactable = drop.interactable = reserve.interactable = false;
        }

        private void ShowHelp()
        {
            MakeOverlay(640, 960, true);
            Display(overlay, "COMO JOGAR", 57, 163, 524, 80, 67, Yellow);
            Label(overlay, "Arraste e veja quanto da peça deve encostar. Procure bom apoio dos dois lados antes de soltar.",
                61, 246, 410, 98, 22, Cream);
            Label(overlay, "Gire ou guarde a peça se precisar. Aos 12 m, salve a torre ou continue subindo.",
                61, 343, 410, 88, 22, Quiet);
            MakeButton(overlay, "Voltar ao menu", 61, 466, 217, 50, ShowStart, Yellow);
        }

        private Texture2D MenuShade()
        {
            if (menuShade != null)
                return menuShade;
            menuShade = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[64];
            for (int index = 0; index < pixels.Length; index++)
            {
                float fade = Mathf.InverseLerp(14f, 53f, index);
                pixels[index] = new Color(Dark.r, Dark.g, Dark.b, Mathf.Lerp(0.99f, 0.02f, fade));
            }
            menuShade.SetPixels(pixels);
            menuShade.Apply(false, true);
            return menuShade;
        }

        private void Finish()
        {
            pending.runs.Add(new RankingApi.Submission
            {
                p_run = Guid.NewGuid().ToString(),
                p_name = nickname,
                p_height = rules.ScoringHeight,
                p_pieces = rules.ScoringPieces
            });
            SaveQueue();
            UpdateScore();
            stability.gameObject.SetActive(false);
            landingMark.gameObject.SetActive(false);
            saveRun.gameObject.SetActive(false);
            challenge.text = "";
            tip.color = Cream;
            tip.text = "Pontuação confirmada.";
            ShowRanking(true);
        }

        private void ShowRanking(bool ended)
        {
            menuOpen = !ended;
            MakeOverlay(432, ended ? 808 : 500, !ended);
            string title = !ended ? "Ranking global" : rules.Won ? "Torre salva!" : "Fim de partida";
            Display(overlay, title.ToUpper(Portuguese), 22, 10, 456, 43, 39, Yellow);
            if (ended)
            {
                Label(overlay, Points(rules.BestScore) + " pts  ·  " + Metres(rules.ScoringHeight)
                    + "  ·  " + rules.ScoringPieces + (rules.ScoringPieces == 1 ? " peça" : " peças"),
                    22, 53, 419, 29, 20, Cream, true);
                DrawRecord();
                Label(overlay, "RANKING GLOBAL", 470, 18, 309, 27, 18, Yellow, true);
                MakeButton(overlay, "Repetir sequência", 22, 363, 160, 48, () => NewRound(seed), Yellow);
                MakeButton(overlay, "Nova sequência", 191, 363, 145, 48, NewSequence, Edge);
                MakeButton(overlay, "Menu", 346, 363, 95, 48, ShowStart, Edge);
            }
            else
                MakeButton(overlay, "Voltar", 22, 363, 266, 48, ShowStart, Yellow);
            int x = ended ? 470 : 22;
            int width = ended ? 310 : 456;
            onlineStatus = Label(overlay, "", x, ended ? 49 : 86, width, 53, 16, Quiet);
            results = Label(overlay, "", x, ended ? 108 : 134, width, 224, 18, Cream, true, TextAnchor.UpperLeft);
            MakeButton(overlay, "Atualizar", ended ? x : 302, 363, 176, 48, Sync, Edge);
            Sync();
        }

        private void DrawRecord()
        {
            RectTransform display = Panel(overlay, "Torre do recorde", 22, 92, 419, 254, new Color32(169, 190, 216, 255));
            AddArtwork(display, "Laje do recorde", 419, 254, Resources.Load<Texture2D>("Laje"));
            float scale = Mathf.Min(65, 194 / Mathf.Max(1, rules.ScoringHeight / 100f));
            float span = pieces[Platform].width / 2;
            foreach (Pose pose in recordTower)
                span = Mathf.Max(span, Mathf.Abs(pose.position.x)
                    + Mathf.Max(pieces[pose.index].width, pieces[pose.index].height) / 2);
            scale = Mathf.Min(scale, 197 / span);
            const int floor = 224;
            if (rules.ScoringHeight > 0)
                Panel(display, "Marca do recorde", 12, Mathf.RoundToInt(floor - rules.ScoringHeight / 100f * scale), 395, 1, Red);
            DrawRecordPiece(display, Platform, new Vector2(0, -pieces[Platform].height / 2), 0, scale, floor);
            foreach (Pose pose in recordTower)
                DrawRecordPiece(display, pose.index, pose.position, pose.angle, scale, floor);
        }

        private void DrawRecordPiece(RectTransform parent, int index, Vector2 position, float angle, float scale, int floor)
        {
            Piece piece = pieces[index];
            RectTransform art = Art(parent, index, piece.width * scale, piece.height * scale);
            art.anchoredPosition = new Vector2(209.5f + position.x * scale, -floor + position.y * scale);
            art.localRotation = Quaternion.Euler(0, 0, angle);
        }

        private void Sync()
        {
            if (!api.Ready)
            {
                networkError = "Ranking ainda sem configuração.";
                UpdateRanking();
                return;
            }
            if (!syncing)
                StartCoroutine(SyncRanking());
            else
                UpdateRanking();
        }

        private IEnumerator SyncRanking()
        {
            syncing = true;
            networkError = null;
            UpdateRanking();
            if (pending.runs.Count == 0)
                yield return api.Send(null, Receive);
            while (networkError == null && pending.runs.Count > 0)
            {
                yield return api.Send(pending.runs[0], Receive);
                if (networkError == null)
                {
                    pending.runs.RemoveAt(0);
                    SaveQueue();
                }
            }
            if (networkError != null && pending.runs.Count > 0)
            {
                // Preserve a fila e tente mostrar o ranking, mesmo se o envio estiver bloqueado.
                yield return api.Send(null, (entries, error) =>
                {
                    if (error == null)
                        ranking = entries;
                });
            }
            syncing = false;
            UpdateRanking();
        }

        private void Receive(RankingApi.Entry[] entries, string error)
        {
            networkError = error;
            if (error == null)
                ranking = entries;
        }

        private void UpdateRanking()
        {
            if (onlineStatus == null)
                return;
            string status = syncing ? "Sincronizando…" : networkError
                ?? (ranking == null || ranking.Length == 0 ? "Nenhuma partida registrada."
                    : ranking[0].legacy ? "Ranking anterior · por altura" : "1 pt por cm + 25 pts por peça");
            if (!syncing && networkError != null && pending.runs.Count > 0)
                status += " Resultado salvo neste navegador.";
            onlineStatus.text = status;
            if (ranking == null)
                return;
            var lines = new List<string>();
            for (int index = 0; index < ranking.Length && index < 10; index++)
            {
                RankingApi.Entry entry = ranking[index];
                string value = entry.legacy ? Metres(entry.height) : Points(entry.score) + " pts";
                lines.Add((index + 1) + ".  " + entry.nickname + "  ·  " + value);
            }
            results.text = string.Join("\n", lines);
        }

        private void SaveQueue()
        {
            PlayerPrefs.SetString("gambiarra.pending", JsonUtility.ToJson(pending));
            PlayerPrefs.Save();
        }

        private void MakeOverlay(int height, int width = 500, bool withMenuArt = false)
        {
            ClearOverlay();
            var shade = Panel(frame, "Fundo do menu", 0, 0, Mathf.RoundToInt(layoutWidth), Mathf.RoundToInt(layoutHeight),
                withMenuArt ? Dark : new Color(0.1f, 0.08f, 0.08f, 0.82f));
            shade.GetComponent<Image>().raycastTarget = true;
            if (withMenuArt)
            {
                overlayCover = AddArtwork(shade, "Capa", width, height, Resources.Load<Texture2D>("Capa"));
                overlayShade = AddArtwork(shade, "Sombra do menu", width, height, MenuShade());
            }
            overlay = Panel(shade, "Menu", 0, 0, width, height, height >= 640 ? Color.clear : Deck);
            PositionOverlay();
            if (height < 640)
                Panel(overlay, "Acabamento", 0, 0, width, 3, Red);
        }

        private void PositionOverlay()
        {
            if (overlayCover != null)
            {
                float aspect = (float)overlayCover.texture.width / overlayCover.texture.height;
                float artWidth = Mathf.Min(layoutWidth, layoutHeight * aspect);
                float crop = Mathf.Clamp01(artWidth / (layoutHeight * aspect));
                overlayCover.rectTransform.sizeDelta = new Vector2(artWidth, layoutHeight);
                overlayCover.rectTransform.anchoredPosition = new Vector2(layoutWidth - artWidth, 0);
                overlayCover.uvRect = new Rect((1 - crop) * 0.69f, 0, crop, 1);
            }
            if (overlayShade != null)
                overlayShade.rectTransform.sizeDelta = frame.sizeDelta;
            if (menuSoundButton != null)
                menuSoundButton.anchoredPosition = new Vector2(layoutWidth - 157, -22);

            float scale = Mathf.Min(1, layoutWidth / overlay.sizeDelta.x, layoutHeight / overlay.sizeDelta.y);
            overlay.localScale = new Vector3(scale, scale, 1);
            float leftSpace = layoutWidth - overlay.sizeDelta.x * scale;
            float topSpace = layoutHeight - overlay.sizeDelta.y * scale;
            bool coverLayout = overlayCover != null && overlay.sizeDelta.y >= 640;
            float x = coverLayout ? Mathf.Min(leftSpace / 2, 70) : leftSpace / 2;
            float y = coverLayout && layoutHeight > layoutWidth * 1.2f ? topSpace * 0.79f : topSpace / 2;
            overlay.anchoredPosition = new Vector2(x, -y);
        }

        private void ClearOverlay()
        {
            if (overlay != null)
            {
                overlay.parent.gameObject.SetActive(false);
                Destroy(overlay.parent.gameObject);
            }
            onlineStatus = results = null;
            menuSoundText = null;
            menuSoundButton = null;
            overlayCover = overlayShade = null;
        }

        private static RawImage AddArtwork(RectTransform parent, string name, int width, int height, Texture2D texture)
        {
            if (texture == null)
                return null;
            var image = Rect(name, parent, 0, 0, width, height).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        private RectTransform Art(RectTransform parent, int index, float width, float height)
        {
            RectTransform rect = Rect(pieces[index].name, parent, 0, 0, width, height);
            rect.pivot = new Vector2(0.5f, 0.5f);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            Crop crop = atlas?.crops != null && atlas.crops.Length > index ? atlas.crops[index] : null;
            string textureName = string.IsNullOrEmpty(crop?.texture) ? "Objetos" : crop.texture;
            if (crop != null && textures.TryGetValue(textureName, out Texture2D artwork) && artwork != null)
            {
                int sourceWidth = crop.width > 0 ? crop.width : atlas.width;
                int sourceHeight = crop.height > 0 ? crop.height : atlas.height;
                image.texture = artwork;
                image.uvRect = new Rect((float)crop.x / sourceWidth, 1f - (float)(crop.y + crop.h) / sourceHeight,
                    (float)crop.w / sourceWidth, (float)crop.h / sourceHeight);
            }
            else if (ColorUtility.TryParseHtmlString(pieces[index].color, out Color color))
                image.color = color;
            return rect;
        }

        private Button MakeButton(RectTransform parent, string text, int x, int y, int width, int height, Action action, Color color)
        {
            RectTransform rect = Panel(parent, text, x, y, width, height, color);
            Image image = rect.GetComponent<Image>();
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(() => action());
            Color label = color == Yellow ? Ink : Cream;
            Label(rect, text, 4, 0, width - 8, height, 19, label, true, TextAnchor.MiddleCenter);
            return button;
        }

        private Text Display(RectTransform parent, string value, int x, int y, int width, int height, int size, Color color)
        {
            Text label = Label(parent, value, x, y, width, height, size, color);
            label.font = displayFont;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        private Text Label(RectTransform parent, string value, int x, int y, int width, int height, int size, Color color,
            bool bold = false, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            var label = Rect("Texto", parent, x, y, width, height).gameObject.AddComponent<Text>();
            label.font = bold ? boldFont : font;
            label.fontSize = size;
            label.fontStyle = FontStyle.Normal;
            label.alignment = anchor;
            label.color = color;
            label.supportRichText = false;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        private static RectTransform Panel(RectTransform parent, string name, int x, int y, int width, int height, Color color)
        {
            RectTransform rect = Rect(name, parent, x, y, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static RectTransform Rect(string name, RectTransform parent, int x, int y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static string Metres(int score) => (score / 100f).ToString("0.00", Portuguese) + " m";
    }
}
