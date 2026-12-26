using UnityEngine;
using Verse;

namespace MemorialDirector
{
    /// <summary>
    /// 镜头：瞬间切换、平滑推拉摇移、跟随角色。
    /// 动画按游戏速度推进（暂停时镜头也停），保证每次重拍节奏一致。
    /// </summary>
    public class CameraDirector
    {
        Pawn follow; Building_MDProp followProp;   // 跟人，或跟一件会动的道具（大鸟）
        Vector2 followOffset, followOffsetTo;
        bool offsetMoves;
        Vector3 blendFrom;
        float blendT, blendDur;

        bool animating;
        bool animPos;
        Vector3 fromPos, toPos;
        float fromSize, toSize;
        float t, duration;

        public const float MinSize = 2.5f, MaxSize = 80f;

        /// <summary>放开游戏自带的缩放范围（原版约 11–60），让剧本可以拍特写和鸟瞰。</summary>
        public static void UnlockZoomRange()
        {
            var cfg = Find.CameraDriver?.config;
            if (cfg == null) return;
            if (cfg.sizeRange.min != MinSize || cfg.sizeRange.max != MaxSize)
                cfg.sizeRange = new FloatRange(MinSize, MaxSize);
        }

        public static float ZoomFromWord(string word, out bool ok)
        {
            ok = true;
            switch (word.Trim())
            {
                case "特写": return 4f;
                case "近景": case "近": return 6f;
                case "中景": case "中": return 8f;
                case "全景": return 14f;
                case "大全景": case "远": return 28f;
                case "鸟瞰": return 40f;
            }
            ok = float.TryParse(word, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f) && f >= MinSize && f <= MaxSize;
            return f;
        }

        public void Reset()
        {
            follow = null; followProp = null;
            animating = false;
        }

        public void StopFollow() { follow = null; followProp = null; }

        /// <summary>跟随角色。seconds &gt; 0 时镜头在这段时间里平滑地赶上角色（不跳）。</summary>
        /// <summary>offsetTo 不为空时：不做“赶上”，而是在 seconds 内把偏移从 offset 平滑变到 offsetTo（镜头不跳）。</summary>
        public void Follow(Pawn p, Vector2 offset = default, float seconds = 0f, Vector2? offsetTo = null, Building_MDProp prop = null)
        {
            follow = p; followProp = prop;
            followOffset = offset;
            offsetMoves = offsetTo.HasValue;
            followOffsetTo = offsetTo ?? offset;
            blendFrom = CurrentRootPos();
            blendT = 0f;
            blendDur = seconds;
        }

        /// <summary>移动镜头。pos 为 null 表示位置不变；size 为 null 表示缩放不变；seconds 为 0 表示硬切。</summary>
        public void MoveTo(Vector3? pos, float? size, float seconds)
        {
            var driver = Find.CameraDriver;
            if (pos.HasValue) StopFollow(); // 指定了新位置，就不再跟随
            var curPos = CurrentRootPos();
            var curSize = driver.RootSize;

            if (seconds <= 0f)
            {
                animating = false;
                driver.SetRootPosAndSize(pos ?? curPos, size ?? curSize);
                return;
            }
            animating = true;
            animPos = pos.HasValue;
            fromPos = curPos;
            toPos = pos ?? curPos;
            fromSize = curSize;
            toSize = size ?? curSize;
            t = 0f;
            duration = seconds;
        }

        public static Vector3 CurrentRootPos()
        {
            var p = Find.Camera.transform.position;
            return new Vector3(p.x, 0f, p.z);
        }

        public void Update()
        {
            if (Find.CurrentMap == null) return;
            if (!animating && follow == null && followProp == null) return;

            var driver = Find.CameraDriver;
            Vector3? followPos = null;
            if (follow != null || followProp != null)
            {
                Thing target = (Thing)followProp ?? follow;
                if (target.Spawned && target.Map == Find.CurrentMap)
                {
                    var d = followProp != null ? followProp.BodyCenter : follow.DrawPos;
                    float b = 1f;
                    if (blendDur > 0f)
                    {
                        if (!Find.TickManager.Paused && blendT < blendDur) blendT += Time.deltaTime * Find.TickManager.TickRateMultiplier;
                        b = Mathf.Clamp01(blendT / blendDur);
                        // 偏移渐变用匀速（角色本身匀速走，镜头才不会忽快忽慢）；“赶上”用缓入缓出
                        if (!offsetMoves) b = b * b * (3f - 2f * b);
                    }
                    var off = offsetMoves ? Vector2.Lerp(followOffset, followOffsetTo, b) : followOffset;
                    followPos = new Vector3(d.x + off.x, 0f, d.z + off.y);
                    if (!offsetMoves && b < 1f) followPos = Vector3.Lerp(blendFrom, followPos.Value, b);
                }
            }

            Vector3 pos = followPos ?? CurrentRootPos();
            float size = driver.RootSize;

            if (animating)
            {
                if (!Find.TickManager.Paused)
                    t += Time.deltaTime * Find.TickManager.TickRateMultiplier;
                float k = duration <= 0f ? 1f : Mathf.Clamp01(t / duration);
                k = k * k * (3f - 2f * k); // 缓入缓出
                size = Mathf.Lerp(fromSize, toSize, k);
                if (animPos) pos = Vector3.Lerp(fromPos, toPos, k);
                if (k >= 1f) animating = false;
            }

            driver.SetRootPosAndSize(pos, size);
        }
    }
}
