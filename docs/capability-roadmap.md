# 能力扩展差距审查与路线图

本文把 2026-12-21 对能力扩展层（`Hosihikari.Extension.*` 与 `IPlayerView`）相对 Paper API、PocketMine-MP API、Nukkit API、LLAPI、Endstone API 的差距审查落成待办、里程碑与验收标准。实现进度变化时更新本文件的复选框与状态，并同步 `capability-matrix.md`、`README.md` / `README.zh_hans.md`。

状态标记：`[x]` 已落地并验证；`[ ]` 未开始；`[~]` 进行中或有部分载体已支持。每条里程碑的“验收”是关闭该里程碑的最低条件；矩阵里“契约已有但仅单测/未实机”的说明仍按现有口径如实标注。

## 1. 审查基线（2026-12-21）

已落地的跨载体能力：

- **Event**：41 个契约（PlayerJoin、PlayerLeave、PlayerChat、PlayerCommand、PlayerInteract、PlayerInteractActor、PlayerInteractActorAfter、PlayerSignEdit、BlockBreak、BlockPlace、PlayerDropItem、PlayerPickupItem、EntityDeath、EntityDamage、PlayerRespawn、PlayerGameModeChange、PlayerKick、PlayerLogin、PlayerMove、PlayerTeleport、PlayerItemHeld、PlayerItemConsume、ContainerTransaction、ContainerTransactionChanging、EntityContainerTransaction、InventoryOpen、InventoryClose、InventoryClick、CraftItem、ServerLoad、ServerCommand、ChunkLoad、ChunkUnload、WeatherChange、ThunderChange、ServerListPing、MapInitialize、PluginEnable、PluginDisable、PacketReceive、PacketSend）；事件总线由框架 `IEventBus` 提供优先级、`Monitor` 与 `Publish`。
- **Command**：5 种参数类型（Integer、Float、Boolean、String、Message）；注册/派发/回复与命令定义校验。
- **Async**：主线程 `Post` / `RunAsync(Action)` / `SwitchToServerThread`，以及载体安装的服务端线程同步上下文。
- **Hook**：按优先级链安装/摘除原生 detour（`IHookService` / `IHook`），Endstone、LeviLamina、自持 Bedrock 适配器。
- **UI**：动作表单、消息表单、模态表单；动作表单元素 4 种（Header、Label、Divider、Button）；仅 LL 支持 `TryUpdate`。
- **Abstractions**：`IPlayerView`（Name、Xuid、NativeView、SendMessage）；`CarrierCapabilityUnavailableException`。
- **框架已有、不重复造**：`IPluginContext` 的配置、日志、数据目录、事件总线、插件服务注册表、载体服务出口；`IScheduler` 的线程池 `ScheduleOnce` / `SchedulePeriodic`。
- **已有三载体**：Endstone（Interop 0.11.15-r0）、LeviLamina（Interop 26.60.14-r1）、自持 Bedrock 1.21.3；容器交易、容器库存增删、实体容器交易（盔甲架/物品展示框）与 `EntityDeathEvent` 实体元数据在 Endstone 已接线、单测并经 Proton 实机冒烟验证（切片 16：盔甲架装备 slot 3、展示框放入/punch 取出/旋转/破坏与 `Facing`、容器 slot、死亡实体元数据）。

相对同生态的结论：

- 与 Paper / PM-MP / Nukkit 比，缺的最大面不是事件/命令/表单，而是**玩家、世界、实体、物品/库存、权限、计分板/BossBar、网络报文、世界生成/自定义内容**这些日常插件 API；现有五次能力域也没有达到它们的深度。
- 与 LLAPI / Endstone API 比，只覆盖了很小的公开模块子集；Endstone 0.11.16 有 69 个 event 头文件（含基类），Idiomatic 清单只有 35 个类型；LL Idiomatic 6 个类型；Bedrock Idiomatic 10 个值类型。
- 现有五域的主要残缺：事件目录窄且三载体不齐（LL 缺 Drop、Interact 仅右键、无 BlockStates；Endstone 0.11.16 聊天改写广播仍是原文；Bedrock v2/LL 新事件未全部实机）、命令参数/补全/注销/flags 残缺、异步无主线程延迟/周期/取消、UI 缺 5 种自定义控件且多数载体不能更新、Hook 只有裸地址。

## 2. 里程碑总览

| 里程碑 | 目标 | 优先级 | 依赖/备注 |
| --- | --- | --- | --- |
| M0 基线 | 现有五域与三载体验证闭环 | 已完成 | 见第 1 节 |
| M1 事件广度与三载体对齐 | 补高频事件、补齐载荷、消除已知载体差异并完成实机验证 | P0 | 部分事件需要 Endstone/LL 投影或原生 shim 配合 |
| M2 玩家与权限基础契约 | 可保存玩家句柄/在线查询、扩展玩家能力、权限服务 | P0 | 为 UI/Async/后续世界与实体契约提供稳定玩家入口 |
| M3 世界/方块/实体/物品/库存 | 跨载体读写世界、方块、实体、物品与容器 | P0/P1 | 依赖三载体 Idiomatic 或 Interop 包装补齐 |
| M4 命令/调度/表单深度 | 补全现有五域的功能残缺 | P1 | 部分注销/补全需垫片导出；表单控件需三载体适配 |
| M5 表现/网络/内容/持久化 | 计分板/BossBar、网络包、世界生成/自定义内容、富文本/i18n、PDC | P2 | 按使用方需求再切批次 |

建议执行顺序：先做 M1 中不依赖新契约的快速对齐项（M1.4、M1.5），再做 M1.1–M1.3 的事件扩展；随后 M2 → M3；M4 与 M5 按消费方（Proton 等）需求插队。

## 3. 里程碑明细

### M0 基线（已完成）

- [x] 五域契约与三载体适配：Event、Command、Async、Hook、UI。
- [x] Endstone 容器交易事件与容器库存增删（`hosihikari_endstone_block_inventory_add/remove/last_error`、`BlockInventories.Add/Remove`）实机验证。
- [x] 三载体投递冒烟骨架：事件 join/chat/leave、命令、表单、Hook 夹具。

### M1 事件广度与三载体对齐（P0）

目标：事件目录从“核心玩法事件”扩展到覆盖战斗、玩家状态、背包、实体、世界/服务器、网络与插件生命期；载荷达到可用深度；三载体差异有明确记录或修复。

