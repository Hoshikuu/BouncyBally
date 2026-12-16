#!/usr/bin/env python3
"""Bidirectional Excel (.xlsx) Export & Import tool for BouncyBally Skills & Goals.

Zero external dependencies — uses Python 3.12 standard library only (zipfile, xml.etree.ElementTree).

Usage:
    python3 Tools/excel_sync.py export [--skills] [--goals]
    python3 Tools/excel_sync.py import [--dry-run] [--skills] [--goals]
"""

from __future__ import annotations

import argparse
import math
import pathlib
import re
import sys
import zipfile
import xml.etree.ElementTree as ET
from dataclasses import dataclass, field
from typing import Any


# ---------------------------------------------------------------------------
# Enum Definitions (also cross-checked against C# sources when present)
# ---------------------------------------------------------------------------

DEFAULT_SKILL_EFFECT_ENUM: dict[int, str] = {
    0: "BallValue",
    1: "BallCount",
    2: "BallSpeed",
    3: "PinBonus",
    4: "SlotBonus",
    5: "UnlockBall",
    6: "BoardRows",
    7: "SlotMultiplier",
    8: "Cooldown",
    9: "RewardMultiplier",
    10: "AutoLaunch",
    11: "Custom",
    12: "PinTweaker",
    13: "Workshop",
    14: "Luck",
    15: "SplitBatch",
    18: "UnlockBatch",
    19: "AutoBatchValue",
    20: "AutoBatchCount",
    21: "AutoBatchSpeed",
    22: "AutoBatchCooldown",
    23: "AutoBatchMultiplier",
    24: "UnlockBatchEffect",
    25: "UpgradeBatchEffectChance",
    26: "UpgradeBatchEffectPower",
}

DEFAULT_CHALLENGE_METRIC_ENUM: dict[int, str] = {
    0: "Earned",
    1: "BatchValue",
    2: "ManualBatches",
    3: "EdgeRatio",
    4: "CompletedBatches",
    5: "DistinctModules",
    6: "UnlockedBalls",
    7: "SkillLevels",
    8: "UnlockedBatches",
    9: "BoardRows",
    10: "PrestigeCount",
    11: "EdgeLandings",
    12: "TotalPinLevels",
    13: "UnlockedBatchEffects",
    14: "SplitBatches",
}


def parse_cs_enum(cs_path: pathlib.Path, enum_name: str, fallback: dict[int, str]) -> dict[int, str]:
    """Parse a C# enum's integer-to-name mapping from source, falling back if not found."""
    if not cs_path.exists():
        return dict(fallback)
    text = cs_path.read_text(encoding="utf-8")
    m = re.search(rf"public\s+enum\s+{re.escape(enum_name)}\s*\{{([^}}]+)\}}", text, re.S)
    if not m:
        return dict(fallback)
    body = re.sub(r"//.*", "", m.group(1))
    result: dict[int, str] = {}
    next_val = 0
    for token in body.split(","):
        token = token.strip()
        if not token:
            continue
        if "=" in token:
            name, val_str = [p.strip() for p in token.split("=", 1)]
            val = int(val_str, 0)
        else:
            name = token
            val = next_val
        result[val] = name
        next_val = val + 1
    return result if result else dict(fallback)


# ---------------------------------------------------------------------------
# Project Asset & GUID Registry
# ---------------------------------------------------------------------------

@dataclass
class AssetRef:
    file_id: int = 0
    guid: str = ""
    asset_type: int = 0

    @property
    def is_null(self) -> bool:
        return self.file_id == 0 or not self.guid


@dataclass
class AssetRegistry:
    root: pathlib.Path
    guid_to_path: dict[str, str] = field(default_factory=dict)
    path_to_guid: dict[str, str] = field(default_factory=dict)
    # Category-specific lookups: stem/name/relpath -> guid
    skills_by_key: dict[str, str] = field(default_factory=dict)
    balls_by_key: dict[str, str] = field(default_factory=dict)
    effects_by_key: dict[str, str] = field(default_factory=dict)
    sprites_by_key: dict[str, str] = field(default_factory=dict)
    actions_by_key: dict[str, str] = field(default_factory=dict)
    # Ordered lists for Reference_Enums sheet
    skill_names: list[tuple[str, str]] = field(default_factory=list)  # (stem, AssetPath)
    ball_names: list[str] = field(default_factory=list)
    effect_names: list[str] = field(default_factory=list)
    action_names: list[str] = field(default_factory=list)

    @classmethod
    def build(cls, root: pathlib.Path) -> "AssetRegistry":
        reg = cls(root=root)
        reg._scan_meta_dir(root / "Assets/Skills", reg.skills_by_key, ".asset", collect_pairs=reg.skill_names)
        reg._scan_meta_dir(root / "Assets/Balls", reg.balls_by_key, ".asset", collect_names=reg.ball_names)
        reg._scan_meta_dir(root / "Assets/Resources/ExtraBalls", reg.balls_by_key, ".asset", collect_names=reg.ball_names)
        reg._scan_meta_dir(root / "Assets/Effects", reg.effects_by_key, ".asset", collect_names=reg.effect_names)
        reg._scan_meta_dir(root / "Assets/Art", reg.sprites_by_key, None)

        # Also scan any remaining .meta files under Assets/ so all GUIDs are known
        for meta in sorted((root / "Assets").rglob("*.meta")):
            asset_path = str(meta.relative_to(root))[:-5].replace("\\", "/")
            guid = cls._read_guid(meta)
            if guid:
                reg.guid_to_path.setdefault(guid, asset_path)
                reg.path_to_guid.setdefault(asset_path, guid)
                # Detect SkillAction assets if any exist
                p = root / asset_path
                if asset_path.endswith(".asset") and p.exists():
                    head = p.read_text(encoding="utf-8", errors="replace")[:600]
                    if "SkillAction" in head and "SkillDefinition" not in head:
                        stem = p.stem
                        reg._register_key(reg.actions_by_key, stem, asset_path, guid)
                        if stem not in reg.action_names:
                            reg.action_names.append(stem)

        reg.ball_names.sort(key=str.casefold)
        reg.effect_names.sort(key=str.casefold)
        reg.action_names.sort(key=str.casefold)
        reg.skill_names.sort(key=lambda pair: pair[1].casefold())
        return reg

    @staticmethod
    def _read_guid(meta_path: pathlib.Path) -> str:
        text = meta_path.read_text(encoding="utf-8", errors="replace")
        m = re.search(r"^guid:\s*([0-9a-fA-F]+)", text, re.M)
        return m.group(1).lower() if m else ""

    @staticmethod
    def _register_key(table: dict[str, str], stem: str, asset_path: str, guid: str) -> None:
        table[guid.lower()] = guid
        table[asset_path] = guid
        table[asset_path.lower()] = guid
        table[stem] = guid
        table[stem.lower()] = guid

    def _scan_meta_dir(
        self,
        directory: pathlib.Path,
        target_map: dict[str, str],
        required_ext: str | None,
        collect_names: list[str] | None = None,
        collect_pairs: list[tuple[str, str]] | None = None,
    ) -> None:
        if not directory.exists():
            return
        for meta in sorted(directory.rglob("*.meta")):
            asset_file = meta.with_suffix("")  # strips .meta
            if not asset_file.is_file():
                continue
            if required_ext and asset_file.suffix.lower() != required_ext:
                continue
            guid = self._read_guid(meta)
            if not guid:
                continue
            rel = str(asset_file.relative_to(self.root)).replace("\\", "/")
            self.guid_to_path[guid] = rel
            self.path_to_guid[rel] = guid
            self._register_key(target_map, asset_file.stem, rel, guid)
            if collect_names is not None and asset_file.stem not in collect_names:
                collect_names.append(asset_file.stem)
            if collect_pairs is not None:
                collect_pairs.append((asset_file.stem, rel))

    def guid_to_display(self, ref: AssetRef, use_path: bool = False) -> str:
        if ref.is_null:
            return ""
        rel = self.guid_to_path.get(ref.guid.lower())
        if not rel:
            return ref.guid
        if use_path:
            return rel
        return pathlib.Path(rel).stem

    def resolve_to_guid(self, value: str, category_map: dict[str, str], label: str) -> str:
        v = value.strip()
        if not v:
            return ""
        if v in category_map:
            return category_map[v]
        if v.lower() in category_map:
            return category_map[v.lower()]
        if v in self.path_to_guid:
            return self.path_to_guid[v]
        if re.fullmatch(r"[0-9a-fA-F]{32}", v):
            return v.lower()
        raise ValueError(f"Cannot resolve {label} reference: {value!r}")


