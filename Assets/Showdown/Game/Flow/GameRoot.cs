using System.Collections;
using Showdown.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Showdown.Game
{
    /// <summary>
    /// Sahnedeki tek oyun nesnesi. Masayı, kamerayı ve arayüzü kurar; giriş ekranı, oyun ve
    /// bitiş arasında geçiş yapar. Yeni oyun ve ana menü, sahneyi baştan yükleyerek temiz başlar.
    /// </summary>
    public sealed class GameRoot : MonoBehaviour
    {
        [SerializeField] Camera mainCamera;

        /// <summary>Sahne yeniden yüklenince hemen başlatılacak oyun; null ise giriş ekranı açılır.</summary>
        static GameConfig _next;

        public Director Director { get; private set; }

        TableView _table;
        CameraRig _rig;
        AudioHub _audio;
        Hud _hud;
        Prompt _prompt;
        Screens _screens;
        bool _playing, _paused, _ended;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _next = null;

        void Awake()
        {
            QualitySettings.vSyncCount = 1;
            Time.timeScale = 1;
            Controls.Typing = false;

            if (mainCamera == null) mainCamera = Camera.main;
            _table = TableView.Create(transform);
            _rig = mainCamera.gameObject.AddComponent<CameraRig>();
            _rig.SetObstacles(_table.Obstacles);
            _rig.Sensitivity = Settings.Camera;
            _audio = AudioHub.Create(transform);
            BuildLights();
            BuildInterface();

            Director = gameObject.AddComponent<Director>();
            Director.Table = _table;
            Director.Rig = _rig;
            Director.Fx = Effects.Create(transform);
            Director.Audio = _audio;
            Director.Hud = _hud;
            Director.Prompt = _prompt;
            Director.Screens = _screens;
        }

        void BuildInterface()
        {
            var host = new GameObject("Arayüz");
            host.transform.SetParent(transform, false);
            var document = host.AddComponent<UIDocument>();
            var panel = Art.Load<PanelSettings>("UI/Panel");
            if (panel.themeStyleSheet == null) panel.themeStyleSheet = Art.Load<ThemeStyleSheet>("UI/theme");
            document.panelSettings = panel;
            VisualElement root = document.rootVisualElement;
            root.StretchToParentSize();
            root.styleSheets.Add(Art.Load<StyleSheet>("UI/showdown"));

            _hud = new Hud(root);
            _prompt = new Prompt(_hud.Root);
            _screens = new Screens(root);
            Ui.Show(_hud.Root, false);

            _hud.MenuClicked += () => SetPaused(true);
            _prompt.Clicked += () => _audio.Play("buttonClick", 0.7f);
            _screens.Clicked += () => _audio.Play("buttonClick", 0.7f);
            _screens.Resumed += () => SetPaused(false);
            _screens.SettingsChanged += () =>
            {
                _audio.ApplyVolumes();
                _rig.Sensitivity = Settings.Camera;
            };
            _screens.StartRequested += Load;
            _screens.MenuRequested += () => Load(null);
            _screens.EndRequested += () =>
            {
                SetPaused(false);
                Director.RequestEnd();
            };
        }

        /// <summary>Odanın yansıması ve lambanın sıcak ışığı.</summary>
        void BuildLights()
        {
            var probe = new GameObject("Oda yansıması").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(transform, false);
            probe.transform.localPosition = new Vector3(0, 6, 0);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = 0;
            probe.resolution = 256;
            probe.hdr = true;
            probe.size = new Vector3(400, 200, 400);
            probe.intensity = 1f;
            probe.RenderProbe();

            var lamp = new GameObject("Lamba ışığı").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.localPosition = new Vector3(0, 26, 0);
            lamp.transform.localRotation = Quaternion.Euler(90, 0, 0);
            lamp.type = LightType.Spot;
            lamp.color = new Color(1f, 0.82f, 0.58f);
            lamp.intensity = 760;
            lamp.range = 60;
            lamp.spotAngle = 118;
            lamp.innerSpotAngle = 40;
            lamp.shadows = LightShadows.None;
        }

        IEnumerator Start()
        {
            GameConfig config = _next;
            _next = null;
            if (config == null)
            {
                ShowTitleScene();
                _screens.ShowTitle();
                yield break;
            }

            Ui.Show(_hud.Root, true);
            _playing = true;
            yield return Director.Run(config);
            _ended = true;
            _playing = false;
            Time.timeScale = 1;
            _screens.ShowEnd(Director.Result, Director.Seats, Director.Engine.State, () =>
            {
                config.Seed = System.Environment.TickCount;
                Load(config);
            });
        }

        /// <summary>Giriş ekranının arkasında başlangıç karesinde bekleyen altı karakter.</summary>
        void ShowTitleScene()
        {
            for (int i = 0; i < Texts.Characters.Length; i++)
            {
                PawnView pawn = PawnView.Create(Texts.Characters[i], Seat.Colors[i], _table.transform);
                float x = (i - 2.5f) * 1.75f;
                pawn.Place(new Vector3(x, BoardLayout.FeltY, -4.6f + Mathf.Abs(i - 2.5f) * 0.35f), 180 - x * 2.5f);
                if (i == 1 || i == 4) pawn.Body.Cheering = true;
            }
            _rig.Orbit(new Vector3(-3.6f, 1.9f, -4.4f), 10.5f, 11, -6);
            _rig.Snap();
        }

        static void Load(GameConfig config)
        {
            _next = config;
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
        }

        void SetPaused(bool paused)
        {
            if (!_playing || _ended) return;
            _paused = paused;
            _prompt.Paused = paused;
            _screens.ShowPause(paused);
        }

        void Update()
        {
            if (Controls.Pause && _playing) SetPaused(!_paused);
            bool fast = _playing && !_paused && Controls.FastForward;
            Time.timeScale = _paused ? 0 : !_playing ? 1 : (Director.BotActing ? Settings.BotTimeScale : 1) * (fast ? 3 : 1);
            _hud.SetFast(fast);

            if (!_playing || _paused) return;
            if (Controls.ToggleLog) { _hud.ToggleLog(); _audio.Play("logToggle"); }
            if (Controls.Clicked(out Vector2 at) && !_hud.IsOverUi(at)) InspectCell(at);
        }

        void LateUpdate()
        {
            _rig.Tick(!_paused && !Controls.Typing);
            _hud.Tick(mainCamera);
        }

        void InspectCell(Vector2 screen)
        {
            Ray ray = mainCamera.ScreenPointToRay(screen);
            float t = (BoardLayout.Surface - ray.origin.y) / ray.direction.y;
            int id = t > 0 ? BoardLayout.CellAt(ray.GetPoint(t)) : -1;
            if (id < 0)
            {
                _hud.ShowCell(null, null, 0, 0);
                return;
            }
            _audio.Play("cellInspect");
            int owner = Director.OwnerOf(id);
            _hud.ShowCell(Board.Cells[id], owner >= 0 ? Director.Seats[owner] : null, Director.LevelOf(id), Director.RentOf(id));
        }
    }
}