- [~] **M1.1 战斗与玩家状态事件**
  - 原始范围：`EntityDamage`（玩家/实体区分、伤害类型、来源/攻击者、可取消写回）、治疗/回血（按载体能力）、`PlayerRespawn`、`PlayerKick`、`PlayerLogin`（如有原生入口）、`PlayerMove`、`PlayerTeleport`、`PlayerGameModeChange`、`PlayerItemHeld`、`PlayerItemConsume`。
  - 已落地（2026-12-22 批）：`EntityDamageEvent`（可取消；可写 `Damage` 写回载体；`EntityType` + 可空 `Player` 区分玩家/实体；snake_case `DamageType`；归因优先、直接实体兜底的 `Attacker`/`AttackerEntityType`/`AttackerEntityId`；Endstone 走原生 `ActorDamageEvent`，LL 走 loader `ActorHurtEvent`；自持 Bedrock `event_bridge` v5 无伤害钩子，暂不可用）；`PlayerRespawnEvent`（观察态，含 `Player`；Endstone 原生 `PlayerRespawnEvent` 与 LL 同名 loader 事件；LL 钩子仅在生命值 ≤ 0 时触发；自持 Bedrock v5 无重生钩子）；`PlayerGameModeChangeEvent`（可取消，含 `Player` 与 `NewGameMode` 及契约/Endstone Idiomatic 的 `GameMode` 枚举；仅 Endstone 原生事件，取消写回后 Endstone 发回原模式并跳过切换；LL 26.60.13 loader 事件表无游戏模式变更事件，自持 Bedrock v5 无钩子）。以上契约、适配器与 Idiomatic 包装均已编译并单测，尚未实机冒烟。
  - 已落地（2026-12-25 批，剩余玩家状态事件，仅 Endstone）：`PlayerKickEvent`（可取消；`Player` + 可写 `Reason`，改动写回 `setReason` 并用于断连消息）、`PlayerLoginEvent`（可取消；`Player` + 可写 `KickMessage`，取消时 Endstone 标记登录取消并按消息断连）、`PlayerMoveEvent` 与 `PlayerTeleportEvent`（可取消；`Player` + 可写 `From`/`To` `PlayerLocation` 快照，含世界名与 x/y/z/yaw/pitch；改动原地写回事件持有的原生 `Location`，移动/传送目标随之改变；两个原生事件名分别注册）、`PlayerItemHeldEvent`（可取消；只读 `PreviousSlot`/`NewSlot`，取消恢复原槽位）、`PlayerItemConsumeEvent`（可取消；只读 `ItemType`/`Amount` 快照与 `PlayerHand` `MainHand`/`OffHand`，取消跳过效果并保留物品）；Idiomatic 新增对应六个事件包装、`PlayerLocation`、`PlayerHand` 与 `Event.AsPlayerKick/Login/Move/Teleport/ItemHeld/ItemConsume`，位置属性名 `FromLocation`/`ToLocation`。契约、适配器与 Idiomatic 包装已编译并单测，并已通过 Proton 真服冒烟（Endstone 0.11.16 + BDS 1.26.65.1，正式载荷 `Extension.Event.Endstone.dll 280b466d…`：EXIT=0，35 PASS / 2 SKIP / 0 FAIL，无 probe 回调/快照异常，服务端正常退出）：Login 取消+改写 `KickMessage` 拒绝登录；Kick 取消保持连接、改写 `Reason` 生效；Move From/To 及 yaw/pitch 无交换、取消保位、改写目的地坐标/旋转生效（yaw=111.75 pitch=-33.5）、120 包高频（305 MOVE 事件）正常；Teleport 原生 hook 只取 XYZ 调用 `Player::teleportTo` 并丢弃旋转，Capabilities #59 在返回 Endstone 前用 `setRotation` 补偿后重写旋转生效（yaw=142.25 pitch=-18.5，XYZ=-86.5/101/11.5），取消保位但保留 `/tp` 预改旋转（事件 `From` 已带新旋转，Endstone 行为）；ItemHeld 只在 `mob_equipment`（id 31）触发、需后续 `PlayerAuthInput` tick 才落原生槽，取消恢复原槽；Consume 主手普通/取消均过（取消保留物品、效果不生效），副手因 BDS 1.26.65.1 无 offhand parity 实验（26.70+ 才支持）标 2 条 SKIP，迟到 `item_release` 会因 `item_in_use_` 已空再触发一次 `minecraft:air` amount=0 MainHand consume。
  - 盘点（2026-12-25 更新）：上述六类事件在 Endstone 0.11.16 有原生事件与 hook/处理器入口（Kick 走 `ServerNetworkHandler::disconnectClientWithMessage`，Login 走 `tryToLoadPlayer`，Move 走 `PlayerAuthInputPacket` 移动阈值，Teleport 走 `Player::teleportTo`，ItemHeld 走 `PlayerEquipment` 包，ItemConsume 走 `Player::completeUsingItem`），现已接入 Endstone 发布器；LL loader 事件表未暴露这六类事件（LL 的 `PlayerUseItemEvent` 是右键使用而非消耗完成），自持 Bedrock `event_bridge` v5 也无对应 kind/钩子。治疗/回血三载体均无公开事件入口：Endstone 0.11.16 未投影 BDS `ActorBeforeHealEvent`，LL 26.60.13 loader 事件表无治疗事件，自持 Bedrock 无钩子，暂标不可用。
  - 验收：每个事件在至少一个载体实机触发，其余载体要么实现、要么在矩阵写明不可用原因。
