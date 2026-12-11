using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

using System.Drawing.Text;
public class Nightfarer { public string en { get; set; } public string cn { get; set; } }
public class SkinDef { public string en { get; set; } public string cn { get; set; } }
public class Outfit { public int baseId { get; set; } public string nightfarer { get; set; } public string skin { get; set; } public string skinName { get; set; } }
public class Charm { public int id { get; set; } public string name { get; set; } public string effect { get; set; } public string effectName { get; set; } }
public class Goods { public int id { get; set; } public string name { get; set; } }
public class Skill { public int id { get; set; } public string name { get; set; } }
public class Spell { public int id { get; set; } public string name { get; set; } }
public class Nightlord { public string name { get; set; } public string seed { get; set; } public string kind { get; set; } }
public class Tier { public int offset { get; set; } public string value { get; set; } }
public class WeaponDef {
    public int id { get; set; } public string name { get; set; } public string type { get; set; }
    public int quality { get; set; } public string skill_id { get; set; } public string skill { get; set; }
    public string pool { get; set; } public bool catalyst { get; set; }
}
public class AffixDef {
    public int id { get; set; } public string name { get; set; } public string info { get; set; }
    public string effect { get; set; } public int isDebuff { get; set; } public List<Tier> tiers { get; set; }
}
public class BuffDef { public int id { get; set; } public string name { get; set; } public string info { get; set; } public List<Tier> tiers { get; set; } }
public class GameData {
    public List<Nightfarer> nightfarers { get; set; }
    public List<SkinDef> skins { get; set; }
    public List<Outfit> outfits { get; set; }
    public List<Charm> charms { get; set; }
    public List<Goods> goods { get; set; }
    public List<Skill> skills { get; set; }
    public List<Spell> spells { get; set; }
    public List<WeaponDef> weapons { get; set; }
    public List<AffixDef> affixes { get; set; }
    public List<BuffDef> buffs { get; set; }
    public List<Nightlord> nightlords { get; set; }
}

public class WeaponSlot {
    public int id; public int off = -1; public int handle; public int qcode; public bool red;
    public int skill = -1; public int skillDefault = -1;
    public int[] affixes = new int[] { -1, -1, -1 };
    public int[] spells = new int[] { -1, -1 };
}
public class ItemSlot { public int id; public int amount; }
public class SaveState {
    public int slot; public string steamId; public string name;
    public int runes; public int level; public int bagSlots; public int flask; public int flaskMax;
    public int charm0, charm1;

    public Outfit outfit;
    public List<WeaponSlot> weapons = new List<WeaponSlot>();
    public List<ItemSlot> items = new List<ItemSlot>();
    public List<int> buffs = new List<int>();

    public bool inRun; public int mode = -1;
    public int blockLoc = -1;
}

public static class NR {
    public static readonly byte[] Key = new byte[] { 0x18,0xf6,0x32,0x66,0x05,0xbd,0x17,0x8a,0x55,0x24,0x52,0x3a,0xc0,0xa0,0xc6,0x09 };
    const int IV_LEN = 16, TAIL = 28, HDR_LEN = 0x40, ENT_HDR_LEN = 0x20;
    public static byte[] Dec(byte[] raw) {
        using (var aes = Aes.Create()) { aes.Key = Key; aes.IV = Slice(raw, 0, IV_LEN); aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.None;
            using (var d = aes.CreateDecryptor()) return d.TransformFinalBlock(raw, IV_LEN, raw.Length - IV_LEN); }
    }
    public static byte[] Enc(byte[] plain) {
        byte[] iv; using (var md5 = MD5.Create()) iv = md5.ComputeHash(plain);
        using (var aes = Aes.Create()) { aes.Key = Key; aes.IV = iv; aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.None;
            using (var e = aes.CreateEncryptor()) {
                byte[] body = e.TransformFinalBlock(plain, 0, plain.Length);
                byte[] outp = new byte[IV_LEN + body.Length];
                Buffer.BlockCopy(iv, 0, outp, 0, IV_LEN); Buffer.BlockCopy(body, 0, outp, IV_LEN, body.Length); return outp; } }
    }
    public static byte[] Md5Of(byte[] plain) {
        using (var md5 = MD5.Create()) { byte[] tmp = new byte[plain.Length - 4 - TAIL]; Buffer.BlockCopy(plain, 4, tmp, 0, tmp.Length); return md5.ComputeHash(tmp); }
    }
    static byte[] Slice(byte[] src, int off, int len) { byte[] r = new byte[len]; Buffer.BlockCopy(src, off, r, 0, len); return r; }
    public static byte[] SlicePub(byte[] src, int off, int len) { return Slice(src, off, len); }
    public static uint U32(byte[] b, int o) { return (uint)b[o] | ((uint)b[o+1] << 8) | ((uint)b[o+2] << 16) | ((uint)b[o+3] << 24); }
    public static ulong U64(byte[] b, int o) { return (ulong)U32(b, o) | ((ulong)U32(b, o + 4) << 32); }
    public static void SetU32(byte[] b, int o, uint v) { b[o] = (byte)(v & 0xFF); b[o+1] = (byte)((v >> 8) & 0xFF); b[o+2] = (byte)((v >> 16) & 0xFF); b[o+3] = (byte)((v >> 24) & 0xFF); }
    public static void SetU64(byte[] b, int o, ulong v) { SetU32(b, o, (uint)(v & 0xFFFFFFFF)); SetU32(b, o + 4, (uint)(v >> 32)); }
    public static void SetF32(byte[] b, int o, float f) { SetU32(b, o, BitConverter.ToUInt32(BitConverter.GetBytes(f), 0)); }
    public static int IndexOf(byte[] hay, byte[] needle, int start) {
        for (int i = start; i <= hay.Length - needle.Length; i++) { bool ok = true;
            for (int j = 0; j < needle.Length; j++) if (hay[i + j] != needle[j]) { ok = false; break; }
            if (ok) return i; }
        return -1;
    }
    public static List<int[]> ReadEntries(byte[] data) {
        int n = (int)(uint)data[12] | (int)((uint)data[13] << 8) | (int)((uint)data[14] << 16) | (int)((uint)data[15] << 24);
        var list = new List<int[]>();
        for (int i = 0; i < n; i++) { int pos = HDR_LEN + ENT_HDR_LEN * i;
            list.Add(new int[] { (int)U32(data, pos + 8), (int)U32(data, pos + 16) }); }
        return list;
    }
    // 遍历物品池，收集武器实例 [off, id, handle]
    public static int WalkPool(byte[] blob, List<int[]> weapons) {
        int off = 0x14;
        for (int i = 0; i < 5120; i++) {
            uint ga = U32(blob, off);
            if (ga == 0 || ga == 0xFFFFFFFF) { off += 8; continue; }
            uint t = ga & 0xF0000000u;
            int size = t == 0x80000000u ? 88 : (t == 0x90000000u ? 16 : (t == 0xC0000000u ? 80 : 8));
            if (t == 0x80000000u && weapons != null) weapons.Add(new int[] { off, (int)U32(blob, off + 4), (int)ga });
            off += size;
        }
        return off + 0x94;
    }

    public static SaveState Parse(byte[] data, GameData g) {
        var ents = ReadEntries(data);
        int si = 0; for (int i = 0; i < Math.Min(10, ents.Count); i++) if (ents[i][0] - IV_LEN >= 1048000) { si = i; break; }
        byte[] blob = Dec(Slice(data, ents[si][1], ents[si][0]));
        var weps = new List<int[]>();
        int nameOff = WalkPool(blob, weps);
        byte[] ud = Dec(Slice(data, ents[10][1], ents[10][0]));
        const int B = 0x1958;
        var st = new SaveState();
        st.slot = si;
        st.name = Utf16Z(blob, nameOff);
        st.flaskMax = blob[nameOff + 0x63];
        st.runes = (int)U32(blob, nameOff - 0x30);
        st.level = (int)U32(blob, nameOff - 0x34);
        uint bagRaw = U32(blob, nameOff + 0x3C);
        st.bagSlots = (bagRaw <= 4) ? (int)bagRaw + 4 : 4;
        ulong sid = U64(ud, 0x8);
        if (sid > 76561197960265728UL && sid < 76561210000000000UL) st.steamId = sid.ToString();
        int armorBase = (int)(U32(ud, B + 0x1BC) & 0x0FFFFFFF);
        st.outfit = null;
        for (int i = 0; i < g.outfits.Count; i++) if (g.outfits[i].baseId == armorBase) { st.outfit = g.outfits[i]; break; }
        st.charm0 = (int)U32(ud, B + 0x1D0);
        st.charm1 = (int)U32(ud, B + 0x1D4);
        // UD0 镜像（真实装备槽）

        for (int k = 0; k < 6; k++) {
            uint handle = U32(blob, nameOff + 0x538 + k * 4);
            int off = -1, wid = (int)U32(ud, B + 0x1FC + k * 4);
            for (int i = 0; i < weps.Count; i++) if ((uint)weps[i][2] == handle) { off = weps[i][0]; wid = weps[i][1]; break; }
            var w = new WeaponSlot();
            w.id = wid; w.off = off; w.handle = (int)handle;
            if (off >= 0) {
                w.qcode = (int)((U32(blob, off + 0x2C) >> 16) & 0xFF);
                w.red = (w.qcode == 3);
                w.skill = (int)U32(blob, off + 0x14);
                w.skillDefault = (int)U32(blob, off + 0x4C);
                for (int j = 0; j < 3; j++) w.affixes[j] = (int)U32(blob, off + 0x18 + j * 4);
                for (int j = 0; j < 2; j++) w.spells[j] = (int)U32(blob, off + 0x24 + j * 4);
            }
            st.weapons.Add(w);
        }

        int cnt = (int)U32(blob, nameOff + 0x5B8);
        int ent = nameOff + 0x5BC;
        var itemIds = new HashSet<int>();
        for (int i = 0; i < g.goods.Count; i++) if (MainForm.IsItemBar(g.goods[i].id)) itemIds.Add(g.goods[i].id);
        for (int k = 0; k < Math.Min(cnt, 3065); k++) {
            uint ga = U32(blob, ent + k * 14);
            if (ga == 0) continue;
            uint t = ga & 0xF0000000u, iid = ga & 0x0FFFFFFFu;
            if (t == 0xB0000000u && iid == 1001) st.flask = (int)U32(blob, ent + k * 14 + 4);
            else if (t == 0xB0000000u && itemIds.Contains((int)iid)) { var it = new ItemSlot(); it.id = (int)iid; it.amount = (int)U32(blob, ent + k * 14 + 4); st.items.Add(it); }
        }
        var buffSet = BuffSet(g);
        for (int o = nameOff + 0x150; o < nameOff + 0x410; o += 8) {
            int bid = (int)U32(blob, o + 4);
            if (buffSet.Contains(bid)) st.buffs.Add(bid);
        }
        byte[] magic8 = new byte[] { 0x04,0x04,0x10,0x00,0x04,0xa0,0x0f,0x00 };
        int ab = IndexOf(ud, magic8, 0);
        st.blockLoc = ab;
        if (ab >= 0 && U32(ud, ab + 8) == 0x00000901u) {
            st.inRun = true; st.mode = (int)U32(ud, ab + 0x2C);
        }
        return st;
    }