# ---------------------------------------------------------------------------
# Unity YAML Parsing & Surgical Updating
# ---------------------------------------------------------------------------

_REF_RE = re.compile(
    r"\{\s*fileID:\s*(-?\d+)(?:\s*,\s*guid:\s*([0-9a-fA-F]+)\s*,\s*type:\s*(\d+))?\s*\}"
)
_VEC2_RE = re.compile(r"\{\s*x:\s*([^,\s]+)\s*,\s*y:\s*([^}\s]+)\s*\}")


def parse_unity_ref(raw: str) -> AssetRef:
    m = _REF_RE.search(raw.strip())
    if not m:
        return AssetRef()
    fid = int(m.group(1))
    guid = (m.group(2) or "").lower()
    atype = int(m.group(3) or 0)
    return AssetRef(file_id=fid, guid=guid, asset_type=atype)


def parse_yaml_scalar_str(raw: str) -> str:
    """Decode a single-line Unity YAML scalar string."""
    s = raw.strip()
    if not s:
        return ""
    if len(s) >= 2 and s[0] == '"' and s[-1] == '"':
        inner = s[1:-1]
        out: list[str] = []
        i = 0
        while i < len(inner):
            ch = inner[i]
            if ch == "\\" and i + 1 < len(inner):
                nxt = inner[i + 1]
                if nxt == "n":
                    out.append("\n")
                elif nxt == "r":
                    out.append("\r")
                elif nxt == "t":
                    out.append("\t")
                elif nxt == '"':
                    out.append('"')
                elif nxt == "\\":
                    out.append("\\")
                else:
                    out.append(nxt)
                i += 2
            else:
                out.append(ch)
                i += 1
        return "".join(out)
    if len(s) >= 2 and s[0] == "'" and s[-1] == "'":
        return s[1:-1].replace("''", "'")
    return s


def format_yaml_scalar_str(val: str) -> str:
    """Format a string safely for Unity YAML."""
    if val == "":
        return '""'
    needs_quotes = (
        val != val.strip()
        or any(c in val for c in (":", "#", '"', "'", "\n", "\r", "\t", "\\"))
        or val[0] in "-[]{}&*!|>%@`,"
        or val.lower() in ("true", "false", "null", "~", "yes", "no", "on", "off")
    )
    if not needs_quotes:
        # Also quote if it looks like a pure number so Unity doesn't misread it
        try:
            float(val)
            needs_quotes = True
        except ValueError:
            pass
    if not needs_quotes:
        return val
    escaped = (
        val.replace("\\", "\\\\")
        .replace('"', '\\"')
        .replace("\n", "\\n")
        .replace("\r", "\\r")
        .replace("\t", "\\t")
    )
    return f'"{escaped}"'


def parse_yaml_number(raw: str) -> int | float:
    s = raw.strip()
    if re.fullmatch(r"-?\d+", s):
        return int(s)
    return float(s)


def format_yaml_number(val: int | float) -> str:
    if isinstance(val, int) and not isinstance(val, bool):
        return str(val)
    f = float(val)
    if f.is_integer() and abs(f) < 1e15:
        return str(int(f))
    return repr(f)