- [~] **M1.2 背包、容器与物品事件载荷**
  - 新增 `InventoryOpen` / `InventoryClose` / `InventoryClick` / `CraftItem`（按载体拆分，先做三载体都有原生入口的部分）。
  - 扩展现有事件载荷：Drop/Pickup 带 ItemStack/Meta/槽位；`ContainerTransactionEvent` 增槽位、可取消/写回（需垫片）；玩家物品栏与容器区分。
  - 已落地（2026-12-23 切片 16）：`ContainerTransactionEvent.Slot`（尾追加可选参数，默认 `-1`；Endstone 容器垫片记录 v2 / 120 字节在 offset 112 追加 action 的槽位）；新增观察态 `EntityContainerTransactionEvent`（`Player`、世界与方块坐标、`ActorType`/`ActorId`/`ActorRuntimeId`、归一化 `ContainerType`、`Slot`、`ItemType`/`Amount`、`Action`、可空 `Facing`）：Endstone 对盔甲架在实体交互前后按 6 槽（CoreProtect 顺序脚 0/腿 1/胸 2/头 3/主手 4/副手 5）做装备快照差分，对物品展示框（方块实体，非 actor；`ActorId`/`ActorRuntimeId` 为 0、`Slot` 为 0、`Amount` 恒为 1）在右键/左键（punch）方块交互与破坏事件前后做快照差分并从方块状态 `facing_direction` 取朝向，交互与破坏共用按玩家+方块的 pending 去重，旋转物品不产生事件（物品未变）；垫片新增 `hosihikari_endstone_item_frame_read`、`hosihikari_endstone_actor_equipment_read`、`hosihikari_endstone_entity_container_last_error`。Proton 实机冒烟已验证盔甲架装备（`Added` slot 3）、展示框放入/punch 取出/旋转/破坏（`Facing=WEST`）、容器 slot 0/3 与死亡实体元数据；盔甲架破坏与展示框依附方块移除尚未覆盖。LL 与自持 Bedrock 暂未发布该事件；可取消/写回与 Drop/Pickup 槽位、`Inventory*`/`CraftItem` 仍未做。
  - 已落地（2026-12-25 第一批，Capabilities #61 `95f2ac4e` + #62 `af1b7389`；垫片 EndstoneBinding #20 `4a1fb3c1`、BedrockBinding #69 `5124ccb1`；HostingShim #108 `cc2a2616` + #109 `8631bada`）：
    - 新增不可变 `ItemMetaSnapshot`（`Data`、`DisplayName`、`Lore` 只读拷贝，`Empty`）；`PlayerDropItemEvent`/`PlayerPickupItemEvent` 构造末尾追加可选参数 `meta`/`slot`（默认 `Empty`/`-1`），`ContainerTransactionEvent` 追加可选 `playerSlot`/`meta`（默认 `-1`/`Empty`）。Endstone 适配器从 `ItemStack.Data`/`ItemMeta`（owned 克隆，读取后释放）填 Drop/Pickup 的 `Meta`，槽位 `-1`；LL 拾取从 `ItemStackBase` 的 `getAuxValue()`/`getCustomName()`/`getCustomLore()` 填 `Meta`，`favoredSlot()` 指针读出非负目标槽提示（无效归一 `-1`），LL 仍无 Drop；自持 Bedrock 事件桥升 v6（488 字节，尾部追加 `item_data`/`item_slot`/`item_display_name`/`item_lore`，lore 为 JSON 字符串数组，v5 仍接受并回退默认）。
    - 新增四个观察态契约：`InventoryOpenEvent`、`InventoryCloseEvent`、`InventoryClickEvent`（玩家物品栏逐槽变化，非原始点击包）、`CraftItemEvent`；Endstone 适配器经新 `EndstoneInventoryService` / `EndstoneInventoryBridge`（shim 导出 `hosihikari_endstone_inventory_attach/_detach/_last_error`，记录 v1 / 152 字节）接入，按玩家 name/xuid 记住最近 open 容器供 close 使用，方块容器 `ContainerType` 走现有方块查询、实体容器带 `EntityId`（玩家自己打开背包/合成界面时 BDS `container_type=-1`，`EntityId` 归 0），槽位为负/未知 kind/回调异常均记日志吞掉，旧 shim 缺导出时软失败不影响既有事件。shim 导出已随 EndstoneBinding #20 落地（挂钩 `ScriptPlayerGameplayHandler::handleEvent1` 链并调用原 Endstone 处理器）；attach 经 `ServerExecutor.Post` 延后到首个 tick，避开 `onEnable` 时 `server.getLevel()` 尚为空的问题（#62）。
    - Endstone 容器桥兼容 v3（160 字节，尾部追加 `player_slot`/`item_data`/`item_display_name`/`item_lore`），v2（120 字节）仍接受并回退 `PlayerSlot=-1`/空 Meta。Proton 真服冒烟（Endstone 0.11.16 + BDS 1.26.65.1，正式载荷 `Extension.Event.Endstone.dll 41b465d1…`）14/15 PASS：开箱/关箱（方块坐标、`minecraft:chest`、close 记住最近 open）、玩家物品栏 CLICK（give/clear、合成消耗与产物）、背包/合成台屏幕 open、容器 v3 `playerSlot=0` 与 `metaName=[Smoke Gem]`、Drop/Pickup（`item_stack_request drop` + 生存自动拾取）`slot=-1` 与 `metaName=[Smoke Gem]` 均通过；服务端 NBT 用 anvil `item_stack_request` 重命名获得（BDS 1.26.65 `/give` legacy 组件不支持 lore，实机 `metaLore=[]`，JSON lore 解码由单测覆盖）。
    - 实机缺口：BDS 1.26.65 在现代 `item_stack_request` 合成（2x2 inventory 与 3x3 crafting_table 均成功）及 legacy `crafting_event` 路径均未从 `PlayerGameplayEvent<void>` 发出 `PlayerCraftRecipeAfterEvent`（`inventory_trace` 仅有合成库存变化的 CLICK，无 kind=3），`CraftItemEvent` 契约/适配器保留并单测，暂标实机缺口；替代挂钩或载体补齐留待 M1.2-b。`ContainerTransactionEvent` 的可取消/写回与事务级动作列表见下条 M1.2-b。
    - 已落地（2026-12-28 M1.2-b，Capabilities PR #64 + EndstoneBinding PR #21；正式载荷 `Extension.Event.Endstone.dll a9c8b1a1…`、`Extension.Event.dll cd45a97d…`、Shim `4f8c3c3f…`）：新增执行前事务级可取消契约 `ContainerTransactionChangingEvent : CancellableExtensionEvent`（`Player`/`World`/`X`/`Y`/`Z`/`ContainerType` 与 `Changes`）及 `ContainerTransactionChange`（`Slot`/`PlayerSlot`/`ItemType`/`Action`/`Meta`，`Amount` 可替换为写回数量）；`Cancel()` 取消整笔事务，成功后仍按原语义逐栈发布 `ContainerTransactionEvent`。Endstone 容器桥记录升 v4（执行前事务记录 104 字节 + 变更数组项 80 字节，沿用 `hosihikari_endstone_container_attach/_detach/_last_error` 导出，按记录 version/size 区分；旧 shim 只有 v3 时自动退化为仅成功观察事件）。垫片在 `executeFull` 前回调，按决策跳过原函数返回 `InventoryTransactionError::ApiDenied` 取消，或按新数量改写容器/唯一配对玩家动作后执行（配对不唯一或超量时忽略写回并按原量执行）。Proton 真服冒烟（Endstone 0.11.16 + BDS 1.26.65.1）24 PASS + 1 SKIP：取消整组 bread×3 存入（玩家仍 3、箱子空、无成功事件、无幽灵）；一次两动作事务写回 golden_apple×3→2、diamond×4→1，ChangingEvent 两变更顺序与槽位/玩家槽位/元数据正确，成功后事件报实际量 2/1，resync 双侧一致；原 16 项回归全过，CraftItem 仍 1 SKIP（1.26.65 不发）。写回本批仅支持 `Amount`，`ItemType`/`Meta` 替换留后续物品契约批次；LL 与自持 Bedrock 仍未发布该事件。
    - 已落地（2026-12-29 M1.2-c，Capabilities #66 `0934d426` + #67；LeviLaminaBinding #6 `71bc79d0`；BedrockBinding #70 `ed0eea7f` + #71 `8f6ce1a8`）：LL 新增独立原生 drop 桥（`hosihikari_levilamina_drop_attach/_detach/_last_error`，32 字节 v1 记录；detour `Player::$drop`），LL 适配器发布可取消 `PlayerDropItemEvent`（元数据从借用投影 `ItemStack` 读取，`Slot=-1`，`Cancel()` 使 detour 返回 false 跳过原掉落；旧 shim 缺导出只 warning 软失败，停组件先停 drop 服务排空回调）。自持 Bedrock 新增独立容器桥 v7（`hosihikari_bedrock_container_attach/_detach/_last_error`，沿用 Endstone 容器桥布局：执行前事务记录 version 4 / 104 字节 + 变更项 80 字节，成功后逐栈记录 version 3 / 160 字节；双 detour：legacy `InventoryTransaction::executeFull`（取消跳过原函数返回 `ApiDenied`(8)）与现代 `ItemStackRequestActionHandler::handleRequestAction`（Win RVA 26498048 / Linux 110600624，take/place/swap 支持，ISR `request_id` 须负奇数；取消返回 `ItemStackNetResult::Error`，`write_amount` 改写 action 数量），`write_amount` 超量/不可配对忽略并按原量执行；容器坐标/ID/类型从打开的 `ContainerManagerModel` 读，读不到归一 0/空）；Capabilities Bedrock 适配器发布 `ContainerTransactionChangingEvent` 与 `ContainerTransactionEvent`，`ContainerType` 经 `Actor.Borrow(player).getDimensionBlockSource().getBlock(x,y,z).getName().getString()` 解析（无方块或读取失败退空串），回调异常记录并恢复默认决策，旧 shim 缺导出软失败不影响既有事件。验证：Capabilities 单测与格式检查通过；LL 桥实机探针（LL 26.60.14 / BDS 1.26.60.6）验证 attach 单属主/幂等、detach 排空、32 字节 v1 记录、取消跳过原函数（临时 forward 计数 delta 0）与默认转发一次（delta 1）、detach 后不再回调；运行时 PreLoader 缺失的投影方法（`getCustomName`/`getNameTag` 等）在回调内抛 `SEHException`，适配器逐字段回退默认值（`mCount`/`getAuxValue`/`getTypeName`/`getRealName` 正常）；探针里 `bedrock-protocol` 客户端的 `player_action`/`item_stack_request` 掉落包未走到 `Player::$drop`，真实客户端 Q 包路径待实机确认。Bedrock 容器桥以 1.21.3 布局静态断言编译通过、双 detour attach/单属主/幂等探针通过；自持 1.21.3 实机探针（箱子 0,100,0）验证现代 ISR 存入/取出 V4+V3（slot0/pslot0/amount5/diamond、has_block1/cid2/ctype0）、取消写回（response `status:error`、无 V3、后续同 `stack_id` 请求完整存入 5 无幽灵）、`write_amount=2` 存/取均实际移动 2（response 与 V3 都报 2）、`write_amount=9` 超量忽略移动 5；限制：ISR 多动作请求/光标槽/非 take|place|swap 动作暂按缺口，legacy `executeFull` 仅 attach 探针、未单独实机验事务。剩余缺口：LL `ContainerTransactionEvent`/`ContainerTransactionChangingEvent` 未发布（26.60.14 头无 `executeFull`，候选入口待探针），Bedrock 与 LL 的 `InventoryOpenEvent`/`InventoryCloseEvent`/`InventoryClickEvent`/`CraftItemEvent` 未发布，`EntityContainerTransactionEvent` 仍仅 Endstone；Bedrock 容器桥的 `executeFull` 路径覆盖与限制见矩阵。
    - 旁注（2026-12-29）：EndstoneBinding #22 `979abba3` 已按 Endstone 0.11.15 / BDS 1.26.60 重新生成绑定（Interop `0.11.15-r0`；`Button.setIcon(string)`、`ModalForm.getControls()` 变为 `Variant_27d5b872[]`；容器桥 Win 兼容 BDS 1.26.60/1.26.65 的 `executeFull` RVA），Capabilities 与 Idiomatic 的 Endstone 包版本随之对齐到 `0.11.15-r0`，源码编译通过；Proton 实机冒烟记录仍来自 0.11.16 + BDS 1.26.65.1。
