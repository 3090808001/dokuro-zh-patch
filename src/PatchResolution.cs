using System;
using System.IO;
using System.Text;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Patch windowed resolution 960x544 -> 1920x1080 (DEFAULT_RESOLUTION_W/H constants).
class PatchResolution
{
    static void Main(string[] args)
    {
        string asmPath = args.Length > 0 ? args[0] : @"F:\SteamLibrary\steamapps\common\Dokuro\main_Data\Managed\Assembly-CSharp.dll";
        int newW = args.Length > 1 ? int.Parse(args[1]) : 1920;
        int newH = args.Length > 2 ? int.Parse(args[2]) : 1080;

        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(asmPath));
        var rp = new ReaderParameters { AssemblyResolver = resolver, ReadSymbols = false };
        byte[] fileBytes = File.ReadAllBytes(asmPath);
        var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(fileBytes), rp);
        var module = asm.MainModule;

        TypeDefinition aaa = null;
        foreach (var t in module.Types) if (t.Name == "aaa") { aaa = t; break; }

        int patched = 0;
        foreach (var m in aaa.Methods)
        {
            if (m.Name != "Awake") continue;
            var instr = m.Body.Instructions;
            for (int i = 0; i < instr.Count; i++)
            {
                if (instr[i].OpCode == OpCodes.Stsfld)
                {
                    var fr = instr[i].Operand as FieldReference;
                    if (fr == null) continue;
                    if (fr.Name == "DEFAULT_RESOLUTION_W" && i > 0 && IsLdcI4(instr[i - 1]))
                    {
                        int old = GetLdcValue(instr[i - 1]);
                        SetLdcValue(instr[i - 1], newW);
                        Console.WriteLine("DEFAULT_RESOLUTION_W: " + old + " -> " + newW);
                        patched++;
                    }
                    else if (fr.Name == "DEFAULT_RESOLUTION_H" && i > 0 && IsLdcI4(instr[i - 1]))
                    {
                        int old = GetLdcValue(instr[i - 1]);
                        SetLdcValue(instr[i - 1], newH);
                        Console.WriteLine("DEFAULT_RESOLUTION_H: " + old + " -> " + newH);
                        patched++;
                    }
                }
            }
        }

        if (patched != 2) { Console.WriteLine("WARNING: patched " + patched + " constants (expected 2)"); }

        string tmp = asmPath + ".tmp";
        asm.Write(tmp);
        File.Copy(tmp, asmPath, true);
        File.Delete(tmp);
        Console.WriteLine("Wrote " + asmPath);
    }

    static bool IsLdcI4(Instruction i)
    {
        switch (i.OpCode.Code)
        {
            case Code.Ldc_I4:
            case Code.Ldc_I4_S:
            case Code.Ldc_I4_0: case Code.Ldc_I4_1: case Code.Ldc_I4_2: case Code.Ldc_I4_3:
            case Code.Ldc_I4_4: case Code.Ldc_I4_5: case Code.Ldc_I4_6: case Code.Ldc_I4_7:
            case Code.Ldc_I4_8: case Code.Ldc_I4_M1:
                return true;
            default: return false;
        }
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
            default: throw new Exception("not ldc: " + i.OpCode);
        }
    }

    static void SetLdcValue(Instruction i, int val)
    {
        if (val >= -1 && val <= 8)
        {
            // use short opcodes
            switch (val)
            {
                case 0: i.OpCode = OpCodes.Ldc_I4_0; break;
                case 1: i.OpCode = OpCodes.Ldc_I4_1; break;
                case 2: i.OpCode = OpCodes.Ldc_I4_2; break;
                case 3: i.OpCode = OpCodes.Ldc_I4_3; break;
                case 4: i.OpCode = OpCodes.Ldc_I4_4; break;
                case 5: i.OpCode = OpCodes.Ldc_I4_5; break;
                case 6: i.OpCode = OpCodes.Ldc_I4_6; break;
                case 7: i.OpCode = OpCodes.Ldc_I4_7; break;
                case 8: i.OpCode = OpCodes.Ldc_I4_8; break;
                case -1: i.OpCode = OpCodes.Ldc_I4_M1; break;
            }
            i.Operand = null;
        }
        else if (val >= -128 && val <= 127)
        {
            i.OpCode = OpCodes.Ldc_I4_S;
            i.Operand = (sbyte)val;
        }
        else
        {
            i.OpCode = OpCodes.Ldc_I4;
            i.Operand = val;
        }
    }
}
