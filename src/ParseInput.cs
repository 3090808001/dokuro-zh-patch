using System;
using System.IO;
using System.Text;

// Parse Unity 4.2 InputManager binary (in mainData) with 4-byte-aligned strings.
class ParseInput
{
    static void Main(string[] args)
    {
        string path = args.Length > 0 ? args[0] : @"F:\SteamLibrary\steamapps\common\Dokuro\main_Data\mainData";
        byte[] b = File.ReadAllBytes(path);

        int idx = IndexOf(b, Encoding.ASCII.GetBytes("jp.gungho.dokuro"));
        int pos = idx + 16;
        int v = ReadInt(b, pos); pos += 4;
        if (v == 0) { v = ReadInt(b, pos); pos += 4; }
        int count = v;
        Console.WriteLine("Input axis count = " + count);

        for (int i = 0; i < count; i++)
        {
            string name = ReadStr(b, ref pos);
            string desc = ReadStr(b, ref pos);
            string descNeg = ReadStr(b, ref pos);
            string neg = ReadStr(b, ref pos);
            string posBtn = ReadStr(b, ref pos);
            string altNeg = ReadStr(b, ref pos);
            string altPos = ReadStr(b, ref pos);
            float gravity = ReadFloat(b, pos); pos += 4;
            float dead = ReadFloat(b, pos); pos += 4;
            float sens = ReadFloat(b, pos); pos += 4;
            int snap = ReadInt(b, pos); pos += 4;
            int invert = ReadInt(b, pos); pos += 4;
            int type = ReadInt(b, pos); pos += 4;
            int axis = ReadInt(b, pos); pos += 4;
            Console.WriteLine("[{0,2}] \"{1}\" neg=\"{2}\" pos=\"{3}\" altNeg=\"{4}\" altPos=\"{5}\" type={6} axis={7}",
                i, name, neg, posBtn, altNeg, altPos, type, axis);
        }
        Console.WriteLine("ended at pos=" + pos + " fileSize=" + b.Length);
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
        if (len < 0 || len > 10000) throw new Exception("bad string len " + len + " at pos " + pos);
        string s = Encoding.UTF8.GetString(b, pos, len);
        pos += len;
        // pad to 4-byte alignment
        int pad = (4 - (len % 4)) % 4;
        pos += pad;
        return s;
    }
}