def parse_asset_fields(text: str) -> dict[str, Any]:
    """Parse serialized MonoBehaviour fields from a Unity .asset YAML file."""
    lines = text.splitlines()
    fields: dict[str, Any] = {}
    i = 0
    in_mono = False
    while i < len(lines):
        line = lines[i]
        if line.startswith("MonoBehaviour:"):
            in_mono = True
            i += 1
            continue
        if not in_mono:
            i += 1
            continue
        # Top-level field inside MonoBehaviour (2-space indent)
        m = re.match(r"^  ([A-Za-z_][A-Za-z0-9_]*):(.*)$", line)
        if not m:
            i += 1
            continue
        key = m.group(1)
        rest = m.group(2).strip()
        if rest == "" and i + 1 < len(lines) and lines[i + 1].startswith("  - "):
            # YAML list
            items: list[str] = []
            j = i + 1
            while j < len(lines) and lines[j].startswith("  - "):
                items.append(lines[j][4:].strip())
                j += 1
            fields[key] = items
            i = j
            continue
        fields[key] = rest
        i += 1
    return fields


def update_asset_yaml(
    original_text: str,
    updates: dict[str, str | list[str]],
) -> str:
    """Surgically replace only the specified fields in a Unity .asset YAML text.

    `updates` maps field_name -> new formatted value string (after `field: `)
    or list of formatted item strings (for list fields like `targetBalls`).
    """
    if not updates:
        return original_text
    lines = original_text.splitlines()
    out: list[str] = []
    i = 0
    in_mono = False
    while i < len(lines):
        line = lines[i]
        if line.startswith("MonoBehaviour:"):
            in_mono = True
            out.append(line)
            i += 1
            continue
        if in_mono:
            m = re.match(r"^  ([A-Za-z_][A-Za-z0-9_]*):(.*)$", line)
            if m and m.group(1) in updates:
                key = m.group(1)
                new_val = updates[key]
                # Skip any existing list items under this key
                j = i + 1
                if m.group(2).strip() == "":
                    while j < len(lines) and lines[j].startswith("  - "):
                        j += 1
                if isinstance(new_val, list):
                    if not new_val:
                        out.append(f"  {key}: []")
                    else:
                        out.append(f"  {key}:")
                        for item in new_val:
                            out.append(f"  - {item}")
                else:
                    out.append(f"  {key}: {new_val}")
                i = j
                continue
        out.append(line)
        i += 1
    trailing = "\n" if original_text.endswith("\n") else ""
    return "\n".join(out) + trailing


# ---------------------------------------------------------------------------
# Pure Python Stdlib OOXML (.xlsx) Writer & Reader
# ---------------------------------------------------------------------------

def col_index_to_letter(idx: int) -> str:
    """0-based column index -> Excel column letters (0 -> A, 25 -> Z, 26 -> AA)."""
    letters: list[str] = []
    n = idx + 1
    while n > 0:
        n, rem = divmod(n - 1, 26)
        letters.append(chr(65 + rem))
    return "".join(reversed(letters))


def col_letter_to_index(col_str: str) -> int:
    """Excel column letters -> 0-based column index."""
    idx = 0
    for ch in col_str:
        if ch.isalpha():
            idx = idx * 26 + (ord(ch.upper()) - 64)
    return idx - 1


def _xml_escape(text: str) -> str:
    # Strip invalid XML 1.0 control chars except \t, \n, \r
    cleaned = "".join(
        ch for ch in text
        if ch in ("\t", "\n", "\r") or (ord(ch) >= 0x20 and ord(ch) != 0xFFFE and ord(ch) != 0xFFFF)
    )
    return (
        cleaned.replace("&", "&amp;")
        .replace("<", "&lt;")
        .replace(">", "&gt;")
        .replace('"', "&quot;")
    )


@dataclass
class SheetSpec:
    name: str
    headers: list[str]
    rows: list[list[Any]]
    freeze_header: bool = True
    auto_filter: bool = True


def _compute_col_widths(headers: list[str], rows: list[list[Any]]) -> list[float]:
    widths = [max(len(h) + 4, 10) for h in headers]
    for row in rows:
        for c_idx, val in enumerate(row):
            if c_idx >= len(widths):
                continue
            if val is None or val == "":
                continue
            s = str(val)
            # Use longest line if multiline
            longest = max((len(part) for part in s.splitlines()), default=0)
            widths[c_idx] = max(widths[c_idx], min(longest + 3, 56))
    return [float(w) for w in widths]


def _build_worksheet_xml(sheet: SheetSpec) -> bytes:
    num_cols = len(sheet.headers)
    num_rows = len(sheet.rows) + 1
    widths = _compute_col_widths(sheet.headers, sheet.rows)

    parts: list[str] = [
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>',
        '<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"'
        ' xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">',
    ]

    # SheetViews (frozen top row)
    if sheet.freeze_header:
        parts.append(
            '<sheetViews><sheetView tabSelected="1" workbookViewId="0">'
            '<pane ySplit="1" topLeftCell="A2" activePane="bottomLeft" state="frozen"/>'
            "</sheetView></sheetViews>"
        )
    else:
        parts.append('<sheetViews><sheetView workbookViewId="0"/></sheetViews>')

    parts.append('<sheetFormatPr defaultRowHeight="15"/>')

    # Column widths
    if widths:
        parts.append("<cols>")
        for idx, w in enumerate(widths, start=1):
            parts.append(f'<col min="{idx}" max="{idx}" width="{w:.2f}" customWidth="1"/>')
        parts.append("</cols>")

    # SheetData
    parts.append("<sheetData>")

    # Header row (row 1, style s="1")
    parts.append('<row r="1" ht="22" customHeight="1">')
    for c_idx, h in enumerate(sheet.headers):
        ref = f"{col_index_to_letter(c_idx)}1"
        parts.append(
            f'<c r="{ref}" s="1" t="inlineStr"><is><t xml:space="preserve">{_xml_escape(str(h))}</t></is></c>'
        )
    parts.append("</row>")

    # Data rows
    for r_offset, row in enumerate(sheet.rows, start=2):
        parts.append(f'<row r="{r_offset}">')
        for c_idx, val in enumerate(row):
            if val is None or val == "":
                continue
            ref = f"{col_index_to_letter(c_idx)}{r_offset}"
            if isinstance(val, bool):
                parts.append(f'<c r="{ref}" s="0" t="b"><v>{1 if val else 0}</v></c>')
            elif isinstance(val, (int, float)):
                num_str = str(val) if isinstance(val, int) else repr(val)
                parts.append(f'<c r="{ref}" s="0" t="n"><v>{num_str}</v></c>')
            else:
                parts.append(
                    f'<c r="{ref}" s="0" t="inlineStr"><is><t xml:space="preserve">{_xml_escape(str(val))}</t></is></c>'
                )
        parts.append("</row>")

    parts.append("</sheetData>")

    # AutoFilter must appear after <sheetData>
    if sheet.auto_filter and num_cols > 0 and num_rows >= 1:
        last_col = col_index_to_letter(num_cols - 1)
        parts.append(f'<autoFilter ref="A1:{last_col}{num_rows}"/>')

    parts.append("</worksheet>")
    return "".join(parts).encode("utf-8")


