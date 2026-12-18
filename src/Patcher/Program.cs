using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;

/// <summary>
/// Точечный IL-патчер для cwidfudt.dll (SOLIDWORKS CircuitWorks 2018).
/// 1. Внедряет один приватный статический метод OpenIdfStreamReader из скомпилированного IdfEncodingHelper.dll.
/// 2. Заменяет ровно два блока создания StreamReader (в IDFFiletoUDT и GetComponents) на вызов этого метода.
/// 3. Проверяет, что в сборку не добавлено ни одной новой внешней зависимости (AssemblyRef).
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        string? origDll = null;
        string? helperDll = null;
        string? outDll = null;
        string? refsDir = null;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--input":
                case "-i":
                    origDll = i + 1 < args.Length ? args[++i] : null;
                    break;
                case "--helper":
                case "-h":
                    helperDll = i + 1 < args.Length ? args[++i] : null;
                    break;
                case "--output":
                case "-o":
                    outDll = i + 1 < args.Length ? args[++i] : null;
                    break;
                case "--refs-dir":
                case "-r":
                    refsDir = i + 1 < args.Length ? args[++i] : null;
                    break;
            }
        }

        if (string.IsNullOrWhiteSpace(origDll) ||
            string.IsNullOrWhiteSpace(helperDll) ||
            string.IsNullOrWhiteSpace(outDll))
        {
            Console.Error.WriteLine("Usage: Patcher --input <orig_cwidfudt.dll> --helper <IdfEncodingHelper.dll> --output <patched_cwidfudt.dll> [--refs-dir <CircuitWorksFullDir>]");
            return 2;
        }

        if (!File.Exists(origDll))
        {
            Console.Error.WriteLine($"Input file not found: {origDll}");
            return 1;
        }
        if (!File.Exists(helperDll))
        {
            Console.Error.WriteLine($"Helper DLL not found: {helperDll}");
            return 1;
        }

        refsDir ??= Path.GetDirectoryName(Path.GetFullPath(origDll))!;
        string? outParent = Path.GetDirectoryName(Path.GetFullPath(outDll));
        if (!string.IsNullOrEmpty(outParent))
            Directory.CreateDirectory(outParent);

        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(refsDir);

        var rp = new ReaderParameters { AssemblyResolver = resolver };
        using var targetAsm = AssemblyDefinition.ReadAssembly(origDll, rp);
        using var helperAsm = AssemblyDefinition.ReadAssembly(helperDll, rp);

        var targetModule = targetAsm.MainModule;
        var origRefs = targetModule.AssemblyReferences.Select(r => r.FullName).OrderBy(x => x).ToList();

        var clsIdfUdt = targetModule.GetType("cwIDFUDT.clsIDFUDT")
            ?? throw new InvalidOperationException("Type cwIDFUDT.clsIDFUDT not found in target assembly.");

        if (clsIdfUdt.Methods.Any(m => m.Name == "OpenIdfStreamReader"))
            throw new InvalidOperationException("Target assembly already appears to be patched (OpenIdfStreamReader already exists).");

        var helperType = helperAsm.MainModule.GetType("cwIDFUDT.IdfEncodingHelper")
            ?? throw new InvalidOperationException("Type cwIDFUDT.IdfEncodingHelper not found in helper assembly.");
        var helperMethodSrc = helperType.Methods.First(m => m.Name == "OpenIdfStreamReader");

        var injectedMethod = CloneStaticMethod(helperMethodSrc, targetModule);
        clsIdfUdt.Methods.Add(injectedMethod);

        foreach (string methodName in new[] { "IDFFiletoUDT", "GetComponents" })
        {
            var m = clsIdfUdt.Methods.FirstOrDefault(x => x.Name == methodName)
                ?? throw new InvalidOperationException($"Method {methodName} not found in clsIDFUDT.");
            PatchMethod(m, injectedMethod);
        }

        // Integrity check: verify no new AssemblyReferences were introduced
        var newRefs = targetModule.AssemblyReferences.Select(r => r.FullName).OrderBy(x => x).ToList();
        if (!origRefs.SequenceEqual(newRefs))
        {
            var added = newRefs.Except(origRefs).ToList();
            throw new InvalidOperationException($"Unexpected new assembly references introduced: {string.Join(", ", added)}");
        }

        targetAsm.Write(outDll);
        Console.WriteLine($"OK: Patched 2 methods (IDFFiletoUDT, GetComponents) with 0 new assembly dependencies.");
        Console.WriteLine($"Output: {Path.GetFullPath(outDll)}");
        return 0;
    }

    private static MethodDefinition CloneStaticMethod(MethodDefinition src, ModuleDefinition targetModule)
    {
        var dest = new MethodDefinition(
            src.Name,
            MethodAttributes.Private | MethodAttributes.Static | MethodAttributes.HideBySig,
            targetModule.ImportReference(src.ReturnType));

        foreach (var p in src.Parameters)
            dest.Parameters.Add(new ParameterDefinition(p.Name, p.Attributes, targetModule.ImportReference(p.ParameterType)));

        dest.Body.InitLocals = src.Body.InitLocals;
        dest.Body.MaxStackSize = src.Body.MaxStackSize;

        foreach (var v in src.Body.Variables)
            dest.Body.Variables.Add(new VariableDefinition(targetModule.ImportReference(v.VariableType)));

        var map = new Dictionary<Instruction, Instruction>();
        var il = dest.Body.GetILProcessor();

        foreach (var ins in src.Body.Instructions)
        {
            Instruction cloned = ins.Operand switch
            {
                null => il.Create(ins.OpCode),
                MethodReference mr => il.Create(ins.OpCode, targetModule.ImportReference(mr)),
                FieldReference fr => il.Create(ins.OpCode, targetModule.ImportReference(fr)),
                TypeReference tr => il.Create(ins.OpCode, targetModule.ImportReference(tr)),
                ParameterDefinition pd => il.Create(ins.OpCode, dest.Parameters[src.Parameters.IndexOf(pd)]),
                VariableDefinition vd => il.Create(ins.OpCode, dest.Body.Variables[src.Body.Variables.IndexOf(vd)]),
                Instruction target => il.Create(ins.OpCode, target),
                Instruction[] targets => il.Create(ins.OpCode, targets),
                string s => il.Create(ins.OpCode, s),
                sbyte sb => il.Create(ins.OpCode, sb),
                byte b => il.Create(ins.OpCode, b),
                int i => il.Create(ins.OpCode, i),
                long l => il.Create(ins.OpCode, l),
                float f => il.Create(ins.OpCode, f),
                double d => il.Create(ins.OpCode, d),
                _ => throw new NotSupportedException($"Unsupported IL operand type: {ins.Operand.GetType()}")
            };
            map[ins] = cloned;
            il.Append(cloned);
        }

        foreach (var ins in dest.Body.Instructions)
        {
            if (ins.Operand is Instruction oldTarget)
                ins.Operand = map[oldTarget];
            else if (ins.Operand is Instruction[] oldTargets)
                ins.Operand = oldTargets.Select(t => map[t]).ToArray();
        }

        foreach (var eh in src.Body.ExceptionHandlers)
        {
            dest.Body.ExceptionHandlers.Add(new ExceptionHandler(eh.HandlerType)
            {
                TryStart = eh.TryStart != null ? map[eh.TryStart] : null,
                TryEnd = eh.TryEnd != null ? map[eh.TryEnd] : null,
                HandlerStart = eh.HandlerStart != null ? map[eh.HandlerStart] : null,
                HandlerEnd = eh.HandlerEnd != null ? map[eh.HandlerEnd] : null,
                FilterStart = eh.FilterStart != null ? map[eh.FilterStart] : null,
                CatchType = eh.CatchType != null ? targetModule.ImportReference(eh.CatchType) : null
            });
        }

        return dest;
    }

    private static void PatchMethod(MethodDefinition method, MethodDefinition helperMethod)
    {
        method.Body.SimplifyMacros();
        var il = method.Body.GetILProcessor();
        var ins = method.Body.Instructions;

        int idx = -1;
        for (int i = 0; i < ins.Count; i++)
        {
            if (ins[i].OpCode == OpCodes.Ldfld &&
                ins[i].Operand is FieldReference fr &&
                fr.Name == "IDFEncoding")
            {
                idx = i;
                break;
            }
        }
        if (idx < 1)
            throw new InvalidOperationException($"Field IDFEncoding not found in {method.Name}.");

        int blockStart = idx - 1;
        if (ins[blockStart].OpCode != OpCodes.Call ||
            ins[blockStart].Operand is not MethodReference mrInst ||
            mrInst.Name != "get_Instance")
        {
            throw new InvalidOperationException($"Expected clsOptions.get_Instance() right before IDFEncoding in {method.Name}.");
        }

        VariableDefinition? streamReaderVar = null;
        ParameterDefinition? filePathParam = null;
        int lastNewObjStloc = -1;
        int srCount = 0;

        for (int i = idx; i < Math.Min(ins.Count, idx + 60); i++)
        {
            if (ins[i].OpCode == OpCodes.Newobj &&
                ins[i].Operand is MethodReference ctor &&
                ctor.DeclaringType.FullName == "System.IO.StreamReader")
            {
                srCount++;
                if (ins[i + 1].OpCode == OpCodes.Stloc && ins[i + 1].Operand is VariableDefinition vd)
                {
                    streamReaderVar = vd;
                    lastNewObjStloc = i + 1;
                }
                for (int k = i - 1; k >= Math.Max(idx, i - 8); k--)
                {
                    if (ins[k].OpCode == OpCodes.Ldarg &&
                        ins[k].Operand is ParameterDefinition pd &&
                        pd.ParameterType.FullName == "System.String")
                    {
                        filePathParam = pd;
                        break;
                    }
                }
                if (srCount == 3)
                    break;
            }
        }

        if (srCount != 3 || streamReaderVar == null || filePathParam == null || lastNewObjStloc < 0)
            throw new InvalidOperationException($"Could not match expected 3 StreamReader branches in {method.Name} (found {srCount}).");

        Instruction anchor = ins[blockStart];
        var getInstanceRef = (MethodReference)ins[blockStart].Operand;
        var idfEncodingRef = (FieldReference)ins[idx].Operand;

        anchor.OpCode = OpCodes.Ldarg;
        anchor.Operand = filePathParam;

        var toRemove = new List<Instruction>();
        for (int i = blockStart + 1; i <= lastNewObjStloc; i++)
            toRemove.Add(ins[i]);

        var i1 = il.Create(OpCodes.Call, getInstanceRef);
        var i2 = il.Create(OpCodes.Ldfld, idfEncodingRef);
        var i3 = il.Create(OpCodes.Call, helperMethod);
        var i4 = il.Create(OpCodes.Stloc, streamReaderVar);

        il.InsertAfter(anchor, i1);
        il.InsertAfter(i1, i2);
        il.InsertAfter(i2, i3);
        il.InsertAfter(i3, i4);

        foreach (var r in toRemove)
            il.Remove(r);

        var removedSet = new HashSet<Instruction>(toRemove);
        foreach (var x in method.Body.Instructions)
        {
            if (x.Operand is Instruction t && removedSet.Contains(t))
                throw new InvalidOperationException($"Dangling branch detected in {method.Name}.");
            if (x.Operand is Instruction[] ts && ts.Any(removedSet.Contains))
                throw new InvalidOperationException($"Dangling switch target detected in {method.Name}.");
        }

        method.Body.OptimizeMacros();
        Console.WriteLine($"  Patched {method.Name}: replaced IL instructions [{blockStart}..{lastNewObjStloc}] -> OpenIdfStreamReader({filePathParam.Name}, IDFEncoding)");
    }
}
