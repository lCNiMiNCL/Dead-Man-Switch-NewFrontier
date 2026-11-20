# 殖民办公室 UI · 合作事务接手交接

> 日期：2026-11-20
> 接手对象：UI 制作
> 前置文档：`ColonialOffice_Cooperation_Handoff.md`（**已过期，只作起点记录**）、`ColonialOffice_UI_Baseline_Card_V1.md` **V1.3**（权威）、`06_Business_And_Support_Pages.md`
> 本文件是当前唯一有效的接手入口

---

## 0. 一分钟版

**现在到哪一步**：合作事务的**导航骨架已定稿**（方案 C），**支援页的六字段版式与三态已定稿**，四个频道（军事/商贸/后勤/外部）各有一稿。**一行 C# 代码都没改**——所有成果都是设计稿 + 文档。

**你第一步做什么**：

```powershell
cd Source\DMSNF\Docs\ui-review-assets\cooperation-nav
python build_cooperation_nav_draft.py c      # 出导航骨架定稿
python build_cooperation_nav_draft.py s1     # 出支援页可用态
```

看图 → 读两份稿 → 从「补齐剩下三个状态」开始。

**三条不要踩的坑**：

1. 文档里的坐标**只能从生成器打印值抄**，不许手算（上一页连挂两版就是「文档写 746、图上画 847」）。
2. 不许编造文案。Keyed 里没有的字，宁可留空并登记缺口。
3. 改版面前先量。本页已经因为「差 4px」返工过一次（§5-2）。

---

## 1. 仓库与分支

| 项 | 值 |
|---|---|
| 仓库 | `https://github.com/lCNiMiNCL/The-Deadman-s-Switch-New-Frontier`（**私有**，需先被邀请） |
| 分支 | `feat/colonial-office-ui-rework`（已推到 origin） |
| 分支页 | `https://github.com/lCNiMiNCL/The-Deadman-s-Switch-New-Frontier/tree/feat/colonial-office-ui-rework` |
| 一步到位的克隆 | `git clone -b feat/colonial-office-ui-rework https://github.com/lCNiMiNCL/The-Deadman-s-Switch-New-Frontier.git` |
| 起手命令（已克隆过） | `git fetch origin && git switch --track origin/feat/colonial-office-ui-rework` |
| 本文件所在提交 | `docs(colonial-office): 合作事务导航骨架与支援页设计稿（方案 C 定稿）` |
| 生成器 | `Source/DMSNF/Docs/ui-review-assets/cooperation-nav/build_cooperation_nav_draft.py` |
| 评审图 | 同目录 `ColonialOffice_Cooperation_{Nav,Support,Channels,}_V1*.{svg,png}` |
| 导航稿 | `Source/DMSNF/Docs/ColonialOffice_Cooperation_Nav_Draft_V1.md` |
| 支援页稿 | `Source/DMSNF/Docs/ColonialOffice_Cooperation_Support_Draft_V1.md` |
| 基线卡（权威） | `Source/DMSNF/Docs/ColonialOffice_UI_Baseline_Card_V1.md` **V1.3** |
| 页面规格 | `ColonialOffice_UI_Framework/06_Business_And_Support_Pages.md` |
| 历史稿归档 | `Source/DMSNF/Docs/ui-review-assets/archive/`（132 个旧版稿打包成 zip + 早期 HTML 原型）。**不是当前依据**，只在需要查"某一版长什么样"时解压 |
| 任务清单 | `Source/DMSNF/Docs/TODO_ColonialOffice.md`（`COUI-NAV-01`、`COUI-SUPPORT-01`、`COUI-COPY-01`） |
| 中文 Keyed | `1.7/Languages/ChineseSimplified/Keyed/DMSNF_ColonialOffice.xml`（173 条 `Support_*`） |

> 仓库里 `.chrome-headless-profile/` 是历史遗留的 Chrome 临时目录，**不要提交**。

---

## 2. 已定稿（改动前先问）

| # | 决定 | 落地值 | 出处 |
|---|---|---|---|
| 1 | 一级导航 3 项 | 主页 / 产业概况 / 合作事务，分隔线 `436 / 844`（gutter 中心） | V10 / V29 既有稿 + **I-06** |
| 2 | 二级导航 = **方案 C** | 面板内 `y 210..250`，5 格 × **204**（落列边界 `32/236/440/644/848`，止于 `1052`），标签左对齐 `48/252/456/660/864`，选中 = 标签宽度的 `2px` 暖铜状态条 | 导航稿 §2.1、§3.5 |
| 3 | 支援页六字段版式 | 内容区 `252..1248 × 258..664`（996×**406**）；左栏 `252..832`（580）、右栏 `848..1248`（400）；操作区分界 `y=596`，按钮 `1064,612 168×36` | 支援页稿 §1 |
| 4 | 三态几何一致 | s1 可用 / s2 关系不足 / s3 条件不足，切态**零位移** | 支援页稿 §3 |
| 5 | 编成概要 → **覆层** | 主面板不画编制表；`I-27` 只允许覆层与档案正文内部滚动，这是唯一不改 I 层的活路 | 支援页稿 §2 |
| 6 | 商贸档案 → **内联分段 ≤4 项** | 超过 4 项再转覆层 | 支援页稿 §8 |
| 7 | 主导航选中条 = **暖铜** | 代码现状是军绿 `SpecAccentMilitary`，实现时改 `DrawNavButtonCore` | 导航稿 §6-5（已裁决） |

