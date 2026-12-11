# 噶呜·古拉｜《杀戮尖塔 2》角色模组

与朋友一同试玩 Gawr Gura。当前设计版本为 **v4.4 Beta**，游戏模组清单版本为 **0.4.4**，支持简体中文和英语。模组包含 92 张卡牌、9 件可获得的遗物和 3 种药水，以及蓝色、红色和重生后的 Saba 战斗立绘。

## Windows / Steam 安装

1. 两位玩家都使用《杀戮尖塔 2》**v0.111.1**，并退出游戏。在 Steam 库中右键游戏，选择「管理」→「浏览本地文件」打开游戏安装目录。
2. 下载 [STS2-RitsuLib 0.6.16 的 0.111 兼容包](https://github.com/BAKAOLC/STS2-RitsuLib/releases/download/v0.6.16/STS2.RitsuLib.Compat.0.111.0.0.6.16.github.zip)。在游戏目录创建 `mods/STS2-RitsuLib/`，将前置 ZIP 中的全部文件解压到这里。`STS2-RitsuLib.dll` 应直接位于此目录，旁边有 `shared/` 和 `compat/`。
3. 下载 [Gura-v4.4.0-beta.zip](https://github.com/MilkMangoTea/Slay-the-Spire-gawr-gura-MOD/releases/download/v4.4.0-beta/Gura-v4.4.0-beta.zip)，把包内的整个 `Gura` 文件夹复制到游戏的 `mods/`。升级旧版时，在游戏关闭后用新包替换旧版的三个同名文件。
4. 启动游戏，在模组列表中确认 Gawr Gura 和 STS2-RitsuLib 均已启用。如果游戏提示重启，重启后再建房。

安装后的文件位置应为：

```text
Slay the Spire 2/
└─ mods/
   ├─ Gura/
   │  ├─ Gura.dll
   │  ├─ Gura.json
   │  └─ Gura.pck
   └─ STS2-RitsuLib/
      ├─ STS2-RitsuLib.dll
      ├─ compat/
      ├─ shared/
      └─ …（保留前置包里的其余文件）
```

## 和朋友开局

双方使用相同游戏版本、同一份古拉安装包和相同版本的前置。其他影响玩法的模组也要一致。在多人游戏中由一人建房，另一人加入，再选角开始新局。如果提示模组不匹配，先对照双方已启用的模组和版本。

已用 Windows 游戏 v0.111.1 的两个独立进程验证双古拉开局、客机接收粉丝和客机选牌升级。此次测试使用本机 ENet 回环。两台电脑的 Steam 好友邀请仍待实测。

可用《大型演唱会》核对版本：未升级的基础伤害为 14，升级为 18，本场每新生成一张粉丝加 2，最多计前 6 张。

作者 MilkMangoTea。非官方粉丝作品，Gawr Gura 及相关角色权利归原权利人所有。