- [ ] **M1.3 实体、方块、世界与服务器事件**
  - 实体：`EntitySpawn`、`EntityRemove`、`EntityExplode`、`EntityKnockback`、`EntityTeleport`。
  - 方块：`BlockCook`、`BlockGrow`、`BlockForm`、`BlockExplode`、`BlockPistonExtend/Retract`、`LeavesDecay`。
  - 世界/服务器：`ChunkLoad`、`ChunkUnload`、`WeatherChange`、`ThunderChange`、`ServerCommand`、`ServerLoad`、`ServerListPing`、`PluginEnable`、`PluginDisable`、`MapInitialize`、`PacketSend`、`PacketReceive`。
  - 已落地（2026-12-30 M1.3 第一批，Capabilities #71；Binding.Idiomatic #37；LeviLaminaBinding #7（同步合并 #8，main `5a1403f`）；BedrockBinding #72（v1.21.3 `8749ea92`））：新增四个契约：可取消 `EntitySpawnEvent`、观察态 `EntityRemoveEvent`、可取消 `EntityExplodeEvent` 与可取消 `BlockExplodeEvent`（`EntityType`/`EntityId`/`World`/`X`/`Y`/`Z`，`BlockExplodeEvent` 另带爆炸位置方块快照 `BlockType`/`BlockStates`/`BlockStatesJson`；本批不带受影响方块列表）。Endstone 注册 `ActorSpawnEvent`/`ActorExplodeEvent`/`BlockExplodeEvent` 并复用 `ActorRemoveEvent`（仅非玩家，与死亡兜底共用监听；spawn/explode 取消写回原生；ActorExplode 位置取事件位置并回退 actor 位置；BlockExplode 取爆炸位置处方块快照），Idiomatic 新增 `ActorSpawnEvent`/`ActorExplodeEvent`/`BlockExplodeEvent` 包装与 `Event.AsActorSpawn/AsActorExplode/AsBlockExplode`。LL 发布 `EntitySpawnEvent` 走 loader `SpawningMobEvent`（仅 mob spawn 路径，`EntityType` 经 shim `hosihikari_levilamina_entity_identifier_name` 读取，`EntityId` 为 0，取消写回 loader 可取消事件；`/summon` 绕过该路径）；`EntityRemoveEvent`/`EntityExplodeEvent`/`BlockExplodeEvent` 走 shim 新增 `entity_bridge`（`hosihikari_levilamina_entity_attach/_detach/_last_error`，112 字节 v1 记录 kinds 10–13）：detour `Actor::$remove`（仅非玩家、仅观察）与 `Level::$explode` 九个参数和 `Explosion&` 两个重载（source 非空→EntityExplode，空→BlockExplode 并在坐标读方块；取消返回 false 跳过原函数，线程局部深度守卫抑制嵌套重复），旧 shim 缺导出软失败。自持 Bedrock `event_bridge` 升 v7（496 字节，尾部 `entity_id`@488，kinds 10–13；旧 kinds 0–9 仍写 v6/488 字节）：`Spawner::spawnMob`→EntitySpawn（取消返回 null）、`Actor::remove`→EntityRemove（仅非玩家、allow-only）、`Level::explode`→EntityExplode/BlockExplode（source 分支与位置方块快照，取消返回 false）；适配器要求新 kind 为 v7 并继续接受 v1–v6 旧记录。验证：Capabilities/Idiomatic 单测与格式检查通过；LL 原生探针（26.60.14 / BDS 1.26.60.6）覆盖 112 字节记录、`Actor::$remove`、`Level::explode` 两重载、取消抑制与 `SpawningMobEvent` 的 identifier/pos/world/取消，`/summon` 不触发 `SpawningMobEvent` 为已知覆盖缺口；Bedrock 1.21.3.01 探针覆盖 `/summon` TNT 的 kind 12/11 与实体字段、取消 kind 12 保留邻近僵尸、取消 kind 13 保留石头、注入 `Spawner::spawnMob` 验证 kind 10 取消不生成，null-source `block_explode` 仅探针注入（无控制台原生触发），玩家移除跳过未在无客户端探针中实测；Endstone 四事件经 Proton 在 M1.3 正式载荷（Capabilities `39a552a4` / Idiomatic `eee11a74` / EndstoneBinding `979abba3`）上实机冒烟通过 17 PASS / 0 FAIL：`/summon` zombie/armor_stand/TNT 的 spawn 字段与取消、`/kill` remove 字段且玩家不过滤出 remove、普通/取消 TNT 的 explode 字段与取消写回（目标方块保留）、充能重生锚的 block explode 普通/取消（cancel 写回且取消后目标 dirt 保留）；实测充能重生锚触发 `BlockExplodeEvent` 时爆炸位置处方块已被消耗为 air（`type=minecraft:air`、states 为空），冒烟按实测值断言，取消仍有效；共享 BDS 部署同载荷后 delivery smoke 74 PASS / 0 FAIL。剩余 M1.3：`EntityKnockback`、`EntityTeleport`、`BlockCook`、`BlockGrow`、`BlockForm`、`BlockPistonExtend/Retract`、`LeavesDecay` 与世界/服务器事件留后续（Endstone 0.11.15 头/Interop 有 BlockGrow/BlockForm 但 runtime 无触发点，记缺口；爆炸受影响方块列表本批暂缓）。
  - 已落地（2026-12-31 M1.3 第二批托管侧，Capabilities #74；Binding.Idiomatic #38 `3a7f146f`；LL/Bedrock 原生桥待 generator）：新增可取消 `EntityKnockbackEvent`（`EntityType`/`EntityId`/`World`/`X`/`Y`/`Z`、可空来源实体 `SourceEntityType`/`SourceEntityId`、只读 `System.Numerics.Vector3 Knockback` 快照；取消阻止/清零击退，向量写回本批未暴露）与可取消 `EntityTeleportEvent`（`EntityType`/`EntityId`、可写 `PlayerLocation From`/`To`；仅非玩家 Actor，取消保持原位，替换目的地写回 xyz，rotation/世界名写回不保证）。Endstone 注册 `ActorKnockbackEvent`/`ActorTeleportEvent`，发布两契约并写回 cancel 与替换的 From/To；Idiomatic 新增 `ActorKnockbackEvent`/`ActorTeleportEvent` 包装与 `Event.AsActorKnockback/AsActorTeleport`。LL 托管适配器把既有 `entity_bridge` 扩展到 v2（192 字节；旧 kinds 10–13 仍接受 v1/112 字节；尾部 +112 `source_entity_id`、+120 `source_entity_type`、+136/140/144 `knockback_x/y/z`、+148..164 `from_x/y/z/yaw/pitch`、+168..184 `to_x/y/z/yaw/pitch`；kinds 14=EntityKnockback、15=EntityTeleport），取消写回 `cancel`、teleport 目的地写回 `to_*`；原生 shim 的 `Mob::knockback` 与非玩家 `Actor::teleportTo` hooks 及探针待 generator。自持 Bedrock 托管适配器把 `event_bridge` 升 v8（576 字节；旧 kinds 0–9 仍 v6/488，10–13 仍 v7/496；尾部 +496 `source_entity_id`、+504 `source_entity_type`、+520/524/528 `knockback_x/y/z`、+532..548 `from_x/y/z/yaw/pitch`、+552..568 `to_x/y/z/yaw/pitch`；kinds 14=EntityKnockback、15=EntityTeleport），取消写回 `action=cancel`、teleport 目的地写回 `to_*`；v8 hooks 与探针待 generator。验证：Capabilities/Idiomatic 构建、单测（契约、v2/v8 布局与旧记录 offset 不变、解码/写回/取消/替换/旧版本兼容）与格式检查通过；Endstone 两事件经 Proton 在 M1.3b 正式载荷（Capabilities `202939c6` / Idiomatic `3a7f146f` / EndstoneBinding `979abba3`）上实机冒烟 29 PASS / 0 FAIL（原四事件 17 项回归 + Knockback 6 项 + Teleport 6 项）：Knockback 以 bot 近战 `item_use_on_entity action_type=attack` 触发僵尸受击（`/damage ... entity_attack` 造成伤害但不触发 `ActorKnockbackEvent`，记触发缺口），字段含 entity/source id/type、world/坐标与向量（实测 vy 0.4784、水平约 ±0.27 逐次微波动），取消写回后僵尸留在出生格（未取消离开且存活）；Teleport `/tp` cow 字段含 From/To xyz+yaw+pitch（整数 `/tp` 落方块中心 +0.5），取消写回牛留在原位，替换 To=(-84,101,14,yaw=123.5,pitch=37.5) 后牛精确落到 `(-84,101,14)`，From yaw/pitch 仍为自身朝向（不应用替换 rotation，符合契约）；共享 BDS delivery smoke（同载荷）74 PASS / 0 FAIL。LL/Bedrock 原生 v2/v8 hooks、探针与托管实机尚未完成（generator handoff），矩阵如实标缺口。剩余 M1.3：`BlockCook`、`BlockGrow`、`BlockForm`、`BlockPistonExtend/Retract`、`LeavesDecay` 与世界/服务器事件留后续（Endstone 0.11.15 头/Interop 有 BlockGrow/BlockForm 但 runtime 无触发点，记缺口；爆炸受影响方块列表暂缓）。
  - 已落地（2026-12-31 M1.3 第三批，Capabilities #76 `3e930e56`；Binding.Idiomatic #39 `5a68a90b`；HostingShim #119 `8cc66e00`；仅 Endstone）：新增可取消 `BlockCookEvent`（`World`/`X`/`Y`/`Z`/`BlockType`/`BlockStates`/`BlockStatesJson` 与只读 `SourceItemType`/`SourceAmount`/`ResultItemType`/`ResultAmount`；Endstone 仅营火/灵魂营火 `_finishCooking` 触发；取消不生成结果且保留烹饪槽，原生 `setResult` 结果替换本批未暴露）、可取消 `BlockPistonExtendEvent`/`BlockPistonRetractEvent`（方块快照与 `Direction`；Endstone 事件方块为活塞自身，Extend 为活塞朝向、Retract 为反方向，适配器只经 `MapFace` 映射 raw Endstone `BlockFace`；取消跳过移动）与可取消 `LeavesDecayEvent`（方块快照；自然 randomTick 衰变，持久叶不触发；取消保留叶子且不掉落）。Endstone 注册并发布 `BlockCookEvent`/`BlockPistonExtendEvent`/`BlockPistonRetractEvent`/`LeavesDecayEvent` 并写回取消；Idiomatic 新增四事件借用包装与 `Event.AsBlockCook/AsBlockPistonExtend/AsBlockPistonRetract/AsLeavesDecay`（`BlockCookEvent.Source`/`Result` 为借用 `ItemStack`，Piston `Direction` 为 raw int）。LL 与自持 Bedrock 本批未发布；后续（2026-12-31 托管侧，Capabilities #78）把 LL 托管适配器扩展到 entity_bridge v3（240 字节，kinds 16-19，尾部 source/result item 快照与 piston direction）并发布四契约、写回取消，把自持 Bedrock 托管适配器扩展到 event_bridge v9（624 字节，同 kinds/字段）；原生 hooks 与探针待 generator（LL 仅 loader 观察态 `BlockChangedEvent`；Bedrock `event_bridge` v8 无对应 kinds/hooks，campfire `_finishCooking` 等入口待后续桥与探针）。验证：Capabilities/Idiomatic 构建、契约/包装单测、格式检查与 manifest 校验通过；M1.3c 正式载荷（`Projection/artifacts/endstone-payload-m13c`，Shim `cbeaa1e3`、Extension.Event.Endstone `f9aab237`、Extension.Event `3d9fd08e`、Binding.Endstone `b934cdee`、Interop `d97abb36`）部署共享 BDS 后 delivery smoke 74 PASS / 0 FAIL；Endstone 实机冒烟（Proton 会话当时不可达，由本会话临时探针在共享 BDS 正式载荷上执行）22 PASS / 0 FAIL：普通营火 BlockCook 1 次（world=Overworld、type=minecraft:campfire、states `extinguished=false;minecraft:cardinal_direction=south`、source `minecraft:beef`×1、result `minecraft:cooked_beef`×1、cancel=False），取消营火同字段 cancel=True 且连续重试 25 次；活塞 Extend 正常/取消均 `direction=East`（方块 `facing_direction=4`），Retract 正常/取消均 `direction=West`，方块检查确认正常伸出/收回移动泥土、取消伸出停在原位、取消收回停在伸出位；普通叶 decay 1 次后变 air，取消叶 cancel=True（randomtickspeed=1000 下重试 334 次）且保留 `oak_leaves`（states `persistent_bit=false;update_bit=true`）。仅普通营火、普通/粘性活塞与橡树叶实机覆盖；灵魂营火/其他叶型/持久叶未单独覆盖。当时剩余 M1.3：`BlockGrow`、`BlockForm`（Endstone 0.11.15 头/Interop 有但 runtime 无触发点）、世界/服务器事件，以及四方块事件的 LL/Bedrock 原生 hooks 与探针（托管侧已支持）。
  - 已落地（2027-01-01 M1.3 第四批，Capabilities #79；Binding.Idiomatic #40 `918e1cd2`）：新增观察态 `ServerLoadEvent`（`ServerLoadType.Startup`/`Reload`）、可取消 `ServerCommandEvent`（`SenderName` 与可写 `Command`，本批仅控制台/DedicatedServer 来源）、观察态 `ChunkLoadEvent`/`ChunkUnloadEvent`（`World`/`ChunkX`/`ChunkZ`）、可取消 `WeatherChangeEvent`（`World`/`ToWeatherState`）与 `ThunderChangeEvent`（`World`/`ToThunderState`）。Endstone 注册并发布全部六事件（chunk load/unload 连接器；weather/thunder 取消写回；server command 控制台原文含前导 `/` 与尾部空格、改写 `Command` 写回后派发、取消在派发前返回）；Idiomatic 新增 `Chunk`/`ServerLoadType`/`ServerLoadEvent`/`ChunkLoadEvent`/`ChunkUnloadEvent`/`WeatherChangeEvent`/`ThunderChangeEvent`/`ServerCommandEvent` 包装与 `Event.AsChunkLoad/AsChunkUnload/AsWeatherChange/AsThunderChange/AsServerLoad/AsServerCommand`。LL 监听 `ServerStartedEvent` 发布 `ServerLoadEvent(Startup)`（loader 无 reload 入口），并在 `ExecutingCommandEvent` 的 `DedicatedServer` origin 发布 `ServerCommandEvent("Server", command)` 且写回改写与取消；LL 编译/单测通过，实机验证待做，四个世界事件 LL 无 loader 入口留缺口。自持 Bedrock `event_bridge` v9 无对应 kinds/hooks，留缺口。验证：Capabilities/Idiomatic 构建、契约/包装/映射单测与格式检查通过；Endstone 临时探针在 M1.3d 载荷（`Projection/artifacts/endstone-payload-m13d`）上 19 PASS / 0 FAIL：启动时 `ServerLoadEvent(Startup)` 一次；`/tickingarea add/remove` 触发 chunk 100/100 与 200/200 的 load，remove 后 200/200 收到 unload；首次 `/weather rain` 与 `/weather thunder` 取消写回，重复命令再次触发后放行，`/weather clear` 收到 false 转换；控制台每条命令 `SenderName=Server`，被改写 `setblock` 实际放下 `gold_block`，被取消 `setblock` 保持 `air`（Reload 未实机触发，仅单测）；共享 BDS delivery smoke 74 PASS / 0 FAIL。剩余 M1.3：`BlockGrow`、`BlockForm`（Endstone 0.11.15 头/Interop 有但 runtime 无触发点）、`ServerListPing`/`MapInitialize`/`PluginEnable`/`PluginDisable`/`PacketSend`/`PacketReceive`，以及 M1.3c 四方块事件与 M1.3d 服务器/世界事件的 LL/Bedrock 原生 hooks 与探针。
  - 已落地（2027-01-01 M1.3 第五批，Capabilities #80 `5046fa4a`；Binding.Idiomatic #41 `8783b81c`；仅 Endstone）：新增可取消 `ServerListPingEvent`（可写 `Motd`/`NumPlayers`/`MaxPlayers`/`LevelName`/`MinecraftVersionNetwork`/`GameMode`，只读 `NetworkProtocolVersion`/`ServerGuid`/`LocalPort`/`LocalPortV6`；空值与未知枚举校验，取消抑制 ping 响应）、观察态 `MapInitializeEvent`（`MapId`/`World`/`Scale`/`CenterX`/`CenterZ`/`Locked`/`UnlimitedTracking`/`IsVirtual`）、观察态 `PluginEnableEvent`/`PluginDisableEvent`（`PluginName`）与可取消 `PacketReceiveEvent`/`PacketSendEvent`（`IPlayerView? Player` 登录前为空、`PacketId`、只读字符串 `Payload` 不含包头；本批不回写 payload）。Endstone 注册 `ServerListPingEvent`/`MapInitializeEvent`/`PluginEnableEvent`/`PluginDisableEvent` 并扩展现有 `PacketSendEvent`/`PacketReceiveEvent` 监听：ping 可写字段变化写回原生、取消写回；map/plugin 仅观察；packet 每包发布并写回取消，告示牌桥仅在未取消时运行；新增契约→Endstone `GameMode` 反向映射辅助。Idiomatic 新增 `MapView`/`MapInitializeEvent`/`ServerListPingEvent`/`PluginEnableEvent`/`PluginDisableEvent` 借用包装与 `Event.AsServerListPing/AsMapInitialize/AsPluginEnable/AsPluginDisable`，并让 `Player.SendMap` 经 `MapView` 包装；既有 packet 包装复用。LL 与自持 Bedrock 无对应 loader/bridge 事件，留缺口。验证：Capabilities/Idiomatic 构建、契约/包装/映射单测与格式检查通过；M1.3e 正式载荷（`Projection/artifacts/endstone-payload-m13e`）部署共享 BDS 后 delivery smoke 74 PASS / 0 FAIL；Endstone 临时探针在正式载荷上 27 PASS / 0 FAIL：NetherNet `getMetadata` 每次 `bedrock.ping` 客户端发两次元数据请求，取消第一个 ping 客户端的两次请求后客户端超时，第二个 ping 响应带回改写后的 motd `M13E-PONG`、人数 11/77、关卡名 `m13e-level` 与游戏模式 creative（协议 2225、GUID 非空、LocalPort/LocalPortV6 实测为 0）；`createMap` 对 Overworld 返回 scale 3 新地图并触发同 id 的 `MapInitializeEvent`（world=/scale/centerX/centerZ/locked/unlimited/virtual 与返回 MapView 一致；同批还触发周边 scale 4..0 的地图初始化）；通过 `PluginManager` 禁用再启用 helper `m13e_helper` 分别收到 `PluginDisableEvent` 与 `PluginEnableEvent`（启动时观察到 `m13e_probe`/`proton`/`m13e_helper`/`delivery_probe` 的 enable 事件）；bot `M13EBot` 的聊天标记事件带非空 player、正数 packetId（实测 9）与含标记的字符串 payload，取消入站 `M13E-CANCEL-IN-1` 未广播、放行 `M13E-ALLOW-IN-1` 收到，取消出站 `M13E-CANCEL-OUT-1` 被丢弃、放行 `M13E-ALLOW-OUT-1` 收到；登录期包事件 player 为 null。剩余 M1.3：`BlockGrow`/`BlockForm`（Endstone 0.11.15 runtime 仍无触发点；0.11.18 仅新增 liquid_block `BlockFormEvent` hook）、M1.3c/M1.3d 与 M1.3e 事件的 LL/Bedrock 原生 hooks 与探针。
