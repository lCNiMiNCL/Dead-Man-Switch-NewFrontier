#!/usr/bin/env python3
"""DMSNF config validation:
- all project XML files are well-formed
- every DMSNF DefOf field has a matching defName in Defs
- Keyed localization key sets are consistent across languages
- DefInjected tags are well-formed, reference existing DefNames, and have no duplicates
- LoadFolders entries point to existing directories
- XML class references (thingClass / Class= / driverClass / giverClass / Def element names)
  resolve to real C# types under Source/DMSNF
- every texPath (XML and C# string literals) resolves, honouring Graphic_Multi direction
  fallbacks and Graphic_StackCount letter suffixes
- space-program research projects never require SimpleResearchBench
"""
import re
import sys
import xml.etree.ElementTree as ET
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def fail(msg: str) -> None:
    print(f"FAIL: {msg}")
    sys.exit(1)


def iter_project_xml():
    """Return the XML files that are part of the mod configuration data."""
    explicit = [
        ROOT / "About" / "About.xml",
        ROOT / "LoadFolders.xml",
    ]
    for path in explicit:
        if path.exists():
            yield path

    data_dir = ROOT / "1.7"
    if data_dir.exists():
        yield from sorted(data_dir.rglob("*.xml"))


def collect_def_names() -> set[str]:
    def_names = set()
    for xml_path in iter_project_xml():
        try:
            tree = ET.parse(xml_path)
        except ET.ParseError as e:
            fail(f"{xml_path.relative_to(ROOT)}: XML parse error: {e}")
        root = tree.getroot()
        if root.tag != "Defs":
            continue
        for child in root:
            def_name = child.findtext("defName")
            if def_name:
                def_names.add(def_name.strip())
    return def_names


def validate_xml_well_formed() -> None:
    count = 0
    for xml_path in iter_project_xml():
        try:
            ET.parse(xml_path)
        except ET.ParseError as e:
            fail(f"{xml_path.relative_to(ROOT)}: XML parse error: {e}")
        count += 1
    if count == 0:
        fail("no project XML files found")
    print(f"OK: parsed {count} XML files")


def validate_defof(def_names: set[str]) -> None:
    defof_paths = sorted((ROOT / "Source" / "DMSNF").rglob("*DefOf*.cs"))
    if not defof_paths:
        fail("no *DefOf*.cs files found under Source/DMSNF")
    fields = []
    for defof_path in defof_paths:
        text = defof_path.read_text(encoding="utf-8")
        found = re.findall(
            r"public\s+static\s+[A-Za-z0-9_.<>\[\],\?]+\s+(\w+)\s*(?:=|;)",
            text,
        )
        fields.extend((name, defof_path.relative_to(ROOT)) for name in found)
    missing = [(name, path) for name, path in fields if name not in def_names]
    if missing:
        details = ", ".join(f"{name} ({path})" for name, path in missing)
        fail(f"DefOf references missing in Defs: {details}")
    print(f"OK: {len(fields)} DefOf fields found and present in Defs")


def validate_keyed_localization() -> dict[str, set[str]]:
    langs_dir = ROOT / "1.7" / "Languages"
    if not langs_dir.exists():
        fail("1.7/Languages/ directory not found")
    key_sets = {}
    for keyed_path in sorted(langs_dir.rglob("Keyed/*.xml")):
        try:
            tree = ET.parse(keyed_path)
        except ET.ParseError as e:
            fail(f"{keyed_path.relative_to(ROOT)}: XML parse error: {e}")
        lang = keyed_path.parent.parent.name
        key_sets.setdefault(lang, set())
        for child in tree.getroot():
            if child.tag:
                key_sets[lang].add(child.tag)

    required_langs = {"ChineseSimplified", "English"}
    if not required_langs.issubset(key_sets.keys()):
        fail(f"expected ChineseSimplified and English Keyed files, got {sorted(key_sets.keys())}")

    base = key_sets["ChineseSimplified"]
    for lang, keys in key_sets.items():
        if keys != base:
            only_a = sorted(base - keys)
            only_b = sorted(keys - base)
            fail(
                f"Keyed mismatch for {lang}: "
                f"missing={only_a} extra={only_b}"
            )
    print(
        f"OK: {len(base)} Keyed keys consistent across "
        f"{sorted(key_sets)} ({len(key_sets)} lang(s))"
    )
    return key_sets


