# -*- coding: utf-8 -*-
"""重建 game_data.json：计算器 xlsx + CT 表 + dingdangmarket 解包。"""
import json, re
from pathlib import Path
import openpyxl

ROOT = Path(r"C:\Users\yinsh\Desktop\黑夜君临存档解析")
EDITOR = ROOT / "局内存档编辑器"
XLSX = ROOT / "黑夜君临 n合一计算器 v1.03.3.xlsx"
AFFIX_XLSX = ROOT / "ct表和词条表" / "【艾尔登法环：黑夜君临】全词条表（12.14日版）.xlsx"
CT = ROOT / "ct表和词条表" / "ER_NR_Hexinton_CN_0116(缝缝又补补).CT"
RAW = EDITOR / "data" / "_raw"
OUT = {}

def strip_annot(s):
    return re.sub(r'[（(](法术|祷告|魔法|战技)[）)]\s*$', '', str(s or "")).strip()

NF = [("Wylder","追踪者"),("Guardian","守护者"),("Ironeye","铁之眼"),("Duchess","女爵"),
      ("Raider","无赖"),("Revenant","复仇者"),("Recluse","隐者"),("Executioner","执行者"),
      ("Scholar","学者"),("Gravekeeper","送葬者")]
OUT["nightfarers"] = [{"en": e, "cn": c} for e, c in NF]
OUT["skins"] = [
  {"en":"Default","cn":"默认"},{"en":"Dawn","cn":"黎明"},{"en":"Darkness","cn":"黑暗"},
  {"en":"Rememberance","cn":"追忆"},{"en":"Extra1","cn":"皮肤5"},{"en":"Extra2","cn":"皮肤6"}]

# 皮肤：base = 5000000 + x*1000 + k*10000，k = 0/1/2/3/5/6
SKIN_EN = {
  "Extra1": {0:"Abysswalker",1:"Sunlight Knight",2:"Ringfinger",3:"Black Leather",4:"Rock-like",
             5:"The Sister in the Painting",6:"Heretic Sorcerer",7:"Thorns"},
  "Extra2": {0:"Lion Knight",2:"Sellsword",3:"Wraith",4:"Catarina",5:"Dragon School",
             6:"Sunlight Witch",7:"Sable Church"},
}
SKIN_CN = {
  "Abysswalker":"深渊行者","Sunlight Knight":"太阳骑士","Ringfinger":"环指","Black Leather":"黑皮装",
  "Rock-like":"岩石","The Sister in the Painting":"绘画修女","Heretic Sorcerer":"异端魔法师","Thorns":"荆棘",
  "Lion Knight":"狮子骑士","Sellsword":"佣兵","Wraith":"怨灵","Catarina":"卡塔利纳",
  "Dragon School":"龙学院","Sunlight Witch":"太阳魔女","Sable Church":"沙力万教团",
}
outfits = []
for x, (en, cn) in enumerate(NF):
    for k, sk in [(0,"Default"),(1,"Dawn"),(2,"Darkness"),(3,"Rememberance"),(5,"Extra1"),(6,"Extra2")]:
        if sk in ("Extra1","Extra2") and x not in SKIN_EN[sk]:
            continue
        name = SKIN_EN[sk].get(x) if sk in ("Extra1","Extra2") else sk
        outfits.append({"base": 5000000 + x*1000 + k*10000,
                        "baseId": 5000000 + x*1000 + k*10000,
                        "nightfarer": en, "skin": sk,
                        "skinName": SKIN_CN.get(name, name)})
OUT["outfits"] = outfits

# CT 命名列表
ct_text = CT.read_text(encoding="utf-8", errors="replace")
def named_list(name):
    m = re.search(r'<Description>"%s"</Description>\s*<DropDownList[^>]*>(.*?)</DropDownList>'
                  % re.escape(name), ct_text, re.S)
    if not m: return []
    out = []
    for line in m.group(1).splitlines():
        line = line.strip()
        if not line or ":" not in line: continue
        k, _, v = line.partition(":"); k, v = k.strip(), v.strip()
        if not (k.isdigit() or k.startswith("-")) or not v or v.startswith("<"): continue
        out.append((int(k), v))
    return out
