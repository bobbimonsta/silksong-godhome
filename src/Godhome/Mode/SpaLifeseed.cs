using System.Linq;
using UnityEngine;

namespace Godhome;

internal sealed class SpaLifeseed : MonoBehaviour
{
    private tk2dSprite? sprite;
    private BoxCollider2D? trigger;
    private Bounds original;

    private void Start()
    {
        sprite = GetComponent<tk2dSprite>();
        // Health Flyer 的第一个框由 tk2d 更新，优先使用独立的触发框。
        trigger = GetComponents<BoxCollider2D>().LastOrDefault(box => box.enabled && box.isTrigger);
        if (sprite == null || trigger == null)
        {
            return;
        }
        original = new Bounds(trigger.offset, trigger.size);
        sprite.SpriteChanged += FitTrigger;
        FitTrigger(sprite);
    }

    private void FitTrigger(tk2dBaseSprite frame)
    {
        // 飞行和落地帧会伸出原触发框。每帧从原框取并集，保留原判定，不动落地检测。
        Bounds bounds = original;
        bounds.Encapsulate(frame.GetBounds());
        trigger!.offset = bounds.center;
        trigger.size = bounds.size;
    }

    private void OnDestroy()
    {
        if (sprite != null)
        {
            sprite.SpriteChanged -= FitTrigger;
        }
    }
}
