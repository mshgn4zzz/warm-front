using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WarmFront.Domain.Endless;

namespace WarmFront.Endless.Unity
{
    public class SceneFlightWipe : MonoBehaviour
    {
        private const float Duration = 0.95f;
        private const float SwapPoint = 0.51f;

        [SerializeField] private Canvas _canvas;
        [SerializeField] private RectTransform _screen;
        [SerializeField] private RectTransform _ribbon;
        [SerializeField] private RectTransform _aircraft;
        [SerializeField] private Image _cover;
        [SerializeField] private AudioSource _motor;

        private bool _isTravelling;
        private GameObject _arrivalAircraft;

        public RouteTicket Route { get; private set; }

        public void SetUp(Canvas canvas, RectTransform screen, RectTransform ribbon, RectTransform aircraft,
            Image cover, AudioSource motor)
        {
            _canvas = canvas;
            _screen = screen;
            _ribbon = ribbon;
            _aircraft = aircraft;
            _cover = cover;
            _motor = motor;
        }

        public static SceneFlightWipe HideUntilArrival(GameObject aircraft)
        {
            SceneFlightWipe arrival = FindArrival();
            if (arrival != null)
            {
                arrival.WaitForReveal(aircraft);
            }

            return arrival;
        }

        public static SceneFlightWipe FindArrival()
        {
            foreach (SceneFlightWipe wipe in FindObjectsByType<SceneFlightWipe>(FindObjectsInactive.Exclude))
            {
                if (wipe._isTravelling)
                {
                    return wipe;
                }
            }

            return null;
        }

        public void WaitForReveal(GameObject aircraft)
        {
            _arrivalAircraft = aircraft;
            aircraft.SetActive(false);
        }

        public bool TryTravelTo(string scene, float effects, RouteTicket route = default)
        {
            if (_isTravelling || UnityEngine.Application.CanStreamedLevelBeLoaded(scene) == false)
            {
                return false;
            }

            Route = route;
            _isTravelling = true;
            name = "Scene transition playback";
            DontDestroyOnLoad(gameObject);
            _motor.volume = effects * 0.77f;
            PlayAsync(scene).Forget();
            return true;
        }

        private async UniTask PlayAsync(string scene)
        {
            try
            {
                AsyncOperation load = SceneManager.LoadSceneAsync(scene);
                if (load == null)
                {
                    throw new System.InvalidOperationException("The scene could not be loaded: " + scene);
                }

                load.allowSceneActivation = false;
                _canvas.enabled = true;
                Canvas.ForceUpdateCanvases();
                Apply(0f);
                _motor.Play();
                await AnimateAsync(0f, SwapPoint);
                await UniTask.WaitUntil(() => load.progress >= 0.9f);
                load.allowSceneActivation = true;
                await load.ToUniTask();
                await AnimateAsync(SwapPoint, 1f);
            }
            finally
            {
                if (_arrivalAircraft != null)
                {
                    _arrivalAircraft.SetActive(true);
                }

                Destroy(gameObject);
            }
        }

        private async UniTask AnimateAsync(float start, float end)
        {
            float time = start * Duration;
            float limit = end * Duration;
            while (time < limit)
            {
                Apply(time / Duration);
                await UniTask.Yield(PlayerLoopTiming.Update);
                time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            }

            Apply(end);
        }

        private void Apply(float progress)
        {
            float scale = Mathf.Max(0.01f, _canvas.scaleFactor);
            float width = _screen.rect.width;
            float height = _screen.rect.height;
            if (width <= 1f || height <= 1f)
            {
                width = Mathf.Max(Screen.width / scale, 1f);
                height = Mathf.Max(Screen.height / scale, 1f);
            }

            float sweep = Mathf.Lerp(-width * 1.1f, width * 1.1f, progress);
            _aircraft.anchoredPosition = new Vector2(sweep, height * Mathf.Lerp(-0.09f, 0.11f, progress));
            _aircraft.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-7f, 5f, progress));
            float drawingWidth = Mathf.Min(width, height * 9f / 16f);
            _aircraft.sizeDelta = new Vector2(drawingWidth * 0.79f, drawingWidth * 0.53f);
            _ribbon.anchoredPosition = new Vector2(sweep * 0.79f, 0f);
            _ribbon.sizeDelta = new Vector2(width * 0.45f, height * 1.22f);
            Color tint = _cover.color;
            float distance = Mathf.Abs(progress - SwapPoint);
            tint.a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.018f, 0.14f, distance));
            _cover.color = tint;
        }
    }
}