- [~] **M1.4 现有事件载荷补齐**
  - `PlayerInteractEvent`：BlockFace、手持 ItemType/ItemStack、点击位置。（已落地 `BlockFace`、方块局部 `ClickedPosition`、`HasItem`/`ItemType` 三载体适配：自持 Bedrock 用 `event_bridge` 版本 3 尾字段与 `player_interact` 的 `item_type`，Endstone 走 `getItem()` owned 投影；ItemStack 对象本身（数量/数据/元数据）尚未进契约。）
  - `BlockBreakEvent` / `BlockPlaceEvent`：工具/手持物已落地三载体（`HasItem`/`ItemType`：Endstone 读主手、LL 读 `getCarriedItem()`、自持 Bedrock 用 `event_bridge` 的 `item_type`）；`BlockPlaceEvent` 的被替换/依附方块快照（`ReplacedBlock`/`AgainstBlock`）已进契约（Endstone 走 `BlockReplaced`/`BlockAgainst`，LL 查 block source 与点击面邻居，自持 Bedrock 走 `event_bridge` v4：392 字节，按 `checkBlockPermissions` 的点击位置、`face` 与可替换方块语义换算放置位置与依附方块）；掉落物/经验三载体事件都没有入口，明确不支持。
  - `EntityDeathEvent`：观察态——三载体死亡事件均不可取消，且都不暴露掉落物/经验，契约不加这些字段。新增 `KillerEntityType`/`KillerEntityId`（归因实体优先、直接伤害实体兜底：Endstone 取 `DamageSource.Actor`/`DamagingActor` 的 `Type`/`Id`，LL 取 `ActorDamageSource` 的实体 id 与 `ActorType` 映射表，自持 Bedrock 走 `event_bridge` v5：448 字节）与 `DeathMessage`/`DeathMessageParameters`（未翻译的字面文本或翻译键+参数顺序：Endstone 读 `PlayerDeathEvent.getDeathMessage()`，自持 Bedrock v5 读 `ActorDamageSource.getDeathMessage()` 并以 JSON 字符串数组传参数；LL 的 pair 返回仍是 Obsolete stub，两字段留空）。`DamageType` 三载体已对齐同一套 snake_case（Bedrock 1.21.3 枚举止于 `all`，没有 `mace_smash`）。切片 16 追加实体元数据 `EntityId`/`CustomName`/`CustomNameVisible`（尾追加可选参数，默认 `0`/空/`false`）：Endstone 从死亡 actor 读 `Id`、`getNameTag()` 与 `IsNameTagAlwaysVisible`（Idiomatic `Actor` 已折叠名牌可见性属性）；LL 与自持 Bedrock 暂留默认值并在契约文档写明。随后追加 `Equipment`（尾追加可选参数 `EntityEquipmentSnapshot(Slot, ItemType, Amount)` 列表，默认空）：Endstone 对 `minecraft:armor_stand` 在死亡/移除时读取六槽（脚 0/腿 1/胸 2/头 3/主手 4/副手 5）并只列出占用槽，`ActorRemoveEvent` 同时为 `minecraft:armor_stand` 兜底（该实体继承 `Mob`，且 `/kill` 时血量不为 0，因此盔甲架不论 Mob 视图或血量都发布；Bedrock 在移除前已清空装备，故发布器缓存交互/变更/受伤与每次玩家或控制台命令前的实时扫描快照，移除时实时读为空则回退缓存；`/kill` 与 punch 破坏可发 `EntityDeathEvent`）；LL 与自持 Bedrock 留空列表。`EntityContainerTransactionEvent` 同为切片 16 落地，Endstone 专用。
  - `PlayerInteractActorEvent`：可取消（取消即跳过原版实体交互）——Endstone 走原生 `PlayerInteractActorEvent`（`ScriptPlayerGameplayHandler` 在 `PlayerInteractWithEntityBeforeEvent` 触发），携带 `Player`、`ActorType`/`ActorId`/`ActorRuntimeId`、`World` 与实体方块坐标 `X`/`Y`/`Z`，并扩展主手物品（`HasItem`/`ItemType`）与交互前状态（`IsSheared`/`IsLeashed`）；配套观察态 `PlayerInteractActorAfterEvent`（`PlayerInteractActorAction`：`Generic`/`Shear`/`Leash`/`Unleash`，按交互前后状态推断，经两次 Post 延后到 `Level::tick` 应用状态之后的下一个 heartbeat 发布）与 `PlayerSignEditEvent`（`SignFace`：`Front`/`Back`，`Lines` 固定 4 行快照）契约已落盘，Idiomatic 增加 `Actor.IsSheared`/`IsLeashed`、`PlayerInteractActorEvent.Item`/`ItemType`、`Signs.TryRead`/`Signs.TryWrite`/`SignText`/`SignDecoration`（`SignText.Decoration` 及 `FrontColor`/`BackColor`/`FrontGlowing`/`BackGlowing`/`Waxed`；旧 6 参 `TryWrite` 只写文字保留装饰，新 7 参重载同时写文字与装饰）与 `PacketReceiveEvent`/`PacketSendEvent` 包装。Endstone 适配器与发布器已接线（shim 导出 `hosihikari_endstone_actor_state`、`hosihikari_endstone_sign_read`、`hosihikari_endstone_sign_write`、`hosihikari_endstone_sign_read_decoration`、`hosihikari_endstone_sign_write_decoration`、`hosihikari_endstone_sign_open_packet`、`hosihikari_endstone_sign_edit_packet`），已通过 Proton 切片 15 真服冒烟（正式载荷 97/97，覆盖剪毛/拴绳分类与告示牌读取/编辑）、切片 18 真服冒烟（115/115，覆盖 `Signs.TryWrite` 双面回滚/还原并保留另一面）与切片 21 真服冒烟（125/125，覆盖 `Signs.TryRead`/`TryWrite` 颜色/发光/蜡封装饰读写、`a:sign` 回滚/恢复文本与装饰往返及切片 18 文本回滚回归）；LL 与自持 Bedrock 当前没有对应事件投影，契约先只在 Endstone 可用。
  - `PlayerCommandEvent`：`Command` 已是各载体的原始命令行（含参数，未归一化前导 `/`），本次评估来源事件：Endstone 对 DedicatedServer 控制台有原生 `ServerCommandEvent`（未投影）、命令方块走原路由无事件；LL `ExecutingCommandEvent` 覆盖所有 origin，但适配器只发 Player，控制台/命令方块未投影；自持 Bedrock detour 只拦 Player origin，其余直接转发。三载体都不发控制台/命令方块事件契约，保持只读评估记录。
  - `PlayerChatEvent`：新增可写 `Format`（`{0}` 玩家名、`{1}` 消息）与只读 `Recipients`（按序 `IPlayerView` 拷贝）。仅 Endstone 原生暴露两者：`Format` 经 `setFormat` 写回，Endstone 0.11.16 在 format 变化时自行格式化并发送给接收者（绕过广播比较 quirk）；`Recipients` 来自 `getRecipients()` 的玩家指针集合（无显式目标时为全部在线玩家）。LL 与自持 Bedrock 只暴露消息，两字段留空；前缀/后缀与频道三载体都未暴露，未进契约。