# Keys used in C# that belong to RimWorld/DMS Core/other mods rather than DMSNF Keyed files.
KNOWN_NON_DMSNF_KEYS = {
    "AcceptWith", "BadTemperature", "BillNutrition", "CallCancel", "CallConfirm",
    "Cancel", "Confirm", "DeepDrillExhausted", "DeepDrillExhaustedNoFallback",
    "DeepDrillNoResources", "GoBack", "MessageCannotAcceptQuest",
    "MessageNoColonistCanAcceptQuest", "MessageQuestAccepted",
    "MessageShuttleLoadingProcessStarted", "MilitaryAidConfirmMutualEnemy",
    "MustBeAlly", "NextSpawnedItemIn", "OK", "ProgressToNextPortion",
    "QuestDiscoveredFromDebug", "QuestGivesRoyalFavor", "ResourceBelow",
    "RoyalIncapableOfSocial", "RoyalWithConceitedTrait",
    "RoyalWithTraitAffectingPsylinkNegatively",
    "TradeCaravanRequestDeniedDueTitle", "TraderSent", "WaitTime",
    "WantToContinue",
}


def validate_used_translation_keys(key_sets: dict[str, set[str]]) -> None:
    all_keys = set()
    for keys in key_sets.values():
        all_keys.update(keys)

    used = set()
    for cs_path in sorted((ROOT / "Source" / "DMSNF").rglob("*.cs")):
        text = cs_path.read_text(encoding="utf-8", errors="replace")
        used.update(re.findall(r'"([^"]+)"\s*\.\s*Translate\s*\(', text))

    missing = sorted((used - all_keys) - KNOWN_NON_DMSNF_KEYS)
    if missing:
        fail(f"C# Translate() keys missing from Keyed localization: {missing}")
    print(f"OK: {len(used)} Translate() keys checked; all custom keys are declared in Keyed files")


def validate_definjected(def_names: set[str]) -> None:
    langs_dir = ROOT / "1.7" / "Languages"
    if not langs_dir.exists():
        fail("1.7/Languages/ directory not found")
    seen_by_lang = defaultdict(set)
    total_tags = 0
    for xml_path in sorted(langs_dir.rglob("*.xml")):
        parts = xml_path.relative_to(ROOT).parts
        if "DefInjected" not in parts:
            continue
        lang = parts[2]
        try:
            tree = ET.parse(xml_path)
        except ET.ParseError as e:
            fail(f"{xml_path.relative_to(ROOT)}: XML parse error: {e}")
        for child in tree.getroot():
            tag = child.tag
            if "." not in tag:
                continue
            def_name = tag.split(".", 1)[0]
            if def_name not in def_names:
                fail(
                    f"{xml_path.relative_to(ROOT)}: DefInjected tag '{tag}' "
                    f"references missing DefName '{def_name}'"
                )
            if tag in seen_by_lang[lang]:
                fail(
                    f"{xml_path.relative_to(ROOT)}: duplicate DefInjected tag "
                    f"'{tag}' in language '{lang}'"
                )
            if child.text is None or not child.text.strip():
                fail(
                    f"{xml_path.relative_to(ROOT)}: DefInjected tag '{tag}' "
                    f"has empty value"
                )
            seen_by_lang[lang].add(tag)
            total_tags += 1

    print(
        f"OK: {total_tags} DefInjected tags across "
        f"{len(seen_by_lang)} language(s), all reference existing DefNames"
    )



def strip_cs_comments(text: str) -> str:
    """去掉 C# 注释：注释里的示例写法不该被当成代码。"""
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    return re.sub(r"//[^\n]*", "", text)


def class_body(text: str, brace_pos: int) -> str:
    """从 class 的 '{' 位置起，按花括号配平取出类体（跳过字符串字面量里的花括号）。"""
    depth = 0
    i = brace_pos
    in_string = False
    while i < len(text):
        ch = text[i]
        if in_string:
            if ch == "\\":
                i += 2
                continue
            if ch == '"':
                in_string = False
        elif ch == '"':
            in_string = True
        elif ch == "{":
            depth += 1
        elif ch == "}":
            depth -= 1
            if depth == 0:
                return text[brace_pos + 1 : i]
        i += 1
    return text[brace_pos + 1 :]


