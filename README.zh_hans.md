# Hosihikari Projection — 能力扩展

[English](README.md) | [简体中文](README.zh_hans.md)

面向插件作者的载体无关能力。插件按 `Hosihikari.Extension.*` 契约定型写一次，不在代码里指名载体；绑定面仍按载体分开（Design ADR-0002），本层在其上做能力抹平（Design ADR-0028）。

| 包                                      | 形态                                    | 版本                           |
| --------------------------------------- | --------------------------------------- | ------------------------------ |
| `Hosihikari.Extension.Abstractions`     | 共享契约（`IPlayerView` 等）            | 0.1.0                          |
| `Hosihikari.Extension.Event`            | 事件目录与事件能力                      | 0.1.0                          |
| `Hosihikari.Extension.Event.Endstone`   | Endstone 适配器                         | 跟随 Endstone Idiomatic 版本   |
| `Hosihikari.Extension.Event.LeviLamina` | LeviLamina 适配器与载体组件             | 26.60.8-r0                     |
| `Hosihikari.Extension.Event.Bedrock`    | 自持态 Bedrock 事件适配器与组件         | 1.21.3-r0                      |
| `Hosihikari.Extension.Hook`             | Hook 能力（Paper 式运行期挂钩）         | 0.1.0                          |
| `Hosihikari.Extension.Hook.LeviLamina`  | LeviLamina Hook 适配器                  | 跟随 LeviLamina Idiomatic 版本 |
| `Hosihikari.Extension.Hook.Bedrock`     | 自持态 Bedrock Hook 适配器与组件        | 1.21.3-r0                      |
| `Hosihikari.Extension.Hook.Endstone`    | Endstone Hook 适配器与载体组件          | 跟随 Endstone Idiomatic 版本   |
| `Hosihikari.Extension.UI`               | UI 能力（表单）                         | 0.2.0                          |
| `Hosihikari.Extension.UI.Endstone`      | Endstone 表单适配器                     | 跟随 Endstone Idiomatic 版本   |
| `Hosihikari.Extension.UI.LeviLamina`    | LeviLamina 表单适配器与组件             | 26.60.12-r0                    |
| `Hosihikari.Extension.UI.Bedrock`       | 自持态 Bedrock 表单适配器与组件         | 1.21.3-r0                      |
| `Hosihikari.Carrier.LeviLamina`         | LeviLamina 载体组件（服务端线程上下文） | 26.60.8-r0                     |
| `Hosihikari.Carrier.Endstone`           | Endstone 载体组件与宿主句柄契约         | 0.11.15-r0                     |
| `Hosihikari.Extension.Async`            | Async 能力（服务端线程调度）            | 0.1.0                          |
| `Hosihikari.Extension.Async.LeviLamina` | LeviLamina Async 适配器                 | 26.60.8-r0                     |
| `Hosihikari.Extension.Async.Endstone`   | Endstone Async 适配器与载体组件         | 跟随 Endstone Idiomatic 版本   |
| `Hosihikari.Extension.Async.Bedrock`    | 自持态 Bedrock Async 适配器与组件       | 1.21.3-r0                      |
| `Hosihikari.Extension.Command`          | 命令能力（注册与派发）                  | 0.1.0                          |
| `Hosihikari.Extension.Command.LeviLamina` | LeviLamina 命令适配器与组件           | 26.60.12-r0                    |
| `Hosihikari.Extension.Command.Bedrock`  | 自持态 Bedrock 命令适配器与组件         | 1.21.3-r0                      |
| `Hosihikari.Extension.Command.Endstone` | Endstone 命令适配器与组件               | 跟随 Endstone Idiomatic 版本   |

`Abstractions` 与 `Event` 是共享层程序集：框架总线按 `typeof(TEvent)` 精确匹配，所有插件必须看到同一份事件类型。载体声明它们，发布器作为进程级**载体组件**运行（框架 ADR-0061）；插件只通过 `IPluginContext.Events` 订阅。

契约包走自己的 SemVer；适配器与所适配载体的 Idiomatic 包锁步。

## 状态

