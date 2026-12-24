using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Patch LocalizeText::.cctor: replace English (lang 0) strings with Simplified Chinese.
class PatchText
{
    static void Main(string[] args)
    {
        // usage: PatchText <in.dll> <out.dll> <translation_zh.tsv>
        string asmPath = args.Length > 0 ? args[0] : @"main_Data\Managed\Assembly-CSharp.dll";
        string outPath = args.Length > 1 ? args[1] : @"main_Data\Managed\Assembly-CSharp.zh.dll";
        string transPath = args.Length > 2 ? args[2] : @"translations\translation_zh.tsv";

        // Load translation map keyed by field|row.
        var trans = new Dictionary<string, string>();
        foreach (var line in File.ReadAllLines(transPath, Encoding.UTF8))
        {
            if (line.Trim().Length == 0) continue;
            var p = line.Split('\t');
            if (p.Length < 3) continue;
            string key = p[0] + "|" + p[1];
            string val = p[2].Replace("\\n", "\n");
            trans[key] = val;
        }
        Console.WriteLine("Loaded " + trans.Count + " translations.");

        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(asmPath));
        var rp = new ReaderParameters { AssemblyResolver = resolver, ReadSymbols = false };
        var asm = AssemblyDefinition.ReadAssembly(asmPath, rp);

        TypeDefinition lt = null;
        foreach (var t in asm.MainModule.Types)
            if (t.FullName == "LocalizeText" || t.FullName.EndsWith(".LocalizeText")) { lt = t; break; }
        MethodDefinition cctor = null;
        foreach (var m in lt.Methods) if (m.Name == ".cctor") { cctor = m; break; }

        int replaced = 0;
        int notFound = 0;
        var pending = new List<Pending>();

        foreach (var ins in cctor.Body.Instructions)
        {
            if (ins.OpCode == OpCodes.Newobj && ((MethodReference)ins.Operand).Name == ".ctor")
            {
                pending = new List<Pending>();
            }
            else if (ins.OpCode == OpCodes.Newarr)
            {
                pending = new List<Pending>();
            }
            else if ((ins.OpCode == OpCodes.Call || ins.OpCode == OpCodes.Callvirt) && ((MethodReference)ins.Operand).Name == "Set")
            {
                var textIns = ins.Previous;
                var colIns = textIns.Previous;
                var rowIns = colIns.Previous;
                int row = GetLdcValue(rowIns);
                int col = GetLdcValue(colIns);
                pending.Add(new Pending { row = row, lang = col, ins = textIns });
            }
            else if (ins.OpCode == OpCodes.Stelem_Ref)
            {
                var textIns = ins.Previous;
                var idxIns = textIns.Previous;
                int idx = GetLdcValue(idxIns);
                pending.Add(new Pending { row = idx, lang = idx, ins = textIns });
            }
            else if (ins.OpCode == OpCodes.Stsfld)
            {
                var fr = ins.Operand as FieldReference;
                if (fr != null && fr.Name.StartsWith("s_"))
                {
                    foreach (var e in pending)
                    {
                        if (e.lang == 0)
                        {
                            string key = fr.Name + "|" + e.row;
                            if (trans.ContainsKey(key))
                            {
                                e.ins.Operand = trans[key];
                                replaced++;
                            }
                            else
                            {
                                notFound++;
                                Console.WriteLine("NO TRANSLATION: " + key + " => " + (string)e.ins.Operand);
                            }
                        }
                    }
                    pending = new List<Pending>();
                }
            }
        }

        Console.WriteLine("Replaced: " + replaced + ", not found: " + notFound);
        asm.Write(outPath);
        Console.WriteLine("Wrote " + outPath);
    }

    static int GetLdcValue(Instruction i)
    {
        switch (i.OpCode.Code)
        {
            case Code.Ldc_I4_0: return 0;
            case Code.Ldc_I4_1: return 1;
            case Code.Ldc_I4_2: return 2;
            case Code.Ldc_I4_3: return 3;
            case Code.Ldc_I4_4: return 4;
            case Code.Ldc_I4_5: return 5;
            case Code.Ldc_I4_6: return 6;
            case Code.Ldc_I4_7: return 7;
            case Code.Ldc_I4_8: return 8;
            case Code.Ldc_I4_M1: return -1;
            case Code.Ldc_I4_S: return Convert.ToInt32((sbyte)i.Operand);
            case Code.Ldc_I4: return (int)i.Operand;
            default: throw new Exception("unexpected ldc opcode: " + i.OpCode);
        }
    }

    class Pending { public int row; public int lang; public Instruction ins; }
}