def collect_enum_members() -> dict[str, set[str]]:
    """C# 里声明的枚举 → 成员名集合。"""
    enums: dict[str, set[str]] = {}
    for cs_path in sorted((ROOT / "Source" / "DMSNF").rglob("*.cs")):
        text = strip_cs_comments(cs_path.read_text(encoding="utf-8", errors="replace"))
        for match in re.finditer(r"enum\s+(\w+)[^{;]*\{(.*?)\}", text, flags=re.S):
            body = match.group(2)
            # 成员写法：Name = 0, / Name, / Name
            members = re.findall(r"(\w+)\s*(?:=\s*[^,}]+)?(?:,|$)", body, flags=re.M)
            members = {m for m in members if m and not m[0].isdigit()}
            if members:
                enums[match.group(1)] = members
    return enums


def collect_comp_props_enum_fields(enums: dict[str, set[str]]) -> dict[str, dict[str, str]]:
    """CompProperties 子类里的"枚举字段名 → 枚举名"。"""
    result: dict[str, dict[str, str]] = {}
    for cs_path in sorted((ROOT / "Source" / "DMSNF").rglob("*.cs")):
        text = strip_cs_comments(cs_path.read_text(encoding="utf-8", errors="replace"))
        for match in re.finditer(r"class\s+(CompProperties_\w+)[^{]*\{", text):
            body = class_body(text, match.end() - 1)
            fields: dict[str, str] = {}
            for field in re.finditer(r"public\s+(\w+)\s+(\w+)\s*(?:=|;)", body):
                type_name, field_name = field.group(1), field.group(2)
                if type_name in enums:
                    fields[field_name] = type_name
            if fields:
                result[match.group(1)] = fields
    return result


def validate_xml_enum_values() -> None:
    """
    校验 XML 里按成员名写的枚举字段。

    这类错（例如把 <kind> 写成另一个枚举的成员名）XML 是合法的、DefOf/翻译检查也都过得去，
    只有进游戏读 def 时才炸（ParseHelper.FromString 会抛 ArgumentException，整个 def 加载失败）。
    """
    enums = collect_enum_members()
    if not enums:
        fail("no C# enums found under Source/DMSNF")
    comp_fields = collect_comp_props_enum_fields(enums)

    checked = 0
    for xml_path in iter_project_xml():
        try:
            tree = ET.parse(xml_path)
        except ET.ParseError:
            continue  # 已经在 validate_xml_well_formed 里报过
        root = tree.getroot()
        if root.tag != "Defs":
            continue
        parent_map = {child: parent for parent in root.iter() for child in parent}
        for li in root.iter("li"):
            cls = (li.get("Class") or "").split(".")[-1]
            fields = comp_fields.get(cls)
            if not fields:
                continue
            for child in li:
                enum_name = fields.get(child.tag)
                if enum_name is None:
                    continue
                value = (child.text or "").strip()
                if value not in enums[enum_name]:
                    location = xml_path.relative_to(ROOT)
                    owner = enclosing_def_name(parent_map, li)
                    fail(
                        f"{location}: <{child.tag}>{value}</{child.tag}> in {cls}{owner} "
                        f"is not a member of {enum_name} "
                        f"(valid values: {', '.join(sorted(enums[enum_name]))})"
                    )
                checked += 1
    print(f"OK: {checked} XML enum values match their C# enums")


def enclosing_def_name(parent_map: dict, node) -> str:
    current = parent_map.get(node)
    while current is not None:
        def_name = current.findtext("defName")
        if def_name:
            return f" (defName {def_name.strip()})"
        current = parent_map.get(current)
    return ""


