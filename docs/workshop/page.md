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

**Optional auto-orders.** After the first call, choose Small batch or Large batch for each supplier. The mod reorders overnight when the cooldown ends and the chosen batch is available. Check the morning report for the result. You still pay the courier as usual.\
**自动订货。**首次通话后，可为每位供应商选择小批（Small batch）或大批（Large batch）。冷却结束且可订购所选批量时，模组会在夜间自动下单。次日晨报会显示结果，送货上门后仍需照常付款。

![The supplier menu offers Off, Small batch or Large batch.](03-auto-order.png)

## Settings / 功能设置

In the Mods menu, select Better Phonebook and click the gear. Switch first-call Quick Dial, faster calls, contact editing and auto-orders on or off independently. Click Apply to save your choices across all saves. Turning off auto-orders pauses repeats and keeps your batch choices.\
在模组菜单中选中 Better Phonebook，点击齿轮，即可分别开关首次通话前的快捷拨号、快速通话、联系人编辑和自动订货。点击「应用」后，设置对所有存档生效。关闭自动订货会暂停订货，保留各供应商的批量选择。

![Better Phonebook settings for Quick Dial, faster calls, contact editing and auto-orders.](04-phonebook-settings.png)

## Compatibility and saves / 兼容性与存档

Each supplier starts with auto-orders off. Repeat orders work with the four original suppliers. Removing a shortcut or changing its number cancels repeat orders.\
每位供应商的自动订货默认关闭。仅支持四位原版供应商。移除联系人或更改号码后，该联系人的自动订货也会取消。

Quick Dial also shows unlocked contacts that other mods register with the game. A custom number needs a game or mod service to answer it.\
其他模组在游戏电话簿中注册的联系人解锁后也会自动显示。手动添加的号码需要游戏或其他模组提供接听服务。

Each save keeps its own shortcuts and order settings. Disabling the mod stops future orders. Deliveries already booked still arrive.\
每个存档单独保存联系人和订货设置。停用模组后会停止自动下单，已预约的送货仍会到达。

Tested on Probably Stolen 1.0.1.5. No dependencies or extra permissions. The editor controls and auto-order reports are in English. Original contact names follow the game's language.\
已在《深空当铺》1.0.1.5 测试，无需前置模组或额外权限。编辑界面和自动订货报告使用英文，原版联系人姓名跟随游戏语言。

[Source code on GitHub / 源代码 (MIT)](https://github.com/stanley50z/better-phonebook)

---

<details>
<summary>Author notes</summary>

The [Workshop description](description.bbcode) contains the player text in [Steam BBCode](https://steamcommunity.com/comment/Recommendation/formattinghelp). The numbered images above are the gallery order. The cover is a separate 1280 × 720 PNG. The first three screenshots come from duplicate saves on the Simplified Chinese interface. The first panel shows the same Day 44 run before and after the pharmacy introduction. The editor shows the three batch choices with auto-order off. The fourth screenshot shows the in-game Mods menu on version 1.0.3.

Suggested tags, if available, are Mod, Quality of Life, Gameplay and Automation.

### Change note

1.0.3 - Added separate switches for first-call Quick Dial, faster calls, contact editing and auto-orders. 新增独立开关，可分别控制首次通话前的快捷拨号、快速通话、联系人编辑和自动订货。

### Upload files

The [item template](item.vdf) updates [Better Phonebook on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3856703445) with item ID `3856703445` and [public visibility](https://partner.steamgames.com/doc/api/ISteamRemoteStorage#ERemoteStoragePublishedFileVisibility) of `0`. Use a working copy with absolute paths to the staged content directory and the cover. Update the change note for each version. See the [upload guide](https://partner.steamgames.com/doc/features/workshop/implementation) for the item fields.

Stage only `BetterPhonebook.dll` and [manifest.xml](../../manifest.xml). Keep the cover and gallery separate. Use the BBCode file for the listing.

</details>