def write_xlsx(output_path: pathlib.Path, sheets: list[SheetSpec]) -> None:
    """Write a valid OOXML .xlsx workbook using stdlib zipfile only."""
    output_path.parent.mkdir(parents=True, exist_ok=True)

    content_types_sheets = "".join(
        f'<Override PartName="/xl/worksheets/sheet{i}.xml" '
        'ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>'
        for i in range(1, len(sheets) + 1)
    )
    content_types = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
        '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">'
        '<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>'
        '<Default Extension="xml" ContentType="application/xml"/>'
        '<Override PartName="/xl/workbook.xml" '
        'ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>'
        '<Override PartName="/xl/styles.xml" '
        'ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>'
        f"{content_types_sheets}"
        "</Types>"
    ).encode("utf-8")

    root_rels = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
        '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
        '<Relationship Id="rId1" '
        'Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" '
        'Target="xl/workbook.xml"/>'
        "</Relationships>"
    ).encode("utf-8")

    wb_sheets = "".join(
        f'<sheet name="{_xml_escape(s.name)}" sheetId="{i}" r:id="rId{i}"/>'
        for i, s in enumerate(sheets, start=1)
    )
    workbook_xml = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
        '<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" '
        'xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">'
        f"<sheets>{wb_sheets}</sheets>"
        "</workbook>"
    ).encode("utf-8")

    wb_rels_items = "".join(
        f'<Relationship Id="rId{i}" '
        'Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" '
        f'Target="worksheets/sheet{i}.xml"/>'
        for i in range(1, len(sheets) + 1)
    )
    styles_rid = len(sheets) + 1
    wb_rels = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
        '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
        f"{wb_rels_items}"
        f'<Relationship Id="rId{styles_rid}" '
        'Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" '
        'Target="styles.xml"/>'
        "</Relationships>"
    ).encode("utf-8")

    # Dark slate header (#1E293B) with bold light text (#F8FAFC)
    styles_xml = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
        '<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">'
        '<fonts count="2">'
        '<font><sz val="11"/><name val="Calibri"/></font>'
        '<font><b/><sz val="11"/><color rgb="FFF8FAFC"/><name val="Calibri"/></font>'
        "</fonts>"
        '<fills count="3">'
        '<fill><patternFill patternType="none"/></fill>'
        '<fill><patternFill patternType="gray125"/></fill>'
        '<fill><patternFill patternType="solid"><fgColor rgb="FF1E293B"/></patternFill></fill>'
        "</fills>"
        '<borders count="1">'
        "<border><left/><right/><top/><bottom/><diagonal/></border>"
        "</borders>"
        '<cellStyleXfs count="1">'
        '<xf numFmtId="0" fontId="0" fillId="0" borderId="0"/>'
        "</cellStyleXfs>"
        '<cellXfs count="2">'
        '<xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>'
        '<xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" '
        'applyFont="1" applyFill="1" applyAlignment="1">'
        '<alignment vertical="center"/>'
        "</xf>"
        "</cellXfs>"
        '<cellStyles count="1">'
        '<cellStyle name="Normal" xfId="0" builtinId="0"/>'
        "</cellStyles>"
        "</styleSheet>"
    ).encode("utf-8")

    with zipfile.ZipFile(output_path, "w", compression=zipfile.ZIP_DEFLATED) as zf:
        zf.writestr("[Content_Types].xml", content_types)
        zf.writestr("_rels/.rels", root_rels)
        zf.writestr("xl/workbook.xml", workbook_xml)
        zf.writestr("xl/_rels/workbook.xml.rels", wb_rels)
        zf.writestr("xl/styles.xml", styles_xml)
        for i, sheet in enumerate(sheets, start=1):
            zf.writestr(f"xl/worksheets/sheet{i}.xml", _build_worksheet_xml(sheet))


def _local_tag(elem: ET.Element) -> str:
    tag = elem.tag
    return tag.split("}", 1)[1] if "}" in tag else tag


def _read_shared_strings(zf: zipfile.ZipFile) -> list[str]:
    if "xl/sharedStrings.xml" not in zf.namelist():
        return []
    root = ET.fromstring(zf.read("xl/sharedStrings.xml"))
    strings: list[str] = []
    for si in root:
        if _local_tag(si) != "si":
            continue
        # Concatenate all <t> descendants (handles both plain <t> and rich-text <r><t>)
        chunks: list[str] = []
        for elem in si.iter():
            if _local_tag(elem) == "t" and elem.text is not None:
                chunks.append(elem.text)
        strings.append("".join(chunks))
    return strings


def _find_sheet_zip_path(zf: zipfile.ZipFile, sheet_name: str) -> str:
    if "xl/workbook.xml" in zf.namelist() and "xl/_rels/workbook.xml.rels" in zf.namelist():
        wb_root = ET.fromstring(zf.read("xl/workbook.xml"))
        rels_root = ET.fromstring(zf.read("xl/_rels/workbook.xml.rels"))
        rid_to_target: dict[str, str] = {}
        for rel in rels_root:
            rid = rel.attrib.get("Id", "")
            target = rel.attrib.get("Target", "")
            if rid and target:
                rid_to_target[rid] = target
        for elem in wb_root.iter():
            if _local_tag(elem) == "sheet" and elem.attrib.get("name") == sheet_name:
                # r:id may be namespaced
                rid = next((v for k, v in elem.attrib.items() if k.endswith("}id") or k == "id"), "")
                target = rid_to_target.get(rid, "")
                if target:
                    clean = target.lstrip("/")
                    return clean if clean.startswith("xl/") else f"xl/{clean}"
    return "xl/worksheets/sheet1.xml"