OUT["charms"] = [{"id": k, "name": v} for k, v in named_list("ringID") if k]
OUT["goods"] = [{"id": k, "name": v} for k, v in named_list("GoodsName")]
OUT["skills"] = [{"id": k, "name": strip_annot(v)} for k, v in named_list("IsaID")]
OUT["spells"] = [{"id": k, "name": strip_annot(v)} for k, v in named_list("spell2")]

# 武器：CT wpID 是权威 id，按名字合并计算器的类型/品质/战技
wb = openpyxl.load_workbook(XLSX, read_only=True, data_only=True)
ws = wb["武器"]; rows = list(ws.iter_rows(values_only=True))
hdr = {h: i for i, h in enumerate(rows[0]) if h}
CAT = {"法杖", "圣印记"}
def norm_name(s):
    s = str(s or "").replace("的", "").replace("式", "型")
    return s
calc_by_name = {}
for r in rows[1:]:
    try: int(r[hdr["ID"]])
    except (TypeError, ValueError): continue
    calc_by_name[norm_name(r[hdr["名称"]])] = r
wp = dict(named_list("wpID"))
JUNK = {"不修改", "Simplified Chinese", ""}
weapons = []
for wid, nm in wp.items():
    if nm in JUNK: continue
    c = calc_by_name.get(norm_name(nm))
    if c is not None:
        weapons.append({"id": wid, "name": nm, "type": c[hdr["类型"]] or "",
                        "quality": int(c[hdr["品质"]] or 0), "skill_id": str(c[hdr["战技id"]] or ""),
                        "skill": strip_annot(c[hdr["初始战技法术"]]), "pool": str(c[hdr["战技池"]] or ""),
                        "catalyst": (c[hdr["类型"]] or "") in CAT})
    else:
        weapons.append({"id": wid, "name": nm, "type": "", "quality": 0,
                        "skill_id": "", "skill": "", "pool": "", "catalyst": False})
OUT["weapons"] = weapons

# 解包
def load_fmg(path):
    if not path.exists(): return {}, {}
    d = json.loads(path.read_text(encoding="utf-8"))
    nm, info = {}, {}
    for w in d.get("FmgWrappers", []):
        wn = w.get("Name", "")
        for e in w.get("Fmg", {}).get("Entries", []):
            try: i = int(e["ID"])
            except: continue
            if "Name" in wn and e.get("Text"): nm[i] = e["Text"]
            if "Info" in wn and e.get("Text"): info[i] = e["Text"]
    return nm, info
ae_name, ae_info = load_fmg(RAW / "attachEffects_zh.json")
pb_name, pb_info = load_fmg(RAW / "permanentBuff_zh.json")

def split_tiers(effect):
    """把 '前缀值1 / 值2 / 值3' 或 '前值1 / 值2点后' 拆成完整档位串。"""
    if not effect: return []
    parts = [x.strip() for x in effect.split(" / ") if x.strip()]
    if not parts: return []
    if len(parts) == 1: return [parts[0]]
    def is_short(s): return bool(re.match(r'^[+\-]?[\d.%点秒]+$', s))
    if all(is_short(x) for x in parts[1:]):
        m = re.match(r'^(.*?)([+\-]?[\d.]+%?[点秒/]*)$', parts[0])
        if m and m.group(1):
            pre = m.group(1)
            return [parts[0]] + [pre + x for x in parts[1:]]
    m0 = re.search(r'(\d+)[^\d]*$', parts[0])
    m1 = re.match(r'^(\d+)', parts[1]) if len(parts) > 1 else None
    if m0 and m1:
        pre = parts[0][:m0.start()]
        suf = parts[1][m1.end():]
        nums = [m0.group(1), m1.group(1)]
        for x in parts[2:]:
            m = re.match(r'^(\d+)', x)
            if m: nums.append(m.group(1))
        return [pre + n + suf for n in nums]
    return parts

# 词条：局内(效果列2) + 深夜(效果列3) + 局外(效果列3) + 补充
wba = openpyxl.load_workbook(AFFIX_XLSX, read_only=True, data_only=True)
affixes = {}
SHEETS = [("局内词条（武器随机buff+潜在能力）", 2),
          ("深夜模式局内词条（武器随机buff+潜在能力）", 3),
          ("局外词条（遗物+武器固有效果）", 3),
          ("深夜模式局外词条（遗物+武器固有效果）", 3)]