def validate_version_consistency() -> None:
    about_path = ROOT / "About" / "About.xml"
    if not about_path.exists():
        fail("About/About.xml not found")
    try:
        about_tree = ET.parse(about_path)
    except ET.ParseError as e:
        fail(f"About/About.xml: XML parse error: {e}")
    mod_version = about_tree.getroot().findtext("modVersion")
    if not mod_version:
        fail("About.xml does not define modVersion")

    assembly_path = ROOT / "Source" / "DMSNF" / "Properties" / "AssemblyInfo.cs"
    if not assembly_path.exists():
        fail("Source/DMSNF/Properties/AssemblyInfo.cs not found")
    text = assembly_path.read_text(encoding="utf-8")
    match = re.search(r'\[assembly:\s*AssemblyVersion\("([^"]+)"\)\]', text)
    if not match:
        fail("AssemblyInfo.cs does not contain AssemblyVersion")
    assembly_version = match.group(1)

    about_parts = mod_version.strip().split(".")
    asm_parts = assembly_version.strip().split(".")
    if len(asm_parts) != 4 or about_parts != asm_parts[: len(about_parts)]:
        fail(
            f"version mismatch: About.xml modVersion={mod_version}, "
            f"AssemblyInfo.cs AssemblyVersion={assembly_version}"
        )
    readme_path = ROOT / "README.md"
    if not readme_path.exists():
        fail("README.md not found")
    readme_text = readme_path.read_text(encoding="utf-8")
    readme_match = re.search(r"Mod\s*版本[：:]\s*\**\s*([0-9]+(?:\.[0-9]+)+)", readme_text)
    if not readme_match:
        fail("README.md does not declare the current Mod version")
    readme_version = readme_match.group(1)
    if readme_version != mod_version:
        fail(
            f"version mismatch: About.xml modVersion={mod_version}, "
            f"README.md Mod version={readme_version}"
        )

    changelog_path = ROOT / "CHANGELOG.md"
    if not changelog_path.exists():
        fail("CHANGELOG.md not found")
    changelog_text = changelog_path.read_text(encoding="utf-8")
    if f"## [{mod_version}]" not in changelog_text:
        fail(f"CHANGELOG.md does not contain a '## [{mod_version}]' section")

    print(
        f"OK: About.xml modVersion {mod_version} matches AssemblyVersion "
        f"{assembly_version}, README.md and CHANGELOG.md"
    )

def validate_load_folders() -> None:
    load_folders_path = ROOT / "LoadFolders.xml"
    if not load_folders_path.exists():
        fail("LoadFolders.xml not found")
    try:
        tree = ET.parse(load_folders_path)
    except ET.ParseError as e:
        fail(f"LoadFolders.xml: XML parse error: {e}")

    missing = []
    count = 0
    for li in tree.getroot().findall(".//li"):
        text = (li.text or "").strip()
        if text in ("", "/"):
            continue
        target = ROOT / text.lstrip("/")
        if not target.exists():
            missing.append(text)
        count += 1
    if missing:
        fail(f"LoadFolders entries point to missing directories/files: {missing}")
    print(f"OK: {count} LoadFolders entries point to existing paths")


def validate_procurement_bundles() -> None:
    catalog_paths = [
        ROOT / "1.7" / "Defs" / "ColonialOffice" / "DMSNF_MaterielCatalog.xml",
        ROOT / "1.7" / "Mods" / "Combat Extended" / "Defs" / "DMSNF_MaterielCatalog_CE.xml",
    ]
    known_entries: set[str] = set()
    for catalog_path in catalog_paths:
        if not catalog_path.exists():
            continue
        tree = ET.parse(catalog_path)
        for node in tree.getroot():
            def_name = node.findtext("defName")
            if def_name:
                known_entries.add(def_name.strip())

    bundle_paths = [
        ROOT / "1.7" / "Defs" / "ColonialOffice" / "DMSNF_ProcurementBundles.xml",
        ROOT / "1.7" / "Mods" / "Combat Extended" / "Defs" / "DMSNF_ProcurementBundles_CE.xml",
    ]
    missing: list[tuple[str, str]] = []
    slot_count = 0
    bundle_count = 0
    for bundle_path in bundle_paths:
        if not bundle_path.exists():
            continue
        tree = ET.parse(bundle_path)
        for bundle in tree.getroot():
            if "ProcurementBundleDef" not in bundle.tag:
                continue
            bundle_count += 1
            bundle_name = bundle.findtext("defName") or "<unnamed>"
            slots = bundle.findall("slots/li")
            if not slots:
                fail(f"{bundle_path.relative_to(ROOT)}: {bundle_name} has no slots")
            for slot in slots:
                slot_count += 1
                entries = slot.findall("catalogEntries/li")
                if not entries:
                    fail(f"{bundle_path.relative_to(ROOT)}: {bundle_name} has an empty catalogEntries slot")
                for entry in entries:
                    entry_name = (entry.text or "").strip()
                    if not entry_name:
                        fail(f"{bundle_path.relative_to(ROOT)}: {bundle_name} has an empty catalog entry")
                    if entry_name not in known_entries:
                        missing.append((bundle_name, entry_name))

    if missing:
        details = ", ".join(f"{bundle}:{entry}" for bundle, entry in missing)
        fail(f"procurement bundle references missing catalog entries: {details}")
    print(
        f"OK: {bundle_count} procurement bundles / {slot_count} slots "
        f"reference {len(known_entries)} known catalog entries"
    )


