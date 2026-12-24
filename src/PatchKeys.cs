using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

// Patch Unity 4.2 InputManager (in mainData) key bindings, keeping the section byte-identical in size.
class PatchKeys
{
    class Axis
    {
        public string name, desc, descNeg, neg, pos, altNeg, altPos;
        public byte[] tail; // 28 raw bytes: 3 floats (gravity/dead/sensitivity) + 4 ints (snap/invert/type/axis)
    }

    static void Main(string[] args)
    {
        string path = args.Length > 0 ? args[0] : @"F:\SteamLibrary\steamapps\common\Dokuro\main_Data\mainData";
        bool verifyOnly = Array.IndexOf(args, "--verify") >= 0;
        byte[] b = File.ReadAllBytes(path);

        int idx = IndexOf(b, Encoding.ASCII.GetBytes("jp.gungho.dokuro"));
        int pos = idx + 16;
        int v = ReadInt(b, pos); pos += 4;
        if (v == 0) { v = ReadInt(b, pos); pos += 4; }
        int count = v;
        int sectionStart = pos - 4; // start of the count field
        Console.WriteLine("count=" + count + " sectionStart=" + sectionStart);

        var axes = new List<Axis>();
        for (int i = 0; i < count; i++)
        {
            var a = new Axis();
            a.name = ReadStr(b, ref pos);
            a.desc = ReadStr(b, ref pos);
            a.descNeg = ReadStr(b, ref pos);
            a.neg = ReadStr(b, ref pos);
            a.pos = ReadStr(b, ref pos);
            a.altNeg = ReadStr(b, ref pos);
            a.altPos = ReadStr(b, ref pos);
            a.tail = new byte[28];
            Array.Copy(b, pos, a.tail, 0, 28);
            pos += 28;
            axes.Add(a);
        }
        int sectionEnd = pos;
        int sectionSize = sectionEnd - sectionStart;
        Console.WriteLine("sectionEnd=" + sectionEnd + " size=" + sectionSize);

        // Apply key changes by INDEX (keyboard axes are the first block; avoid joystick duplicates).
        if (!verifyOnly)
        {
            // 2=Fire1(attack)->Q, 4=Fire3(interact)->F, 5=Jump->Space, 6=Change->Tab, 14=Pause->Escape
            axes[2].pos = "q";
            axes[4].pos = "f";
            axes[5].pos = "space";
            axes[6].pos = "tab";
            if (axes[14].pos == "space") axes[14].pos = "escape";

            // Compensate the +4 bytes from Jump "." -> "space" by shortening a dead "xxx" axis name.
            // "Changexxx" (9 chars) -> "ChangeX" (7 chars) saves exactly 4 bytes; stays disabled.
            if (axes[13].name == "Changexxx") axes[13].name = "ChangeX";
        }

        // Re-serialize and measure size.
        var ms = new MemoryStream();
        WriteInt(ms, count);
        foreach (var a in axes)
        {
            WriteStr(ms, a.name);
            WriteStr(ms, a.desc);
            WriteStr(ms, a.descNeg);
            WriteStr(ms, a.neg);
            WriteStr(ms, a.pos);
            WriteStr(ms, a.altNeg);
            WriteStr(ms, a.altPos);
            ms.Write(a.tail, 0, 28);
        }
        byte[] newSection = ms.ToArray();
        Console.WriteLine("new size=" + newSection.Length + " old size=" + sectionSize + " delta=" + (newSection.Length - sectionSize));

        int delta = newSection.Length - sectionSize;
        if (verifyOnly)
        {
            Console.WriteLine("VERIFY round-trip: new size=" + newSection.Length + " old size=" + sectionSize + " delta=" + delta);
            return;
        }
        if (delta != 0)
        {
            Console.WriteLine("ERROR: size changed by " + delta + "; adjust compensation before writing.");
            return;
        }

        // Sanity: re-parse original and re-serialize (should be identical) to validate format understanding.
        Console.WriteLine("Writing patch...");
        Array.Copy(newSection, 0, b, sectionStart, newSection.Length);
        File.WriteAllBytes(path, b);
        Console.WriteLine("DONE. Wrote " + path);
    }

    static int IndexOf(byte[] hay, byte[] needle)
    {
        for (int i = 0; i <= hay.Length - needle.Length; i++)
        {
            bool ok = true;
            for (int j = 0; j < needle.Length; j++) if (hay[i + j] != needle[j]) { ok = false; break; }
            if (ok) return i;
        }
        return -1;
    }

    static int ReadInt(byte[] b, int pos) { return b[pos] | (b[pos + 1] << 8) | (b[pos + 2] << 16) | (b[pos + 3] << 24); }
    static float ReadFloat(byte[] b, int pos) { return BitConverter.ToSingle(b, pos); }

    static string ReadStr(byte[] b, ref int pos)
    {
        int len = ReadInt(b, pos); pos += 4;
        string s = Encoding.UTF8.GetString(b, pos, len);
        pos += len;
        pos += (4 - (len % 4)) % 4;
        return s;
    }

    static void WriteInt(Stream s, int val)
    {
        s.WriteByte((byte)(val & 0xFF));
        s.WriteByte((byte)((val >> 8) & 0xFF));
        s.WriteByte((byte)((val >> 16) & 0xFF));
        s.WriteByte((byte)((val >> 24) & 0xFF));
    }

    static void WriteStr(Stream s, string str)
    {
        byte[] data = Encoding.UTF8.GetBytes(str);
        WriteInt(s, data.Length);
        s.Write(data, 0, data.Length);
        int pad = (4 - (data.Length % 4)) % 4;
        for (int i = 0; i < pad; i++) s.WriteByte(0);
    }
}
