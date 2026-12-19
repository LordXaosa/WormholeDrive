using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using Vortice.Dxc;

// Offline: compiles Project/Shaders/Wormhole/WormholePixel.hlsl with the game's own dxcompiler.dll, with the options of
// ShaderManager.Compile, for every define set the game's shader cache holds for the safe-zone pixel shader.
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
        foreach (var file in Directory.EnumerateFiles(Path.Combine(engine, @"Content\ShaderCache")))
        {
            using var s = File.OpenRead(file); var head = new byte[4]; s.ReadExactly(head);
            var json = new byte[BitConverter.ToInt32(head)]; s.ReadExactly(json);
            var text = Encoding.UTF8.GetString(json).TrimEnd('\0');
            if (!text.Contains(@"geometry\\materials\\safezonepixel.hlsl")) continue;
            using var doc = JsonDocument.Parse(text.TrimStart('\uFEFF')); var v = doc.RootElement.GetProperty("$Value");
            var defs = v.GetProperty("Description").GetProperty("Defines").EnumerateArray()
                .Select(d => new DxcDefine { Name = d.GetProperty("Name").GetString()!, Value = d.GetProperty("Value").GetString()! })
                .Append(new DxcDefine { Name = "STAGE_PIXEL", Value = "" }).ToArray();
            using var include = DxcCompiler.Utils.CreateDefaultIncludeHandler();
            var r = DxcCompiler.Compile(DxcShaderStage.Pixel, source, "__PixelShader",
                new DxcCompilerOptions { EnableDebugInfo = true, WarningsAreErrors = true, ShaderModel = DxcShaderModel.Model6_1 }, null, defs, include,
                ["-I", Path.Combine(project, "Shaders"), "-I", Path.Combine(engine, "Shaders"), "-HV", "2021"]);
            string pass = string.Join(' ', defs.Select(d => d.Name).Where(n => n.StartsWith("PASS") || n.StartsWith("DEBUG_MAT") || n.StartsWith("NO_")));
            if (r.GetStatus().Failure) { bad++; Console.WriteLine($"FAIL {pass}\n{r.GetErrors()[..Math.Min(1200, r.GetErrors().Length)]}"); }
            else { ok++; Console.WriteLine($"ok   {pass}: {r.GetResult().BufferSize} bytes of DXIL"); }
        }
        Console.WriteLine($"{ok} compiled, {bad} failed"); return bad;
    }
}
