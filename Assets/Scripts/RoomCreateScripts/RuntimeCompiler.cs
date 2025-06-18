using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using UnityEngine;

public class CompilationResult
{
    public bool Success { get; set; }
    public Assembly CompiledAssembly { get; set; }

    // ← 여기를 추가합니다.
    // 컴파일 중 발생한 Error/Warning 진단 정보를 보관할 List<Diagnostic>
    public List<Diagnostic> Diagnostics { get; set; }
}

public static class RuntimeCompiler
{
/// <summary>
    /// 여러 개의 SyntaxTree를 받아서 한 번에 컴파일하고,
    /// 결과를 CompilationResult로 반환합니다.
    /// </summary>
    public static CompilationResult CompileScriptsTogether(List<SyntaxTree> syntaxTrees)
    {
        // --- (1) AppDomain에 로드된 모든 어셈블리 목록 확보
        var loadedAssemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
            .Distinct()
            .ToList();

        // --- (2) 기본 참조 목록: MetadataReference로 변환
        var references = loadedAssemblies
            .Select(a => MetadataReference.CreateFromFile(a.Location))
            .OfType<PortableExecutableReference>()
            .Cast<MetadataReference>()
            .ToList();

        // --- (3) 필수 어셈블리 추가 (Assembly-CSharp.dll, UnityEngine.CoreModule.dll, Unity.InputSystem.dll)
        AddRequiredAssemblies(references, loadedAssemblies);

        // --- (4) CSharpCompilation 생성
        var compilation = CSharpCompilation.Create(
            assemblyName: "DynamicScriptAssembly_" + Guid.NewGuid().ToString("N"),
            syntaxTrees: syntaxTrees,
            references: references.ToArray(),
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );

        // --- (5) Emit (메모리 스트림에 DLL 생성)
        using var ms = new MemoryStream();
        var result = compilation.Emit(ms);

        // 진단(Diagnostic) 결과를 그대로 반환용 리스트에 보관
        var allDiagnostics = result.Diagnostics
            .Where(d => d.Severity == DiagnosticSeverity.Error || d.Severity == DiagnosticSeverity.Warning)
            .ToList();

        if (!result.Success)
        {
            // 실패했을 때도 진단(Diagnostic)을 돌려주기만 하고, Assembly는 null로
            return new CompilationResult
            {
                Success = false,
                CompiledAssembly = null,
                Diagnostics = allDiagnostics
            };
        }

        // --- (6) 메모리 스트림에서 Assembly 로드
        ms.Seek(0, SeekOrigin.Begin);
        var compiledAssembly = Assembly.Load(ms.ToArray());

        return new CompilationResult
        {
            Success = true,
            CompiledAssembly = compiledAssembly,
            Diagnostics = allDiagnostics
        };
    }

    /// <summary>
    /// (Helper) Assembly-CSharp.dll, UnityEngine.CoreModule.dll, Unity.InputSystem.dll 같은
    /// Unity 런타임에 필요한 참조를 추가해 줍니다.
    /// </summary>
    private static void AddRequiredAssemblies(
        List<MetadataReference> references,
        List<Assembly> loadedAssemblies)
    {
        // 1) Assembly-CSharp.dll 추가
        string asmCSharpPath = Path.Combine(
            UnityEngine.Application.dataPath,
            "../Library/ScriptAssemblies/Assembly-CSharp.dll"
        );
        if (File.Exists(asmCSharpPath))
        {
            var asmRef = MetadataReference.CreateFromFile(asmCSharpPath);
            if (!references.OfType<PortableExecutableReference>().Any(pe => pe.FilePath == asmRef.FilePath))
            {
                references.Add(asmRef);
            }
        }

        // 2) UnityEngine.CoreModule.dll 추가
        var unityCore = loadedAssemblies
            .FirstOrDefault(a => a.GetName().Name.Equals(
                "UnityEngine.CoreModule", StringComparison.OrdinalIgnoreCase));
        if (unityCore != null)
        {
            var unityCoreRef = MetadataReference.CreateFromFile(unityCore.Location);
            if (!references.OfType<PortableExecutableReference>().Any(pe => pe.FilePath == unityCoreRef.FilePath))
            {
                references.Add(unityCoreRef);
            }
        }

        // 3) Unity.InputSystem.dll 추가
        var inputSys = loadedAssemblies
            .FirstOrDefault(a => a.GetName().Name.Equals(
                "Unity.InputSystem", StringComparison.OrdinalIgnoreCase));
        if (inputSys != null)
        {
            var inputSysRef = MetadataReference.CreateFromFile(inputSys.Location);
            if (!references.OfType<PortableExecutableReference>().Any(pe => pe.FilePath == inputSysRef.FilePath))
            {
                references.Add(inputSysRef);
            }
        }
    }
}
