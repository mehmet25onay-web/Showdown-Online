#!/usr/bin/env python3
"""Toon.shader'ın her geçişini URP'nin gerçek kaynaklarıyla derler (Unity gerekmez).

Derleyici: Slang (HLSL). `pip download --no-deps slangpy` paketinden libslang-compiler çıkarılır.

    python3 Tools/Unity/check_shader.py <Unity BuiltInPackages klasörü> <libslang-compiler.so yolu>
"""
import ctypes as C
import re
import shutil
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
HLSL_TARGET, SOURCE_HLSL, STAGES = 5, 1 + 4, {"vertex": 1, "fragment": 5}

# Slang'de min16float yok; aynı işi gören half'a bağla.
MIN16 = [f"min16{a}{n}={b}{n}" for a, b in (("float", "half"), ("int", "int16_t"), ("uint", "uint16_t")) for n in [""] + [str(i) for i in (2, 3, 4)] + [f"{i}x{j}" for i in (2, 3, 4) for j in (2, 3, 4)]]


def compiler(path):
    lib = C.CDLL(path)
    for name, result, args in (("spCreateSession", C.c_void_p, [C.c_char_p]), ("spCreateCompileRequest", C.c_void_p, [C.c_void_p]), ("spDestroyCompileRequest", None, [C.c_void_p]),
                               ("spSetCodeGenTarget", None, [C.c_void_p, C.c_int]), ("spAddSearchPath", None, [C.c_void_p, C.c_char_p]), ("spAddPreprocessorDefine", None, [C.c_void_p, C.c_char_p, C.c_char_p]),
                               ("spFindProfile", C.c_int, [C.c_void_p, C.c_char_p]), ("spSetTargetProfile", None, [C.c_void_p, C.c_int, C.c_int]),
                               ("spAddTranslationUnit", C.c_int, [C.c_void_p, C.c_int, C.c_char_p]), ("spAddTranslationUnitSourceString", None, [C.c_void_p, C.c_int, C.c_char_p, C.c_char_p]),
                               ("spAddEntryPoint", C.c_int, [C.c_void_p, C.c_int, C.c_char_p, C.c_int]), ("spCompile", C.c_int, [C.c_void_p]),
                               ("spGetDiagnosticOutput", C.c_char_p, [C.c_void_p]), ("spGetEntryPointSource", C.c_char_p, [C.c_void_p, C.c_int])):
        f = getattr(lib, name)
        f.restype, f.argtypes = result, args
    return lib


def main(packages, library):
    sp = compiler(library)
    session = sp.spCreateSession(None)
    text = (ROOT / "Assets/Showdown/Art/Shaders/Toon.shader").read_text()
    shared = re.search(r"HLSLINCLUDE(.*?)ENDHLSL", text, re.S).group(1)
    failed = 0
    with tempfile.TemporaryDirectory() as tmp:
        for package in ("core", "universal", "universal-config"):
            name = f"com.unity.render-pipelines.{package}"
            shutil.copytree(Path(packages) / name, Path(tmp) / "Packages" / name, ignore=lambda d, names: [n for n in names if (Path(d) / n).is_file() and not n.endswith((".hlsl", ".cs.hlsl"))])
        # Slang, sabit olmayan "static const" başlangıç değerini kabul etmiyor; anlamı aynı kalan bir makroya çevir.
        file = Path(tmp) / "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityInput.hlsl"
        file.write_text(re.sub(r"static const uint (unity_RendererUserValue) = (.*);", r"#define \1 \2", file.read_text()))
        for name, code in re.findall(r'Name "(\w+)".*?HLSLPROGRAM(.*?)ENDHLSL', text, re.S):
            stages = dict(re.findall(r"#pragma (vertex|fragment) (\w+)", code))
            # Her "multi_compile" seçeneği kapalı ve açık denenir.
            keys = [k for line in re.findall(r"#pragma multi_compile_(?:vertex|fragment) (.*)", code) for k in line.split() if k != "_"]
            for extra in [[]] + [[k] for k in keys]:
                for stage, entry in stages.items():
                    r = sp.spCreateCompileRequest(session)
                    sp.spSetCodeGenTarget(r, HLSL_TARGET)
                    sp.spSetTargetProfile(r, 0, sp.spFindProfile(session, b"sm_5_0"))
                    sp.spAddSearchPath(r, tmp.encode())
                    for d in ["SHADER_API_D3D11", "SHADER_API_DESKTOP", "SHADER_TARGET=45", "UNITY_VERSION=60000331", "UNITY_COMPILER_HLSL", f"SHADER_STAGE_{stage.upper()}"] + MIN16 + extra:
                        k, _, v = d.partition("=")
                        sp.spAddPreprocessorDefine(r, k.encode(), (v or "1").encode())
                    unit = sp.spAddTranslationUnit(r, SOURCE_HLSL, None)
                    sp.spAddTranslationUnitSourceString(r, unit, f"{name}.hlsl".encode(), (shared + re.sub(r"#pragma .*", "", code)).encode())
                    sp.spAddEntryPoint(r, unit, entry.encode(), STAGES[stage])
                    bad = sp.spCompile(r) < 0
                    failed += bad
                    print("HATA " if bad else "tamam", name, stage, *extra)
                    if bad:
                        blocks = re.split(r"\n(?=\S*(?:error|warning|note)\b)", "\n" + (sp.spGetDiagnosticOutput(r) or b"").decode().replace(tmp + "/", ""))
                        print("\n".join([b[:500] for b in blocks if b.lstrip().startswith("error")][:4]))
                    elif "--kod" in sys.argv:
                        print((sp.spGetEntryPointSource(r, 0) or b"").decode())
                    sp.spDestroyCompileRequest(r)
    return failed


if __name__ == "__main__":
    sys.exit(bool(main(*sys.argv[1:3])))
