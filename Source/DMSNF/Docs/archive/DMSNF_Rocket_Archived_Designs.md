# DMSNF 火箭历史实现归档（已停用 / 未启用方案）

> **历史归档**：本文汇总已停用 / 未启用的火箭实现方案，非当前实现依据。归档日期：2026-12-17。
> 当前实现 / 主文档见 [`../TransportPod,Shuttle,DMSNF_Rockets机制与实现.md`](../TransportPod,Shuttle,DMSNF_Rockets机制与实现.md)。

本文件汇总了当前版本中已停用或未启用的火箭实现方案，仅作配置备份与对照参考，**不会被 RimWorld 加载**。若需回滚某一方案，可按对应小节说明将片段合并回主线 XML / 代码。

---

## A. 起飞第一阶段左右喷烟（已停用）

原独立参考文档未随仓库保留。

当前版本已移除该效果，起飞初段烟火由发射台特效链路负责（`MapComponent_DMSNFLaunchBlastFX` / `LaunchPadRadialBlastSpawner`），保留此节仅供回溯。

### A.1 效果定义（历史）

- 时间范围：`evaluate <= initialLateralPhasePct`  
- 表现：火箭本体两侧（`rotation ± 90°`）喷出小型烟雾  
- 目的：在火箭尚未抬升前提供“点火准备”视觉提示

### A.2 历史实现位置

- 组件：`Source/DMSNF/SpaceLaunch/CompRocketExhaustTrail.cs`  
- 方法：`ThrowExhaust(Vector3 drawPos, float rotation, float evaluate, float speed, bool extendedTrail)`  
- 历史分支：`if (inInitialLateralPhase) { ... }` 下的 `smokeFleck` 生成逻辑

核心思路：

1. 由 `forward` 求侧向向量 `lateral = (forward.z, 0, -forward.x)`  
2. 在 `drawPos + lateral * side * lateralOffset`（`side = -1, +1`）生成左右两股烟  
3. 将 `velocityAngle` 设为 `rotation + side * 90f + spread`，使烟沿左右方向抛射  
4. 通过 `initialSmokeScaleMultiplier` 控制第一阶段烟量较小

### A.3 已移除参数

以下参数曾用于该“左右喷烟”阶段，现已从 `CompProperties_RocketExhaustTrail` 删除：

- `initialLateralOffset`  
- `initialLateralPlumeSegments`  
- `initialFlameScaleMultiplier`  
- `initialSmokeScaleMultiplier`

保留参数：

- `initialLateralPhasePct`（仍用于界定第一阶段范围；当前阶段内不再由火箭本体产生烟/火）

---

## B. 入轨轨迹旧版配置（未启用）

原独立参考文档未随仓库保留。

本节记录的是测试阶段采用的入轨父类片段，**未包含**后续为「尖端朝上」而增加的 `rotationCurve` 与切线 Comp 的末段修正；现在版本已改用更新实现。

若需恢复此版本，可将下方 XML 片段合并回 `1.7/Defs/ThingDefs_Misc/Ethereal/DMSNF_RocketSkyfallers.xml` 中 `DMSNF_RocketIncomingBase` 对应节点（当时为 1.6 路径；并视情况撤销 `CompRocketTangentGraphic.cs` 中入轨末段 `sq` 过小时的逻辑）。

### B.1 `DMSNF_RocketIncomingBase` 旧版存档片段

```xml
  <!--
    入轨（返回）：DropPodIncoming + Decelerate，TimeInAnimation 0（高空）→1（接地）。
    angleCurve：斜向接近 → 末段竖直；speedCurve：全程减速，末约 0.5s（30tick）急剧下降；着陆缓冲烟/焰见 CompRocketLandingBurn。
    【存档】无 rotationCurve；测试中贴图易呈尖端朝下，末段或出现与 angle 切换相关的跳变。
  -->
  <ThingDef Name="DMSNF_RocketIncomingBase" ParentName="DropPodIncoming" Abstract="True">
    <skyfaller>
      <movementType>Decelerate</movementType>
      <rotateGraphicTowardsDirection>true</rotateGraphicTowardsDirection>
      <ticksToImpactRange>
        <min>320</min>
        <max>320</max>
      </ticksToImpactRange>
      <shadow>Things/Skyfaller/SkyfallerShadowRectangle</shadow>
      <shadowSize>(5, 6)</shadowSize>
      <anticipationSound>DropPod_Fall</anticipationSound>
      <anticipationSoundTicks>100</anticipationSoundTicks>
      <impactSound>DropPod_Impact</impactSound>
      <motesPerCell>0</motesPerCell>
      <speed>1.05</speed>
      <speedCurve>
        <points>
          <li>(0, 1.22)</li>
          <li>(0.18, 1.05)</li>
          <li>(0.35, 0.88)</li>
          <li>(0.52, 0.68)</li>
          <li>(0.68, 0.48)</li>
          <li>(0.78, 0.36)</li>
          <li>(0.88, 0.26)</li>
          <li>(0.906, 0.20)</li>
          <li>(0.94, 0.075)</li>
          <li>(0.97, 0.028)</li>
          <li>(1, 0.01)</li>
        </points>
      </speedCurve>
      <angleCurve>
        <points>
          <li>(0, -33.7)</li>
          <li>(0.32, -33.7)</li>
          <li>(0.42, -28)</li>
          <li>(0.52, -18)</li>
          <li>(0.62, -8)</li>
          <li>(0.72, 0)</li>
          <li>(1, 0)</li>
        </points>
      </angleCurve>
    </skyfaller>
    <comps>
      <li Class="DMSNF.SpaceLaunch.CompProperties_RocketTangentGraphic" />
      <li Class="DMSNF.SpaceLaunch.CompProperties_RocketLandingBurn">
        <burnDurationSeconds>0.5</burnDurationSeconds>
        <engineBackset>2.6</engineBackset>
        <flameFleck>DMS_Fleck_RocketFlame</flameFleck>
        <smokePuffsPerTick>5</smokePuffsPerTick>
        <flameBurstsPerTick>2</flameBurstsPerTick>
        <smokeScale>2.2</smokeScale>
        <flameScale>1.35</flameScale>
        <spawnJitter>0.35</spawnJitter>
        <onlyOnCurrentMap>true</onlyOnCurrentMap>
      </li>
    </comps>
  </ThingDef>
```