def read_xlsx_sheet(xlsx_path: pathlib.Path, sheet_name: str) -> tuple[list[str], list[dict[str, Any]]]:
    """Read an .xlsx worksheet into (headers, list_of_row_dicts).

    Supports inlineStr, sharedStrings.xml (t="s"), numeric (t="n" or omitted),
    formula cached values (t="str" or numeric <v>), and booleans (t="b").
    """
    with zipfile.ZipFile(xlsx_path, "r") as zf:
        shared_strings = _read_shared_strings(zf)
        sheet_zip_path = _find_sheet_zip_path(zf, sheet_name)
        ws_root = ET.fromstring(zf.read(sheet_zip_path))

    raw_rows: dict[int, dict[int, Any]] = {}
    for elem in ws_root.iter():
        if _local_tag(elem) != "row":
            continue
        r_attr = elem.attrib.get("r")
        row_idx = int(r_attr) if r_attr else (max(raw_rows.keys(), default=0) + 1)
        row_cells: dict[int, Any] = {}
        fallback_col = 0
        for c in elem:
            if _local_tag(c) != "c":
                continue
            ref = c.attrib.get("r", "")
            if ref:
                col_letters = "".join(ch for ch in ref if ch.isalpha())
                col_idx = col_letter_to_index(col_letters)
            else:
                col_idx = fallback_col
            fallback_col = col_idx + 1

            ctype = c.attrib.get("t", "n")
            val: Any = None
            if ctype == "inlineStr":
                chunks: list[str] = []
                for sub in c.iter():
                    if _local_tag(sub) == "t" and sub.text is not None:
                        chunks.append(sub.text)
                val = "".join(chunks)
            else:
                v_elem = next((sub for sub in c if _local_tag(sub) == "v"), None)
                v_text = v_elem.text if v_elem is not None and v_elem.text is not None else ""
                if ctype == "s":
                    val = shared_strings[int(v_text)] if v_text != "" else ""
                elif ctype == "b":
                    val = v_text == "1"
                elif ctype in ("str", "e"):
                    val = v_text
                else:
                    # Numeric (t="n" or omitted)
                    if v_text == "":
                        val = None
                    elif re.fullmatch(r"-?\d+", v_text):
                        val = int(v_text)
                    else:
                        val = float(v_text)
            row_cells[col_idx] = val
        raw_rows[row_idx] = row_cells

    if 1 not in raw_rows:
        raise ValueError(f"Missing header row in {xlsx_path} ({sheet_name})")

    header_cells = raw_rows[1]
    max_col = max(header_cells.keys())
    headers = [str(header_cells.get(c, "") or "") for c in range(max_col + 1)]

    rows: list[dict[str, Any]] = []
    for r_idx in sorted(raw_rows.keys()):
        if r_idx <= 1:
            continue
        cells = raw_rows[r_idx]
        if not any(v is not None and v != "" for v in cells.values()):
            continue
        row_dict = {headers[c]: cells.get(c, "") for c in range(len(headers)) if headers[c]}
        rows.append(row_dict)
    return headers, rows


# ---------------------------------------------------------------------------
# Skills Export & Import
# ---------------------------------------------------------------------------

SKILL_COLUMNS = [
    "AssetPath",
    "Category",
    "Title",
    "Description",
    "Effect",
    "TargetBalls",
    "UnlockBall",
    "CustomAction",
    "TargetEffect",
    "UnlockEffect",
    "AmountPerLevel",
    "FirstCost",
    "CostGrowth",
    "MaxLevel",
    "PosX",
    "PosY",
    "Prerequisite",
    "PrerequisiteLevel",
    "IconAsset",
    "GUID",
]


def _skill_category(rel_path: str) -> str:
    # rel_path like "Assets/Skills/Auto Batch/Auto Batch Cooldown I.asset"
    parts = pathlib.PurePosixPath(rel_path).parts
    if len(parts) > 3:
        return "/".join(parts[2:-1])
    return ""