- [ ] **M1.5 三载体对齐修复（快速项）**
  - LL：`PlayerDropItemEvent`（M1.2-c 已由原生 drop 桥发布）；`PlayerInteractEvent` 补左键/空气动作；`BlockStates` 补枚举或明确降级策略（依赖投影/Idiomatic）。
  - Endstone：追平 0.11.16 聊天改写广播限制（记录或升级到含修复的 Endstone 版本）。
  - Bedrock：v2 钩子（break/place/interact/command/death/drop/pickup）实机冒烟；LL 新事件实机冒烟。
  - 验收：矩阵里每个事件标明“已验证 / 仅契约 / 载体不可用”，不再出现只有映射单测却与已验证同格的情况。

### M2 玩家与权限基础契约（P0）

目标：插件在回调之外也能稳定拿到玩家、查询在线玩家并执行常用玩家操作；权限不再只服务于命令注册。

- [ ] **M2.1 玩家生命周期与句柄设计**
  - 设计并决定 `IPlayerView` 是否可保存，或新增 `IPlayerHandle` / snapshot；明确离线、退服、玩家包装失效的语义。
  - 新增 `IPlayerService`：按名字/Xuid/UUID 查找在线玩家、在线列表、全部玩家、离线玩家（按载体支持）、广播。
- [ ] **M2.2 玩家能力扩展**
  - 基础：唯一 ID、世界/位置/朝向、生命/最大生命、游戏模式（读/写）、权限/OP 查询、延迟 ping（按载体）、locale。
  - 操作：传送、踢出、发送标题/副标题/动作栏、设置游戏模式、发送消息（已部分有 `SendMessage`）。
  - 只读属性按载体能力矩阵标注；写操作在服务器线程调用并在文档说明。