    public static byte[] Patch(byte[] data, SaveState st, GameData g) {
        byte[] buf = (byte[])data.Clone();
        var ents = ReadEntries(buf);
        byte[] blob = Dec(Slice(buf, ents[st.slot][1], ents[st.slot][0]));
        int nameOff = WalkPool(blob, null);
        byte[] ud = Dec(Slice(buf, ents[10][1], ents[10][0]));
        const int B = 0x1958;

        for (int i = 0; i < 32; i++) blob[nameOff + i] = 0;
        byte[] nm = Encoding.Unicode.GetBytes((st.name == null ? "" : st.name).Length > 15 ? st.name.Substring(0, 15) : (st.name == null ? "" : st.name));
        Buffer.BlockCopy(nm, 0, blob, nameOff, Math.Min(nm.Length, 32));
        blob[nameOff + 0x63] = (byte)Math.Max(0, Math.Min(255, st.flaskMax));
        SetU32(blob, nameOff - 0x30, (uint)st.runes);
        SetU32(blob, nameOff - 0x34, (uint)st.level);
        SetU32(blob, nameOff + 0x3C, (uint)(st.bagSlots - 4));

        SetU32(ud, B + 0x1D0, (uint)st.charm0);
        SetU32(ud, B + 0x1D4, (uint)st.charm1);
        SetU32(ud, B + 0x250, (uint)(st.charm0 & 0x0FFFFFFF));
        SetU32(ud, B + 0x254, (uint)(st.charm1 & 0x0FFFFFFF));

        SetU32(blob, nameOff + 0x58C, st.charm0 == 0 ? 0 : (uint)st.charm0);
        SetU32(blob, nameOff + 0x590, st.charm1 == 0 ? 0 : (uint)st.charm1);

        for (int k = 0; k < 6; k++) {
            var w = st.weapons[k];
            SetU32(ud, B + 0x17C + k * 4, (uint)(0x80000000 | (w.id & 0x7FFFFF)));
            SetU32(ud, B + 0x1FC + k * 4, (uint)w.id);
            if (w.off < 0) continue;
            SetU32(blob, w.off + 0x04, (uint)w.id);
            SetU32(blob, w.off + 0x10, (uint)w.id);
            for (int j = 0; j < 3; j++) SetU32(blob, w.off + 0x18 + j * 4, w.affixes[j] > 0 ? (uint)w.affixes[j] : 0xFFFFFFFFu);
            for (int j = 0; j < 2; j++) SetU32(blob, w.off + 0x24 + j * 4, w.spells[j] > 0 ? (uint)w.spells[j] : 0xFFFFFFFFu);
            if (w.skill >= 0) SetU32(blob, w.off + 0x14, (uint)w.skill);
            if (w.skillDefault >= 0) SetU32(blob, w.off + 0x4C, (uint)w.skillDefault);
            uint orig = U32(blob, w.off + 0x2C);
            SetU32(blob, w.off + 0x2C, (orig & 0xFFFF00FFu) | ((w.red ? 3u : 0u) << 16));
        }

        int cnt = (int)U32(blob, nameOff + 0x5B8);
        int ent = nameOff + 0x5BC;
        for (int k = 0; k < Math.Min(cnt, 3065); k++) {
            uint ga = U32(blob, ent + k * 14);
            if ((ga & 0xF0000000u) == 0xB0000000u && (ga & 0x0FFFFFFFu) == 1001) { SetU32(blob, ent + k * 14 + 4, (uint)st.flask); break; }
        }
        var itemIds = new HashSet<int>();
        for (int i = 0; i < g.goods.Count; i++) if (MainForm.IsItemBar(g.goods[i].id)) itemIds.Add(g.goods[i].id);

        // 整表读入（原位修改，不重建顺序）
        var bagGa = new uint[3065]; var bagAmt = new uint[3065]; var bagAcq = new uint[3065];
        var bagF = new byte[3065]; var bagB = new byte[3065];
        int bagCnt = Math.Min(cnt, 3065);
        // 只读 count 范围内的槽位；count 之后的残留数据一律丢弃，避免被重新计入
        for (int k = 0; k < bagCnt; k++) {
            bagGa[k] = U32(blob, ent + k * 14); bagAmt[k] = U32(blob, ent + k * 14 + 4);
            bagAcq[k] = U32(blob, ent + k * 14 + 8);
            bagF[k] = blob[ent + k * 14 + 12]; bagB[k] = blob[ent + k * 14 + 13];
        }
        uint maxAcq = 0; for (int k = 0; k < bagCnt; k++) if (bagAcq[k] > maxAcq) maxAcq = bagAcq[k];

        // 现有道具栏槽位
        var itemSlots = new List<int>();
        for (int k = 0; k < bagCnt; k++) {
            uint t = bagGa[k] & 0xF0000000u, iid = bagGa[k] & 0x0FFFFFFFu;
            if (t == 0xB0000000u && iid != 1001 && itemIds.Contains((int)iid)) itemSlots.Add(k);
        }
        // 原位写回道具栏
        int writePtr = bagCnt;
        for (int i = 0; i < st.items.Count; i++) {
            var it = st.items[i];
            if (i < itemSlots.Count) {
                int s = itemSlots[i];
                if (it.id == 0) { bagGa[s] = 0; bagAmt[s] = 0; bagAcq[s] = 0; bagF[s] = 0; bagB[s] = 0; }
                else { bagGa[s] = (uint)(0xB0000000 | it.id); bagAmt[s] = (uint)it.amount; bagAcq[s] = ++maxAcq; bagF[s] = 0; bagB[s] = 1; }
            } else if (it.id != 0 && writePtr < 3065) {
                bagGa[writePtr] = (uint)(0xB0000000 | it.id); bagAmt[writePtr] = (uint)it.amount; bagAcq[writePtr] = ++maxAcq; bagF[writePtr] = 0; bagB[writePtr] = 1;
                writePtr++;
            }
        }
        for (int i = st.items.Count; i < itemSlots.Count; i++) { int s = itemSlots[i]; bagGa[s] = 0; bagAmt[s] = 0; bagAcq[s] = 0; bagF[s] = 0; bagB[s] = 0; }

        // 护符：确保已拥有（包里补 0xA 条目）
        int[] chs = { st.charm0, st.charm1 };
        for (int ci = 0; ci < 2; ci++) {
            if (chs[ci] == 0) continue;
            int cid = chs[ci] & 0x0FFFFFFF;
            bool owned = false;
            for (int k = 0; k < 3065; k++) {
                if ((bagGa[k] & 0xF0000000u) == 0xA0000000u && (bagGa[k] & 0x0FFFFFFFu) == (uint)cid) { owned = true; break; }
            }
            if (owned) continue;
            int fs = -1;
            for (int k = 0; k < 3065; k++) if (bagGa[k] == 0) { fs = k; break; }
            if (fs >= 0) { bagGa[fs] = (uint)(0xA0000000 | cid); bagAmt[fs] = 1; bagAcq[fs] = ++maxAcq; bagF[fs] = 0; bagB[fs] = 0; }
        }

        // 写回整表
        for (int k = 0; k < 3065; k++) {
            int b = ent + k * 14;
            SetU32(blob, b, bagGa[k]); SetU32(blob, b + 4, bagAmt[k]); SetU32(blob, b + 8, bagAcq[k]);
            blob[b + 12] = bagF[k]; blob[b + 13] = bagB[k];
        }
        int newCnt = bagCnt;
        for (int k = 3065 - 1; k >= 0; k--) if (bagGa[k] != 0) { newCnt = Math.Max(bagCnt, k + 1); break; }
        SetU32(blob, nameOff + 0x5B8, (uint)newCnt);

        var buffSet = BuffSet(g);
        for (int o = nameOff + 0x150; o < nameOff + 0x410; o += 8) {
            int bid = (int)U32(blob, o + 4);
            if (buffSet.Contains(bid)) { SetU32(blob, o, 0); SetU32(blob, o + 4, 0xFFFFFFFFu); }
        }
        int bi = 0;
        for (int o = nameOff + 0x150; o < nameOff + 0x410 && bi < st.buffs.Count; o += 8) {
            if (U32(blob, o + 4) == 0xFFFFFFFFu) { SetF32(blob, o, 1.0f); SetU32(blob, o + 4, (uint)st.buffs[bi]); bi++; }
        }
        byte[] md = Md5Of(blob); Buffer.BlockCopy(md, 0, blob, blob.Length - TAIL, 16);
        byte[] eb = Enc(blob); Buffer.BlockCopy(eb, 0, buf, ents[st.slot][1], eb.Length);
        byte[] md2 = Md5Of(ud); Buffer.BlockCopy(md2, 0, ud, ud.Length - TAIL, 16);
        byte[] eb2 = Enc(ud); Buffer.BlockCopy(eb2, 0, buf, ents[10][1], eb2.Length);
        return buf;
    }
    public static string Utf16Z(byte[] b, int off) { int end = off; while (end + 1 < b.Length && (b[end] != 0 || b[end + 1] != 0)) end += 2; return Encoding.Unicode.GetString(b, off, end - off); }
    static HashSet<int> BuffSet(GameData g) {
        var s = new HashSet<int>();
        for (int i = 0; i < g.buffs.Count; i++) s.Add(g.buffs[i].id);
        for (int i = 0; i < g.affixes.Count; i++) {
            int a = g.affixes[i].id;
            if ((a >= 8000000 && a < 9000000) || (a >= 18000000 && a < 19000000)) s.Add(a);
        }
        return s;
    }
}


public class PickItem { public int id; public string name; public string meta; public PickItem(int i, string n, string m) { id = i; name = n; meta = m; } }
public class Hit { public RectangleF rect; public Action left; public Action right; public Hit(RectangleF r, Action l) { rect = r; left = l; } public Hit(RectangleF r, Action l, Action rr) { rect = r; left = l; right = rr; } }

