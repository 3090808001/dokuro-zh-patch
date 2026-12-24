using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Extract ALL localized strings from LocalizeText::.cctor (2D arrays, 1D arrays, simple strings).
// Output TSV: field \t kind(2D|1D|str) \t rowIdx \t lang \t text
class ExtractText
{
    static void Main(string[] args)
    {
        string asmPath = args.Length > 0 ? args[0] : @"F:\SteamLibrary\steamapps\common\Dokuro\main_Data\Managed\Assembly-CSharp.dll";
        string outPath = args.Length > 1 ? args[1] : @"F:\SteamLibrary\steamapps\common\Dokuro\_mod\text_extract.tsv";

        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(asmPath));
        var rp = new ReaderParameters { AssemblyResolver = resolver, ReadSymbols = false };
        var asm = AssemblyDefinition.ReadAssembly(asmPath, rp);

        TypeDefinition lt = null;
        foreach (var t in asm.MainModule.Types)
            if (t.FullName == "LocalizeText" || t.FullName.EndsWith(".LocalizeText")) { lt = t; break; }

        MethodDefinition cctor = null;
        foreach (var m in lt.Methods) if (m.Name == ".cctor") { cctor = m; break; }

        var rows = new List<string>();
        var pending = new List<Entry>();
        string pendingKind = null;

        var instr = cctor.Body.Instructions;
        for (int i = 0; i < instr.Count; i++)
        {
            var ins = instr[i];
            if (ins.OpCode == OpCodes.Newobj && ((MethodReference)ins.Operand).Name == ".ctor")
            {
                pending = new List<Entry>();
                pendingKind = "2D";
            }
            else if (ins.OpCode == OpCodes.Newarr)
            {
                pending = new List<Entry>();
                pendingKind = "1D";
            }
            else if ((ins.OpCode == OpCodes.Call || ins.OpCode == OpCodes.Callvirt) && ((MethodReference)ins.Operand).Name == "Set")
            {
                var textIns = ins.Previous;
                var colIns = textIns.Previous;
                var rowIns = colIns.Previous;
                int row = GetLdcValue(rowIns);
                int col = GetLdcValue(colIns);
                string text = (string)textIns.Operand;
                pending.Add(new Entry { row = row, lang = col, text = text, kind = "2D" });
            }
            else if (ins.OpCode == OpCodes.Stelem_Ref)
            {
                var textIns = ins.Previous;
                var idxIns = textIns.Previous;
                int idx = GetLdcValue(idxIns);
                string text = (string)textIns.Operand;
                pending.Add(new Entry { row = idx, lang = idx, text = text, kind = "1D" });
            }
            else if (ins.OpCode == OpCodes.Stsfld)
            {
                var fr = ins.Operand as FieldReference;
                if (fr != null && fr.Name.StartsWith("s_"))
                {
                    if (pending.Count > 0 && pendingKind != null)
                    {
                        foreach (var e in pending)
                            rows.Add(fr.Name + "\t" + e.kind + "\t" + e.row + "\t" + e.lang + "\t" + Escape(e.text));
                    }
                    else
                    {
                        // simple string field: ldstr directly before stsfld
                        if (ins.Previous != null && ins.Previous.OpCode == OpCodes.Ldstr)
                            rows.Add(fr.Name + "\tstr\t-1\t0\t" + Escape((string)ins.Previous.Operand));
                        else
                            rows.Add(fr.Name + "\tstr\t-1\t0\t<?non-literal>");
                    }
                    pending = new List<Entry>();
                    pendingKind = null;
                }
            }
        }

        File.WriteAllLines(outPath, rows.ToArray(), new UTF8Encoding(true));
        Console.WriteLine("Wrote " + rows.Count + " entries to " + outPath);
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

    static string Escape(string s)
    {
        return s.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\n", "\\n").Replace("\r", "\\r");
    }

    class Entry { public int row; public int lang; public string text; public string kind; }
}
