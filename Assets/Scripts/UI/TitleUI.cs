using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Apocalypse
{
    public sealed partial class GameApp
    {
        bool showTitleSplash = true;
        float splashDisplayedAt;
        CanvasGroup splashPrompt;
        Texture2D menuShade;

        void UpdateTitleSplash()
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            {
                DismissTitleSplash();
                return;
            }

            if (splashPrompt == null) return;
            float pulse = Mathf.PingPong(1f + (Time.unscaledTime - splashDisplayedAt) / .8f, 1f);
            splashPrompt.alpha = Mathf.SmoothStep(.08f, 1f, pulse);
        }

        void DismissTitleSplash()
        {
            if (!showTitleSplash) return;
            showTitleSplash = false;
            Render();
        }

        void RenderTitleSplash(Transform root)
        {
            root.name = "Splash continue";
            var background = root.GetComponent<Image>();
            background.color = new Color(.019f, .023f, .031f);
            var frame = Box(root, "Splash composition", Vector2.zero, Vector2.one, Color.clear);
            var cover = Resources.Load<Texture2D>("Art/Title/crimson-rift-v1");
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = cover != null ? cover.width / (float)cover.height : 16f / 9f;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            ScreenArt(frame, "Crimson rift illustration", cover);

            var logoFrame = Box(frame, "Splash logo frame", new Vector2(.070f,.20f), new Vector2(.59f,.414f), Color.clear);
            var wordmark = Resources.Load<Texture2D>("Art/Title/celestial-wordmark-v1");
            if (wordmark != null)
            {
                var logo = ScreenArt(logoFrame, "Celestial wordmark", wordmark);
                // Trim transparent vertical padding without changing the approved wordmark.
                logo.uvRect = new Rect(0f,.156f,1f,.652f);
                var logoFit = logo.gameObject.AddComponent<AspectRatioFitter>();
                logoFit.aspectRatio = wordmark.width / (wordmark.height * logo.uvRect.height);
                logoFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            }
            else
            {
                var fallback = Positioned(logoFrame, "종말의 성좌", Vector2.zero, Vector2.one, 70, gold);
                fallback.alignment = TextAnchor.MiddleCenter;
                fallback.fontStyle = FontStyle.Bold;
            }

            var cue = Positioned(frame, "Enter 또는 Space를 눌러 시작", new Vector2(.12f,.055f), new Vector2(.88f,.114f), 28);
            cue.name = "Splash prompt";
            cue.alignment = TextAnchor.MiddleCenter;
            cue.fontStyle = FontStyle.Bold;
            var shadow = cue.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f,0f,0f,.95f);
            shadow.effectDistance = new Vector2(0f,-2f);
            splashPrompt = cue.gameObject.AddComponent<CanvasGroup>();
            splashDisplayedAt = Time.unscaledTime;

            var advance = root.gameObject.AddComponent<Button>();
            advance.targetGraphic = background;
            advance.transition = Selectable.Transition.None;
            advance.navigation = new Navigation { mode = Navigation.Mode.None };
            advance.onClick.AddListener(DismissTitleSplash);
        }

        void RenderTitle(Transform root)
        {
            var stage = Box(root, "Menu backdrop", Vector2.zero, Vector2.one, Color.clear);
            stage.gameObject.AddComponent<RectMask2D>();
            if (city != null)
            {
                var backdrop = ScreenArt(stage, "Ruined city backdrop", city);
                var fit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectRatio = city.width / (float)city.height;
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            }

            if (menuShade == null)
            {
                menuShade = new Texture2D(1,64,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < menuShade.height; y++)
                {
                    float height = y / (menuShade.height - 1f);
                    float opacity = Mathf.SmoothStep(.90f,.08f,Mathf.InverseLerp(0f,.72f,height));
                    menuShade.SetPixel(0,y,new Color(.021f,.021f,.029f,opacity));
                }
                menuShade.Apply(false,true);
            }
            ScreenArt(root, "Menu bottom shade", menuShade);

            bool hasSave = Saves.Exists;
            Button primary = null;
            if (hasSave)
                primary = MenuButton(root, "이어하기", .232f, true, () => LoadGame());
            var start = MenuButton(root, "새로 시작", hasSave ? .130f : .181f, !hasSave, () => { confirmNew = true; Render(); });

            if (!string.IsNullOrEmpty(notice))
            {
                var message = Positioned(root, notice, new Vector2(.12f,.016f), new Vector2(.88f,.119f), 20, gold);
                message.alignment = TextAnchor.MiddleCenter;
            }
            if (confirmNew) RenderNewGameWarning(root);
            else StartCoroutine(FocusMenuButton(primary ?? start));
        }

        RawImage ScreenArt(Transform parent, string name, Texture texture)
        {
            var picture = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            picture.transform.SetParent(parent,false);
            var image = picture.GetComponent<RawImage>();
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.raycastTarget = false;
            image.texture = texture;
            image.enabled = texture != null;
            return image;
        }

        Button MenuButton(Transform root, string caption, float bottom, bool primary, Action action)
        {
            var rim = Box(root, "Button " + caption, new Vector2(.355f,bottom), new Vector2(.645f,bottom+.074f),
                primary ? new Color(.99f,.86f,.62f) : new Color(.65f,.53f,.37f));
            var face = Box(rim, "Menu button fill", Vector2.zero, Vector2.one, Color.white);
            face.offsetMin = new Vector2(2f,2f);
            face.offsetMax = new Vector2(-2f,-2f);
            var label = Positioned(rim, caption, Vector2.zero, Vector2.one, 32, primary ? new Color(.115f,.080f,.049f) : ink);
            label.alignment = TextAnchor.MiddleCenter;
            label.fontStyle = FontStyle.Bold;
            label.raycastTarget = false;

            var button = rim.gameObject.AddComponent<Button>();
            button.targetGraphic = face.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = primary ? new Color(.87f,.74f,.50f) : new Color(.094f,.090f,.089f);
            colors.highlightedColor = primary ? new Color(1f,.89f,.66f) : new Color(.22f,.18f,.14f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = primary ? new Color(.77f,.60f,.37f) : new Color(.16f,.13f,.10f);
            colors.disabledColor = colors.normalColor;
            button.colors = colors;
            button.interactable = !confirmNew;
            button.onClick.AddListener(() => action());
            return button;
        }

        static IEnumerator FocusMenuButton(Button button)
        {
            // Do not let the same Enter press dismiss the splash and submit a menu choice.
            yield return null;
            if (button != null && button.isActiveAndEnabled && button.interactable && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
