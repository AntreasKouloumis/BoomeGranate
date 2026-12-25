using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Boomegranate
{
    /// <summary>Creates the canvas, owns the match and switches between screens.</summary>
    public sealed class Game : MonoBehaviour
    {
        public Settings Settings { get; private set; }
        public Sounds Sounds { get; private set; }
        public Match Match { get; private set; }
        /// <summary>A game from before the app was closed. The setup screen offers to carry on with it.</summary>
        public Match Unfinished { get; private set; }

        /// <summary>Where the draw pile stood on the table, so the card and the pomegranate can fly from there.</summary>
        public Vector2 Pile { get; set; }

        /// <summary>The size that covers the whole screen from the middle of the safe area, with a rim for the shaking.</summary>
        public Vector2 Cover
        {
            get
            {
                Vector2 all = canvas.rect.size, middle = (safe.anchorMin + safe.anchorMax) * .5f;
                return new Vector2(all.x * (1 + 2 * Mathf.Abs(middle.x - .5f)) + 80, all.y * (1 + 2 * Mathf.Abs(middle.y - .5f)) + 80);
            }
        }

        RectTransform canvas, shaker, safe;
        View view;
        Type viewType;
        Rect lastSafe;
        Vector2 lastSize;
        float builtHeight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            new GameObject("Boomegranate").AddComponent<Game>();
        }

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Settings = new Settings();
            Sounds = gameObject.AddComponent<Sounds>();

            if (Camera.allCamerasCount == 0)
            {
                var cam = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
                cam.transform.SetParent(transform);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Ui.Blue;
                cam.cullingMask = 0;
                cam.gameObject.AddComponent<AudioListener>();
            }
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule)).transform.SetParent(transform);

            var c = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            c.transform.SetParent(transform);
            c.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var s = c.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1080, 1920);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvas = c.GetComponent<RectTransform>();

            shaker = Ui.Fill(canvas, "Shaker");
            var door = Ui.Fill(shaker, "Door");
            door.offsetMin = new Vector2(-40, -40); door.offsetMax = new Vector2(40, 40);
            Ui.Paint(door, "door", Ui.White);
            safe = Ui.Fill(shaker, "SafeArea");
        }

        IEnumerator Start()
        {
            // The canvas takes its final size during the first frame.
            yield return null;
            FitSafeArea();
            Unfinished = Match.Load(Settings.SavedMatch, Cards(), new System.Random(), Settings.Played);
            Show<SetupView>();
            yield return Models.Prepare();
        }

        public void Show<T>() where T : View { viewType = typeof(T); Reopen(); }

        /// <summary>Rebuilds the current screen from scratch.</summary>
        public void Reopen()
        {
            if (view) { view.Close(); view.gameObject.SetActive(false); Destroy(view.gameObject); }
            float height = builtHeight = safe.rect.height;
            var box = Ui.Box(safe, viewType.Name, 0, 0, View.W, height);
            box.anchorMin = box.anchorMax = new Vector2(.5f, 1);
            box.anchoredPosition = new Vector2(0, -height / 2);
            view = (View)box.gameObject.AddComponent(viewType);
            view.Open(this, box, height);
        }

        void FitSafeArea()
        {
            lastSafe = Screen.safeArea;
            lastSize = new Vector2(Screen.width, Screen.height);
            safe.anchorMin = new Vector2(lastSafe.xMin / lastSize.x, lastSafe.yMin / lastSize.y);
            safe.anchorMax = new Vector2(lastSafe.xMax / lastSize.x, lastSafe.yMax / lastSize.y);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }

        void Update()
        {
            if (!view) return;
            if (lastSafe != Screen.safeArea || lastSize.x != Screen.width || lastSize.y != Screen.height) FitSafeArea();
            // A running round and the explosion are never rebuilt halfway.
            bool live = Match != null && (Match.Phase == Phase.Burning || Match.Phase == Phase.Blame);
            if (!live && Mathf.Abs(safe.rect.height - builtHeight) > 1) Reopen();
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) view.Back();
#endif
        }

        static List<Card> Cards() { return Card.Parse(Resources.Load<TextAsset>("Boomegranate/Cards").text); }

        public void CarryOn()
        {
            Match = Unfinished;
            Unfinished = null;
            Show<TableView>();
        }

        public void ForgetUnfinished()
        {
            Unfinished = null;
            Settings.SavedMatch = "";
            Reopen();
        }

        public void NewMatch()
        {
            Settings.Save();
            var fuse = Settings.Fuses[Settings.FuseOption];
            var names = Enumerable.Range(0, Settings.Names.Count).Select(Settings.NameOf);
            Match = new Match(names, Settings.Rounds, fuse.x, fuse.y, Cards(), new System.Random(), Settings.Played);
            Show<TableView>();
        }

        public void EndMatch()
        {
            Match = null;
            Settings.SavedMatch = "";
            Show<SetupView>();
        }

        public void LightFuse()
        {
            Match.Light();
            Settings.Played = Match.Played;
            Show<LiveView>();
        }

        public void Retake()
        {
            Sounds.Card();
            Match.Retake();
            Settings.Played = Match.Played;
        }

        public void GiveCard(Player holder)
        {
            Sounds.Card();
            Match.GiveCard(holder);
            Settings.SavedMatch = Match.Phase == Phase.Finished ? "" : Match.Save();
            if (Match.Phase == Phase.Finished) Show<EndView>();
            else Show<TableView>();
        }

        /// <summary>Takes back the last answer to "Who was holding the phone?".</summary>
        public void Undo()
        {
            Sounds.Tap();
            Match.Undo();
            Settings.SavedMatch = Match.Save();
            Show<BoomView>();
        }

        /// <summary>Two buzzes and a screen shake for the explosion.</summary>
        public IEnumerator Shake()
        {
            Vibrate();
            for (float t = 0; t < .6f; t += Time.deltaTime)
            {
                float k = 34 * (1 - t / .6f);
                shaker.anchoredPosition = new Vector2(Mathf.Sin(t * 71) * k, Mathf.Cos(t * 53) * k);
                yield return null;
            }
            shaker.anchoredPosition = Vector2.zero;
            Vibrate();
        }

        static void Vibrate()
        {
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
    }
}