def validate_aerospace_program() -> None:
    """Check the aerospace activity -> research gate graph.

    Hard failures: missing activities, data-only activities used as records,
    missing research prerequisites, prerequisite cycles that would deadlock,
    and data requirements that are unreachable even if every external event fires.

    Informational: which gated projects a DMSNF test stand alone can finish.
    Everything else is blocked on PFL/vanilla flight events.
    """
    research_dir = ROOT / "1.7" / "Defs" / "Research"
    if not research_dir.exists():
        print("SKIP: 1.7/Defs/Research not found")
        return

    activities = {}
    projects = {}
    for xml_path in sorted(research_dir.rglob("*.xml")):
        tree = ET.parse(xml_path)
        for node in tree.getroot():
            if node.tag.endswith("AerospaceActivityDef"):
                def_name = (node.findtext("defName") or "").strip()
                if not def_name:
                    continue
                activities[def_name] = {
                    "source": (node.findtext("source") or "External").strip(),
                    "research": (node.findtext("researchPrerequisite") or "").strip(),
                    "grants_record": (node.findtext("grantsTestRecord") or "true").strip().lower() == "true",
                    "data": float((node.findtext("firstCompletionData") or "0").strip() or 0),
                }
            elif node.tag == "ResearchProjectDef":
                def_name = (node.findtext("defName") or "").strip()
                if not def_name:
                    continue
                prereqs = {(li.text or "").strip() for li in node.findall("prerequisites/li")}
                requirement = None
                for li in node.findall("modExtensions/li"):
                    if not (li.get("Class") or "").endswith("ModExtension_AerospaceResearchRequirement"):
                        continue
                    requirement = {
                        "data": float((li.findtext("aerospaceDataRequired") or "0").strip() or 0),
                        "records": [(x.text or "").strip() for x in li.findall("requiredTestRecords/li")],
                    }
                projects[def_name] = {"prereqs": prereqs, "requirement": requirement}

    if not activities:
        fail("no AerospaceActivityDef found under 1.7/Defs/Research")

    for name, activity in activities.items():
        if activity["source"] not in ("External", "TestStand"):
            fail(
                f"activity {name} has invalid source '{activity['source']}' "
                f"(expected External or TestStand)"
            )
        if activity["research"] and activity["research"] not in projects:
            fail(
                f"activity {name} references missing ResearchProjectDef "
                f"'{activity['research']}'"
            )

    def ancestors(name):
        seen = set()
        stack = list(projects.get(name, {}).get("prereqs", []))
        while stack:
            prereq = stack.pop()
            if prereq in seen:
                continue
            seen.add(prereq)
            stack.extend(projects.get(prereq, {}).get("prereqs", []))
        return seen

    gated = {name for name, project in projects.items() if project["requirement"]}
    for name in sorted(gated):
        requirement = projects[name]["requirement"]
        anc = ancestors(name)
        for record_name in requirement["records"]:
            activity = activities.get(record_name)
            if activity is None:
                fail(f"research {name} requires missing activity '{record_name}'")
            if not activity["grants_record"]:
                fail(f"research {name} requires data-only activity '{record_name}'")
            if not activity["research"]:
                fail(f"activity '{record_name}' has no researchPrerequisite")
            if activity["research"] not in anc:
                fail(
                    f"research {name} requires '{record_name}', but its prerequisite "
                    f"'{activity['research']}' is not an ancestor of {name} "
                    f"(the gate would deadlock)"
                )
        available_all = sum(
            activity["data"] for activity in activities.values()
            if not activity["research"] or activity["research"] in anc
        )
        if available_all + 0.001 < requirement["data"]:
            fail(
                f"research {name} requires {requirement['data']:.0f} data, but only "
                f"{available_all:.0f} is available before it even if every external "
                f"event fires"
            )

    # Fixed point: which gates can a DMSNF test stand finish without PFL/vanilla events?
    reachable = {name for name in projects if name not in gated}
    changed = True
    while changed:
        changed = False
        for name in sorted(gated - reachable):
            requirement = projects[name]["requirement"]
            if any(
                prereq in gated and prereq not in reachable
                for prereq in projects[name]["prereqs"]
            ):
                continue
            available_dmsnf = sum(
                activity["data"] for activity in activities.values()
                if activity["source"] == "TestStand"
                and (not activity["research"] or activity["research"] in reachable)
            )
            if available_dmsnf + 0.001 < requirement["data"]:
                continue
            records_ok = True
            for record_name in requirement["records"]:
                activity = activities[record_name]
                if activity["source"] != "TestStand":
                    records_ok = False
                    break
                if activity["research"] and activity["research"] not in reachable:
                    records_ok = False
                    break
            if not records_ok:
                continue
            reachable.add(name)
            changed = True

    dmsnf_closed = sorted(gated & reachable)
    external_blocked = sorted(gated - reachable)
    print(
        f"OK: {len(activities)} aerospace activities / {len(projects)} research projects "
        f"({len(gated)} gated); full-graph data/record reachability OK"
    )
    print(
        f"INFO: DMSNF test stands alone can finish {len(dmsnf_closed)}/{len(gated)} "
        f"gated projects: {', '.join(dmsnf_closed) if dmsnf_closed else 'none'}"
    )
    if external_blocked:
        print(
            "INFO: gated projects blocked on PFL/vanilla flight events: "
            + ", ".join(external_blocked)
        )