public class MainForm : Form {
    static readonly Color Bg = Color.FromArgb(0xF5, 0xF4, 0xEF);
    static readonly Color Panel = Color.FromArgb(0xFC, 0xFB, 0xF8);
    static readonly Color Ink = Color.FromArgb(0x1F, 0x1E, 0x1B);
    static readonly Color Muted = Color.FromArgb(0x6E, 0x6A, 0x5E);
    static readonly Color Accent = Color.FromArgb(0xC2, 0x5A, 0x3F);
    static readonly Color AccentSoft = Color.FromArgb(0xF0, 0xE0, 0xDA);
    static readonly Color Line = Color.FromArgb(0xE5, 0xE2, 0xD8);
    static readonly Color FieldBg = Color.FromArgb(0xFF, 0xFF, 0xFF);
    static readonly Color[] Q = new Color[] {
        Color.FromArgb(0xB9,0xB4,0xA7), Color.FromArgb(0x5B,0x7A,0x9D),
        Color.FromArgb(0x7D,0x5B,0x9D), Color.FromArgb(0xB0,0x8A,0x3E),
        Color.FromArgb(0xA3,0x3B,0x30) };
    // 显示顺序：白蓝紫红金（红=金档 id + 红标记，金=金档 id）
    static readonly string[] QN = new string[] { "白", "蓝", "紫", "金", "红" };

    Font fDisplay, fBody, fSmall, fMono;
    GameData g;
    SaveState st;
    byte[] raw;
    string srcPath, status = "";
    int screen = 0;
    bool canHover = true;
    int overlayReturn = 1;
    List<Hit> hits = new List<Hit>();
    Point mouse = new Point(-1, -1);

    string pickTitle = "", pickQuery = "";
    List<PickItem> pickAll = new List<PickItem>(), pickView = new List<PickItem>();
    int pickCur, pickScroll;
    Action<int> pickDone;
    Action<int> pickRight;
    bool pickKeepOpen = false;

    List<PickItem> dropItems = new List<PickItem>();
    string dropTitle = "";
    RectangleF dropAnchor;
    Action<int> dropDone;
    Action<int> dropGeneric;
    int dropCur;
    int dropReturn = 1;

    int wIdx, wBase = -1, wQuality, wSkill = -1;
    int[] wSpells = new int[] { -1, -1 };
    int[] wAffixes = new int[] { -1, -1, -1 };
    string wCat = "武器";

    TextBox ed;
    string edMode = ""; // "", "field", "search"
    Action<string> edCommit;
    RectangleF edFieldRect;

    float mainScroll;
    float mainContentH;
    Charm tipCharm; RectangleF tipAnchor; bool tipVisible;
    System.Windows.Forms.Timer tipTimer;
    Action hoverClear;