def export_skills(root: pathlib.Path, reg: AssetRegistry, enum_map: dict[int, str], out_path: pathlib.Path) -> int:
    skill_files = sorted((root / "Assets/Skills").rglob("*.asset"))
    rows: list[list[Any]] = []
    for p in skill_files:
        rel_path = str(p.relative_to(root)).replace("\\", "/")
        fields = parse_asset_fields(p.read_text(encoding="utf-8"))
        guid = reg.path_to_guid.get(rel_path, "")
        category = _skill_category(rel_path)

        title = parse_yaml_scalar_str(str(fields.get("title", "")))
        desc = parse_yaml_scalar_str(str(fields.get("description", "")))
        eff_int = int(fields.get("effect", 0))
        eff_name = enum_map.get(eff_int, str(eff_int))

        raw_targets = fields.get("targetBalls", [])
        if isinstance(raw_targets, str):
            raw_targets = []
        target_balls_str = ", ".join(
            reg.guid_to_display(parse_unity_ref(item)) for item in raw_targets
        )

        unlock_ball = reg.guid_to_display(parse_unity_ref(str(fields.get("unlockBall", "{fileID: 0}"))))
        custom_action = reg.guid_to_display(parse_unity_ref(str(fields.get("customAction", "{fileID: 0}"))))
        target_effect = reg.guid_to_display(parse_unity_ref(str(fields.get("targetEffect", "{fileID: 0}"))))
        unlock_effect = reg.guid_to_display(parse_unity_ref(str(fields.get("unlockEffect", "{fileID: 0}"))))
        prereq = reg.guid_to_display(parse_unity_ref(str(fields.get("prerequisite", "{fileID: 0}"))))
        icon_asset = reg.guid_to_display(parse_unity_ref(str(fields.get("icon", "{fileID: 0}"))), use_path=True)

        amount = parse_yaml_number(str(fields.get("amountPerLevel", "1")))
        first_cost = parse_yaml_number(str(fields.get("firstCost", "12")))
        cost_growth = parse_yaml_number(str(fields.get("costGrowth", "2")))
        max_level = int(fields.get("maxLevel", 1))
        prereq_level = int(fields.get("prerequisiteLevel", 1))

        pos_m = _VEC2_RE.search(str(fields.get("position", "{x: 0, y: 0}")))
        pos_x = parse_yaml_number(pos_m.group(1)) if pos_m else 0
        pos_y = parse_yaml_number(pos_m.group(2)) if pos_m else 0

        rows.append([
            rel_path,
            category,
            title,
            desc,
            eff_name,
            target_balls_str,
            unlock_ball,
            custom_action,
            target_effect,
            unlock_effect,
            amount,
            first_cost,
            cost_growth,
            max_level,
            pos_x,
            pos_y,
            prereq,
            prereq_level,
            icon_asset,
            guid,
        ])

    # Sort cleanly by Category then Title
    rows.sort(key=lambda r: (str(r[1]).casefold(), str(r[2]).casefold()))

    # Reference_Enums sheet
    eff_list = [enum_map[k] for k in sorted(enum_map.keys())]
    ref_len = max(len(eff_list), len(reg.action_names), len(reg.ball_names), len(reg.effect_names), len(reg.skill_names), 1)
    ref_rows: list[list[Any]] = []
    for i in range(ref_len):
        ref_rows.append([
            eff_list[i] if i < len(eff_list) else "",
            reg.action_names[i] if i < len(reg.action_names) else "",
            reg.ball_names[i] if i < len(reg.ball_names) else "",
            reg.effect_names[i] if i < len(reg.effect_names) else "",
            reg.skill_names[i][0] if i < len(reg.skill_names) else "",
        ])

    write_xlsx(
        out_path,
        [
            SheetSpec(name="Skills", headers=SKILL_COLUMNS, rows=rows),
            SheetSpec(
                name="Reference_Enums",
                headers=["SkillEffect", "SkillAction", "Balls", "BatchEffects", "Skills"],
                rows=ref_rows,
            ),
        ],
    )
    return len(rows)


def _num_equal(a: int | float, b: int | float) -> bool:
    return math.isclose(float(a), float(b), rel_tol=1e-9, abs_tol=1e-12)


def _cell_str(val: Any) -> str:
    if val is None:
        return ""
    if isinstance(val, float) and val.is_integer():
        return str(int(val))
    return str(val)


def _cell_num(val: Any, default: float = 0.0) -> int | float:
    if val is None or val == "":
        return default
    if isinstance(val, (int, float)) and not isinstance(val, bool):
        return val
    s = str(val).strip()
    if re.fullmatch(r"-?\d+", s):
        return int(s)
    return float(s)


def _cell_int(val: Any, default: int = 0) -> int:
    if val is None or val == "":
        return default
    if isinstance(val, int) and not isinstance(val, bool):
        return val
    return int(round(float(val)))


def _resolve_enum(val: Any, enum_map: dict[int, str], label: str) -> int:
    rev = {name.lower(): k for k, name in enum_map.items()}
    if isinstance(val, int) and val in enum_map:
        return val
    s = str(val or "").strip()
    if s.lower() in rev:
        return rev[s.lower()]
    if re.fullmatch(r"-?\d+", s) and int(s) in enum_map:
        return int(s)
    raise ValueError(f"Invalid {label} value: {val!r}")