CLASS_REF_PATTERNS = [
    (re.compile(r"<thingClass>\s*([^<\s]+)\s*</thingClass>"), "thingClass"),
    (re.compile(r'Class="\s*([^"]+?)\s*"'), "Class="),
    (re.compile(r"<driverClass>\s*([^<\s]+)\s*</driverClass>"), "driverClass"),
    (re.compile(r"<giverClass>\s*([^<\s]+)\s*</giverClass>"), "giverClass"),
    # Def 根节点直接写成全限定类名，例如 <DMSNF.SpaceProject.AerospaceActivityDef>
    (re.compile(r"<([A-Za-z_]\w*(?:\.[A-Za-z_]\w*)+)[\s>/]"), "Def element"),
]

# 贴图借用原版或前置模组的路径：原版贴图打包在 Unity 资源里，磁盘上找不到，
# 只能按前缀/精确路径放行，避免把“原版贴图”误报成缺失。
EXTERNAL_TEXPATH_PREFIXES = ("Things/Mote/", "Terrain/Surfaces/")
EXTERNAL_TEXPATHS = {
    "Things/Building/Furniture/ShelfSmall",  # 原版家具贴图（DMSNF_FeedContainer / DMSNF_RailTrack 借用）
    "Things/Skyfaller/MobileCargoLifter",    # Dead-Man-Switch 核心模组
}

# Graphic_Multi 的方向后缀。贴图按方向拆文件时，只要有一个方向就能加载。
TEXTURE_SUFFIXES = ("north", "east", "south", "west")


def collect_source_types() -> set[str]:
    """C# 源文件里声明的 namespace.type 全名集合。"""
    known: set[str] = set()
    for cs_path in sorted((ROOT / "Source" / "DMSNF").rglob("*.cs")):
        text = strip_cs_comments(cs_path.read_text(encoding="utf-8-sig"))
        match = re.search(r"(?m)^\s*namespace\s+([\w.]+)", text)
        if not match:
            continue
        namespace = match.group(1)
        for type_name in re.findall(r"(?:class|struct|enum|interface)\s+([A-Za-z_]\w*)", text):
            known.add(f"{namespace}.{type_name}")
    return known


