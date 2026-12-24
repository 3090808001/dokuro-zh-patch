using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

class InjectKeysUI
{
    static int Main(string[] args)
    {
        if (args.Length < 3)
        {
            Console.WriteLine("usage: InjectKeysUI <asm> <keysDll> <out>");
            return 1;
        }
        string asmPath = args[0], keysPath = args[1], outPath = args[2];
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(asmPath)));
        resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(keysPath)));
        var asm = AssemblyDefinition.ReadAssembly(asmPath, new ReaderParameters { AssemblyResolver = resolver });
        var mod = asm.MainModule;
        using (var keysAsm = AssemblyDefinition.ReadAssembly(keysPath, new ReaderParameters { AssemblyResolver = resolver }))
        {
            var hub = keysAsm.MainModule.GetType("DokuroKeys.Hub");
            if (hub == null) { Console.WriteLine("no DokuroKeys.Hub"); return 2; }
            if (!mod.AssemblyReferences.Any(a => a.Name == "DokuroKeys"))
                mod.AssemblyReferences.Add(new AssemblyNameReference("DokuroKeys", new Version(1, 0, 0, 0)));

            Func<string, MethodReference> href = name =>
            {
                var md = hub.Methods.FirstOrDefault(m => m.Name == name);
                if (md == null) throw new Exception("missing Hub." + name);
                return MakeRef(mod, md);
            };

            var zzz = mod.GetType("zzz");
            if (zzz == null) { Console.WriteLine("no zzz"); return 3; }
            string[] names = { "GetButton", "GetButtonDown", "GetButtonUp", "GetAxis", "GetAxisRaw", "GetKey", "GetKeyDown", "GetKeyUp" };
            int total = 0;
            foreach (var name in names)
            {
                var m = zzz.Methods.FirstOrDefault(x => x.Name == name);
                if (m == null || !m.HasBody) { Console.WriteLine("zzz." + name + " missing"); continue; }
                var r = href(name);
                int c = 0;
                foreach (var ins in m.Body.Instructions)
                {
                    var mr = ins.Operand as MethodReference;
                    if (mr != null && mr.DeclaringType.FullName == "UnityEngine.Input") { ins.Operand = r; c++; }
                }
                total += c;
                Console.WriteLine("zzz." + name + " -> " + c + " call(s)");
            }

            var pause = mod.GetType("Ui_Pause");
            if (pause == null) { Console.WriteLine("no Ui_Pause"); return 4; }
            var setKey = pause.Methods.FirstOrDefault(m => m.Name == "SetKey" && m.Parameters.Count == 0);
            if (setKey == null || !setKey.HasBody) { Console.WriteLine("no SetKey"); return 5; }
            var openRef = href("Open");
            var il = setKey.Body.GetILProcessor();
            il.InsertBefore(setKey.Body.Instructions[0], il.Create(OpCodes.Call, openRef));
            Console.WriteLine("Ui_Pause.SetKey: injected Hub.Open()");

            var upd = pause.Methods.FirstOrDefault(m => m.Name == "updateKey" && m.Parameters.Count == 0);
            if (upd == null || !upd.HasBody) { Console.WriteLine("no updateKey"); return 6; }
            var cs = pause.Methods.FirstOrDefault(m => m.Name == "changeState" && m.Parameters.Count == 1);
            if (cs == null) { Console.WriteLine("no changeState"); return 7; }
            var pk = href("PauseKeyUpdate");
            var b = upd.Body;
            b.Instructions.Clear();
            b.ExceptionHandlers.Clear();
            b.Variables.Clear();
            var p = b.GetILProcessor();
            var ret = p.Create(OpCodes.Ret);
            p.Append(p.Create(OpCodes.Call, pk));
            p.Append(p.Create(OpCodes.Brfalse, ret));
            p.Append(p.Create(OpCodes.Ldarg_0));
            p.Append(p.Create(OpCodes.Ldc_I4_1));
            p.Append(p.Create(OpCodes.Call, mod.ImportReference(cs)));
            p.Append(ret);
            Console.WriteLine("Ui_Pause.updateKey: rewritten -> Hub.PauseKeyUpdate()");

            asm.Write(outPath);
            Console.WriteLine("wrote " + outPath + " (patched input call sites: " + total + ")");
        }
        return 0;
    }

    static MethodReference MakeRef(ModuleDefinition target, MethodDefinition src)
    {
        var decl = target.ImportReference(src.DeclaringType);
        var mr = new MethodReference(src.Name, target.ImportReference(src.ReturnType), decl);
        mr.HasThis = src.HasThis;
        mr.ExplicitThis = src.ExplicitThis;
        mr.CallingConvention = src.CallingConvention;
        foreach (var p in src.Parameters)
            mr.Parameters.Add(new ParameterDefinition(target.ImportReference(p.ParameterType)));
        return mr;
    }
}