def import_skills(
    root: pathlib.Path,
    reg: AssetRegistry,
    enum_map: dict[int, str],
    xlsx_path: pathlib.Path,
    dry_run: bool,
) -> tuple[int, int, list[str]]:
    _, rows = read_xlsx_sheet(xlsx_path, "Skills")
    checked = 0
    changed_files = 0
    diff_logs: list[str] = []

    for row in rows:
        rel_path = _cell_str(row.get("AssetPath")).replace("\\", "/").strip()
        guid = _cell_str(row.get("GUID")).strip().lower()
        if not rel_path and guid in reg.guid_to_path:
            rel_path = reg.guid_to_path[guid]
        asset_path = root / rel_path
        if not rel_path or not asset_path.exists():
            raise FileNotFoundError(f"Skill asset not found for row: AssetPath={rel_path!r}, GUID={guid!r}")

        checked += 1
        original_text = asset_path.read_text(encoding="utf-8")
        fields = parse_asset_fields(original_text)
        updates: dict[str, str | list[str]] = {}
        file_diffs: list[str] = []

        # String fields
        for col, yaml_key in [("Title", "title"), ("Description", "description")]:
            new_s = _cell_str(row.get(col))
            old_s = parse_yaml_scalar_str(str(fields.get(yaml_key, "")))
            if new_s != old_s:
                updates[yaml_key] = format_yaml_scalar_str(new_s)
                file_diffs.append(f"  {yaml_key}: {old_s!r} -> {new_s!r}")

        # Enum: Effect
        new_eff = _resolve_enum(row.get("Effect"), enum_map, "SkillEffect")
        old_eff = int(fields.get("effect", 0))
        if new_eff != old_eff:
            updates["effect"] = str(new_eff)
            file_diffs.append(f"  effect: {old_eff} -> {new_eff}")

        # targetBalls list
        raw_tb_cell = _cell_str(row.get("TargetBalls"))
        new_tb_guids = [
            reg.resolve_to_guid(part, reg.balls_by_key, "Ball")
            for part in re.split(r"[,;]", raw_tb_cell)
            if part.strip()
        ]
        old_tb_raw = fields.get("targetBalls", [])
        if isinstance(old_tb_raw, str):
            old_tb_raw = []
        old_tb_guids = [parse_unity_ref(item).guid for item in old_tb_raw if not parse_unity_ref(item).is_null]
        if new_tb_guids != old_tb_guids:
            updates["targetBalls"] = [f"{{fileID: 11400000, guid: {g}, type: 2}}" for g in new_tb_guids]
            file_diffs.append(f"  targetBalls: {old_tb_guids} -> {new_tb_guids}")

        # Single ScriptableObject / Sprite refs
        ref_specs = [
            ("UnlockBall", "unlockBall", reg.balls_by_key, "Ball", 11400000, 2),
            ("CustomAction", "customAction", reg.actions_by_key, "SkillAction", 11400000, 2),
            ("TargetEffect", "targetEffect", reg.effects_by_key, "BatchEffect", 11400000, 2),
            ("UnlockEffect", "unlockEffect", reg.effects_by_key, "BatchEffect", 11400000, 2),
            ("Prerequisite", "prerequisite", reg.skills_by_key, "Skill", 11400000, 2),
            ("IconAsset", "icon", reg.sprites_by_key, "Sprite", 21300000, 3),
        ]
        for col, yaml_key, lookup, label, fid, atype in ref_specs:
            new_guid = reg.resolve_to_guid(_cell_str(row.get(col)), lookup, label)
            old_ref = parse_unity_ref(str(fields.get(yaml_key, "{fileID: 0}")))
            old_guid = "" if old_ref.is_null else old_ref.guid
            if new_guid != old_guid:
                updates[yaml_key] = "{fileID: 0}" if not new_guid else f"{{fileID: {fid}, guid: {new_guid}, type: {atype}}}"
                file_diffs.append(f"  {yaml_key}: {old_guid or 'null'} -> {new_guid or 'null'}")

        # Float fields
        for col, yaml_key in [("AmountPerLevel", "amountPerLevel"), ("FirstCost", "firstCost"), ("CostGrowth", "costGrowth")]:
            new_n = _cell_num(row.get(col))
            old_n = parse_yaml_number(str(fields.get(yaml_key, "0")))
            if not _num_equal(new_n, old_n):
                updates[yaml_key] = format_yaml_number(new_n)
                file_diffs.append(f"  {yaml_key}: {old_n} -> {new_n}")

        # Int fields
        for col, yaml_key in [("MaxLevel", "maxLevel"), ("PrerequisiteLevel", "prerequisiteLevel")]:
            new_i = _cell_int(row.get(col))
            old_i = int(fields.get(yaml_key, 1))
            if new_i != old_i:
                updates[yaml_key] = str(new_i)
                file_diffs.append(f"  {yaml_key}: {old_i} -> {new_i}")

        # Vector2 position
        new_px = _cell_num(row.get("PosX"))
        new_py = _cell_num(row.get("PosY"))
        pos_m = _VEC2_RE.search(str(fields.get("position", "{x: 0, y: 0}")))
        old_px = parse_yaml_number(pos_m.group(1)) if pos_m else 0
        old_py = parse_yaml_number(pos_m.group(2)) if pos_m else 0
        if not (_num_equal(new_px, old_px) and _num_equal(new_py, old_py)):
            updates["position"] = f"{{x: {format_yaml_number(new_px)}, y: {format_yaml_number(new_py)}}}"
            file_diffs.append(f"  position: ({old_px}, {old_py}) -> ({new_px}, {new_py})")

        if updates:
            changed_files += 1
            diff_logs.append(f"[Skill] {rel_path}\n" + "\n".join(file_diffs))
            if not dry_run:
                new_text = update_asset_yaml(original_text, updates)
                asset_path.write_text(new_text, encoding="utf-8")

    return checked, changed_files, diff_logs


# ---------------------------------------------------------------------------
# Goals Export & Import
# ---------------------------------------------------------------------------

GOAL_COLUMNS = [
    "AssetPath",
    "ID",
    "Title",
    "Description",
    "Metric",
    "Target",
    "MinimumSamples",
    "Tickets_Cores",
    "RequiredSkill",
    "GUID",
]


def export_goals(root: pathlib.Path, reg: AssetRegistry, enum_map: dict[int, str], out_path: pathlib.Path) -> int:
    goal_files = sorted((root / "Assets/Goals").rglob("*.asset"))
    rows: list[list[Any]] = []
    for p in goal_files:
        rel_path = str(p.relative_to(root)).replace("\\", "/")
        fields = parse_asset_fields(p.read_text(encoding="utf-8"))
        guid = reg.path_to_guid.get(rel_path, "")

        goal_id = parse_yaml_scalar_str(str(fields.get("id", "")))
        title = parse_yaml_scalar_str(str(fields.get("title", "")))
        desc = parse_yaml_scalar_str(str(fields.get("description", "")))
        metric_int = int(fields.get("metric", 0))
        metric_name = enum_map.get(metric_int, str(metric_int))
        target = parse_yaml_number(str(fields.get("target", "1")))
        min_samples = int(fields.get("minimumSamples", 0))
        tickets = int(fields.get("tickets", 1))
        req_skill = reg.guid_to_display(parse_unity_ref(str(fields.get("requiredSkill", "{fileID: 0}"))))

        rows.append([
            rel_path,
            goal_id,
            title,
            desc,
            metric_name,
            target,
            min_samples,
            tickets,
            req_skill,
            guid,
        ])

    rows.sort(key=lambda r: str(r[0]).casefold())

    metric_list = [enum_map[k] for k in sorted(enum_map.keys())]
    ref_len = max(len(metric_list), len(reg.skill_names), 1)
    ref_rows: list[list[Any]] = []
    for i in range(ref_len):
        ref_rows.append([
            metric_list[i] if i < len(metric_list) else "",
            reg.skill_names[i][0] if i < len(reg.skill_names) else "",
            reg.skill_names[i][1] if i < len(reg.skill_names) else "",
        ])

    write_xlsx(
        out_path,
        [
            SheetSpec(name="Goals", headers=GOAL_COLUMNS, rows=rows),
            SheetSpec(
                name="Reference_Enums",
                headers=["ChallengeMetric", "SkillName", "SkillAssetPath"],
                rows=ref_rows,
            ),
        ],
    )
    return len(rows)


