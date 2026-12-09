using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace ValhallaGauntlet.Ui
{
    /// <summary>
    /// The game's yellow message in the middle of the screen, which the run's announcements use,
    /// is one line however long it is, so a long one ran off both sides. It wraps now: across the
    /// middle <see cref="Share"/> of the screen, as many lines as it takes.
    ///
    /// The text is TextMeshPro in the game, which this mod doesn't build against, so it's set by
    /// name; plain UI text is handled too. Anything that doesn't match is left as the game made it.
    /// </summary>
    [HarmonyPatch(typeof(MessageHud), "Awake")]
    internal static class MessageWrap
    {
        /// <summary>How much of the screen's width the message may use.</summary>
        private const float Share = 0.7f;

        private static void Postfix(MessageHud __instance)
        {
            try
            {
                if (!(AccessTools.Field(typeof(MessageHud), "m_messageCenterText")?.GetValue(__instance) is Component text)) return;
                var rect = text.transform as RectTransform;
                Jotunn.Logger.LogDebug($"Centre message: {text.GetType().Name}, anchors {rect?.anchorMin}-{rect?.anchorMax}, size {rect?.sizeDelta}.");
                if (!Wrap(text)) return;
                if (rect) Widen(rect);

                // A fitter that sizes it to its text would keep it on one line.
                ContentSizeFitter fitter = text.GetComponent<ContentSizeFitter>();
                if (fitter) fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            }
            catch (Exception e)
            {
                Jotunn.Logger.LogWarning($"Couldn't make the centre message wrap: {e.Message}");
            }
        }

        /// <summary>Turns wrapping on, and lets the lines spill above and below the box. False if it's text of a kind not known here.</summary>
        private static bool Wrap(Component text)
        {
            if (text is Text ui)
            {
                ui.horizontalOverflow = HorizontalWrapMode.Wrap;
                ui.verticalOverflow = VerticalWrapMode.Overflow;
                return true;
            }

            Type type = text.GetType();
            PropertyInfo mode = AccessTools.Property(type, "textWrappingMode"); // newer TextMeshPro
            PropertyInfo words = AccessTools.Property(type, "enableWordWrapping");
            if (mode != null && mode.PropertyType.IsEnum && mode.CanWrite)
            {
                mode.SetValue(text, Enum.ToObject(mode.PropertyType, 1)); // Normal
            }
            else if (words != null && words.CanWrite)
            {
                words.SetValue(text, true);
            }
            else
            {
                return false;
            }

            PropertyInfo overflow = AccessTools.Property(type, "overflowMode");
            if (overflow != null && overflow.PropertyType.IsEnum && overflow.CanWrite)
            {
                overflow.SetValue(text, Enum.ToObject(overflow.PropertyType, 0)); // Overflow: every line shows
            }

            return true;
        }

        /// <summary>The middle <see cref="Share"/> of the screen's width, wherever it sat up and down.</summary>
        private static void Widen(RectTransform rect)
        {
            float x = rect.anchoredPosition.x;
            rect.pivot = new Vector2(0.5f, rect.pivot.y);
            rect.anchorMin = new Vector2(0.5f - Share / 2f, rect.anchorMin.y);
            rect.anchorMax = new Vector2(0.5f + Share / 2f, rect.anchorMax.y);
            rect.sizeDelta = new Vector2(0f, rect.sizeDelta.y);
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }
    }
}
