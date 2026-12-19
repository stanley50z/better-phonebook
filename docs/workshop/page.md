# Better Phonebook / 电话簿优化

![Better Phonebook with the gear beside the phone's close button.](preview.png)

**Quick Dial from the first call.** Unlock a supplier through Joe Wild and their name appears on Quick Dial. No need to open the card or type the number. Click the name to make the first call and get your free sample.\
**解锁后直接拨号。**通过乔·王尔德的引荐解锁供应商后，快捷拨号里就会出现对方的名字。无需翻看名片或手动输入号码，点击名字即可首次通话，领取免费样品。

![Dale appears in Quick Dial after the pharmacy introduction.](01-quick-dial.png)

**Faster calls.** Skip the ringing, pickup delay and typing animation. Calls still wait for your choices. Story events and cooldowns work as usual.\
**跳过通话等待。**跳过响铃、接听等待和逐字显示动画。遇到对话选项时仍由你选择，剧情和冷却时间照旧。

**Edit your phonebook.** Click the gear beside the phone's close button to add a number, change a nickname or remove a shortcut. You can restore hidden game contacts there too.\
**管理电话簿。**点击电话关闭按钮旁的齿轮，即可添加号码、修改备注或移除快捷联系人。隐藏的原版联系人也能在这里恢复。

![The gear beside the close button opens the list of names and numbers.](02-contacts.png)

**Optional auto-orders.** Check Auto next to a supplier in the phone gear menu. After the free sample, Auto orders the biggest unlocked batch whenever the cooldown ends. It switches to Large as soon as you unlock it. To keep a fixed size, click the supplier and choose Small batch or Large batch. Existing fixed orders stay as saved. You still pay the courier. Check Auto next to Odin to invite him when he's available.\
**自动订货。**点击电话旁的齿轮，在供应商名字右侧勾选 Auto。首次通话领取免费样品后，每次冷却结束，模组都会自动订购已解锁的最大批量。解锁大批后会自动改订大批。想固定批量，可点击供应商选择小批（Small batch）或大批（Large batch）。原有的固定批量设置保持不变，送货时仍需照常付款。勾选奥丁旁的 Auto 即可在他有空时自动邀请他来店。

![The supplier menu after unlocking Large batch.](03-auto-order.png)

## Settings / 功能设置

In the Mods menu, select Better Phonebook and click the gear. Switch first-call Quick Dial, faster calls, contact editing and auto-orders on or off independently. Click Apply to save your choices across all saves. Turning off auto-orders pauses supplier orders and Odin's invitations without losing your settings.\
在模组菜单中选中 Better Phonebook，点击齿轮，即可分别开关首次通话前的快捷拨号、快速通话、联系人编辑和自动订货。点击「应用」后，设置对所有存档生效。关闭自动订货会暂停订货和邀请奥丁，并保留原有设置。

![Better Phonebook settings for Quick Dial, faster calls, contact editing and auto-orders.](04-phonebook-settings.png)

## Compatibility and saves / 兼容性与存档

The four original suppliers and Odin start with automatic calls off. Removing a shortcut or changing its number cancels future calls.\
四位原版供应商的自动订货和奥丁的自动拨号默认关闭。移除联系人或更改号码后，模组会停止自动拨打该号码。

Quick Dial also shows unlocked contacts that other mods register with the game. A custom number needs a game or mod service to answer it.\
其他模组在游戏电话簿中注册的联系人解锁后也会自动显示。手动添加的号码需要游戏或其他模组提供接听服务。

Each save keeps its own shortcuts and schedules. Disabling the mod stops future calls. Booked deliveries and visits still happen.\
每个存档单独保存联系人和自动拨号设置。停用模组后会停止自动拨号，已预约的送货和来访不受影响。

Automated checks passed on Probably Stolen 1.0.1.6. No dependencies or extra permissions. The editor controls and auto-order reports are in English. Original contact names follow the game's language.\
已通过《深空当铺》1.0.1.6 自动化测试，无需前置模组或额外权限。编辑界面和自动订货报告使用英文，原版联系人姓名跟随游戏语言。

[Source code on GitHub / 源代码 (MIT)](https://github.com/stanley50z/better-phonebook)

## My other mods / 我的其他模组

- [Cross-Tab Hoppers / 跨页料斗](https://steamcommunity.com/sharedfiles/filedetails/?id=3854637658)\
  Move items across all tabs in a container. / 让料斗跨页取放物品。
- [Better Junker QoL / 废料客工具优化](https://steamcommunity.com/sharedfiles/filedetails/?id=3856495532)\
  Pack materials automatically and unload full packs at 20. / 自动打包材料，满 20 自动移出。
- [Drag Batteries from Chargers / 直接从充能器拖出电池](https://steamcommunity.com/sharedfiles/filedetails/?id=3858062919)\
  Take one battery without opening the charger. / 无需打开充能器就能取出一节电池。
- [Better Counter / 卖货优化](https://steamcommunity.com/sharedfiles/filedetails/?id=3858717094)\
  Fill the counter for a buyer in one click. / 一键为顾客上架。

---

<details>
<summary>Author notes</summary>

The [Workshop description](description.bbcode) contains the player text in [Steam BBCode](https://steamcommunity.com/comment/Recommendation/formattinghelp). The numbered images above are the gallery order. The cover is a separate 1280 × 720 PNG. The first three screenshots come from duplicate saves on the Simplified Chinese interface. The first panel shows the same Day 44 run before and after the pharmacy introduction. The editor shows the three batch choices with auto-order off. The fourth screenshot shows the in-game Mods menu on version 1.0.3.

Suggested tags, if available, are Mod, Quality of Life, Gameplay and Automation.

### Change note

1.0.5 - Check Auto in the contact list to order the biggest unlocked batch or invite Odin. 在联系人列表中勾选 Auto，即可自动订购已解锁的最大批量或邀请奥丁。

### Upload files

From the mods library root, use `python tools/workshop.py 3856703445` for [Better Phonebook on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3856703445). Pass the staged folder to `--content` and the release summary to `--note`. Omit `--visibility` to keep the item public. Review the preview before adding `--submit`.

Stage only `BetterPhonebook.dll` and [manifest.xml](../../manifest.xml). Keep the cover and gallery separate. Use the BBCode file for the listing.

</details>