def import_goals(
    root: pathlib.Path,
    reg: AssetRegistry,
    enum_map: dict[int, str],
    xlsx_path: pathlib.Path,
    dry_run: bool,
) -> tuple[int, int, list[str]]:
    _, rows = read_xlsx_sheet(xlsx_path, "Goals")
    checked = 0
    changed_files = 0
    diff_logs: list[str] = []

    for row in rows:
        rel_path = _cell_str(row.get("AssetPath")).replace("\\", "/").strip()
        guid = _cell_str(row.get("GUID")).strip().lower()
        if not rel_path and guid in reg.guid_to_path:
            rel_path = reg.guid_to_path[guid]
        asset_path = root / rel_path
        if not rel_path or not asset_path.exists():
            raise FileNotFoundError(f"Goal asset not found for row: AssetPath={rel_path!r}, GUID={guid!r}")

        checked += 1
        original_text = asset_path.read_text(encoding="utf-8")
        fields = parse_asset_fields(original_text)
        updates: dict[str, str | list[str]] = {}
        file_diffs: list[str] = []

        for col, yaml_key in [("ID", "id"), ("Title", "title"), ("Description", "description")]:
            new_s = _cell_str(row.get(col))
            old_s = parse_yaml_scalar_str(str(fields.get(yaml_key, "")))
            if new_s != old_s:
                updates[yaml_key] = format_yaml_scalar_str(new_s)
                file_diffs.append(f"  {yaml_key}: {old_s!r} -> {new_s!r}")

        new_metric = _resolve_enum(row.get("Metric"), enum_map, "ChallengeMetric")
        old_metric = int(fields.get("metric", 0))
        if new_metric != old_metric:
            updates["metric"] = str(new_metric)
            file_diffs.append(f"  metric: {old_metric} -> {new_metric}")

        new_target = _cell_num(row.get("Target"), 1.0)
        old_target = parse_yaml_number(str(fields.get("target", "1")))
        if not _num_equal(new_target, old_target):
            updates["target"] = format_yaml_number(new_target)
            file_diffs.append(f"  target: {old_target} -> {new_target}")

        for col, yaml_key in [("MinimumSamples", "minimumSamples"), ("Tickets_Cores", "tickets")]:
            new_i = _cell_int(row.get(col))
            old_i = int(fields.get(yaml_key, 0))
            if new_i != old_i:
                updates[yaml_key] = str(new_i)
                file_diffs.append(f"  {yaml_key}: {old_i} -> {new_i}")

        new_req = reg.resolve_to_guid(_cell_str(row.get("RequiredSkill")), reg.skills_by_key, "Skill")
        old_req_ref = parse_unity_ref(str(fields.get("requiredSkill", "{fileID: 0}")))
        old_req = "" if old_req_ref.is_null else old_req_ref.guid
        if new_req != old_req:
            updates["requiredSkill"] = "{fileID: 0}" if not new_req else f"{{fileID: 11400000, guid: {new_req}, type: 2}}"
            file_diffs.append(f"  requiredSkill: {old_req or 'null'} -> {new_req or 'null'}")

        if updates:
            changed_files += 1
            diff_logs.append(f"[Goal] {rel_path}\n" + "\n".join(file_diffs))
            if not dry_run:
                new_text = update_asset_yaml(original_text, updates)
                asset_path.write_text(new_text, encoding="utf-8")

    return checked, changed_files, diff_logs


# ---------------------------------------------------------------------------
# CLI Entrypoint
# ---------------------------------------------------------------------------

def find_project_root() -> pathlib.Path:
    script_dir = pathlib.Path(__file__).resolve().parent
    if (script_dir.parent / "Assets").is_dir():
        return script_dir.parent
    cwd = pathlib.Path.cwd()
    if (cwd / "Assets").is_dir():
        return cwd
    raise RuntimeError("Could not locate Unity project root containing Assets/")


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="BouncyBally Excel (.xlsx) Export/Import tool")
    sub = parser.add_subparsers(dest="command", required=True)

    for cmd in ("export", "import"):
        p = sub.add_parser(cmd, help=f"{cmd.capitalize()} Skills and/or Goals")
        p.add_argument("--skills", action="store_true", help="Process Skills only")
        p.add_argument("--goals", action="store_true", help="Process Goals only")
        if cmd == "import":
            p.add_argument("--dry-run", action="store_true", help="Validate and print diffs without modifying .asset files")

    args = parser.parse_args(argv)
    do_skills = args.skills or not args.goals
    do_goals = args.goals or not args.skills

    root = find_project_root()
    reg = AssetRegistry.build(root)
    skill_enum = parse_cs_enum(root / "Assets/Scripts/Skills/SkillDefinition.cs", "SkillEffect", DEFAULT_SKILL_EFFECT_ENUM)
    goal_enum = parse_cs_enum(root / "Assets/Scripts/Progression/ChallengeDefinition.cs", "ChallengeMetric", DEFAULT_CHALLENGE_METRIC_ENUM)

    skills_xlsx = root / "DataExports/BouncyBally_Skills.xlsx"
    goals_xlsx = root / "DataExports/BouncyBally_Goals.xlsx"

    if args.command == "export":
        if do_skills:
            n_skills = export_skills(root, reg, skill_enum, skills_xlsx)
            print(f"Exported {n_skills} skills -> {skills_xlsx.relative_to(root)}")
        if do_goals:
            n_goals = export_goals(root, reg, goal_enum, goals_xlsx)
            print(f"Exported {n_goals} goals -> {goals_xlsx.relative_to(root)}")
        return 0

    # import
    dry_run = bool(args.dry_run)
    mode_tag = "[DRY-RUN] " if dry_run else ""
    total_diffs = 0
    if do_skills:
        checked, changed, logs = import_skills(root, reg, skill_enum, skills_xlsx, dry_run=dry_run)
        total_diffs += changed
        print(f"{mode_tag}Skills: checked={checked}, changed={changed} (from {skills_xlsx.relative_to(root)})")
        for log in logs:
            print(log)
    if do_goals:
        checked, changed, logs = import_goals(root, reg, goal_enum, goals_xlsx, dry_run=dry_run)
        total_diffs += changed
        print(f"{mode_tag}Goals: checked={checked}, changed={changed} (from {goals_xlsx.relative_to(root)})")
        for log in logs:
            print(log)

    if dry_run and total_diffs == 0:
        print("Round-trip verification PASSED: 0 diffs across all checked assets.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
