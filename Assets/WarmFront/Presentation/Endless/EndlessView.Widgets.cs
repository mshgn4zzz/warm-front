using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using WarmFront.Application.Endless;

namespace WarmFront.Presentation.Endless
{
    public partial class EndlessView
    {
        private static float EaseOutCubic(float progress)
        {
            float remaining = 1f - progress;
            return 1f - remaining * remaining * remaining;
        }

        private void BuildModalShade(RectTransform parent)
        {
            RectTransform shade = Rectangle("Backdrop shade", parent);
            _modalShades.Add(shade);
            Paint(shade, new Color32(5, 23, 35, 183));
        }

        private static RectTransform Rectangle(string name, RectTransform parent)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)panel.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static RectTransform Place(string name, RectTransform parent, Rect area)
        {
            RectTransform rect = Rectangle(name, parent);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(area.x, -area.y);
            rect.sizeDelta = area.size;
            return rect;
        }

        private static Image Paint(RectTransform rect, Color color)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Image Plate(string name, RectTransform parent, Rect area, Color color)
        {
            return Paint(Place(name, parent, area), color);
        }

        private static Image WingIcon(string name, RectTransform parent, Rect area, Sprite sprite, Color tint)
        {
            Image image = Plate(name, parent, area, tint);
            image.sprite = sprite;
            image.preserveAspect = true;
            return image;
        }

        private static Sprite LoadIcon(string name)
        {
            Sprite sprite = Resources.Load<Sprite>("EndlessFlightHud/" + name);
            if (sprite == null)
            {
                throw new InvalidOperationException("The HUD sprite is missing: " + name);
            }

            return sprite;
        }

        private static Image FleetPicture(string name, RectTransform parent, Rect area, string artwork)
        {
            return WingIcon(name, parent, area, LoadFleetSprite(artwork), Color.white);
        }

        private static Sprite LoadFleetSprite(string artwork)
        {
            Sprite sprite = Resources.Load<Sprite>("WarmFrontFleet/" + artwork);
            if (sprite == null)
            {
                throw new InvalidOperationException("The fleet interface sprite is missing: " + artwork);
            }

            return sprite;
        }

        private static void FitCaption(TMP_Text label, float minSize)
        {
            label.enableAutoSizing = true;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = minSize;
            label.overflowMode = TextOverflowModes.Truncate;
        }

        private CanvasGroup MakeLayer(string name)
        {
            RectTransform rect = Place(name, _page, new Rect(0f, 0f, Width, Height));
            CanvasGroup canvasGroup = rect.gameObject.AddComponent<CanvasGroup>();
            rect.gameObject.SetActive(false);
            return canvasGroup;
        }

        private TMP_Text Caption(
            string name, RectTransform parent, Rect area, string value, float size, Color color, bool display = false)
        {
            RectTransform rect = Place(name, parent, area);
            rect.gameObject.SetActive(false);
            TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.raycastTarget = false;
            label.font = _bodyFont;
            if (display)
            {
                label.font = _displayFont;
            }

            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.text = value;
            rect.gameObject.SetActive(true);
            return label;
        }

        private RunTapButton MakeButton(string name, RectTransform parent, Rect area, RunAction action,
            out RectTransform content)
        {
            RectTransform hit = Place(name, parent, area);
            Image hitArea = Paint(hit, Color.clear);
            hitArea.raycastTarget = true;
            hitArea.canvasRenderer.cullTransparentMesh = false;
            content = Rectangle("Button content", hit);
            content.sizeDelta = area.size;

            RunTapButton button = hit.gameObject.AddComponent<RunTapButton>();
            button.SetUp(content, hitArea, action);
            button.Tapped += NotifyRequested;
            _buttons.Add(button);
            return button;
        }

        private static void SetText(TMP_Text label, string value)
        {
            if (label.text != value)
            {
                label.text = value;
            }
        }

        private static void SetText(TMP_Text label, string format, float value, ref float lastValue)
        {
            if (lastValue == value)
            {
                return;
            }

            lastValue = value;
            label.SetText(format, value);
        }

        private static void SetCount(TMP_Text label, int value, ref int lastValue)
        {
            if (lastValue == value)
            {
                return;
            }

            lastValue = value;
            label.text = value.ToString(CultureInfo.InvariantCulture);
        }

        private static TMP_FontAsset LoadFont(string resourceName)
        {
            Font source = Resources.Load<Font>("WarmFrontHud/" + resourceName);
            if (source == null)
            {
                throw new InvalidOperationException("The font asset is missing: " + resourceName);
            }

            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(
                source, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            if (font == null)
            {
                throw new InvalidOperationException("The font atlas could not be created for " + resourceName);
            }

            font.name = resourceName + " Endless";
            return font;
        }

        private static void ReleaseFont(TMP_FontAsset font)
        {
            if (font == null)
            {
                return;
            }

            foreach (Texture2D atlas in font.atlasTextures)
            {
                if (atlas != null)
                {
                    Destroy(atlas);
                }
            }

            Destroy(font.material);
            Destroy(font);
        }
    }
}
