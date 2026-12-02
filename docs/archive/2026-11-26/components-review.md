# 组件重构执行后审查与纠错

状态：历史实施后审查，记录 2026-11-26 实际修复和验证。测试数量及“未提交或推送”描述当时的工作现场；不代表当前工作区状态，也不替代本次验证。

审查日期：2026-11-26。基线提交：`e873d5b`。对应方案：[通用组件重构执行报告](components-plan.md)。本轮在协作模型实现上直接修复确认问题，未提交或推送。

原有 335 项托管测试通过，但异常首帧、跨层停止、空覆盖和嵌套对象退出缺少覆盖。通过 Pi 的两份独立只读复核、主审代码检查及新增实际回归，补齐以下路径。

## 已修复问题

| 范围 | 触发条件与原错误 | 修复 |
|---|---|---|
| 行为树内核 | 第一次 Tick 的并行分支抛错，父任务尚未记录 Running，Abort 跳过整树，已开始分支未清理 | 在执行用户代码前记录开始状态，异常路径可清理所有已开始任务 |
| 行为树运行器 | Stop 中清理委托抛错，停止标记尚未设置，随后仍允许 Tick | 先关闭推进能力，再执行清理；异常仍交付调用者 |
| 行为树场景适配 | 自动推进的任务异常直接穿过 `_Process` 到引擎 | 自动路径记录并停止，手动路径保留异常传播 |
| HSM 根操作 | 子机 Start/Process 内部结束时清掉共享根操作标记和停止请求，叶回调 Stop 丢失、父层重入守卫失效 | 仅根入口管理操作生命周期；递归内部只推进；停止请求保留至根统一退出 |
| HSM 挂载 | 相同状态与子机重复挂载被双向父链检测误判成环 | 环判断只检查真正会形成环的祖先关系，保留共享占用校验和幂等分支 |
| HSM 异常退出 | 一个状态 Exit 抛错后清理循环中断，后代残留活动；清理顺序也可能先父后子 | 逐层先子后父，逐个隔离清理异常并清空活动引用，主异常置于聚合首位 |
| 输入覆盖 | 文件中的动作为空数组或缺少手柄组，仅生成实际出现的组变更，旧绑定未清除 | 对文件中每个动作生成键鼠和手柄两组替换；未出现的动作仍保持 |
| 捕获完成通知 | 回调时旧捕获尚未结束；订阅者开启下一个捕获后又被返回路径清掉 | 通知前完成旧会话；返回后不再清理订阅者新建的会话，Applied/Unchanged 均覆盖 |
| 原生输入转换 | 超大键码或手柄索引可强转并提交，报告成功却产生不可触发绑定 | 转换阶段校验 Unicode/引擎特殊键范围、枚举合法性及手柄 Max 哨兵，写入前拒绝 |
| 动画树生命周期 | 只收集直接属性节点目标，嵌套目标和延时片段退出未订阅；目标消失可能误报 Completed | 递归收集片段及目标、去重连接；退出先登记依赖失效，等待宿主退出路径优先处理，再结算 Failed |
| 动画配置 | Nil 目标值绕过类型检查并交给引擎处理 | 构建阶段拒绝未配置值，返回 Failed |
| 原生测试清理 | 运行图修改测试 RemoveChild 后未释放脱离树的节点，退出提示 ObjectDB 残留 | 登记独立清理；最终原生运行不再出现该残留提示 |

动画宿主退出仍交付 OwnerExited；子片段退出不抢先覆盖宿主结果。旧会话取消、自然完成和替换的既有原生测试继续通过。

## 验证证据

新增托管回归位于：

- [BehaviorTreeCoreTests](../../../tests/Bladesmith2048.Tests/BehaviorTreeCoreTests.cs)：首帧异常的并行清理、清理抛错后停止状态。两项均在修复前失败，修复后通过。
- [ComponentReviewRegressionTests](../../../tests/Bladesmith2048.Tests/ComponentReviewRegressionTests.cs)：子机 Enter/Process 停止、重复挂载、父层重入守卫、多个退出错误、完成通知中的下一捕获会话。
- [InputRebindOverrideTests](../../../tests/Bladesmith2048.Tests/InputRebindOverrideTests.cs)：空动作和缺失设备组的覆盖恢复。

新增原生回归：[TweenLifecycleRegressionTest](../../../tests/Bladesmith2048.GodotTests/TweenLifecycleRegressionTest.cs)。修复前实际观察到嵌套目标退出被报告为 Completed；修复后嵌套目标、延时片段退出、Nil 目标值和无效原生输入索引均按契约处理。

| 验证 | 结果 |
|---|---|
| 全项目 xUnit | 345 通过，0 失败，0 跳过，较原基线增加 10 项 |
| 原生宿主构建 | 0 警告，0 错误 |
| Godot .NET 原生用例组 | 7/7 通过，退出码 0 |
| 原生最终退出诊断 | 未再报告 ObjectDB 泄漏或孤立 StringName |
| git diff --check | 通过 |

实际命令：

```powershell
& 'C:/Program Files/dotnet/dotnet.exe' test tests/Bladesmith2048.Tests/Bladesmith2048.Tests.csproj --no-restore --verbosity minimal
& 'C:/Program Files/dotnet/dotnet.exe' build tests/Bladesmith2048.GodotTests/Bladesmith2048.GodotTests.csproj --no-restore --verbosity minimal
& 'C:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --headless --verbose --path tests/Bladesmith2048.GodotTests
```

原生二进制：Godot `4.7.2.stable.mono.official.ed1daf0bf`。最终日志存于本机临时目录 `bladesmith-component-review-native-final.log`。无效场景测试仍有预期的配置拒绝日志，未将这些受控失败算作业务成功。

本轮复核未发现需要修改队列的确定缺陷；这不等于穷举所有线程交错。原生 7 组包含多个子场景，也不等于执行方案全部验收编号一一对应 7 个独立测试。以上结果限定于当前版本和已运行路径，不据此宣称上游补丁已经完成回流。
