using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using Vortice.Dxc;

// Offline: compiles Project/Shaders/Wormhole/WormholePixel.hlsl with the game's own dxcompiler.dll, with the options of
// ShaderManager.Compile, for every define set the game's shader cache holds for the safe-zone pixel shader, and for the same sets
// with the macros of our own material (Game/Effects/FieldMaterial.cs), there with the game's vertex shader that goes before it.
const string Game = @"C:\Program Files (x86)\Steam\steamapps\common\SpaceEngineers2\Game2";
AssemblyLoadContext.Default.Resolving += (c, n) => { var p = Path.Combine(Game, n.Name + ".dll"); return File.Exists(p) ? c.LoadFromAssemblyPath(p) : null; };
return Proof.Run(Game, args[0]);

static class Proof
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static int Run(string game, string project)
    {
        NativeLibrary.Load(Path.Combine(game, "dxil.dll")); NativeLibrary.Load(Path.Combine(game, "dxcompiler.dll"));
        string engine = Path.GetFullPath(Path.Combine(game, @"..\VRage\GameData\Engine"));
        string source = File.ReadAllText(Path.Combine(project, @"Shaders\Wormhole\WormholePixel.hlsl"));
        if (source.Contains("#include <Wormhole/")) { Console.WriteLine("FAIL the shader still includes a file of ours; package it with tools/inline_shader.js"); return 1; }
        int ok = 0, bad = 0;
        string vertex = File.ReadAllText(Path.Combine(engine, @"Shaders\Geometry\Materials\SafeZoneVertex.hlsl"));
        void Try(DxcShaderStage stage, string code, string entry, DxcDefine[] defs, string pass)
        {
            using var include = DxcCompiler.Utils.CreateDefaultIncludeHandler();
            var r = DxcCompiler.Compile(stage, code, entry, new DxcCompilerOptions { EnableDebugInfo = true, WarningsAreErrors = true, ShaderModel = DxcShaderModel.Model6_1 }, null, defs, include,
                ["-I", Path.Combine(project, "Shaders"), "-I", Path.Combine(engine, "Shaders"), "-I", Path.Combine(engine, @"Shaders\Geometry\Materials"), "-HV", "2021"]);
            if (r.GetStatus().Failure) { bad++; Console.WriteLine($"FAIL {stage} {pass}\n{r.GetErrors()[..Math.Min(1200, r.GetErrors().Length)]}"); }
            else
            {
                ok++;
                Console.WriteLine($"ok   {stage} {pass}: {r.GetResult().BufferSize} bytes of DXIL");
                if (Environment.GetEnvironmentVariable("RESOURCES") == "1" && pass.EndsWith("mask"))
                {
                    var code1 = r.GetResult();   // what it reads, and where that must be bound
                    DxcCompiler.Compiler.Disassemble(new DxcBuffer { Ptr = code1.BufferPointer, Size = code1.BufferSize }, out IDxcResult? listed).CheckError();
                    string text = DxcCompiler.Utils.GetBlobAsUtf8(listed!.GetOutput(DxcOutKind.Disassembly)).StringPointer;
                    int at = text.IndexOf("; Resource Bindings:");
                    Console.WriteLine(text[at..text.IndexOf("target datalayout", at)]);
                }
            }
        }
        foreach (var file in Directory.EnumerateFiles(Path.Combine(engine, @"Content\ShaderCache")))
        {
            using var s = File.OpenRead(file); var head = new byte[4]; s.ReadExactly(head);
            var json = new byte[BitConverter.ToInt32(head)]; s.ReadExactly(json);
            var text = Encoding.UTF8.GetString(json).TrimEnd('\0');
            if (!text.Contains(@"geometry\\materials\\safezonepixel.hlsl")) continue;
            using var doc = JsonDocument.Parse(text.TrimStart('\uFEFF')); var v = doc.RootElement.GetProperty("$Value");
            var defs = v.GetProperty("Description").GetProperty("Defines").EnumerateArray()
                .Select(d => new DxcDefine { Name = d.GetProperty("Name").GetString()!, Value = d.GetProperty("Value").GetString()! })
                .ToArray();
            DxcDefine[] With(params string[] more) => [.. defs, .. more.Where(m => defs.All(d => d.Name != m)).Select(m => new DxcDefine { Name = m, Value = "" })];
            string pass = string.Join(' ', defs.Select(d => d.Name).Where(n => n.StartsWith("PASS") || n.StartsWith("DEBUG_MAT") || n.StartsWith("NO_")));
            Try(DxcShaderStage.Pixel, source, "__PixelShader", With("STAGE_PIXEL"), pass);
            if (!defs.Any(d => d.Name == "PASS_TRANSPARENT")) continue;
            Try(DxcShaderStage.Pixel, source, "__PixelShader", With("STAGE_PIXEL", "FLAT_SHADING", "FSR_MASKS", "WRITE_MOTION_VECTOR"), pass + " as ours");
            Try(DxcShaderStage.Vertex, vertex, "__VertexShader", With("STAGE_VERTEX", "FLAT_SHADING", "FSR_MASKS", "WRITE_MOTION_VECTOR"), pass + " as ours");
            // The mask: the same surface drawn into the scene.
            DxcDefine[] Mask(string at) => [.. With(at, "PASS_UNLIT", "FLAT_SHADING", "FSR_MASKS", "WRITE_MOTION_VECTOR", "PIXEL_SHADER_DEPTH_OFFSET").Where(d => d.Name is not ("PASS_TRANSPARENT" or "PRECOMPUTED_LIGHT_SHADOW_TRANSFORMS"))];
            Try(DxcShaderStage.Pixel, source, "__PixelShader", Mask("STAGE_PIXEL"), pass + " as the mask");
            Try(DxcShaderStage.Vertex, vertex, "__VertexShader", Mask("STAGE_VERTEX"), pass + " as the mask");
        }
        Console.WriteLine($"{ok} compiled, {bad} failed"); return bad;
    }
}
