using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElGato
{
    // A single-line TextMeshPro input built in code (the project has no prefab for it).
    public static class CodeField
    {
        public static TMP_InputField Create(Transform parent, string name, float size, Color bg, Color fg, string placeholder, bool mono)
        {
            var root = UIKit.Panel(parent, name, bg, 10);
            var viewport = UIKit.Node("Text Area", root.transform);
            UIKit.Stretch(viewport, 14, 14, 4, 4);
            viewport.gameObject.AddComponent<RectMask2D>();

            var ph = UIKit.Label(viewport, placeholder, size, PeixeCode.WithAlpha(fg, 0.45f), TextAlignmentOptions.Left, FontStyles.Italic);
            UIKit.Stretch(ph.rectTransform);
            ph.textWrappingMode = TextWrappingModes.NoWrap;
            ph.raycastTarget = false;

            var text = UIKit.Label(viewport, "", size, fg, TextAlignmentOptions.Left);
            UIKit.Stretch(text.rectTransform);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.richText = false;
            if (mono && PeixeCode.Mono != null) { text.font = PeixeCode.Mono; ph.font = PeixeCode.Mono; }

            var field = root.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = root;
            field.textViewport = viewport;
            field.textComponent = text;
            field.placeholder = ph;
            field.fontAsset = text.font;
            field.pointSize = size;
            field.richText = false;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.caretColor = PeixeCode.Cyan;
            field.caretWidth = 3;
            field.customCaretColor = true;
            field.selectionColor = PeixeCode.WithAlpha(PeixeCode.Cyan, 0.35f);
            field.onFocusSelectAll = false;
            field.restoreOriginalTextOnEscape = false;
            // Code is not prose: no autocorrect or capitalizing on the phone keyboard.
            field.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            field.inputType = TMP_InputField.InputType.Standard;
            return field;
        }
    }
}
