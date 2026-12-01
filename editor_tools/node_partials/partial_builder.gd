@tool
extends RefCounted
## 为已有的普通 C# partial 节点类补齐同目录分部文件，不改写主脚本或已有分部。

const PART_NAMES = [
    "Dependencies", "Properties", "Signals", "Events", "Styles", "Animations",
]
const TEMPLATE_DIRECTORY = "res://script_templates/Node/partials"


static func generate(script_path: String, parts: Array = PART_NAMES) -> Dictionary:
    var result = {"created": [], "skipped": [], "error": "", "namespace": ""}
    if not script_path.begins_with("res://") or script_path.get_extension() != "cs":
        result.error = "请选择项目内节点的 C# 主脚本（例如 Tile.cs）。"
        return result

    var class_name_text = script_path.get_file().get_basename()
    var identifier = RegEx.create_from_string("^[A-Za-z_][A-Za-z0-9_]*$")
    if identifier.search(class_name_text) == null:
        result.error = "请从主脚本生成分部，不要选择 Tile.Styles.cs 等分部文件。"
        return result

    var source_file = FileAccess.open(script_path, FileAccess.READ)
    if source_file == null:
        result.error = "无法读取主脚本：%s（%s）" % [script_path, error_string(FileAccess.get_open_error())]
        return result
    var source = source_file.get_as_text().trim_prefix("\uFEFF")
    source_file.close()
    # 不把注释、普通/逐字/原始字符串中的 namespace 或 class 示例识别为声明。
    var trivia = RegEx.create_from_string(
        '(?s)/\\*.*?\\*/|//[^\\r\\n]*|(?<quotes>"{3,}).*?\\k<quotes>|@"(?:""|[^"])*"|"(?:\\\\.|[^"\\\\])*"|\'(?:\\\\.|[^\'\\\\])*\''
    )
    var structure = trivia.sub(source, " ", true)

    # 限定为普通顶层节点类，避免误把不同类型或泛型类当作主脚本。
    var declaration = RegEx.create_from_string(
        "(?m)^[ \\t]*(?:(?:public|internal|abstract|sealed|static|unsafe|new)[ \\t]+)*partial[ \\t]+class[ \\t]+"
        + class_name_text + "[ \\t\\r\\n]*(?::[^\\r\\n{]+[\\r\\n \\t]*)?\\{"
    )
    var class_declaration = declaration.search(structure)
    if class_declaration == null:
        result.error = "主脚本必须声明与文件同名的普通 partial class：%s。" % class_name_text
        return result

    var namespace_pattern = RegEx.create_from_string(
        "(?m)^[ \\t]*namespace[ \\t]+(@?[A-Za-z_][A-Za-z0-9_]*(?:\\.@?[A-Za-z_][A-Za-z0-9_]*)*)[ \\t\\r\\n]*([;{])"
    )
    var namespaces = namespace_pattern.search_all(structure)
    if namespaces.size() > 1:
        result.error = "暂不支持包含多个或嵌套 namespace 声明的主脚本。"
        return result
    if namespaces.size() == 1:
        result.namespace = namespaces[0].get_string(1)
        if namespaces[0].get_start() > class_declaration.get_start():
            result.error = "namespace 声明必须位于节点类之前。"
            return result
    var prefix = structure.left(class_declaration.get_start())
    var expected_depth = 1 if namespaces.size() == 1 and namespaces[0].get_string(2) == "{" else 0
    if prefix.count("{") - prefix.count("}") != expected_depth:
        result.error = "暂不支持嵌套节点类，请选择普通顶层 partial 节点类。"
        return result

    # 先检查全部选项和模板，再开始写入，避免无效选项导致部分生成。
    var jobs: Array[Dictionary] = []
    var seen: Dictionary = {}
    for part in parts:
        if not part is String or not PART_NAMES.has(part):
            result.error = "未知分部名称：%s。" % str(part)
            return result
        if seen.has(part):
            continue
        seen[part] = true

        var output_path = script_path.get_base_dir().path_join("%s.%s.cs" % [class_name_text, part])
        if FileAccess.file_exists(output_path):
            result.skipped.append(output_path)
            continue
        if DirAccess.dir_exists_absolute(output_path):
            result.error = "目标路径已被目录占用：%s。" % output_path
            return result

        var template_path = TEMPLATE_DIRECTORY.path_join("%s.cs.template" % part)
        var template_file = FileAccess.open(template_path, FileAccess.READ)
        if template_file == null:
            result.error = "无法读取分部模板：%s。" % template_path
            return result
        var content = template_file.get_as_text().replace("\r\n", "\n")
        template_file.close()
        var namespace_line: String = ""
        if not result.namespace.is_empty():
            namespace_line = "namespace %s;\n\n" % result.namespace
        content = content.replace("_CLASS_", class_name_text).replace("_NAMESPACE_\n", namespace_line)
        jobs.append({"path": output_path, "content": content})

    for job in jobs:
        var output_path: String = job.path
        var output = FileAccess.open(output_path, FileAccess.WRITE)
        if output == null:
            result.error = "无法写入：%s（%s）" % [output_path, error_string(FileAccess.get_open_error())]
            return result
        output.store_string(job.content)
        var write_error = output.get_error()
        output.close()
        if write_error != OK:
            result.error = "写入失败：%s（%s）" % [output_path, error_string(write_error)]
            return result
        result.created.append(output_path)

    return result