for sheet, ecol in SHEETS:
    if sheet not in wba.sheetnames: continue
    for r in wba[sheet].iter_rows(values_only=True):
        if not r or r[0] is None: continue
        try: aid = int(r[0])
        except: continue
        nm = str(r[1] or "").strip()
        effect = str(r[ecol] or "").strip() if ecol < len(r) else ""
        if not nm: continue
        if aid in affixes: continue
        neg = 8760000 <= aid < 8770000
        offsets = [0, 50] if neg else [0, 1, 2]
        tiers = split_tiers(effect)
        tlist = [{"offset": offsets[k] if k < len(offsets) else k,
                  "value": tiers[k] if k < len(tiers) else ""} for k in range(len(tiers))]
        affixes[aid] = {"id": aid, "name": ae_name.get(aid, nm),
                        "info": ae_info.get(aid, effect), "effect": effect,
                        "isDebuff": 1 if neg or "负面" in str(r[2] if len(r) > 2 else "") else 0,
                        "tiers": tlist}
# 补充：武器固有效果（组 850/851）
SUPP = {8850400: ("提升精力恢复速度", "精力回复速度+3点/秒"),
        8851250: ("强化魔法、祷告", "魔法、祷告攻击力+8%")}
for aid, (nm, eff) in SUPP.items():
    if aid not in affixes:
        affixes[aid] = {"id": aid, "name": nm, "info": eff, "effect": eff, "isDebuff": 0,
                        "tiers": [{"offset": k, "value": v} for k, v in enumerate(split_tiers(eff))]}
# 并入 attachEffects 全部：xlsx 缺的补上（名字 + 说明，无档位）
for aid, nm in ae_name.items():
    if aid not in affixes:
        affixes[aid] = {"id": aid, "name": nm, "info": ae_info.get(aid, ""), "effect": ae_info.get(aid, ""),
                        "isDebuff": 0, "tiers": [{"offset": 0, "value": ""}]}
OUT["affixes"] = sorted(affixes.values(), key=lambda x: x["id"])

OUT["attachEffects"] = [{"id": i, "name": ae_name[i], "info": ae_info.get(i, ""), "isDebuff": 0} for i in sorted(ae_name)]
OUT["permanentBuff"] = [{"id": i, "name": pb_name[i], "info": pb_info.get(i, "")} for i in sorted(pb_name)]

# 锻体：permanentBuff 全量，档位优先取词条表
buffs = {}
for bid, nm in pb_name.items():
    a = affixes.get(bid)
    buffs[bid] = {"id": bid, "name": nm, "info": pb_info.get(bid, ""),
                  "tiers": a["tiers"] if a else [{"offset": 0, "value": ""}]}
OUT["buffs"] = sorted(buffs.values(), key=lambda x: x["id"])

# 护符效果：局内词条（护符）sheet
charm_effect = {}
if "局内词条（护符）" in wba.sheetnames:
    for r in wba["局内词条（护符）"].iter_rows(values_only=True):
        if r and r[1] and r[3]:
            charm_effect[str(r[3]).strip()] = {"name": str(r[1]), "effect": str(r[2])}
for c in OUT["charms"]:
    hit = None
    for src, v in charm_effect.items():
        if c["name"] == src or c["name"] in src or src in c["name"]:
            hit = v; break
    if hit:
        c["effectName"] = hit["name"]
        c["effect"] = hit["effect"]

# 夜王
nightlords = []
for line in (ROOT / "work" / "run_boss.tsv").read_text(encoding="utf-8", errors="replace").splitlines():
    line = line.split("#")[0].strip()
    if not line: continue
    p = line.split("\t")
    if len(p) < 2: continue
    try: seed = int(p[0], 16)
    except: continue
    nightlords.append({"name": p[1], "seed": "0x%016x" % seed, "kind": p[2] if len(p) > 2 else ""})
OUT["nightlords"] = nightlords

(EDITOR / "data" / "game_data.json").write_text(json.dumps(OUT, ensure_ascii=False, indent=1), encoding="utf-8")
print("weapons", len(weapons), "affixes", len(OUT["affixes"]), "buffs", len(OUT["buffs"]),
      "charms", len(OUT["charms"]), "goods", len(OUT["goods"]), "spells", len(OUT["spells"]),
      "skills", len(OUT["skills"]), "outfits", len(outfits), "nightlords", len(nightlords))