    public MainForm(string openPath) {
        Text = "局内存档编辑器";
        ClientSize = new Size(1240, 1000);
        MinimumSize = new Size(1040, 820);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Bg;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        AllowDrop = true;
        fDisplay = MakeFont(new string[] { "Georgia", "Times New Roman" }, 16f, FontStyle.Bold);
        fBody = MakeFont(new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei" }, 10f, FontStyle.Regular);
        fSmall = MakeFont(new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei" }, 9f, FontStyle.Regular);
        fMono = MakeFont(new string[] { "Consolas", "Courier New" }, 10f, FontStyle.Regular);

        var ser = new JavaScriptSerializer(); ser.MaxJsonLength = 64 * 1024 * 1024;
        g = ser.Deserialize<GameData>(ReadJson());

        ed = new TextBox();
        ed.BorderStyle = BorderStyle.None;
        ed.BackColor = FieldBg;
        ed.ForeColor = Ink;
        ed.Font = fBody;
        ed.Visible = false;
        ed.ImeMode = ImeMode.On;
        ed.TextChanged += OnEdChanged;
        ed.KeyDown += OnEdKeyDown;
        ed.LostFocus += OnEdLostFocus;
        ed.MouseWheel += OnEdWheel;
        Controls.Add(ed);

        DragEnter += OnDragEnter;
        DragDrop += OnDragDrop;
        MouseWheel += OnWheel;
        KeyPress += OnKeyPress;

        StartStatusTimer();
        tipTimer = new System.Windows.Forms.Timer(); tipTimer.Interval = 600;
        tipTimer.Tick += delegate { tipVisible = true; Invalidate(); };
        if (!string.IsNullOrEmpty(openPath) && File.Exists(openPath)) LoadFile(openPath);
    }

    static string ReadJson() {
        string ext = Path.Combine(Application.StartupPath, "data", "game_data.json");
        if (File.Exists(ext)) return File.ReadAllText(ext, Encoding.UTF8);
        var asm = System.Reflection.Assembly.GetExecutingAssembly();
        using (var s = asm.GetManifestResourceStream("game_data.json")) {
            if (s == null) throw new Exception("缺少 game_data.json");
            using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
        }
    }
    Font MakeFont(string[] names, float size, FontStyle style) {
        foreach (var n in names) { var f = new Font(n, size, style); if (f.Name == n) return f; f.Dispose(); }
        return new Font(FontFamily.GenericSansSerif, size, style);
    }

    /* ---------- 数据辅助 ---------- */
    WeaponDef WeaponOf(int id) { for (int k = 0; k <= 3; k++) { for (int i = 0; i < g.weapons.Count; i++) if (g.weapons[i].id == id - k) return g.weapons[i]; } return null; }
    int WeaponDelta(int id) { for (int k = 0; k <= 3; k++) { for (int i = 0; i < g.weapons.Count; i++) if (g.weapons[i].id == id - k) return k; } return 0; }
    AffixDef AffixOf(int id) { for (int k = 0; k < 4; k++) { int key = id - (k == 3 ? 50 : k); for (int i = 0; i < g.affixes.Count; i++) if (g.affixes[i].id == key) return g.affixes[i]; } return null; }
    int AffixBase(int id) { for (int k = 0; k < 4; k++) { int key = id - (k == 3 ? 50 : k); for (int i = 0; i < g.affixes.Count; i++) if (g.affixes[i].id == key) return key; } return id; }
    BuffDef BuffOf(int id) { for (int k = 0; k < 4; k++) { int key = id - (k == 3 ? 50 : k); for (int i = 0; i < g.buffs.Count; i++) if (g.buffs[i].id == key) return g.buffs[i]; } return null; }
    int BuffBase(int id) { for (int k = 0; k < 4; k++) { int key = id - (k == 3 ? 50 : k); for (int i = 0; i < g.buffs.Count; i++) if (g.buffs[i].id == key) return key; } return AffixBase(id); }
    string CharmName(int id) { int k = id & 0x0FFFFFFF; for (int i = 0; i < g.charms.Count; i++) if (g.charms[i].id == k) return g.charms[i].name; return ""; }
    Charm CharmOf(int id) { int k = id & 0x0FFFFFFF; for (int i = 0; i < g.charms.Count; i++) if (g.charms[i].id == k) return g.charms[i]; return null; }
    string GoodsName(int id) { for (int i = 0; i < g.goods.Count; i++) if (g.goods[i].id == id) return g.goods[i].name; return ""; }
    string SpellName(int id) { if (id <= 0) return ""; for (int i = 0; i < g.spells.Count; i++) if (g.spells[i].id == id) return g.spells[i].name; return ""; }
    string DefaultSpell(WeaponDef def, int slot) {
        if (def == null || !def.catalyst) return "";
        if (slot == 0) return def.skill;
        return def.type == "法杖" ? "辉石弯弧" : "恢复";
    }
    string SpellDisp(WeaponDef def, int val, int slot) {
        if (val > 0) return SpellName(val);
        return DefaultSpell(def, slot);
    }
    string SkillName(int id) { if (id <= 0) return ""; for (int i = 0; i < g.skills.Count; i++) if (g.skills[i].id == id) return g.skills[i].name; return ""; }
    string AffixLabel(int id) {
        if (id <= 0) return "";
        int b = AffixBase(id);
        for (int i = 0; i < g.affixes.Count; i++) {
            if (g.affixes[i].id != b) continue;
            var a = g.affixes[i];
            for (int t = 0; t < a.tiers.Count; t++) if (a.tiers[t].offset == id - b && !string.IsNullOrEmpty(a.tiers[t].value)) return a.tiers[t].value;
            return a.name;
        }
        return "";
    }
    string BuffLabel(int id) {
        if (id <= 0) return "";
        int b = BuffBase(id);
        for (int i = 0; i < g.buffs.Count; i++) {
            if (g.buffs[i].id != b) continue;
            var a = g.buffs[i];
            for (int t = 0; t < a.tiers.Count; t++) if (a.tiers[t].offset == id - b && !string.IsNullOrEmpty(a.tiers[t].value)) return a.tiers[t].value;
            return a.name;
        }
        return AffixLabel(id);
    }
    string NfName(string en) { for (int i = 0; i < g.nightfarers.Count; i++) if (g.nightfarers[i].en == en) return g.nightfarers[i].cn; return en; }
    string SkinDisp(Outfit o) {
        if (o == null) return "";
        if (o.skin == "Extra1" || o.skin == "Extra2") return string.IsNullOrEmpty(o.skinName) ? o.skin : o.skinName;
        for (int i = 0; i < g.skins.Count; i++) if (g.skins[i].en == o.skin) return g.skins[i].cn;
        return o.skin;
    }
    static int ParseInt(string s) { int v; return int.TryParse(s, out v) ? v : 0; }
    public static bool IsItemBar(int id) {
        if (id == 1001) return false;                 // 圣杯瓶
        if (id >= 9000 && id < 10000) return false;   // 动作
        if (id >= 40000 && id < 41000) return false;  // 衣装
        return true;
    }
    int FindSpellByName(string n) { for (int i = 0; i < g.spells.Count; i++) if (g.spells[i].name == n) return g.spells[i].id; return -1; }
    WeaponDef FindWeapon(int id) { for (int i = 0; i < g.weapons.Count; i++) if (g.weapons[i].id == id) return g.weapons[i]; return null; }


    /* ---------- 绘图 ---------- */
    GraphicsPath Round(RectangleF r, float rad) {
        var p = new GraphicsPath(); float d = rad * 2f;
        if (d > r.Width) d = r.Width; if (d > r.Height) d = r.Height;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }
    void Fill(Graphics gr, RectangleF r, Color c, float rad) { using (var p = Round(r, rad)) using (var b = new SolidBrush(c)) gr.FillPath(b, p); }
    void Stroke(Graphics gr, RectangleF r, Color c, float rad) { using (var p = Round(r, rad)) using (var pen = new Pen(c, 1f)) gr.DrawPath(pen, p); }
    void Txt(Graphics gr, string s, Font f, Color c, RectangleF r, StringAlignment ha, StringAlignment va) {
        using (var sf = new StringFormat()) { sf.Alignment = ha; sf.LineAlignment = va; sf.Trimming = StringTrimming.EllipsisCharacter; sf.FormatFlags = StringFormatFlags.NoWrap;
            using (var b = new SolidBrush(c)) gr.DrawString(s == null ? "" : s, f, b, r, sf); }
    }
    void TxtL(Graphics gr, string s, Font f, Color c, float x, float y, float w, float h) { Txt(gr, s, f, c, new RectangleF(x, y, w, h), StringAlignment.Near, StringAlignment.Center); }
    void TxtC(Graphics gr, string s, Font f, Color c, float x, float y, float w, float h) { Txt(gr, s, f, c, new RectangleF(x, y, w, h), StringAlignment.Center, StringAlignment.Center); }
    void TxtR(Graphics gr, string s, Font f, Color c, float x, float y, float w, float h) { Txt(gr, s, f, c, new RectangleF(x, y, w, h), StringAlignment.Far, StringAlignment.Center); }
    bool Hover(RectangleF r) { return canHover && r.Contains(mouse); }

    void Field(Graphics gr, RectangleF r, string value, bool mono) {
        bool h = Hover(r); Fill(gr, r, FieldBg, 8); Stroke(gr, r, h ? Accent : Line, 8);
        TxtL(gr, value, mono ? fMono : fBody, Ink, r.X + 12, r.Y, r.Width - 20, r.Height);
    }
    void ReadOnly(Graphics gr, RectangleF r, string value, bool mono) {
        Fill(gr, r, FieldBg, 8); Stroke(gr, r, Line, 8);
        TxtL(gr, value, mono ? fMono : fBody, Muted, r.X + 12, r.Y, r.Width - 20, r.Height);
    }
    void Btn(Graphics gr, RectangleF r, string label, bool primary) {
        bool h = Hover(r); Color bg = primary ? (h ? Color.FromArgb(0xA7, 0x4A, 0x32) : Accent) : (h ? AccentSoft : FieldBg);
        Fill(gr, r, bg, 8); Stroke(gr, r, primary ? bg : (h ? Accent : Line), 8);
        TxtC(gr, label, fBody, primary ? Color.White : Ink, r.X, r.Y, r.Width, r.Height);
    }
    void Label(Graphics gr, string s, float x, float y, float w) { TxtL(gr, s, fSmall, Muted, x, y, w, 18f); }
    void Section(Graphics gr, string s, float x, float y) { TxtL(gr, s, fDisplay, Ink, x, y, 300, 28); }

    protected override void OnPaint(PaintEventArgs e) {
        var gr = e.Graphics;
        gr.SmoothingMode = SmoothingMode.AntiAlias; gr.PixelOffsetMode = PixelOffsetMode.HighQuality; gr.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        hits.Clear(); hoverClear = null;
        using (var b = new SolidBrush(Bg)) gr.FillRectangle(b, ClientRectangle);
        if (st == null) { DrawEmpty(gr); return; }
        bool mainActive = (screen == 1);
        canHover = mainActive; DrawHeader(gr, mainActive); DrawMain(gr, mainActive);
        if (screen == 2) { canHover = true; DrawWeapon(gr); }
        else if (screen == 3) { canHover = true; DrawPicker(gr); }
        else if (screen == 4) { canHover = true; if (dropReturn == 2) DrawWeapon(gr); DrawDropdown(gr); }
        if (!string.IsNullOrEmpty(status)) TxtL(gr, status, fSmall, Accent, 32, ClientSize.Height - 26, ClientSize.Width - 64, 20);
        if (ed.Visible && edFieldRect.Width > 0) {
            Fill(gr, edFieldRect, FieldBg, 8);
            Stroke(gr, edFieldRect, Accent, 8);
        }
    }

    void DrawHeader(Graphics gr, bool active) {
        float w = ClientSize.Width;
        TxtL(gr, "黑夜君临局内角色编辑器", fDisplay, Ink, 32, 16, 500, 32);
        string sid = string.IsNullOrEmpty(st.steamId) ? "" : "SteamID " + st.steamId;
        TxtR(gr, sid, fMono, Muted, w - 560, 24, 280, 22);
        var rReload = new RectangleF(w - 260, 18, 108, 32);
        var rSave = new RectangleF(w - 140, 18, 108, 32);
        Btn(gr, rReload, "切换存档", false);
        Btn(gr, rSave, "写回存档", true);
        if (active) {
            hits.Add(new Hit(rReload, delegate { OpenDialog(); }));
            hits.Add(new Hit(rSave, delegate { DoSave(); }));
        }
        using (var pen = new Pen(Line)) gr.DrawLine(pen, 32, 62, w - 32, 62);
        if (!string.IsNullOrEmpty(srcPath)) TxtL(gr, Path.GetFileName(srcPath), fSmall, Muted, 32, 68, 600, 16);
    }

    void DrawEmpty(Graphics gr) {
        float w = ClientSize.Width, h = ClientSize.Height;
        var box = new RectangleF(120, 140, w - 240, h - 280);
        Fill(gr, box, Color.FromArgb(0xF0, 0xEE, 0xE6), 16);
        using (var pen = new Pen(Accent, 1.5f)) { pen.DashStyle = DashStyle.Dash; using (var p = Round(box, 16)) gr.DrawPath(pen, p); }
        TxtC(gr, "拖入存档", fDisplay, Ink, box.X, box.Y + box.Height / 2 - 70, box.Width, 36);
        var btn = new RectangleF(box.X + box.Width / 2 - 70, box.Y + box.Height / 2 - 16, 140, 40);
        Btn(gr, btn, "选择文件", true);
        hits.Add(new Hit(btn, delegate { OpenDialog(); }));
        if (!string.IsNullOrEmpty(status)) TxtC(gr, status, fBody, Accent, box.X, box.Bottom - 40, box.Width, 22);
    }

    void DrawMain(Graphics gr, bool active) {
        float x0 = 32, w = ClientSize.Width - 64;
        float y = 88 - mainScroll;

        // 角色
        var p1 = new RectangleF(x0, y, w, 202);
        Fill(gr, p1, Panel, 12); Stroke(gr, p1, Line, 12);
        Section(gr, "角色", x0 + 24, y + 22);
        float cx = x0 + 22;
        float cy = y + 64;
        Label(gr, "渡夜者", cx, cy - 2, 180);
        var rNf = new RectangleF(cx, cy + 18, 190, 36);
        ReadOnly(gr, rNf, st.outfit != null ? NfName(st.outfit.nightfarer) : "未识别", false);

        Label(gr, "皮肤", cx + 206, cy - 2, 160);
        var rSk = new RectangleF(cx + 206, cy + 18, 170, 36);
        ReadOnly(gr, rSk, st.outfit != null ? SkinDisp(st.outfit) : "未识别", false);

        Label(gr, "玩家名称", cx + 392, cy - 2, 200);
        var rNm = new RectangleF(cx + 392, cy + 18, w - 452, 36);
        Field(gr, rNm, st.name == null ? "" : st.name, false);
        if (active) hits.Add(new Hit(rNm, delegate { BeginEdit(rNm, st.name == null ? "" : st.name, "text", delegate (string v) { st.name = v.Length > 15 ? v.Substring(0, 15) : v; }); }));

        float cy2 = y + 132;
        Label(gr, "圣杯瓶", cx, cy2 - 2, 80);
        var rFl = new RectangleF(cx, cy2 + 18, 84, 36);
        Field(gr, rFl, st.flaskMax.ToString(), true);
        if (active) hits.Add(new Hit(rFl, delegate { BeginEdit(rFl, st.flaskMax.ToString(), "number", delegate (string v) { int n; if (int.TryParse(v, out n) && n >= 3 && n <= 10) { st.flask = n; st.flaskMax = n; } }); }));

        Label(gr, "等级", cx + 106, cy2 - 2, 76);
        var rLv = new RectangleF(cx + 106, cy2 + 18, 76, 36);
        Field(gr, rLv, st.level.ToString(), true);
        if (active) hits.Add(new Hit(rLv, delegate { BeginEdit(rLv, st.level.ToString(), "number", delegate (string v) { int n; if (int.TryParse(v, out n) && n >= 0) st.level = n; }); }));

        Label(gr, "卢恩", cx + 198, cy2 - 2, 130);
        var rRn = new RectangleF(cx + 198, cy2 + 18, 140, 36);
        Field(gr, rRn, st.runes.ToString(), true);
        if (active) hits.Add(new Hit(rRn, delegate { BeginEdit(rRn, st.runes.ToString(), "number", delegate (string v) { int n; if (int.TryParse(v, out n) && n >= 0) st.runes = n; }); }));

        Label(gr, "背包", cx + 354, cy2 - 2, 70);
        var rBg = new RectangleF(cx + 354, cy2 + 18, 76, 36);
        Field(gr, rBg, st.bagSlots.ToString(), true);
        if (active) hits.Add(new Hit(rBg, delegate { BeginEdit(rBg, st.bagSlots.ToString(), "number", delegate (string v) { int n; if (int.TryParse(v, out n) && n >= 4 && n <= 8) SetBagSlots(n); }); }));

        Label(gr, "模式", cx + 446, cy2 - 2, 70);
        var rMd = new RectangleF(cx + 446, cy2 + 18, 84, 36);
        ReadOnly(gr, rMd, !st.inRun ? "大厅" : (st.mode == 0x0D ? "深夜" : "普通"), false);

        // 装备
        y = 286 - mainScroll;
        var p2 = new RectangleF(x0, y, w, 396);
        Fill(gr, p2, Panel, 12); Stroke(gr, p2, Line, 12);
        Section(gr, "装备", x0 + 24, y + 22);
        float cwid = (w - 44 - 32) / 3f;
        for (int i = 0; i < 6; i++) {
            int col = i % 3, row = i / 3;
            var r = new RectangleF(x0 + 22 + col * (cwid + 16), y + 60 + row * 116, cwid, 100);
            WeaponCard(gr, r, i, active);
        }
        for (int i = 0; i < 2; i++) {
            var r = new RectangleF(x0 + 22 + i * (cwid + 16), y + 298, cwid, 56);
            int idx = i;
            bool h = Hover(r);
            Fill(gr, r, h ? AccentSoft : FieldBg, 10); Stroke(gr, r, h ? Accent : Line, 10);
            TxtL(gr, "护符 " + (i + 1), fSmall, Muted, r.X + 12, r.Y + 6, 70, 18);
            int cid = i == 0 ? st.charm0 : st.charm1;
            string nm = cid == 0 ? "空" : CharmName(cid);
            TxtL(gr, nm, fBody, cid == 0 ? Muted : Ink, r.X + 12, r.Y + 24, r.Width - 24, 22);
            if (cid != 0 && Hover(r)) { var cc = CharmOf(cid); if (cc != null && !string.IsNullOrEmpty(cc.effect)) {
                if (tipCharm != cc) { tipCharm = cc; tipAnchor = r; tipTimer.Stop(); tipTimer.Start(); tipVisible = false; }
                if (tipVisible) CharmTooltip(gr, r, cc);
            } }
            if (active) {
                hits.Add(new Hit(r, delegate { PickCharm(idx); }));
                if (cid != 0 && Hover(r)) { hoverClear = delegate { if (idx == 0) st.charm0 = 0; else st.charm1 = 0; Invalidate(); }; }
            }
        }

        // 道具
        y = 694 - mainScroll;
        var p3 = new RectangleF(x0, y, w, 160);
        Fill(gr, p3, Panel, 12); Stroke(gr, p3, Line, 12);
        Section(gr, "道具", x0 + 24, y + 22);
        float iwid = (w - 44 - 48) / 4f;
        for (int i = 0; i < st.bagSlots; i++) {
            int col = i % 4, row = i / 4;
            var r = new RectangleF(x0 + 22 + col * (iwid + 16), y + 56 + row * 52, iwid, 44);
            int idx = i;
            bool h = Hover(r);
            Fill(gr, r, h ? AccentSoft : FieldBg, 9); Stroke(gr, r, h ? Accent : Line, 9);
            ItemSlot it = i < st.items.Count ? st.items[i] : null;
            string nm = (it != null && it.id != 0) ? GoodsName(it.id) : "空";
            TxtL(gr, nm, fBody, (it != null && it.id != 0) ? Ink : Muted, r.X + 12, r.Y, r.Width - 70, r.Height);
            if (it != null && it.id != 0) TxtR(gr, "x" + it.amount, fMono, Muted, r.Right - 56, r.Y, 44, r.Height);
            if (active) {
                hits.Add(new Hit(r, delegate { PickItem(idx); }));
                if (it != null && it.id != 0 && Hover(r)) hoverClear = delegate { st.items[idx] = new ItemSlot(); Invalidate(); };
            }
        }

        // 锻体（整页滚动）
        y = 866 - mainScroll;
        Section(gr, "锻体", x0, y);
        var pos = new List<float[]>();
        float bx = x0, by = y + 30, maxx = x0 + w;
        pos.Add(new float[] { bx, by, 96 }); bx += 102;
        for (int i = 0; i < st.buffs.Count; i++) {
            string label = BuffLabel(st.buffs[i]);
            var sz = gr.MeasureString(label, fSmall);
            float cw = sz.Width + 32;
            if (bx + cw > maxx) { bx = x0; by += 36; }
            pos.Add(new float[] { bx, by, cw });
            bx += cw + 6;
        }
        mainContentH = (by + 28 + mainScroll) - 88;
        if (active) {
            var addR = new RectangleF(pos[0][0], pos[0][1], 96, 28);
            Fill(gr, addR, Hover(addR) ? AccentSoft : Panel, 14); Stroke(gr, addR, Hover(addR) ? Accent : Line, 14);
            TxtC(gr, "+ 添加", fSmall, Hover(addR) ? Ink : Muted, addR.X, addR.Y, addR.Width, addR.Height);
            hits.Add(new Hit(addR, delegate { AddBuff(); }));
        }
        for (int i = 0; i < st.buffs.Count; i++) {
            int idx = i;
            var r = new RectangleF(pos[i + 1][0], pos[i + 1][1], pos[i + 1][2], 28);
            bool h = Hover(r);
            Fill(gr, r, h ? AccentSoft : Panel, 14); Stroke(gr, r, h ? Accent : Line, 14);
            TxtC(gr, BuffLabel(st.buffs[i]), fSmall, Ink, r.X, r.Y, r.Width - 14, r.Height);
            TxtR(gr, "×", fSmall, Muted, r.Right - 16, r.Y, 12, r.Height);
            if (active) {
                hits.Add(new Hit(new RectangleF(r.Right - 20, r.Y, 20, r.Height), delegate { st.buffs.RemoveAt(idx); Invalidate(); }));
                hits.Add(new Hit(new RectangleF(r.X, r.Y, r.Width - 20, r.Height), delegate { PickBuff(idx); }));
                if (Hover(r)) hoverClear = delegate { st.buffs.RemoveAt(idx); Invalidate(); };
            }
        }
        // 滚动条在右侧
        float viewH = ClientSize.Height - 88 - 26;
        if (mainContentH > viewH) {
            float trackH = viewH;
            float barH = Math.Max(24, trackH * viewH / mainContentH);
            float maxScroll = mainContentH - viewH;
            float barY = 88 + (viewH - barH) * (mainScroll / maxScroll);
            Fill(gr, new RectangleF(x0 + w - 4, 88, 4, trackH), Color.FromArgb(0xF0, 0xEE, 0xE6), 2);
            Fill(gr, new RectangleF(x0 + w - 4, barY, 4, barH), Hover(new RectangleF(x0 + w - 6, barY, 8, barH)) ? Accent : Color.FromArgb(0xC9, 0xC5, 0xBA), 2);
        }
    }

    void CharmTooltip(Graphics gr, RectangleF anchor, Charm c) {
        string t = string.IsNullOrEmpty(c.effectName) ? "" : c.effectName + "  ";
        t += c.effect == null ? "" : c.effect;
        if (string.IsNullOrEmpty(t)) return;
        var sz = gr.MeasureString(t, fSmall);
        var box = new RectangleF(anchor.X, anchor.Y - 30, sz.Width + 20, 26);
        if (box.X < 8) box.X = 8;
        if (box.Right > ClientSize.Width - 8) box.X = ClientSize.Width - 8 - box.Width;
        Fill(gr, box, Color.FromArgb(0x2B, 0x29, 0x24), 6);
        TxtC(gr, t, fSmall, Color.White, box.X, box.Y, box.Width, box.Height);
    }
    void WeaponCard(Graphics gr, RectangleF r, int idx, bool active) {
        WeaponSlot w = st.weapons[idx];
        WeaponDef def = WeaponOf(w.id);
        int delta = WeaponDelta(w.id);
        int q = w.red ? 4 : (def != null ? Math.Min(def.quality + delta, 4) : 0);
        bool h = Hover(r);
        Fill(gr, r, h ? Color.FromArgb(0xF7, 0xF3, 0xED) : FieldBg, 10);
        Stroke(gr, r, h ? Accent : Line, 10);
        using (var b = new SolidBrush(Q[Math.Max(0, Math.Min(q, 4))])) gr.FillRectangle(b, r.X + 1, r.Y + 1, 4, r.Height - 2);
        bool empty = (def == null);
        string nm = empty ? "徒手" : def.name;
        int affN = 0; for (int i = 0; i < 3; i++) if (w.affixes[i] > 0) affN++;
        TxtL(gr, nm, fBody, empty ? Muted : Ink, r.X + 16, r.Y + 12, r.Width - 90, 22);
        TxtL(gr, empty ? "白" : (QN[Math.Max(0, Math.Min(q, 4))] + "  " + def.type), fSmall, Muted, r.X + 16, r.Y + 38, r.Width - 90, 18);
        if (affN > 0) TxtR(gr, affN + " 词条", fSmall, Muted, r.Right - 88, r.Y + 38, 72, 18);
        string sk;
        if (def != null && def.catalyst) {
            string s0 = SpellDisp(def, w.spells[0], 0);
            string s1 = SpellDisp(def, w.spells[1], 1);
            sk = s0 + (s1.Length > 0 ? " / " + s1 : "");
        } else sk = SkillName(w.skill > 0 ? w.skill : (def != null ? ParseInt(def.skill_id) : 0));
        if (!empty) TxtL(gr, sk, fSmall, Muted, r.X + 16, r.Y + 60, r.Width - 30, 18);
        if (active) {
            int cap = idx;
            hits.Add(new Hit(r, delegate { OpenWeapon(cap); }));
            if (def != null && Hover(r)) hoverClear = delegate { ClearWeapon(cap); };
        }
    }


    /* ---------- 模态 ---------- */
    void Scrim(Graphics gr) { using (var b = new SolidBrush(Color.FromArgb(120, 20, 18, 14))) gr.FillRectangle(b, ClientRectangle); }

    void DrawWeapon(Graphics gr) {
        Scrim(gr);
        float w = Math.Min(760, ClientSize.Width - 100), h = Math.Min(680, ClientSize.Height - 100);
        var panel = new RectangleF((ClientSize.Width - w) / 2, (ClientSize.Height - h) / 2, w, h);
        Fill(gr, panel, Panel, 14); Stroke(gr, panel, Line, 14);
        WeaponDef def = wBase >= 0 ? FindWeapon(wBase) : null;
        TxtL(gr, "装备 " + (wIdx + 1), fDisplay, Ink, panel.X + 24, panel.Y + 18, 300, 28);
        TxtR(gr, def != null ? def.type : wCat, fSmall, Muted, panel.Right - 200, panel.Y + 22, 150, 22);
        var rClose = new RectangleF(panel.Right - 46, panel.Y + 14, 30, 30);
        Fill(gr, rClose, Hover(rClose) ? AccentSoft : Panel, 15);
        TxtC(gr, "×", fBody, Muted, rClose.X, rClose.Y, rClose.Width, rClose.Height);
        hits.Add(new Hit(rClose, delegate { screen = 1; Invalidate(); }));

        float y = panel.Y + 66; float rowH = 46; int row = 0;
        // 分类：切换，无箭头
        { var r = new RectangleF(panel.X + 16, y, panel.Width - 32, rowH - 4);
          if (Hover(r)) Fill(gr, r, Color.FromArgb(0xF2, 0xF0, 0xE9), 8);
          TxtL(gr, "分类", fSmall, Muted, r.X + 12, r.Y, 90, r.Height);
          TxtL(gr, wCat, fBody, Ink, r.X + 108, r.Y, r.Width - 150, r.Height);
          TxtR(gr, "切换", fSmall, Accent, r.Right - 66, r.Y, 52, r.Height);
          hits.Add(new Hit(r, delegate { wCat = wCat == "武器" ? "触媒" : "武器"; Invalidate(); }));
          y += rowH; row++; }
        Row(gr, panel, ref y, rowH, row++, "武器", def != null ? def.name : "选择", delegate { PickWeapon(); }, true);
        if (def != null) {
            Row(gr, panel, ref y, rowH, row++, "品质", QN[Math.Max(0, Math.Min(wQuality, 4))], delegate { PickQuality(); }, true);
            if (def.catalyst) {
                int c0 = 0, c1 = 1;
                Row(gr, panel, ref y, rowH, row++, "法术一", wSpells[0] > 0 ? SpellName(wSpells[0]) : (DefaultSpell(def, 0).Length > 0 ? DefaultSpell(def, 0) : "空"), delegate { PickSpell(c0); }, true);
                Row(gr, panel, ref y, rowH, row++, "法术二", wSpells[1] > 0 ? SpellName(wSpells[1]) : (DefaultSpell(def, 1).Length > 0 ? DefaultSpell(def, 1) : "空"), delegate { PickSpell(c1); }, true);
            } else {
                int sid = wSkill > 0 ? wSkill : ParseInt(def.skill_id);
                Row(gr, panel, ref y, rowH, row++, "战技", SkillName(sid), delegate { PickSkill(); }, true);
            }
            for (int j = 0; j < 3; j++) { int jj = j; Row(gr, panel, ref y, rowH, row++, "词条 " + (j + 1), wAffixes[j] > 0 ? AffixLabel(wAffixes[j]) : "空", delegate { PickAffix(jj); }, true); }
        }
        var done = new RectangleF(panel.X + 24, panel.Bottom - 62, 120, 40);
        Btn(gr, done, "完成", true);
        hits.Add(new Hit(done, delegate { CommitWeapon(); }));
    }

    void Row(Graphics gr, RectangleF panel, ref float y, float h, int idx, string label, string value, Action act, bool arrow) {
        var r = new RectangleF(panel.X + 16, y, panel.Width - 32, h - 4);
        bool hov = Hover(r);
        if (hov) Fill(gr, r, Color.FromArgb(0xF2, 0xF0, 0xE9), 8);
        TxtL(gr, label, fSmall, Muted, r.X + 12, r.Y, 90, r.Height);
        TxtL(gr, value, fBody, Ink, r.X + 108, r.Y, r.Width - 150, r.Height);
        if (arrow) TxtR(gr, "▾", fSmall, Muted, r.Right - 28, r.Y, 16, r.Height);
        hits.Add(new Hit(r, act));
        y += h;
    }

    void DrawPicker(Graphics gr) {
        Scrim(gr);
        float w = Math.Min(720, ClientSize.Width - 120), h = Math.Min(640, ClientSize.Height - 120);
        var panel = new RectangleF((ClientSize.Width - w) / 2, (ClientSize.Height - h) / 2, w, h);
        Fill(gr, panel, Panel, 14); Stroke(gr, panel, Line, 14);
        TxtL(gr, pickTitle, fDisplay, Ink, panel.X + 24, panel.Y + 16, w - 120, 28);
        var rClose = new RectangleF(panel.Right - 46, panel.Y + 14, 30, 30);
        Fill(gr, rClose, Hover(rClose) ? AccentSoft : Panel, 15);
        TxtC(gr, "×", fBody, Muted, rClose.X, rClose.Y, rClose.Width, rClose.Height);
        hits.Add(new Hit(rClose, delegate { CloseOverlay(); }));

        var rSearch = new RectangleF(panel.X + 24, panel.Y + 56, w - 48, 34);
        Fill(gr, rSearch, FieldBg, 8); Stroke(gr, rSearch, Line, 8);
        hits.Add(new Hit(rSearch, delegate { FocusSearch(rSearch); }));

        float ly = panel.Y + 104, lh = 34f;
        int maxRows = (int)((h - 104 - 40) / lh);
        if (pickScroll < 0) pickScroll = 0;
        int maxScroll = Math.Max(0, pickView.Count - maxRows);
        if (pickScroll > maxScroll) pickScroll = maxScroll;
        for (int i = 0; i < maxRows; i++) {
            int idx = pickScroll + i;
            if (idx >= pickView.Count) break;
            var r = new RectangleF(panel.X + 16, ly + i * lh, w - 32, lh - 2);
            bool hov = Hover(r) || idx == pickCur;
            if (hov) Fill(gr, r, idx == pickCur ? AccentSoft : Color.FromArgb(0xF2, 0xF0, 0xE9), 7);
            TxtL(gr, pickView[idx].name, fBody, Ink, r.X + 12, r.Y, r.Width - 160, r.Height);
            if (!string.IsNullOrEmpty(pickView[idx].meta)) TxtR(gr, pickView[idx].meta, fSmall, Muted, r.Right - 140, r.Y, 128, r.Height);
            int captured = idx;
            hits.Add(new Hit(r, delegate { Choose(captured); },
                pickRight != null ? (Action)delegate { if (pickRight != null) pickRight(pickView[captured].id); } : null));
        }
        // 滚动条
        if (pickView.Count > maxRows) {
            float trackX = panel.Right - 16, trackY = ly, trackH = maxRows * lh;
            float barH = trackH * maxRows / pickView.Count;
            float barY = trackY + (trackH - barH) * (pickScroll / (float)(pickView.Count - maxRows));
            Fill(gr, new RectangleF(trackX, trackY, 6, trackH), Color.FromArgb(0xF0, 0xEE, 0xE6), 3);
            var thumb = new RectangleF(trackX, barY, 6, barH);
            Fill(gr, thumb, Hover(thumb) || dragScroll ? Accent : Color.FromArgb(0xC9, 0xC5, 0xBA), 3);
            hits.Add(new Hit(thumb, delegate { dragScroll = true; }));
        }
        TxtR(gr, pickView.Count + " 项", fSmall, Muted, panel.Right - 200, panel.Bottom - 24, 176, 18);
        if (pickKeepOpen) TxtL(gr, "左键填入，Esc 关闭", fSmall, Muted, panel.X + 24, panel.Bottom - 24, 200, 18);
    }

    void DrawDropdown(Graphics gr) {
        float w = Math.Max(200, dropAnchor.Width);
        float itemH = 34f;
        float h = Math.Min(dropItems.Count * itemH + 8, 300);
        var panel = new RectangleF(dropAnchor.X, dropAnchor.Bottom + 4, w, h);
        if (panel.Right > ClientSize.Width - 8) panel.X = ClientSize.Width - 8 - w;
        Fill(gr, panel, Panel, 10); Stroke(gr, panel, Line, 10);
        for (int i = 0; i < dropItems.Count; i++) {
            var r = new RectangleF(panel.X + 6, panel.Y + 4 + i * itemH, panel.Width - 12, itemH - 2);
            bool hov = Hover(r) || i == dropCur;
            if (hov) Fill(gr, r, AccentSoft, 7);
            TxtL(gr, dropItems[i].name, fBody, Ink, r.X + 12, r.Y, r.Width - 24, r.Height);
            int captured = i;
            hits.Add(new Hit(r, delegate { ChooseDrop(captured); }));
        }
    }

    /* ---------- 选择器 ---------- */
    void OpenDropdown(List<PickItem> items, Action<int> done) {
        dropReturn = screen;
        dropItems = items; dropTitle = ""; dropAnchor = new RectangleF(mouse.X, mouse.Y, 160, 10);
        dropCur = 0; dropGeneric = done; screen = 4; Invalidate();
    }
    void ChooseDrop(int idx) {
        int ret = dropReturn;
        var f = dropGeneric; dropGeneric = null;
        if (f != null) f(dropItems[idx].id);
        screen = ret; Invalidate();
    }

    void PickCharm(int idx) {
        var list = new List<PickItem>();
        for (int i = 0; i < g.charms.Count; i++) if (g.charms[i].id != 0) list.Add(new PickItem(g.charms[i].id, g.charms[i].name, g.charms[i].effect));
        list.Add(new PickItem(0, "清空", ""));
        OpenPicker("护符 " + (idx + 1), list, delegate (int id) {
            if (idx == 0) st.charm0 = id == 0 ? 0 : (int)(0xA0000000u | (uint)id);
            else st.charm1 = id == 0 ? 0 : (int)(0xA0000000u | (uint)id);
            CloseOverlay();
        });
    }
    void PickItem(int idx) {
        var list = new List<PickItem>();
        for (int i = 0; i < g.goods.Count; i++) { int gid = g.goods[i].id; if (!IsItemBar(gid)) continue; list.Add(new PickItem(gid, g.goods[i].name, gid.ToString())); }
        OpenPicker("道具 " + (idx + 1), list, delegate (int id) {
            while (st.items.Count <= idx) st.items.Add(new ItemSlot());
            if (st.items[idx].id == id) st.items[idx].amount += 1;
            else { st.items[idx].id = id; st.items[idx].amount = 1; }
            screen = 3;
            Invalidate();
        });
        pickKeepOpen = true;
        pickRight = delegate (int id) {
            while (st.items.Count <= idx) st.items.Add(new ItemSlot());
            int cur = st.items[idx].id == id ? st.items[idx].amount : 1;
            BeginEdit(new RectangleF(ClientSize.Width / 2 - 100, ClientSize.Height / 2 - 20, 200, 40), cur.ToString(), "number", delegate (string v) {
                int n; if (int.TryParse(v, out n) && n >= 1) { st.items[idx].id = id; st.items[idx].amount = n; }
                CloseOverlay();
            });
        };
    }
    void PickBuff(int idx) {
        var list = new List<PickItem>();
        for (int i = 0; i < g.buffs.Count; i++) list.Add(new PickItem(g.buffs[i].id, g.buffs[i].name, ""));
        OpenPicker("锻体", list, delegate (int id) {
            ChooseBuffTier(id, delegate (int v) { st.buffs[idx] = v; CloseOverlay(); });
        });
    }
    void AddBuff() {
        var list = new List<PickItem>();
        for (int i = 0; i < g.buffs.Count; i++) list.Add(new PickItem(g.buffs[i].id, g.buffs[i].name, ""));
        OpenPicker("新增锻体", list, delegate (int id) {
            ChooseBuffTier(id, delegate (int v) { st.buffs.Insert(0, v); CloseOverlay(); });
        });
    }
    void ChooseBuffTier(int id, Action<int> done) {
        var bd = BuffOf(id);
        var tiers = (bd != null && bd.tiers != null && bd.tiers.Count > 0) ? bd.tiers : new List<Tier>();
        if (tiers.Count <= 1) { done(id); return; }
        var tl = new List<PickItem>();
        for (int i = 0; i < tiers.Count; i++) tl.Add(new PickItem(id + tiers[i].offset, string.IsNullOrEmpty(tiers[i].value) ? bd.name : tiers[i].value, ""));
        OpenPicker("档位", tl, delegate (int tid) { done(tid); });
    }

    void OpenWeapon(int idx) {
        wIdx = idx;
        WeaponSlot w = st.weapons[idx];
        WeaponDef def = WeaponOf(w.id);
        wBase = def != null ? def.id : -1;
        wCat = def != null && def.catalyst ? "触媒" : "武器";
        wQuality = w.red ? 4 : (def != null ? Math.Min(def.quality + WeaponDelta(w.id), 4) : 0);
        wSkill = w.skill > 0 && w.skill != -1 && w.skill != unchecked((int)0xFFFFFFFF) ? w.skill : -1;
        wSpells[0] = w.spells[0] == -1 || w.spells[0] == unchecked((int)0xFFFFFFFF) ? -1 : w.spells[0];
        wSpells[1] = w.spells[1] == -1 || w.spells[1] == unchecked((int)0xFFFFFFFF) ? -1 : w.spells[1];
        for (int j = 0; j < 3; j++) wAffixes[j] = w.affixes[j] == -1 || w.affixes[j] == unchecked((int)0xFFFFFFFF) ? -1 : w.affixes[j];
        screen = 2; Invalidate();
    }
    void PickWeapon() {
        var list = new List<PickItem>(); bool wantCat = wCat == "触媒";
        for (int i = 0; i < g.weapons.Count; i++) { if (g.weapons[i].catalyst != wantCat) continue; list.Add(new PickItem(g.weapons[i].id, g.weapons[i].name, g.weapons[i].type + " " + QN[Math.Max(0, Math.Min(g.weapons[i].quality, 4))])); }
        OpenPicker("选择" + wCat, list, delegate (int id) {
            WeaponDef def = FindWeapon(id); wBase = id; wQuality = def != null ? def.quality : 0;
            if (def != null && def.catalyst) { wSkill = -1; wSpells[0] = FindSpellByName(def.skill); wSpells[1] = -1; }
            else { wSkill = ParseInt(def != null ? def.skill_id : ""); wSpells[0] = -1; wSpells[1] = -1; }
            for (int j = 0; j < 3; j++) wAffixes[j] = -1;
            CloseOverlay();
        });
    }
    void PickQuality() {
        WeaponDef def = FindWeapon(wBase); if (def == null) return;
        var list = new List<PickItem>();
        for (int q = def.quality; q <= 3; q++) list.Add(new PickItem(q, QN[q], ""));
        if (def.quality == 2) list.Add(new PickItem(4, "红", ""));
        OpenDropdown(list, delegate (int id) { wQuality = id; screen = 2; Invalidate(); });
    }
    void PickSkill() {
        var list = new List<PickItem>(); for (int i = 0; i < g.skills.Count; i++) list.Add(new PickItem(g.skills[i].id, g.skills[i].name, ""));
        OpenPicker("战技", list, delegate (int id) { wSkill = id; CloseOverlay(); });
    }
    void PickSpell(int j) {
        var list = new List<PickItem>(); for (int i = 0; i < g.spells.Count; i++) list.Add(new PickItem(g.spells[i].id, g.spells[i].name, ""));
        list.Add(new PickItem(0, "空", ""));
        OpenPicker("法术", list, delegate (int id) { wSpells[j] = id == 0 ? -1 : id; CloseOverlay(); });
    }
    void PickAffix(int j) {
        var list = new List<PickItem>();
        for (int i = 0; i < g.affixes.Count; i++) {
            int aid = g.affixes[i].id;
            if (!((aid >= 8000000 && aid < 9000000) || (aid >= 18000000 && aid < 19000000))) continue;
            list.Add(new PickItem(aid, g.affixes[i].name, ""));
        }
        OpenPicker("词条 " + (j + 1), list, delegate (int id) {
            var ad = AffixOf(id);
            var tiers = (ad != null && ad.tiers != null && ad.tiers.Count > 0) ? ad.tiers : new List<Tier>();
            if (tiers.Count <= 1) { wAffixes[j] = id; CloseOverlay(); return; }
            var tl = new List<PickItem>();
            for (int i = 0; i < tiers.Count; i++) tl.Add(new PickItem(id + tiers[i].offset, string.IsNullOrEmpty(tiers[i].value) ? ad.name : tiers[i].value, ""));
            OpenPicker("词条 " + (j + 1) + " 档位", tl, delegate (int tid) { wAffixes[j] = tid; CloseOverlay(); });
        });
    }
    void CommitWeapon() {
        WeaponDef def = FindWeapon(wBase);
        if (def == null) { SetStatus("先选择武器"); return; }
        WeaponSlot w = st.weapons[wIdx];
        w.red = (wQuality == 4);
        w.id = def.id + ((wQuality == 4 ? 3 : wQuality) - def.quality);
        w.qcode = w.red ? 3 : 0;
        for (int j = 0; j < 3; j++) w.affixes[j] = wAffixes[j] < 0 ? -1 : wAffixes[j];
        for (int j = 0; j < 2; j++) w.spells[j] = wSpells[j] < 0 ? -1 : wSpells[j];
        if (!def.catalyst) { w.skill = wSkill > 0 ? wSkill : ParseInt(def.skill_id); w.skillDefault = ParseInt(def.skill_id); }
        screen = 1; Invalidate();
    }
    void ClearWeapon(int idx) {
        st.weapons[idx].id = 0;
        st.weapons[idx].affixes = new int[] { -1, -1, -1 };
        st.weapons[idx].spells = new int[] { -1, -1 };
        st.weapons[idx].skill = -1;
        Invalidate();
    }

    void OpenPicker(string title, List<PickItem> items, Action<int> done) {
        if (screen != 3) overlayReturn = screen;
        pickTitle = title; pickAll = items; pickQuery = ""; pickCur = 0; pickScroll = 0; pickDone = done; pickKeepOpen = false; pickRight = null;
        Filter();
        screen = 3;
        ShowSearchBox();
        Invalidate();
    }
    void Filter() {
        pickView = new List<PickItem>(); string q = pickQuery.Trim();
        for (int i = 0; i < pickAll.Count; i++) if (q.Length == 0 || pickAll[i].name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) pickView.Add(pickAll[i]);
        if (pickCur >= pickView.Count) pickCur = Math.Max(0, pickView.Count - 1);
        if (pickScroll > Math.Max(0, pickView.Count - 1)) pickScroll = 0;
    }
    void Choose(int idx) {
        if (idx < 0 || idx >= pickView.Count) return;
        int id = pickView[idx].id;
        var f = pickDone;
        if (!pickKeepOpen) { pickDone = null; }
        if (f != null) f(id);
    }
    void CloseOverlay() {
        HideSearchBox();
        screen = overlayReturn;
        if (screen == 2 && st == null) screen = 1;
        pickDone = null; Invalidate();
    }
    void FocusSearch(RectangleF r) {
        edMode = "search";
        ed.Bounds = new Rectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height);
        ed.Text = pickQuery;
        ed.Visible = true; ed.Focus();
        if (!string.IsNullOrEmpty(ed.Text)) ed.SelectAll();
    }
    /* ---------- 内联编辑 ---------- */
    void BeginEdit(RectangleF r, string val, string mode, Action<string> commit) {
        edMode = mode == "number" ? "number" : "text";
        edFieldRect = r;
        ed.Bounds = new Rectangle((int)r.X + 4, (int)r.Y + 3, (int)r.Width - 8, (int)r.Height - 6);
        ed.Text = val;
        ed.Visible = true; ed.Focus(); ed.SelectAll();
        edCommit = commit;
        Invalidate();
    }
    void OnEdChanged(object sender, EventArgs e) {
        if (edMode == "search") { pickQuery = ed.Text; Filter(); Invalidate(); return; }
        if (edMode == "number") {
            string t = ""; for (int i = 0; i < ed.Text.Length; i++) if (ed.Text[i] >= '0' && ed.Text[i] <= '9') t += ed.Text[i];
            if (t != ed.Text) { int s = ed.SelectionStart; ed.Text = t; ed.SelectionStart = Math.Min(s, t.Length); }
        }
    }
    void OnEdKeyDown(object sender, KeyEventArgs e) {
        if (e.KeyCode == Keys.Enter) {
            if (edMode == "search") { Choose(pickCur); }
            else { var f = edCommit; edCommit = null; ed.Visible = false; edMode = ""; if (f != null) f(ed.Text); Focus(); Invalidate(); }
            e.Handled = true; return;
        }
        if (e.KeyCode == Keys.Escape) {
            if (edMode == "search") { CloseOverlay(); }
            else { edCommit = null; ed.Visible = false; edMode = ""; Focus(); Invalidate(); }
            e.Handled = true; return;
        }
        if (edMode == "search") {
            if (e.KeyCode == Keys.Down) { pickCur = Math.Min(pickView.Count - 1, pickCur + 1); Invalidate(); e.Handled = true; }
            else if (e.KeyCode == Keys.Up) { pickCur = Math.Max(0, pickCur - 1); Invalidate(); e.Handled = true; }
        }
    }
    void OnEdWheel(object sender, MouseEventArgs e) { OnWheel(sender, e); }
    void OnEdLostFocus(object sender, EventArgs e) {
        if (edMode == "field" || edMode == "text" || edMode == "number") {
            if (edCommit != null) { var f = edCommit; edCommit = null; ed.Visible = false; edMode = ""; f(ed.Text); Invalidate(); }
        }
    }


    /* ---------- 搜索框显示 ---------- */
    void ShowSearchBox() {
        float w = Math.Min(720, ClientSize.Width - 120), h = Math.Min(640, ClientSize.Height - 120);
        var panel = new RectangleF((ClientSize.Width - w) / 2, (ClientSize.Height - h) / 2, w, h);
        var r = new RectangleF(panel.X + 24, panel.Y + 56, w - 48, 34);
        edMode = "search";
        edFieldRect = r;
        ed.Bounds = new Rectangle((int)r.X + 3, (int)r.Y + 2, (int)r.Width - 6, (int)r.Height - 4);
        ed.Text = "";
        ed.Visible = true; ed.Focus();
    }
    void HideSearchBox() { ed.Visible = false; edMode = ""; ed.Text = ""; Focus(); }

    /* ---------- 文件 ---------- */
    void OpenDialog() {
        using (var dlg = new OpenFileDialog()) { dlg.Filter = "存档|*.sl2|所有文件|*.*"; if (dlg.ShowDialog(this) == DialogResult.OK) LoadFile(dlg.FileName); }
    }
    void LoadFile(string p) {
        try {
            raw = File.ReadAllBytes(p);
            srcPath = p;
            st = NR.Parse(raw, g);
            screen = 1; status = ""; HideSearchBox();
            Invalidate();
        } catch (Exception ex) { status = "读取失败: " + ex.Message; screen = 0; Invalidate(); }
    }
    void DoSave() {
        if (raw == null || st == null) return;
        try {
            byte[] outBytes = NR.Patch(raw, st, g);
            File.WriteAllBytes(srcPath, outBytes);
            SetStatus("已写回 " + Path.GetFileName(srcPath));
        } catch (Exception ex) { SetStatus("写回失败: " + ex.Message); }
    }
    void SetStatus(string s) { status = s; Invalidate(); if (statusTimer != null) { statusTimer.Stop(); statusTimer.Start(); } }
    System.Windows.Forms.Timer statusTimer;
    void StartStatusTimer() {
        statusTimer = new System.Windows.Forms.Timer(); statusTimer.Interval = 2500;
        statusTimer.Tick += delegate { statusTimer.Stop(); status = ""; Invalidate(); };
    }
    void SetBagSlots(int v) {
        st.bagSlots = v;
        while (st.items.Count < v) st.items.Add(new ItemSlot());
        while (st.items.Count > v) st.items.RemoveAt(st.items.Count - 1);
        Invalidate();
    }

    /* ---------- 事件 ---------- */
    void OnDragEnter(object sender, DragEventArgs e) { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; }
    void OnDragDrop(object sender, DragEventArgs e) {
        var files = (string[])e.Data.GetData(DataFormats.FileDrop);
        if (files != null && files.Length > 0) LoadFile(files[0]);
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        if (dragScroll && screen == 3) {
            float w = Math.Min(720, ClientSize.Width - 120), h = Math.Min(640, ClientSize.Height - 120);
            var panel = new RectangleF((ClientSize.Width - w) / 2, (ClientSize.Height - h) / 2, w, h);
            float ly = panel.Y + 104, lh = 34f;
            int maxRows = (int)((h - 104 - 40) / lh);
            float trackH = maxRows * lh;
            float rel = (e.Y - ly) / trackH;
            if (rel < 0) rel = 0; if (rel > 1) rel = 1;
            pickScroll = (int)Math.Round(rel * Math.Max(0, pickView.Count - maxRows));
            Invalidate();
        }
        tipCharm = null; tipVisible = false; tipTimer.Stop();
        if (screen == 3 && pickView.Count > 0) {
            float w = Math.Min(720, ClientSize.Width - 120), h = Math.Min(640, ClientSize.Height - 120);
            var panel = new RectangleF((ClientSize.Width - w) / 2, (ClientSize.Height - h) / 2, w, h);
            float ly = panel.Y + 104, lh = 34f;
            int idx = pickScroll + (int)((e.Y - ly) / lh);
            if (idx >= 0 && idx < pickView.Count) pickCur = idx;
        }
        if (mouse != e.Location) { mouse = e.Location; Invalidate(); }
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        if (ed.Visible && (edMode == "text" || edMode == "number") && edCommit != null) {
            var f = edCommit; edCommit = null; ed.Visible = false; string v = ed.Text; edMode = "";
            f(v); Focus();
        }
        for (int i = hits.Count - 1; i >= 0; i--) {
            if (!hits[i].rect.Contains(e.Location)) continue;
            if (e.Button == MouseButtons.Right) { if (hits[i].right != null) { hits[i].right(); Invalidate(); return; } continue; }
            if (e.Button == MouseButtons.Left) { if (hits[i].left != null) { hits[i].left(); Invalidate(); return; } }
        }
        if (screen == 4) { screen = dropReturn; Invalidate(); }
    }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); dragScroll = false; }
    bool dragScroll;
    void OnWheel(object sender, MouseEventArgs e) {
        if (screen == 1) {
            float viewH = ClientSize.Height - 88 - 26;
            if (mainContentH > viewH) {
                mainScroll -= e.Delta > 0 ? 40 : -40;
                if (mainScroll < 0) mainScroll = 0;
                if (mainScroll > mainContentH - viewH) mainScroll = (int)Math.Max(0, mainContentH - viewH);
                Invalidate(); return;
            }
        }
        if (screen == 3) {
            pickScroll -= e.Delta > 0 ? 3 : -3;
            if (pickScroll < 0) pickScroll = 0;
            Invalidate();
        }
    }
    protected override void OnKeyDown(KeyEventArgs e) {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) {
            if (screen == 3) CloseOverlay();
            else if (screen == 4) { screen = dropReturn; Invalidate(); }
            else if (screen == 2) { screen = 1; Invalidate(); }
            return;
        }
        if (screen == 3) {
            if (e.KeyCode == Keys.Down) { pickCur = Math.Min(pickView.Count - 1, pickCur + 1); Invalidate(); e.Handled = true; }
            else if (e.KeyCode == Keys.Up) { pickCur = Math.Max(0, pickCur - 1); Invalidate(); e.Handled = true; }
            else if (e.KeyCode == Keys.Enter) { Choose(pickCur); e.Handled = true; }
            return;
        }
        if (screen == 4) {
            if (e.KeyCode == Keys.Down) { dropCur = Math.Min(dropItems.Count - 1, dropCur + 1); Invalidate(); e.Handled = true; }
            else if (e.KeyCode == Keys.Up) { dropCur = Math.Max(0, dropCur - 1); Invalidate(); e.Handled = true; }
            else if (e.KeyCode == Keys.Enter) { ChooseDrop(dropCur); e.Handled = true; }
            return;
        }
        if (screen == 1 && (e.KeyCode == Keys.D2 || e.KeyCode == Keys.NumPad2)) {
            if (hoverClear != null) { var f = hoverClear; hoverClear = null; f(); e.Handled = true; }
        }
    }
    void OnKeyPress(object sender, KeyPressEventArgs e) {
        // 搜索输入由 TextBox 处理，这里留空
    }
}

