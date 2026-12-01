using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 检查结果窗口：能滚动，底部有“复制”按钮（复制完整文字，包括没显示的部分，方便贴给导演讨论串）。
    /// </summary>
    public class Dialog_Report : Window
    {
        readonly string text, copyText;
        Vector2 scroll;
        int copiedAt = -9999;

        public Dialog_Report(string text, string copyText = null)
        {
            this.text = text;
            this.copyText = copyText ?? text;
            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = true;
            forcePause = true;
        }

        public override Vector2 InitialSize => new Vector2(640f, 520f);

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Small;
            var body = new Rect(inRect.x, inRect.y, inRect.width, inRect.height - 44f);
            float h = Text.CalcHeight(text, body.width - 16f) + 10f;
            var view = new Rect(0f, 0f, body.width - 16f, h);
            Widgets.BeginScrollView(body, ref scroll, view);
            Widgets.Label(view, text);
            Widgets.EndScrollView();

            float bw = (inRect.width - 6f) / 2f;
            var by = inRect.yMax - 36f;
            bool justCopied = Time.frameCount - copiedAt < 120;
            if (Widgets.ButtonText(new Rect(inRect.x, by, bw, 36f), justCopied ? "已复制 ✓" : "复制"))
            {
                GUIUtility.systemCopyBuffer = copyText;
                copiedAt = Time.frameCount;
            }
            if (Widgets.ButtonText(new Rect(inRect.x + bw + 6f, by, bw, 36f), "关闭"))
                Close();
        }
    }
}
