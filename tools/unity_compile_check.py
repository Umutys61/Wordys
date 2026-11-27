"""Compile every script under Assets/Scripts against the Unity DLLs, without Unity.

Useful while the Unity editor has the project open (it cannot be batch-compiled then).
It builds a throwaway copy of Assembly-CSharp.csproj that includes all scripts
(Core included), strips analyzers, points editor paths at the installed Unity
and builds it with `dotnet build`. Prints the error count; exit code 1 on errors.

Usage:  python tools/unity_compile_check.py
"""
import glob
import io
import os
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
INSTALLED_UNITY = r"C:\Program Files\Unity\Hub\Editor\6000.3.8f1"
CHECK_PROJ = os.path.join(ROOT, "_compile_check.csproj")
OBJ_DIR = os.path.join(ROOT, "Temp", "obj", "_compile_check")


def find_newtonsoft():
    pattern = os.path.join(ROOT, "Library", "PackageCache", "com.unity.nuget.newtonsoft-json*",
                           "Runtime", "**", "Newtonsoft.Json.dll")
    hits = glob.glob(pattern, recursive=True)
    if hits:
        return hits[0]
    # Unity has not downloaded the package yet: use the NuGet copy restored by `dotnet test`.
    nuget = os.path.join(os.path.expanduser("~"), ".nuget", "packages", "newtonsoft.json", "*",
                         "lib", "netstandard2.0", "Newtonsoft.Json.dll")
    hits = sorted(glob.glob(nuget))
    return hits[-1] if hits else None


def main():
    src = os.path.join(ROOT, "Assembly-CSharp.csproj")
    if not os.path.exists(src):
        print("Assembly-CSharp.csproj not found: open the project in Unity once so it generates it.")
        return 1

    text = io.open(src, encoding="utf-8-sig").read()
    text = re.sub(r'\s*<Compile Include="[^"]*" />', "", text)
    text = re.sub(r'\s*<Analyzer Include="[^"]*" />', "", text)
    # Drop project references to asmdef projects (e.g. Wordys.Core); their sources are compiled in directly.
    text = re.sub(r'\s*<ProjectReference Include="[^"]*"\s*>.*?</ProjectReference>', "", text, flags=re.S)
    text = re.sub(r'\s*<ProjectReference Include="[^"]*" />', "", text)
    text = re.sub(r"C:\\Program Files\\Unity\\Hub\\Editor\\[^\\]+", lambda m: INSTALLED_UNITY, text)
    text = text.replace(r"Temp\obj\$(MSBuildProjectName)", r"Temp\obj\_compile_check")

    extra = ['<Compile Include="Assets\\Scripts\\**\\*.cs" />']
    newtonsoft = find_newtonsoft()
    if newtonsoft:
        extra.append(f'<Reference Include="Newtonsoft.Json"><HintPath>{newtonsoft}</HintPath></Reference>')
    else:
        print("note: Newtonsoft.Json.dll not in Library/PackageCache yet (let Unity resolve packages); compiling without it")
    text = text.replace("</Project>", "<ItemGroup>" + "".join(extra) + "</ItemGroup></Project>")

    io.open(CHECK_PROJ, "w", encoding="utf-8").write(text)
    out_dir = tempfile.mkdtemp(prefix="wordys_check_")
    try:
        proc = subprocess.run(["dotnet", "build", CHECK_PROJ, "-nologo", "-v", "q", "-o", out_dir],
                              cwd=ROOT, capture_output=True, text=True, encoding="utf-8", errors="replace")
        lines = (proc.stdout + proc.stderr).splitlines()
        errors = sorted({re.sub(r"\s*\[[^\]]*\]$", "", l).strip() for l in lines if " error " in l})
        for e in errors:
            print(e)
        summary = [l.strip() for l in lines if l.strip().endswith("Error(s)")]
        print(summary[-1] if summary else f"{len(errors)} Error(s)")
        return 1 if errors or proc.returncode != 0 else 0
    finally:
        for p in (CHECK_PROJ,):
            if os.path.exists(p):
                os.remove(p)
        shutil.rmtree(OBJ_DIR, ignore_errors=True)
        shutil.rmtree(out_dir, ignore_errors=True)


if __name__ == "__main__":
    sys.exit(main())
