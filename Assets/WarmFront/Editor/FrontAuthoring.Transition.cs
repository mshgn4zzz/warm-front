using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using WarmFront.Endless.Unity;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private const string TransitionArt = Root + "/Art/Transition/";

        private static SceneFlightWipe AuthorTransition()
        {
            Sprite plane = LoadWipePlane();
            AudioClip pass = AssetDatabase.LoadAssetAtPath<AudioClip>(TransitionArt + "Propeller Flyby.wav");
            if (plane == null || pass == null)
            {
                throw new System.InvalidOperationException("The blue plane and propeller recording are required.");
            }

            GameObject root = new("Blue plane scene transition", typeof(RectTransform), typeof(Canvas));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1500;
            canvas.enabled = false;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(540f, 960f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.AddComponent<GraphicRaycaster>();

            RectTransform screen = (RectTransform)root.transform;
            Image cover = AddTransitionImage("Scene load cover", screen, Swatch("84cde5"));
            cover.rectTransform.anchorMin = Vector2.zero;
            cover.rectTransform.anchorMax = Vector2.one;
            cover.rectTransform.offsetMin = Vector2.zero;
            cover.rectTransform.offsetMax = Vector2.zero;
            Image ribbon = AddTransitionImage("Diagonal slipstream", screen, Swatch("84cde5"));
            ribbon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            Image leading = AddTransitionImage("Slipstream edge", ribbon.rectTransform, Swatch("f7edda"));
            leading.rectTransform.anchorMin = new Vector2(1f, 0f);
            leading.rectTransform.anchorMax = Vector2.one;
            leading.rectTransform.offsetMin = new Vector2(-8f, 0f);
            leading.rectTransform.offsetMax = Vector2.zero;

            AddAirStreak(ribbon.rectTransform, "High speed line", new Vector2(-75f, 128f), new Vector2(278f, 3f));
            AddAirStreak(ribbon.rectTransform, "Low speed line", new Vector2(-50f, -174f), new Vector2(245f, 4f));
            AddAirStreak(ribbon.rectTransform, "Short speed line", new Vector2(-33f, 238f), new Vector2(190f, 2f));

            Image craft = AddTransitionImage("Blue glider", screen, Color.white);
            craft.sprite = plane;
            craft.preserveAspect = true;
            AudioSource audio = root.AddComponent<AudioSource>();
            audio.clip = pass;
            audio.playOnAwake = false;
            audio.volume = 0.77f;
            SceneFlightWipe transition = root.AddComponent<SceneFlightWipe>();
            transition.SetUp(canvas, screen, ribbon.rectTransform, craft.rectTransform, cover, audio);
            return transition;
        }

        private static void AddAirStreak(RectTransform parent, string name, Vector2 center, Vector2 size)
        {
            Image streak = AddTransitionImage(name, parent, Swatch("d9f3f4"));
            streak.rectTransform.anchoredPosition = center;
            streak.rectTransform.sizeDelta = size;
            streak.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 5f);
        }

        private static Image AddTransitionImage(string name, RectTransform parent, Color color)
        {
            GameObject child = new(name, typeof(RectTransform), typeof(Image));
            child.transform.SetParent(parent, false);
            Image image = child.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Sprite LoadWipePlane()
        {
            string path = TransitionArt + "Blue Glider.png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