**这七条都已经在文档里写了理由，改之前先看理由；理由不成立再改。**

---

## 3. 仍待办（建议按这个顺序）

| 序 | 任务 | 为什么排这里 |
|---|---|---|
| 1 | **补三个状态**：`Suspended` / `UnavailableDlc` / `UnavailableVef`（06 §12.2 共 6 态，现在做了 3 态） | 会再碰一次面板版式，越早越好；`UnavailableDlc` 要重排右栏（无 Royalty 时火力支援/工人队整块不可用） |
| 2 | **操作反馈六种**（06 §13） | 会影响"面板内要不要留结果区"，是版式问题不是文案问题 |
| 3 | **编成概要覆层** | 去处已定，未出稿。覆层可滚动，是唯一能装下 8 行编制的地方 |
| 4 | **规格同步**（7 条登记，见 §4 末尾） | 等页面全定后一次同步，避免反复改基线卡 |
| 5 | 四个业务页是否跟改 | 方案 C 下它们的横向坐标不动，只损失高度（454→406），风险最低 |
| 6 | **主页 V10 重出一次**（改 Tab 2：`殖民发展` → `产业概况`） | V10 三态稿在库里、页脚已修，**但 Tab 2 还是旧名**。麻烦在于：仓库里**没有主页生成器**（只有 `build_industry_draft.py` 与 `build_cooperation_nav_draft.py`），V10 是手工 SVG，所以改一个词只能手改并重新导出 PNG。要么补一个 `build_home_draft.py`，要么手改 |
| 7 | `COUI-COPY-01` 文案缺口 | 见 §4.3 |

---

## 4. 约束与缺口

### 4.1 硬规则（违反即返工）

- **基线卡 V1.3 是权威**，任何改动引用编号（`I-xx / D-xx / P-xx / F-xx`），不写散文。
- 字号只有 **26 / 14 / 11**；冷青在本页 **0 次**（I-17）；结构强调色至多一个（I-18）。
- 不许用 `·` 拼接两个事实（**I-30**）；读数槽只放决策所需的量（**I-31**）；关闭态不许残留装饰线或空槽（**I-32**）。
- 1px 线只用于真实分界，线的另一侧必须有内容（**I-20**）。
- 命中区 ≥ 24（**I-26**）；禁用项必须有可见原因（**I-29**）。

### 4.2 三风格判据（已按记忆原文核过，见导航稿 §3.5）

| 层 | 判据要点 |
|---|---|
| 瑞士（骨架） | 严格网格；**网格先于排版**；左对齐、偏置、**非对称**；留白分组；4/8/12/16/24/32 节奏；去装饰 |
| 磁带盒（控件） | 状态条 / 状态槽 / 1px 分隔线 / 矩形控件 / 读数；**不决定布局、不决定品牌色**；禁 ASCII 拼边框 |
| 复古（色彩） | 暖铜=主焦点/成本、军绿=军事/可用、琥珀=警告、危险红=失败；禁 CRT/扫描线/像素/霓虹 |

### 4.3 文案缺口（Keyed 里没有的东西，不许编）

| 缺什么 | 现状 | 建议 |
|---|---|---|
| 工人队简介 | `Support_Worker_Title` 只有 `工人队（4人·6天）`，无简介键 | **已裁决：不新造**。头部保持留空 —— 空着是真实状态，编一句会变成下一轮的错误依据 |
| 人数 / 工期 标签 | 拆 `4人·6天` 需要两个标签，Keyed 无 | 需新键 |
| 商队档案标签 | 取自 `TraderKindDef.LabelCap`，香草只有英文，中文环境**会露英文** | **已裁决：不补 Keyed，接受露英文**。稿里保持英文原样，不要翻译 |
| `› ` 前缀 | `Trade_Title`、`Logistics_BtnIssuePass`、`Support_External_Services_Label`、`Support_CompGroup_PickerLabel` 等键都带伪箭头前缀 | 稿里已去掉，Keyed 待清理 |
| `Support_Cond_Ally_Ok/Fail` | 「盟友关系 / 未结盟」是 **GAP-03 明令要删**的关系标签 | 稿里已删该条件行，代码待删 |
| 成本键格式 | `Support_Combat_Cost`=「好感 -25」写死；`Support_Worker_Cost`=「配额点数 {0}」无负号 | 06 §12.3 规定格式：`舰队关系影响：−{0}` 等 4 个键**一个都不存在**，需新造 |

---

## 5. 我踩过的坑（都记在这，别重复）