契约与事件目录是第一个切片。Endstone 发布器组件已写好，等载体包注入宿主句柄后挂接（v2 可部署载体形态，尚无日期）。Hook 能力是 Paper `asm-utils` 的原生对应物：机制可移植，目标按载体与版本；LeviLamina 适配器包载体的 hook 库，Endstone 与自持 Bedrock 适配器走各自垫片的 detour 桥。UI 在两个已部署载体上覆盖动作表单（含 header/label/divider 元素）、消息表单与模态表单，经 `IFormHandle` 发送且仅 LeviLamina 支持更新；自持载体需要在报文面上自建表单 JSON。玩家视图另带 `SendMessage(string)` 发送一行普通聊天：Endstone、LeviLamina 与自持 Bedrock 均已实现；它是 `IPlayerView` 的默认成员，已有自定义视图仍可编译，未覆盖时会明确抛错。实体容器交易（盔甲架与物品展示框）、容器方块槽位元数据与死亡实体名字元数据在 Endstone 上公开；Drop/Pickup 契约携带物品元数据（`ItemMetaSnapshot`）与槽位提示，Endstone 经垫片背包桥发布观察态 `InventoryOpenEvent`/`InventoryCloseEvent`/`InventoryClickEvent`/`CraftItemEvent`（容器交易也从容器桥 v3 携带配对的玩家槽位与物品元数据，容器桥 v4 另加执行前可取消的 `ContainerTransactionChangingEvent`，带事务级动作列表与数量写回，并已通过 Proton 背包冒烟）；LeviLamina 经垫片原生 drop 桥发布可取消 `PlayerDropItemEvent`，自持 Bedrock 经垫片容器桥发布容器事务两契约（沿用相同记录布局，支持取消与数量写回）；LeviLamina 与自持 Bedrock 对载体无法报告的字段保留契约默认值。实体生成/移除/爆炸与方块爆炸事件（`EntitySpawnEvent`、`EntityRemoveEvent`、`EntityExplodeEvent`、`BlockExplodeEvent`）已在 Endstone（原生 actor 事件；生成与爆炸可取消，移除仅观察）、LeviLamina（mob 生成走 `SpawningMobEvent`，其余走垫片实体桥）与自持 Bedrock（`event_bridge` v7）发布；爆炸受影响方块列表留后续。Endstone 四事件已由 Proton 实体冒烟实机验证（17 PASS / 0 FAIL，含取消写回；充能重生锚触发方块爆炸时快照为 `minecraft:air`，因为锚在事件前已被消耗），共享 BDS 的 delivery smoke 74 PASS / 0 FAIL。实体击退/传送事件（`EntityKnockbackEvent`、`EntityTeleportEvent`）已在 Endstone 发布（原生 `ActorKnockbackEvent`/`ActorTeleportEvent`，带 Idiomatic 包装），LL 实体桥 v2/v3 与自持 Bedrock 事件桥 v8/v9 的托管适配器已能解码；原生 hooks 已在 LeviLaminaBinding #9（`3df86b70`）与 BedrockBinding #74（`a83de129`）合并并由 generator 实机探针验证（LL 26.60.14 / BDS 1.26.60.6；Bedrock BDS 1.21.3.01，Linux 因缺私有 RVA 跳过 cook/leaves）。Endstone 两事件已由 Proton 实体冒烟实机验证（29 PASS / 0 FAIL：原 17 项回归 + 6 项击退 + 6 项传送，含取消与目的地替换；`/damage ... entity_attack` 不触发击退，bot 近战会触发），共享 BDS delivery smoke 74 PASS / 0 FAIL。方块烹饪、活塞伸缩与树叶衰变事件（`BlockCookEvent`、`BlockPistonExtendEvent`、`BlockPistonRetractEvent`、`LeavesDecayEvent`）已在 Endstone 发布，带方块快照、只读烹饪源/结果物品快照与活塞方向，Idiomatic 增加四个包装；LL 实体桥 v3（240 字节）与自持 Bedrock 事件桥 v9（624 字节）的托管适配器已能发布四契约并写回取消，原生 hooks 已在同一批合并并由 generator 实机探针验证。本会话临时探针在 M1.3c 载荷上冒烟 22 PASS / 0 FAIL（营火烹饪与取消重试、活塞伸缩方向与取消方块检查、树叶衰变与取消；仅普通营火、活塞与橡树叶），共享 BDS delivery smoke 74 PASS / 0 FAIL。世界与服务器事件（`ServerLoadEvent` 与 `ServerLoadType`、面向控制台来源的可取消 `ServerCommandEvent`、观察态 `ChunkLoadEvent`/`ChunkUnloadEvent`、可取消 `WeatherChangeEvent`/`ThunderChangeEvent`）已在 Endstone 通过原生事件发布，Idiomatic 增加 `Chunk` 与六个事件包装；LeviLamina 把 `ServerStartedEvent` 映射为服务器加载 `Startup`（在随后的首个 `ServerLevelTickEvent` 发布一次，因为 loader 先发 `ServerStartedEvent` 再启用模组，插件订阅闸门到启用时才打开）、把 DedicatedServer 来源命令映射为可改写并写回取消的 `ServerCommandEvent`，两者已在 LeviLamina 26.60.13 / BDS 1.26.60.6 实机验证（改写 `setblock` 落下 `gold_block`，取消的 `setblock` 保持 `air`；四个世界事件 LL 无 loader 入口；托管适配器已扩展为 LL 实体桥 v4（248 字节，kinds 20-23，`state` @240）与自持 Bedrock 事件桥 v10（632 字节，kinds 20-25，`state` @624，含 ServerCommand 改写/取消与启动后一次的 ServerLoad），从原生桥记录发布六事件（LeviLaminaBinding #10 `a42a6b96`、BedrockBinding #76 `37d2404c`；generator 实机探针已验证区块、天气/雷暴以及 Bedrock 控制台命令/启动记录））。本会话临时探针在 M1.3d 载荷上 19 PASS / 0 FAIL（启动 server-load、tickingarea 区块加载/卸载、天气/雷暴取消后重试与 clear 转换、控制台 sender 与命令改写/取消无副作用；reload 未实机触发），共享 BDS delivery smoke 74 PASS / 0 FAIL。第五批 M1.3 新增可取消 `ServerListPingEvent`（可写 motd、人数、关卡名、版本串与游戏模式，只读协议号、GUID 与端口）、观察态 `MapInitializeEvent`（地图 id、世界、scale、中心、锁定/追踪/虚拟标记）、观察态 `PluginEnableEvent`/`PluginDisableEvent` 与可取消 `PacketReceiveEvent`/`PacketSendEvent`（`Player` 登录前可空、`PacketId` 与只读字符串 `Payload`）；Endstone 注册四个新原生事件并扩展现有 packet 监听（告示牌桥仅处理未取消的包），Idiomatic 新增 `MapView` 与五个事件包装（既有 packet 包装复用），LeviLamina 与自持 Bedrock 暂无对应事件。本会话临时探针在 M1.3e 载荷上 27 PASS / 0 FAIL（取消首个 ping 超时、第二个 ping 返回改写值，`createMap` 的 `MapInitializeEvent` 字段匹配，helper 插件禁用/再启用事件，取消/放行的入站与出站聊天包），共享 BDS delivery smoke 74 PASS / 0 FAIL。M1.5 对齐项中，LL `PlayerInteractEvent` 明确降级为仅 `RightClickBlock` 且 `BlockStates` 恒空、`BlockStatesJson` 为 null（`PlayerSwingEvent`/`PlayerUseItemEvent` 无法无歧义区分左键/空气动作），Endstone 0.11.16 聊天改写广播限制已记录在矩阵。Proton slice 24 在正式载荷上的托管冒烟：LL 30 PASS / 0 FAIL（knockback/teleport/cook/piston/leaves 与 ServerLoad/ServerCommand），自持 Bedrock 26/26 PASS（knockback/teleport/cook 普通与取消/piston/leaves）；Bedrock 点击营火曾因 `useItemOn` detour 缺少 `InteractionResult` 隐藏 sret 槽在 `Block::isAir` 崩溃，已在 BedrockBinding #75（`0ac9ff01a346ea34c9b65b9eaabddba13ee83c25`）修复后复跑全过。见 [docs/capability-matrix.md](docs/capability-matrix.md)。差距审查、待办与里程碑见 [docs/capability-roadmap.md](docs/capability-roadmap.md)。

`tests/Hosihikari.Extension.Tests` 在没有适配器的进程里验证插件侧表面，这也是能力不可用路径；CI 构建全部工程并运行它。