def validate_class_references() -> None:
    """XML 里按全限定名引用的类，必须在 Source/DMSNF 里真实存在。

    Def 的 thingClass / Class= / driverClass / giverClass 都按字符串解析，
    改名时漏掉一处，编译期不会报，只有游戏加载才炸。

    已知边界：类型表只来自 `Source/DMSNF`。若某条 XML 引用了依赖程序集里的类型
    （DMS 核心、PFL 等），这里会误报，届时需要把该类型加进白名单。
    """
    known = collect_source_types()
    if not known:
        fail("no C# types found under Source/DMSNF")

    missing: list[str] = []
    checked = 0
    for xml_path in iter_project_xml():
        text = xml_path.read_text(encoding="utf-8-sig")
        for pattern, kind in CLASS_REF_PATTERNS:
            for raw_value in pattern.findall(text):
                # Class="Namespace.Type, AssemblyName" 允许带程序集名，只校验类型部分
                value = raw_value.split(",")[0].strip()
                if "." not in value or not value.startswith(("DMSNF.", "DMS.")):
                    continue
                checked += 1
                if value not in known:
                    missing.append(f"{xml_path.relative_to(ROOT).as_posix()} ({kind}) -> {value}")

    if missing:
        fail("XML references unknown C# types:\n  " + "\n  ".join(sorted(set(missing))))
    print(f"OK: {checked} XML class references resolve to C# types")


def texture_exists(tex_path: str) -> bool:
    """按 RimWorld 的加载规则判断 texPath 能否解析到贴图。

    graphicClass 不同，磁盘上的落法也不同：
    - Graphic_Single：`<path>.png`
    - Graphic_Multi：`<path>_{north,east,south,west}.png`；缺 west 由 east 镜像、
      缺 north 回退 south 等（`Verse/Graphic_Multi.cs:71-140`），所以有一个方向图就能加载
    - Graphic_Collection 家族（Graphic_StackCount / Graphic_Appearances）：texPath 指向
      **目录**，`Graphic_Collection.Init` 用 `ContentFinder.GetAllInFolder(req.path)` 收同名目录里的贴图
      （例：`Things/Resource/Ceramet` → `Textures/Things/Resource/Ceramet/Ceramet_{a,b,c}.png`）
    """
    textures = ROOT / "Textures"
    if (textures / f"{tex_path}.png").exists():
        return True
    if any((textures / f"{tex_path}_{suffix}.png").exists() for suffix in TEXTURE_SUFFIXES):
        return True
    folder = textures / tex_path
    return folder.is_dir() and any(folder.glob("*.png"))


def collect_texpaths() -> list[tuple[str, str]]:
    """XML 的 <texPath> 与 C# 里以 "Things/" 开头的字符串字面量。"""
    found: list[tuple[str, str]] = []
    for xml_path in iter_project_xml():
        text = xml_path.read_text(encoding="utf-8-sig")
        for match in re.finditer(r"<texPath>\s*([^<\s]+)\s*</texPath>", text):
            found.append((xml_path.relative_to(ROOT).as_posix(), match.group(1)))
    for cs_path in sorted((ROOT / "Source" / "DMSNF").rglob("*.cs")):
        text = strip_cs_comments(cs_path.read_text(encoding="utf-8-sig"))
        for match in re.finditer(r'"(Things/[^"]+)"', text):
            found.append((cs_path.relative_to(ROOT).as_posix(), match.group(1)))
    return found


def validate_texpaths() -> None:
    """每条 texPath 都要能解析到贴图，避免“改目录漏改一处 → 进游戏白图”。"""
    missing: list[str] = []
    checked = 0
    for where, tex_path in collect_texpaths():
        if tex_path.startswith(EXTERNAL_TEXPATH_PREFIXES) or tex_path in EXTERNAL_TEXPATHS:
            continue
        checked += 1
        if not texture_exists(tex_path):
            missing.append(f"{where} -> {tex_path}")

    if missing:
        fail("texPath entries resolve to no texture:\n  " + "\n  ".join(sorted(set(missing))))
    print(f"OK: {checked} texPath entries resolve to texture files")