- [ ] **M2.3 权限服务**
  - 新增 `IPermissionService`：任意权限节点检查、登记/注销节点（按载体）、默认权限、OP/权限等级读写、命令发送者权限统一走该服务。
- [ ] **M2.4 三载体适配与 Idiomatic 前置**
  - Endstone：Server/Player/OfflinePlayer/Permission 相关包装与垫片补齐。
  - LL：Player/Actor/Level 等 Idiomatic 包装补齐后再接适配器。
  - 自持 Bedrock：Player/Level 包装与挂接点补齐。
  - 验收：三载体的查询、传送、踢出、权限检查实机冒烟；不可用能力抛 `CarrierCapabilityUnavailableException`。

### M3 世界/方块/实体/物品/库存（P0/P1）

目标：补齐 Paper / PM-MP / Nukkit 日常插件最常用的游戏对象读写面，并把容器库存能力从 Endstone 专用升为通用契约。

- [ ] **M3.1 世界/维度/方块/方块状态**
  - 新增世界/维度契约：维度名（统一为 `Overworld`/`Nether`/`TheEnd` 或显式映射）、方块坐标、区块坐标。
  - 方块读写：取方块类型与状态、设置方块类型/状态、读取方块实体/容器（按载体能力）、时间/天气/难度/游戏规则（按载体）。
  - 区块：已加载判断、加载/卸载（按载体）、区块坐标。