| # | 坑 | 症状 | 防法 |
|---|---|---|---|
| 1 | 5 项等分 `243.2` | 不是网格数、均匀对称，与"偏置/非对称"相反 | 用 2 列一格 = **204**，行止 1052，右侧留白 |
| 2 | 二级导航加 4% 底色当"状态槽" | 槽左缘 `848` 与一级选中板左缘 `844` 差 **4px**，成一条错位缝 | 二级只画文字宽度的状态条，不画格子边 |
| 3 | 禁用按钮"灰块压灰字" | 代码 `disabledTextColor: SpecDisabledBg` 且 `disabledBg` 缺省同色 → **字看不见** | 稿里改「描边 + 灰字」；实现时同步修 |
| 4 | `SegmentedRowH = 22` | 低于 I-26 的 24 命中区 | 稿里取 30 |
| 5 | 外部雇佣末行画收口线 | 线下面没内容 = 装饰线（I-20） | 末行不收线 |
| 6 | 编成概要塞主面板 | 特遣 8 行 × 44 = 396，一块吃满 406 | 移覆层 |
| 7 | 成本数值用 `end` 锚点又减了一次宽度 | 值与标签叠字（自检报"同基线叠字"） | 值锚在 `btn_x-16`，标签再往左排 |
| 8 | 用 PowerShell heredoc 跑 Python | 解析器直接报错 | 用 `edit` 工具改文件，别用 `<<EOF` |
| 9 | 生成器把未定义 op 当图片处理 | `binascii.Error: Incorrect padding` | 新增 op 类型必须同时改 SVG 与 PNG 两个后端 |

---

## 6. 怎么改一稿（工作流）

```powershell
cd Source\DMSNF\Docs\ui-review-assets\cooperation-nav
python build_cooperation_nav_draft.py <变体>
```

| 变体 | 出什么 |
|---|---|
| `a` | 导航骨架 · 方案 A（备选，未采纳） |
| `c` | 导航骨架 · **方案 C（定稿）** |
| `lock` | 封锁态壳层 |
| `s1` / `s2` / `s3` | 支援页 可用 / 关系不足 / 条件不足 |
| `t` / `l` / `e` | 商贸联络 / 后勤服务 / 外部雇佣 |

- 改内容只改文件顶部「内容区」那一段；几何常量在「几何」段，改一处 SVG 与 PNG 同时生效。
- 每次输出末尾会打印 `[check]`：字号三级 / 颜色全 token / 冷青 0 / `·` 0 / 同基线叠字 / 左列越界。**必须是「通过」才能往下走。**
- 依赖只有 Pillow（`C:\Windows\Fonts\msyh.ttc`），不需要浏览器——本机 Chrome headless 被沙箱挡住。

---

## 7. 交接顺序（建议三天）

**第 1 天 · 对齐**

1. 跑上面两条命令，把 `Nav_V1C`、`Support_V1S1/S2/S3` 四张图看一遍。
2. 读三份文档：本文件 → 导航稿 → 支援页稿；遇到编号（`I-13`、`D-01`）回基线卡查。
3. 用生成器改一个无关紧要的字（比如换一个简介），确认"改一处、SVG+PNG 同时变、`[check]` 通过"这条链路你摸熟了。

**第 2 天 · 补三个状态**

4. 先做 `Suspended`（最简单：状态行换成 `Support_Suspended`=「合作事务暂停中。」，按钮禁用）。
5. 再做 `UnavailableDlc`（无 Royalty：火力支援与工人队整块不可用，**要重排右栏**——这是唯一会动几何的一态，先出稿再动手）。
6. `UnavailableVef` 只用于外部区域，是"正式空状态"，不新增语汇。

**第 3 天 · 操作反馈**

7. 06 §13 的六种：未满足条件 / 成本不足 / 成功 / 取消 / 失败 / 冷却中。先定"反馈放哪"（面板内结果区 vs 覆盖层），再出稿。

---

## 8. 需要问用户的问题（别自己拍）

| # | 问题 | 状态 |
|---|---|---|
| 1 | 商队档案的英文标签：补 Keyed 还是接受露英文？ | **已裁决（2026-11-20）：不补 Keyed，接受露英文**。稿里保持英文原样，不要翻译 |
| 2 | 工人队简介要不要新造一条 Keyed？ | **已裁决（2026-11-20）：不新造**。头部保持留空，不要写说明句 |
| 3 | 反馈区放面板内还是覆盖层？ | 待定 |
| 4 | 四个业务页要不要跟着改版（方案 C 已把可用高度压到 406）？ | 待定 |
| 5 | 覆层里的编成表用不用 D-10 的 44 行高（覆层内可滚动，可以放宽，但需登记）？ | 待定 |

> 前两条**不要重开**：它们不是遗漏，是决定。理由是"宁可露出缺口，也不编造文案"——英文标签与空白头部都是真实状态，编出来的中文会变成下一轮的错误依据。

---

## 9. 一句话交接

**骨架和版式已经锁死了，你的工作是"把剩下的状态和反馈填进这套骨架里"，不是重新设计版式。** 如果某个状态在这套骨架里装不下，先量、再出稿、再找人确认——不要为了塞进去而改骨架。