def validate_space_research_bench() -> None:
    """空天计划的研究项目不得落在简易研究台上。

    历史上 `DMSNF_ASP_*` 曾误写 `SimpleResearchBench`（`dbf43b7` 修掉）；这条防复发，
    避免刚开局就能点后期航天项目。扫描范围是全部配置 XML，不限于 `Defs/Research/`，
    防止项目写在别处时漏检。
    """
    wrong: list[str] = []
    checked = 0

    for xml_path in iter_project_xml():
        tree = ET.parse(xml_path)
        for node in tree.getroot():
            if node.tag != "ResearchProjectDef":
                continue
            def_name = (node.findtext("defName") or "").strip()
            if not def_name.startswith("DMSNF_ASP_"):
                continue
            checked += 1
            bench = (node.findtext("requiredResearchBuilding") or "").strip()
            if bench == "SimpleResearchBench":
                wrong.append(f"{def_name} ({xml_path.relative_to(ROOT).as_posix()})")

    if not checked:
        fail("no DMSNF_ASP_* ResearchProjectDef found")
    if wrong:
        fail("space research projects must not require SimpleResearchBench: " + ", ".join(wrong))
    print(f"OK: {checked} space research projects avoid SimpleResearchBench")


# 依赖程序集里、XML 按全限定名引用的类型。它们不在 Source/DMSNF，
# validate_class_references 按前缀跳过（`validate_config.py:661` 只认 DMSNF. / DMS.），
# 所以单独做存在性白名单：FFF 改名或手滑时在这里 FAIL，
# 而不是进游戏后 RimWorld 静默丢弃 modExtension、环境限制悄悄失效。
EXTERNAL_CLASS_WHITELIST = {
    "Fortified.ModExt_EnvironmentalBill",      # 配方环境需求（载荷配方用）
    "Fortified.ModExtension_AutoWorkTable",    # 自动工作台
    "Fortified.ModExtension_RecipeInheritance",  # 配方继承
    "Fortified.Structures.ScenPart_AddStartingStructure",
}
LOCAL_CLASS_PREFIXES = ("DMSNF.", "DMS.")


def validate_external_class_references() -> None:
    """XML 引用的外部程序集类型必须命中白名单。

    边界：白名单是手写常量，FFF 新增可用类型时需同步登记；
    这条闸门只防「已登记的类型被改名 / 被写错」，不判断类型是否真的存在。
    """
    unknown: list[str] = []
    checked = 0
    class_ref = CLASS_REF_PATTERNS[1][0]  # Class="…"

    for xml_path in iter_project_xml():
        text = xml_path.read_text(encoding="utf-8-sig")
        for raw_value in class_ref.findall(text):
            value = raw_value.split(",")[0].strip()
            if "." not in value or value.startswith(LOCAL_CLASS_PREFIXES):
                continue
            checked += 1
            if value not in EXTERNAL_CLASS_WHITELIST:
                unknown.append(f"{xml_path.relative_to(ROOT).as_posix()} -> {value}")

    if unknown:
        fail(
            "XML references unknown external types "
            "(not in Source/DMSNF, not in EXTERNAL_CLASS_WHITELIST):\n  "
            + "\n  ".join(sorted(set(unknown)))
        )
    print(f"OK: {checked} external class references matched whitelist")


def main() -> None:
    validate_xml_well_formed()
    def_names = collect_def_names()
    print(f"OK: collected {len(def_names)} defs from Defs XML")
    validate_defof(def_names)
    key_sets = validate_keyed_localization()
    validate_used_translation_keys(key_sets)
    validate_definjected(def_names)
    validate_xml_enum_values()
    validate_aerospace_program()
    validate_procurement_bundles()
    validate_version_consistency()
    validate_load_folders()
    validate_class_references()
    validate_external_class_references()
    validate_texpaths()
    validate_space_research_bench()
    print("All DMSNF config validation checks passed.")


if __name__ == "__main__":
    main()
