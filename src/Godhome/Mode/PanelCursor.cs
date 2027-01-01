// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at https://mozilla.org/MPL/2.0/.

using HarmonyLib;

namespace Godhome;

/// <summary>
/// 大厅的面板（雕像、万神殿的门、束缚台、挑战记录）开着时，鼠标指针照游戏暂停菜单的规则：用手柄、方向键时藏着，动了鼠标才出来。
/// 游戏没暂停时 InputHandler 每帧都把指针藏起并锁在窗口中心，还跟着关掉界面的鼠标命中（UIManager 的 graphicRaycaster）。
/// 0.24.0 以前是我们每帧再把指针放出来，两边抢：指针在屏幕中心闪、推不动，鼠标也点不了按钮。
/// 所以只改游戏自己那一下用的值，不另外写 Cursor。
/// </summary>
[HarmonyPatch(typeof(InputHandler), "SetCursorVisible")]
internal static class PanelCursor
{
    private static void Prefix(ref bool value, bool ____controllerPressed)
    {
        if (!value && LoomUI.Instance is { ChallengeOpen: true })
        {
            value = !____controllerPressed;
        }
    }
}
