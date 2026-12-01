@tool
class_name CreateNodePartials
extends EditorScript
## 选中挂有 C# 脚本的节点，从命令面板运行 CreateNodePartials，或在此脚本按 Ctrl+Shift+X。

const Builder = preload("res://editor_tools/node_partials/partial_builder.gd")
# 默认补齐全部六种分部；只需要部分类型时，可改为 ["Styles", "Animations"]。
const PARTS = [
    "Dependencies", "Properties", "Signals", "Events", "Styles", "Animations",
]


func _run() -> void:
    var selected_nodes = EditorInterface.get_selection().get_selected_nodes()
    if selected_nodes.is_empty():
        push_warning("请先在场景树中选中挂有 C# 主脚本的节点。")
        return

    var visited: Dictionary = {}
    var created_count = 0
    for node in selected_nodes:
        var node_script: Script = node.get_script()
        if node_script == null or node_script.resource_path.get_extension() != "cs":
            push_warning("节点 %s 没有挂载 C# 脚本，已跳过。" % node.name)
            continue
        var script_path = node_script.resource_path
        if visited.has(script_path):
            continue
        visited[script_path] = true

        # 以磁盘上保存的主文件为准，不改主文件，不重复添加继承或生成器特性。
        var result = Builder.generate(script_path, PARTS)
        for created_path in result.created:
            print("[NodePartials] 已创建：", created_path)
            created_count += 1
        for skipped_path in result.skipped:
            print("[NodePartials] 已存在，保留：", skipped_path)
        if not result.error.is_empty():
            push_error("[NodePartials] %s" % result.error)
        elif result.namespace.is_empty():
            push_warning("%s 未声明命名空间，分部保持相同的全局命名空间。建议生成前先补齐主文件 namespace。" % script_path)

    if created_count > 0:
        EditorInterface.get_resource_filesystem().scan()
    print("[NodePartials] 本次新增 %d 个分部文件。" % created_count)