- [ ] **M3.2 实体契约**
  - 实体句柄/快照：类型、唯一 ID、位置/世界、生命/最大生命、名称、是否玩家、实体属性/效果（按载体）。
  - 操作：生成实体、移除、传送、受伤/治疗（按载体）、骑乘/乘客（按载体）。
- [ ] **M3.3 物品与库存契约**
  - `ItemStack`：类型 ID、数量、数据值/元数据（BOOL/INT/STRING/LIST/COMPOUND 等，按载体）、附魔/耐久/显示名/lore/自定义模型（能投影多少做多少）。
  - 物品栏：内容读取/快照、添加/移除/清空/设置槽位、玩家物品栏/盔甲/副手/快捷栏/光标（按载体）。
  - 配方/合成：配方查询、合成结果事件（可与 M1.2 合并交付）。
- [ ] **M3.4 通用容器库存服务**
  - 把 `BlockInventories.Add/Remove(world, x, y, z, itemType, amount)` 提升为跨载体能力契约（如 `IBlockInventoryService`）；LL/Bedrock 通过垫片或原生入口补齐。
  - 明确容器不存在/非容器返回 0、未知世界抛异常、部分应用返回实际变动数、不触发玩家容器事件等既有语义。
- [ ] **M3.5 Idiomatic 底层补齐批次**
  - Endstone：Inventory、PlayerInventory、ItemFactory、ItemMeta 系列、Recipe、BossBar、Scoreboard、PluginManager、Scheduler、BanList、Chunk、Attribute/Effect/Enchantment 等（按契约需要逐个补，不追求一次全包）。
  - LL：Player、Mob/Actor、Level、Block、ItemStack、Inventory 包装（当前只有 6 个服务/表单/Hook 类型）。
  - 自持 Bedrock：Player、Level、Block、Entity、ItemStack、Inventory 包装或等价最小集（当前只有 10 个值类型）。
  - 验收：每个读写能力有对应载体单测 + 至少一次实机冒烟；所有权和线程语义写进 XML 文档与矩阵。

### M4 命令/调度/表单深度（P1）

目标：把现有五域从“可用骨架”补到接近同生态插件体验；不新增六套完整 API。

- [ ] **M4.1 命令**
  - 参数类型扩展：枚举/固定选项、实体选择器、BlockPos、Vec3、Rotation、ItemStack、Gamemode、时间、目标/计分项；至少先落地选项、选择器、坐标/朝向、Gamemode。
  - 补全与建议：静态/动态 Tab 建议（按载体能力），参数校验错误回显。
  - 命令组织：别名、子命令/重载树、权限节点（端到端应用到载体），注销/重映射（LL `clear()` stub、Endstone 进程级需垫片方案）。
  - Flags 三载体一致生效；`Message` 在 LL/Bedrock 落地；回复支持富文本/本地化/结构化结果。
- [ ] **M4.2 主线程调度**
  - 服务端线程延迟一次、周期任务、取消句柄/`CancellationToken`、`Task<T>` 形式；插件卸载/停用时自动清理任务。
  - 与框架线程池 `IScheduler` 的边界写进文档；三载体实现并冒烟。
- [ ] **M4.3 表单**
  - 动作表单增加 Dropdown、Slider、StepSlider、TextInput、Toggle 五种控件及对应的结构化表单响应（不再只有按钮序号）。
  - `TryUpdate` 在 Endstone/Bedrock 落地；LL 支持更新更多字段（按钮/元素/状态，而不仅 title/content）。
  - 关闭原因枚举、无人作答超时/离场清理、图标类型/URL/图片数据；多步表单链的会话辅助或示例。
- 验收：命令新参数与 Tab 在至少一个真实客户端验证；异步任务卸载清理验证；表单控件/更新/清理三载体逐一验证或矩阵注明限制。

### M5 表现、网络、内容与持久化（P2）

目标：补齐插件生态的长尾能力；按消费方需求拆小批次，不阻塞 M1–M4。

- [ ] **M5.1 表现层**：Scoreboard/Sidebar、BossBar、Tab/玩家列表、Title/Subtitle/ActionBar（若未在 M2 完成）、Map、粒子、声音、展示实体。
- [ ] **M5.2 网络与插件消息**：原始报文发送/接收/拦截/取消/改写，plugin channel / custom payload，PacketSend/PacketReceive 事件（可与 M1.3 同步设计）。
- [ ] **M5.3 世界生成与自定义内容**：区块生成器、群系、Populator、自定义方块/物品/实体/作物/配方（优先有载体原生入口的载体；LLAPI `data` 模块、PM-MP/Nukkit/Paper 都可作参照）。
- [ ] **M5.4 富文本、i18n 与持久化**：富文本/组件消息、翻译键/本地化、PersistentDataContainer/物品 NBT/世界数据、离线玩家与封禁；经济等生态插件能力按需。
- [ ] **M5.5 配套 Idiomatic 扩展**：为 M5 所需类型补 Idiomatic 包装；生成器/垫片负责的投影与导出按角色边界切 PR。

## 4. 横向验收门禁（所有里程碑适用）

- 契约包（`Hosihikari.Extension.*`）不引用载体类型；适配器与组件按载体放在对应项目。
- 每个新增能力同时更新：契约 XML 文档、契约单测、适配器映射单测、`docs/capability-matrix.md` 单元格（区分“已验证 / 仅契约或单测 / 载体不可用及原因”）。
- 涉及真实触发、写入或原生导出的能力，必须有载体投递冒烟或 Proton 实机证据；未验证的能力不得写得像已验证。
- 能力不可用时抛 `CarrierCapabilityUnavailableException` 或文档明确的降级结果，不静默吞掉。
- 跨仓依赖（Generated Interop、Endstone/LeviLamina/Bedrock 垫片、HostingShim 钉值）按角色边界拆分并成对追平。