static class Program {
    [STAThread]
    static void Main(string[] args) {
        if (args != null && args.Length > 0 && args[0] == "--dump" && args.Length > 1) { Dump(args[1]); return; }
        if (args != null && args.Length > 2 && args[0] == "--selftest") { SelfTest(args[1], args[2]); return; }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm(args != null && args.Length > 0 ? args[0] : null));
    }
    static void SelfTest(string src, string dst) {
        var ser = new JavaScriptSerializer(); ser.MaxJsonLength = 64 * 1024 * 1024;
        string ext = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "game_data.json");
        GameData g = ser.Deserialize<GameData>(File.ReadAllText(ext, Encoding.UTF8));
        byte[] raw = File.ReadAllBytes(src);
        SaveState st = NR.Parse(raw, g);
        var sb = new StringBuilder();
        sb.AppendLine("原始: 外观=" + (st.outfit != null ? st.outfit.baseId + "/" + st.outfit.nightfarer + "/" + st.outfit.skin : "null") + " 护符=" + st.charm0 + "," + st.charm1 + " items=" + st.items.Count);
        // 改护符
        if (g.charms.Count > 0) st.charm0 = (int)(0xA0000000u | (uint)g.charms[0].id);
        if (g.charms.Count > 1) st.charm1 = (int)(0xA0000000u | (uint)g.charms[1].id);
        sb.AppendLine("目标护符=" + st.charm0 + "," + st.charm1);
        // 改血瓶：上限 6、当前 6
        int oldMax = st.flaskMax;
        st.flask = 6; st.flaskMax = 6;
        sb.AppendLine("血瓶 原=" + st.flask + "/" + oldMax + " 目标=6/6");
        byte[] outb = NR.Patch(raw, st, g);
        File.WriteAllBytes(dst, outb);
        SaveState rt = NR.Parse(outb, g);
        sb.AppendLine("写回后: 护符=" + rt.charm0 + "," + rt.charm1);
        sb.AppendLine("写回后 items=" + string.Join(",", rt.items.ConvertAll(x => x.id + "x" + x.amount).ToArray()));
        // 直接查三处镜像
        var ents = NR.ReadEntries(outb);
        byte[] ent10 = NR.Dec(NR.SlicePub(outb, ents[10][1], ents[10][0]));
        sb.AppendLine("UD10 +0x1D0 = " + NR.U32(ent10, 0x1958 + 0x1D0).ToString("X8") + "  +0x250 = " + NR.U32(ent10, 0x1958 + 0x250).ToString("X8"));
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest.txt"), sb.ToString(), Encoding.UTF8);
        Application.Exit();
    }

    static void Dump(string path) {
        var ser = new JavaScriptSerializer(); ser.MaxJsonLength = 64 * 1024 * 1024;
        string ext = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "game_data.json");
        GameData g = ser.Deserialize<GameData>(File.ReadAllText(ext, Encoding.UTF8));
        byte[] raw = File.ReadAllBytes(path);
        SaveState st = NR.Parse(raw, g);
        var sb = new StringBuilder();
        sb.AppendLine("name=" + st.name + " level=" + st.level + " runes=" + st.runes + " bag=" + st.bagSlots + " flask=" + st.flask + "/" + st.flaskMax + " inRun=" + st.inRun + " mode=" + st.mode);
        sb.AppendLine("items=" + string.Join(",", st.items.ConvertAll(x => x.id + "x" + x.amount).ToArray()));
        // 无改动回环：验证包是否稳定
        byte[] rt = NR.Patch(raw, st, g);
        SaveState rtst = NR.Parse(rt, g);
        sb.AppendLine("回环 items=" + string.Join(",", rtst.items.ConvertAll(x => x.id + "x" + x.amount).ToArray()) + "  外观=" + (rtst.outfit != null ? rtst.outfit.skin : "null") + "  护符=" + rtst.charm0 + "," + rtst.charm1);
        for (int k = 0; k < 6; k++) {
            var w = st.weapons[k];
            sb.Append("[" + k + "] id=" + w.id + " skill=" + w.skill + " spells=" + w.spells[0] + "/" + w.spells[1] + " affixes=");
            for (int j = 0; j < 3; j++) sb.Append(w.affixes[j] + ",");
            sb.AppendLine();
        }
        sb.AppendLine("buffs=" + string.Join(",", st.buffs));
        // 改动回环：改卢瑟特法术 + 词条，验证写回
        var w1 = st.weapons[1];
        w1.spells[0] = 4220; w1.spells[1] = 6000;
        w1.affixes[0] = 8851250; w1.affixes[1] = 8330401; w1.affixes[2] = 8760150;
        byte[] outBytes = NR.Patch(raw, st, g);
        SaveState st2 = NR.Parse(outBytes, g);
        var w2 = st2.weapons[1];
        sb.AppendLine("roundtrip spells=" + w2.spells[0] + "/" + w2.spells[1] + " affixes=" + w2.affixes[0] + "," + w2.affixes[1] + "," + w2.affixes[2]);
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dump.txt"), sb.ToString(), Encoding.UTF8);
    }
}
