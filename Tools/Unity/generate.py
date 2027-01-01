#!/usr/bin/env python3
"""Unity'nin metin dosyalarını üretir: malzemeler, sahne, panel, .meta dosyaları, paket listesi ve proje ayarları.

Kaynaklar: Tools/Art/materials.json (malzemeler) ve klasördeki dosyalar. GUID'ler dosya yolundan
hesaplanır, bu yüzden tekrar çalıştırmak bağlantıları bozmaz. Var olan .meta dosyalarına dokunmaz
(--force ile kendi ürettiklerini yeniler).

    python3 Tools/Unity/generate.py [--force]
"""
import hashlib
import json
import math
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "Assets"
GAME = ASSETS / "Showdown"
FORCE = "--force" in sys.argv
UNITY = "6000.3.31f1"

LIT = "933532a4fcc9baf4fa0491de14d08ed7"
UNLIT = "650dd9526735d5b46b79224bc6e94025"


def guid(path):
    """Elle verilmiş GUID varsa onu, yoksa yola bağlı sabit bir GUID döndürür."""
    path = Path(path)
    meta = path.with_name(path.name + ".meta")
    if meta.exists():
        return re.search(r"guid: (\w{32})", meta.read_text()).group(1)
    return hashlib.md5(("showdown/" + path.relative_to(ROOT).as_posix()).encode()).hexdigest()


def linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def rgb(code):
    return [int(code[i:i + 2], 16) / 255 for i in (1, 3, 5)]


def color(values, a=1.0):
    r, g, b = values
    return f"{{r: {r:.5g}, g: {g:.5g}, b: {b:.5g}, a: {a:.5g}}}"


# ------------------------------------------------------------------ Malzemeler

HEADER = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"
NONE = "{fileID: 0}"


def texture(path):
    return f"{{fileID: 2800000, guid: {guid(path)}, type: 3}}"


def material(path, base="#ffffff", alpha=1.0, smooth=0.0, metal=0.0, tex=None, normal_tex=None, normal=1.0,
             emit=None, power=1.0, mode="opaque", unlit=False, cull=2):
    keywords, queue, render = [], -1, "Opaque"
    if mode == "cutout":
        keywords.append("_ALPHATEST_ON")
        queue, render = 2450, "TransparentCutout"
    if normal_tex:
        keywords.append("_NORMALMAP")
    if emit:
        keywords.append("_EMISSION")
    clear = mode == "transparent"
    if clear:
        keywords.append("_SURFACE_TYPE_TRANSPARENT")
        queue, render = 3000, "Transparent"
    glow = [linear(c) * power for c in rgb(emit)] if emit else [0, 0, 0]
    slots = {"_BaseMap": tex, "_BumpMap": normal_tex, "_DetailAlbedoMap": None, "_DetailMask": None, "_DetailNormalMap": None,
             "_EmissionMap": None, "_MainTex": tex, "_MetallicGlossMap": None, "_OcclusionMap": None, "_ParallaxMap": None, "_SpecGlossMap": None}
    env = "".join(f"    - {k}:\n        m_Texture: {texture(v) if v else NONE}\n        m_Scale: {{x: 1, y: 1}}\n        m_Offset: {{x: 0, y: 0}}\n" for k, v in slots.items())
    floats = {"_AlphaClip": int(mode == "cutout"), "_AlphaToMask": 0, "_Blend": 0, "_BlendModePreserveSpecular": 0 if clear else 1, "_BumpScale": normal,
              "_ClearCoatMask": 0, "_ClearCoatSmoothness": 0, "_Cull": cull, "_Cutoff": 0.5, "_DetailAlbedoMapScale": 1, "_DetailNormalMapScale": 1,
              "_DstBlend": 10 if clear else 0, "_DstBlendAlpha": 10 if clear else 0, "_EnvironmentReflections": 1, "_GlossMapScale": 0, "_Glossiness": 0,
              "_GlossyReflections": 0, "_Metallic": metal, "_OcclusionStrength": 1, "_Parallax": 0.005, "_QueueOffset": 0, "_ReceiveShadows": 1,
              "_Smoothness": smooth, "_SmoothnessTextureChannel": 0, "_SpecularHighlights": 1, "_SrcBlend": 5 if clear else 1, "_SrcBlendAlpha": 1,
              "_Surface": int(clear), "_WorkflowMode": 1, "_ZWrite": 0 if clear else 1}
    valid = "\n" + "".join(f"  - {k}\n" for k in sorted(keywords)) if keywords else " []\n"
    text = HEADER + f"""--- !u!114 &-6212512525935156909
MonoBehaviour:
  m_ObjectHideFlags: 11
  m_CorrespondingSourceObject: {NONE}
  m_PrefabInstance: {NONE}
  m_PrefabAsset: {NONE}
  m_GameObject: {NONE}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: d0353a89b1f911e48b9e16bdc9f2e058, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: 
  version: 10
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {NONE}
  m_PrefabInstance: {NONE}
  m_PrefabAsset: {NONE}
  m_Name: {path.stem}
  m_Shader: {{fileID: 4800000, guid: {UNLIT if unlit else LIT}, type: 3}}
  m_Parent: {NONE}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords:{valid}  m_InvalidKeywords: []
  m_LightmapFlags: {2 if emit else 4}
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: {queue}
  stringTagMap:
    RenderType: {render}
  disabledShaderPasses:
  - MOTIONVECTORS
{'''  - DepthOnly
  - SHADOWCASTER
''' if clear else ''}  m_LockedProperties: 
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
{env}    m_Ints: []
    m_Floats:
{''.join(f'    - {k}: {v}' + chr(10) for k, v in floats.items())}    m_Colors:
    - _BaseColor: {color(rgb(base), alpha)}
    - _Color: {color(rgb(base), alpha)}
    - _EmissionColor: {color(glow)}
    - _SpecColor: {{r: 0.2, g: 0.2, b: 0.2, a: 1}}
  m_BuildTextureStacks: []
  m_AllowLocking: 1
"""
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text)


def toon_material(path, m):
    """Showdown/Toon gölgelendiricisi; ortak değerler look.json'dan."""
    k = LOOK["toon"]
    floats = {"_Crease": k["crease"], "_Edge": k["edge"], "_Level": k["level"], "_Soft": k["soft"], "_Sun": k["sun"]}
    x, y, z = k["from_view"]
    path.write_text(HEADER + f"""--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {NONE}
  m_PrefabInstance: {NONE}
  m_PrefabAsset: {NONE}
  m_Name: {path.stem}
  m_Shader: {{fileID: 4800000, guid: {guid(GAME / 'Art/Shaders/Toon.shader')}, type: 3}}
  m_Parent: {NONE}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties: 
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs: []
    m_Ints: []
    m_Floats:
{''.join(f'    - {n}: {v}' + chr(10) for n, v in floats.items())}    m_Colors:
    - _BaseColor: {color(rgb(m["color"]))}
    - _FromView: {{r: {x}, g: {y}, b: {z}, a: 0}}
    - _ShadeColor: {color(rgb(m["shade"]))}
  m_BuildTextureStacks: []
  m_AllowLocking: 1
""")


def materials():
    folder = GAME / "Art/Materials"
    tex = GAME / "Art/Textures"
    for name, m in json.loads((ROOT / "Tools/Art/materials.json").read_text()).items():
        if name.startswith("_"):
            continue
        if "shade" in m:
            toon_material(folder / f"{name}.mat", m)
            continue
        t = m.get("tex")
        # Doku kaplaması modelin UV'sinde zaten metreye göre ölçekli.
        material(folder / f"{name}.mat", m["color"], smooth=m["smooth"], metal=m.get("metal", 0), tex=tex / f"{t}.png" if t else None,
                 normal_tex=tex / f"{t}_n.png" if t else None, normal=m.get("normal", 1), emit=m.get("emit"), power=m.get("power", 1))
    base = GAME / "Resources/Base"
    material(base / "Printed.mat", smooth=0.32)
    material(base / "Card.mat", smooth=0.45, mode="cutout")
    material(base / "Decal.mat", smooth=0.05, mode="transparent", alpha=0.85)
    material(base / "Paint.mat", smooth=0.55, emit="#ffffff", power=0.35)
    material(base / "Glow.mat", mode="transparent", unlit=True, cull=0)
    material(base / "Ink.mat", "#17100c", smooth=0.6)
    material(base / "CardEdge.mat", "#efe6d0", smooth=0.2)
    sky = folder / "Room.mat"
    sky.write_text(HEADER + f"""--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {NONE}
  m_PrefabInstance: {NONE}
  m_PrefabAsset: {NONE}
  m_Name: Room
  m_Shader: {{fileID: 103, guid: 0000000000000000f000000000000000, type: 0}}
  m_Parent: {NONE}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties: 
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
    - _Tex:
        m_Texture: {{fileID: 8900000, guid: {guid(GAME / 'Art/Environment/room.hdr')}, type: 3}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
    m_Ints: []
    m_Floats:
    - _Exposure: {LOOK['sky_exposure']}
    - _Rotation: 0
    m_Colors:
    - _Tint: {{r: 0.5, g: 0.5, b: 0.5, a: 0.5}}
  m_BuildTextureStacks: []
  m_AllowLocking: 1
""")


# ------------------------------------------------------------------ Sahne

# Önizleme aracı (Tools/Art/scene.py) da bu değerleri kullanır.
LOOK = json.loads((ROOT / "Tools/Art/look.json").read_text())


def quaternion(x, y, z):
    """Unity'nin Euler sırası: z, x, y."""
    def axis(deg, i):
        q = [0, 0, 0, math.cos(math.radians(deg) / 2)]
        q[i] = math.sin(math.radians(deg) / 2)
        return q

    def mul(a, b):
        ax, ay, az, aw = a
        bx, by, bz, bw = b
        return [aw * bx + ax * bw + ay * bz - az * by, aw * by + ay * bw + az * bx - ax * bz,
                aw * bz + az * bw + ax * by - ay * bx, aw * bw - ax * bx - ay * by - az * bz]
    return mul(mul(axis(y, 1), axis(x, 0)), axis(z, 2))


def vec(names, values):
    return "{" + ", ".join(f"{n}: {v:.6g}" for n, v in zip(names, values)) + "}"


COMMON = f"""  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {NONE}
  m_PrefabInstance: {NONE}
  m_PrefabAsset: {NONE}
"""


def game_object(ident, name, components, position=(0, 0, 0), euler=(0, 0, 0), tag="Untagged"):
    ids = [ident + 1] + [c[0] for c in components]
    text = f"--- !u!1 &{ident}\nGameObject:\n{COMMON}  serializedVersion: 6\n  m_Component:\n"
    text += "".join(f"  - component: {{fileID: {i}}}\n" for i in ids)
    text += f"  m_Layer: 0\n  m_Name: {name}\n  m_TagString: {tag}\n  m_Icon: {NONE}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: 1\n"
    text += f"""--- !u!4 &{ident + 1}
Transform:
{COMMON}  m_GameObject: {{fileID: {ident}}}
  serializedVersion: 2
  m_LocalRotation: {vec('xyzw', quaternion(*euler))}
  m_LocalPosition: {vec('xyz', position)}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {NONE}
  m_LocalEulerAnglesHint: {vec('xyz', euler)}
"""
    for cid, class_id, kind, body in components:
        text += f"--- !u!{class_id} &{cid}\n{kind}:\n{COMMON}  m_GameObject: {{fileID: {ident}}}\n  m_Enabled: 1\n{body}"
    return text


def script(guid_, fields):
    return f"  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: {guid_}, type: 3}}\n  m_Name: \n  m_EditorClassIdentifier: \n{fields}"


def scene():
    settings = (ROOT / "Tools/Unity/scene_settings.yaml").read_text()
    amb = LOOK["ambient"]
    settings = settings.replace("$SKY", f"{{fileID: 2100000, guid: {guid(GAME / 'Art/Materials/Room.mat')}, type: 2}}")
    for key in ("sky", "equator", "ground"):
        settings = settings.replace(f"${key}$", color(amb[key]))
    camera = """  serializedVersion: 2
  m_ClearFlags: 1
  m_BackGroundColor: {r: 0.04, g: 0.02, b: 0.01, a: 0}
  m_projectionMatrixMode: 1
  m_GateFitMode: 2
  m_FOVAxisMode: 0
  m_Iso: 200
  m_ShutterSpeed: 0.005
  m_Aperture: 16
  m_FocusDistance: 10
  m_FocalLength: 50
  m_BladeCount: 5
  m_Curvature: {x: 2, y: 11}
  m_BarrelClipping: 0.25
  m_Anamorphism: 0
  m_SensorSize: {x: 36, y: 24}
  m_LensShift: {x: 0, y: 0}
  m_NormalizedViewPortRect:
    serializedVersion: 2
    x: 0
    y: 0
    width: 1
    height: 1
  near clip plane: 0.15
  far clip plane: 200
  field of view: %s
  orthographic: 0
  orthographic size: 5
  m_Depth: -1
  m_CullingMask:
    serializedVersion: 2
    m_Bits: 4294967295
  m_RenderingPath: -1
  m_TargetTexture: {fileID: 0}
  m_TargetDisplay: 0
  m_TargetEye: 3
  m_HDR: 1
  m_AllowMSAA: 1
  m_AllowDynamicResolution: 0
  m_ForceIntoRT: 0
  m_OcclusionCulling: 0
  m_StereoConvergence: 10
  m_StereoSeparation: 0.022
""" % LOOK["fov"]
    camera_data = """  m_RenderShadows: 1
  m_RequiresDepthTextureOption: 2
  m_RequiresOpaqueTextureOption: 0
  m_CameraType: 0
  m_Cameras: []
  m_RendererIndex: -1
  m_VolumeLayerMask:
    serializedVersion: 2
    m_Bits: 1
  m_VolumeTrigger: {fileID: 0}
  m_VolumeFrameworkUpdateModeOption: 2
  m_RenderPostProcessing: 1
  m_Antialiasing: 2
  m_AntialiasingQuality: 2
  m_StopNaN: 1
  m_Dithering: 1
  m_ClearDepth: 1
  m_AllowXRRendering: 0
  m_AllowHDROutput: 1
  m_UseScreenCoordOverride: 0
  m_ScreenSizeOverride: {x: 0, y: 0, z: 0, w: 0}
  m_ScreenCoordScaleBias: {x: 0, y: 0, z: 0, w: 0}
  m_RequiresDepthTexture: 0
  m_RequiresColorTexture: 0
  m_Version: 2
"""
    sun = LOOK["sun"]
    light = f"""  serializedVersion: 11
  m_Type: 1
  m_Color: {color(sun['color'])}
  m_Intensity: {sun['intensity']}
  m_Range: 10
  m_SpotAngle: 30
  m_InnerSpotAngle: 21.80208
  m_CookieSize: 10
  m_Shadows:
    m_Type: 2
    m_Resolution: -1
    m_CustomResolution: -1
    m_Strength: {sun['shadow']}
    m_Bias: 0.05
    m_NormalBias: 0.4
    m_NearPlane: 0.2
    m_CullingMatrixOverride:
      e00: 1
      e01: 0
      e02: 0
      e03: 0
      e10: 0
      e11: 1
      e12: 0
      e13: 0
      e20: 0
      e21: 0
      e22: 1
      e23: 0
      e30: 0
      e31: 0
      e32: 0
      e33: 1
    m_UseCullingMatrixOverride: 0
  m_Cookie: {NONE}
  m_DrawHalo: 0
  m_Flare: {NONE}
  m_RenderMode: 0
  m_CullingMask:
    serializedVersion: 2
    m_Bits: 4294967295
  m_RenderingLayerMask: 1
  m_Lightmapping: 4
  m_LightShadowCasterMode: 0
  m_AreaSize: {{x: 1, y: 1}}
  m_BounceIntensity: 1
  m_ColorTemperature: 5000
  m_UseColorTemperature: 0
  m_BoundingSphereOverride: {{x: 0, y: 0, z: 0, w: 0}}
  m_UseBoundingSphereOverride: 0
  m_UseViewFrustumForShadowCasterCull: 1
  m_ForceVisible: 0
  m_ShadowRadius: 0
  m_ShadowAngle: 0
"""
    light_data = """  m_Version: 3
  m_UsePipelineSettings: 1
  m_AdditionalLightsShadowResolutionTier: 2
  m_LightLayerMask: 1
  m_RenderingLayers: 1
  m_CustomShadowLayers: 0
  m_ShadowLayerMask: 1
  m_ShadowRenderingLayers: 1
  m_LightCookieSize: {x: 1, y: 1}
  m_LightCookieOffset: {x: 0, y: 0}
  m_SoftShadowQuality: 0
"""
    volume = f"""  m_IsGlobal: 1
  priority: 0
  blendDistance: 0
  weight: 1
  sharedProfile: {{fileID: 11400000, guid: {guid(ASSETS / 'Settings/ShowdownProfile.asset')}, type: 2}}
"""
    text = settings
    text += game_object(100, "Main Camera", [(102, 20, "Camera", camera), (103, 81, "AudioListener", ""),
                                             (104, 114, "MonoBehaviour", script("a79441f348de89743a2939f4d699eac1", camera_data))], (0, 6, -14), (18, 0, 0), "MainCamera")
    text += game_object(200, '"Tavan I\u015F\u0131\u011F\u0131"', [(202, 108, "Light", light),
                                             (203, 114, "MonoBehaviour", script("474bcb49853aa07438625e644c072ee6", light_data))], (0, 20, 0), sun["euler"])
    text += game_object(300, "Global Volume", [(302, 114, "MonoBehaviour", script("172515602e62fb746b5d573b38a5fe58", volume))])
    text += game_object(400, "Oyun", [(402, 114, "MonoBehaviour", script(guid(GAME / "Game/Flow/GameRoot.cs"), "  mainCamera: {fileID: 102}\n"))])
    text += f"--- !u!1660057539 &9223372036854775807\nSceneRoots:\n  m_ObjectHideFlags: 0\n  m_Roots:\n" + "".join(f"  - {{fileID: {i}}}\n" for i in (101, 201, 301, 401))
    SCENE.write_text(text)


SCENE = GAME / "Scenes/Showdown.unity"


def profile():
    """Işıma, kenar karartma, sinema tonları."""
    def component(ident, name, guid_, fields):
        body = "".join(f"  {k}:\n    m_OverrideState: {int(on)}\n    m_Value: {v}\n{extra}" for k, on, v, extra in fields)
        return (f"--- !u!114 &{ident}\nMonoBehaviour:\n  m_ObjectHideFlags: 3\n  m_CorrespondingSourceObject: {NONE}\n  m_PrefabInstance: {NONE}\n  m_PrefabAsset: {NONE}\n"
                f"  m_GameObject: {NONE}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: {guid_}, type: 3}}\n  m_Name: {name}\n  m_EditorClassIdentifier: \n  active: 1\n{body}")
    p = LOOK["post"]
    white, black = "{r: 1, g: 1, b: 1, a: 1}", "{r: 0, g: 0, b: 0, a: 1}"
    text = HEADER + component(1001, "Bloom", "0b2db86121404754db890f4c8dfe81b2", [
        ("skipIterations", 0, 1, ""), ("threshold", 1, p["bloom_threshold"], ""), ("intensity", 1, p["bloom"], ""), ("scatter", 1, 0.62, ""), ("clamp", 0, 65472, ""),
        ("tint", 0, white, ""), ("highQualityFiltering", 1, 1, ""), ("downscale", 0, 0, ""), ("maxIterations", 0, 6, ""),
        ("dirtTexture", 0, NONE, "    dimension: 1\n"), ("dirtIntensity", 0, 0, "")])
    text += component(1002, "Vignette", "899c54efeace73346a0a16faa3afe726", [
        ("color", 0, black, ""), ("center", 0, "{x: 0.5, y: 0.5}", ""), ("intensity", 1, p["vignette"], ""), ("smoothness", 1, 0.4, ""), ("rounded", 0, 0, "")])
    text += component(1003, "Tonemapping", "97c23e3b12dc18c42a140437e53d3951", [("mode", 1, 2, "")])  # 2 = ACES
    text += component(1004, "ColorAdjustments", "66f335fb1ffd8684294ad653bf1c7564", [
        ("postExposure", 1, p["exposure"], ""), ("contrast", 1, p["contrast"], ""), ("colorFilter", 0, white, ""), ("hueShift", 0, 0, ""), ("saturation", 1, p["saturation"], "")])
    text += f"""--- !u!114 &11400000
MonoBehaviour:
{COMMON}  m_GameObject: {NONE}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: d7fd9488000d3734a9e00ee676215985, type: 3}}
  m_Name: ShowdownProfile
  m_EditorClassIdentifier: 
  components:
  - {{fileID: 1001}}
  - {{fileID: 1002}}
  - {{fileID: 1003}}
  - {{fileID: 1004}}
"""
    (ASSETS / "Settings/ShowdownProfile.asset").write_text(text)


def panel():
    b = "guid: 0000000000000000f000000000000000, type: 0"
    text = HEADER + f"""--- !u!114 &11400000
MonoBehaviour:
{COMMON}  m_GameObject: {NONE}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 19101, guid: 0000000000000000e000000000000000, type: 0}}
  m_Name: Panel
  m_EditorClassIdentifier: UnityEngine.dll::UnityEngine.UIElements.PanelSettings
  themeUss: {NONE}
  m_DisableNoThemeWarning: 1
  m_TargetTexture: {NONE}
  m_RenderMode: 0
  m_ColliderUpdateMode: 0
  m_ColliderIsTrigger: 1
  m_ScaleMode: 2
  m_ReferenceSpritePixelsPerUnit: 100
  m_PixelsPerUnit: 100
  m_Scale: 1
  m_ReferenceDpi: 96
  m_FallbackDpi: 96
  m_ReferenceResolution: {{x: 1920, y: 1080}}
  m_ScreenMatchMode: 0
  m_Match: 0.5
  m_SortingOrder: 0
  m_TargetDisplay: 0
  m_BindingLogLevel: 0
  m_ClearDepthStencil: 1
  m_ClearColor: 0
  m_ColorClearValue: {{r: 0, g: 0, b: 0, a: 0}}
  m_VertexBudget: 0
  m_TextureSlotCount: 8
  m_DynamicAtlasSettings:
    m_MinAtlasSize: 64
    m_MaxAtlasSize: 4096
    m_MaxSubTextureSize: 64
    m_ActiveFilters: -1
  m_AtlasBlitShader: {{fileID: 9101, {b}}}
  m_DefaultShader: {{fileID: 9100, {b}}}
  m_RuntimeGaussianBlurShader: {{fileID: 20300, {b}}}
  m_RuntimeColorEffectShader: {{fileID: 20301, {b}}}
  m_SDFShader: {{fileID: 19011, {b}}}
  m_BitmapShader: {{fileID: 9001, {b}}}
  m_SpriteShader: {{fileID: 19012, {b}}}
  m_ICUDataAsset: {NONE}
  forceGammaRendering: 0
  textSettings: {NONE}
"""
    (GAME / "Resources/UI/Panel.asset").write_text(text)


# ------------------------------------------------------------------ .meta dosyaları

TAIL = "  userData: \n  assetBundleName: \n  assetBundleVariant: \n"


def texture_meta(path):
    rel = path.relative_to(GAME).as_posix()
    normal, ui, cube = rel.endswith("_n.png"), "/UI/" in rel or "/Portraits/" in rel, path.suffix == ".hdr"
    card = "/Cards/" in rel
    clamp = 1 if ui or card or "/Tiles/" in rel or cube else 0
    size = 2048
    compression = 0 if ui else 2  # Arayüz sıkıştırmasız, gerisi BC7.
    platform = "".join(f"""  - serializedVersion: 4
    buildTarget: {target}
    maxTextureSize: {size}
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: {compression}
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
""" for target in ("DefaultTexturePlatform", "Standalone"))
    return f"""TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: {0 if cube else 1}
    sRGBTexture: {0 if normal else 1}
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: {int(card)}
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 1
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: {size}
  textureSettings:
    serializedVersion: 2
    filterMode: {1 if cube else 2}
    aniso: {1 if ui or cube else 8}
    mipBias: {-0.5 if ui else 0}
    wrapU: {clamp}
    wrapV: {clamp}
    wrapW: {clamp}
  nPOTScale: {1 if cube else 0}
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: {int(ui or card)}
  spriteTessellationDetail: -1
  textureType: {int(normal)}
  textureShape: {2 if cube else 1}
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
{platform}  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
{TAIL}"""


def model_meta(path):
    names = sorted({m.decode() for m in re.findall(rb"([\w. -]+)\x00\x01Material", path.read_bytes())})
    remap = "".join(f"""  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: {n}
    second: {{fileID: 2100000, guid: {guid(GAME / f'Art/Materials/{n}.mat')}, type: 2}}
""" for n in names)
    return (ROOT / "Tools/Unity/model_meta.yaml").read_text().replace("$REMAP", remap.rstrip("\n"))


def scripted(file_id, extra=""):
    return f"""ScriptedImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 2
{TAIL}  script: {{fileID: {file_id}, guid: 0000000000000000e000000000000000, type: 0}}
  disableValidation: 0
{extra}"""


def importer(path):
    if path.is_dir():
        return "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n" + TAIL
    kind = path.suffix.lower()
    if kind == ".cs":
        return "MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n" + TAIL
    if kind == ".asmdef":
        return "AssemblyDefinitionImporter:\n  externalObjects: {}\n" + TAIL
    if kind in (".png", ".hdr"):
        return texture_meta(path)
    if kind == ".fbx":
        return model_meta(path)
    if kind == ".uss":
        return scripted(12385)
    if kind == ".tss":
        return scripted(12388, "  unsupportedSelectorAction: 0\n")
    if kind == ".mat":
        return "NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n" + TAIL
    if kind == ".asset":
        return "NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n" + TAIL
    if kind == ".shader":
        return "ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n  preprocessorOverride: 0\n" + TAIL
    if kind in (".txt", ".json", ".md"):
        return "TextScriptImporter:\n  externalObjects: {}\n" + TAIL
    if kind in (".wav", ".mp3"):
        music = kind == ".mp3"
        return f"""AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: {2 if music else 0}
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: {0.7 if music else 0.9}
    conversionMode: 0
    preloadAudioData: {0 if music else 1}
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 1
  loadInBackground: 0
  ambisonic: 0
  3D: 0
{TAIL}"""
    if kind == ".ttf":
        family = path.stem.split("-")[0]
        return f"""TrueTypeFontImporter:
  externalObjects: {{}}
  serializedVersion: 4
  fontSize: 16
  forceTextureCase: -2
  characterSpacing: 0
  characterPadding: 1
  includeFontData: 1
  fontName: {family}
  fontNames:
  - {family}
  fallbackFontReferences: []
  customCharacters: 
  fontRenderingMode: 0
  ascentCalculationMode: 1
  useLegacyBoundsCalculation: 0
  shouldRoundAdvanceValue: 1
{TAIL}"""
    return "DefaultImporter:\n  externalObjects: {}\n" + TAIL


def metas():
    made = 0
    for path in sorted(ASSETS.rglob("*")):
        if path.suffix == ".meta" or path.name.startswith("."):
            continue
        meta = path.with_name(path.name + ".meta")
        ours = hashlib.md5(("showdown/" + path.relative_to(ROOT).as_posix()).encode()).hexdigest()
        if meta.exists() and (not FORCE or guid(path) != ours):
            continue
        meta.write_text(f"fileFormatVersion: 2\nguid: {ours}\n" + importer(path))
        made += 1
    return made


# ------------------------------------------------------------------ Paketler ve ayarlar

def packages():
    modules = ("ai animation audio director imageconversion imgui jsonserialize particlesystem physics physics2d screencapture "
               "terrain ui uielements umbra unitywebrequest unitywebrequestassetbundle unitywebrequestaudio unitywebrequesttexture video").split()
    deps = {"com.unity.ide.rider": "3.1.0", "com.unity.ide.visualstudio": "2.0.26", "com.unity.inputsystem": "1.20.2",
            "com.unity.render-pipelines.universal": "17.3.0", "com.unity.test-framework": "1.6.0", "com.unity.ugui": "2.0.0"}
    deps.update({f"com.unity.modules.{m}": "1.0.0" for m in modules})
    (ROOT / "Packages").mkdir(exist_ok=True)
    (ROOT / "Packages/manifest.json").write_text(json.dumps({"dependencies": deps}, indent=2) + "\n")
    (ROOT / "ProjectSettings/ProjectVersion.txt").write_text(f"m_EditorVersion: {UNITY}\n")


def replace(path, pairs):
    text = path.read_text()
    for pattern, new in pairs:
        text, n = re.subn(pattern, lambda _: new, text, count=1, flags=re.M)
        if n != 1:
            raise SystemExit(f"{path}: bulunamadı {pattern}")
    path.write_text(text)


def settings():
    folder = ROOT / "ProjectSettings"
    replace(folder / "ProjectSettings.asset", [
        (r"^  productGUID: \w+", "  productGUID: " + hashlib.md5(b"showdown-online").hexdigest()),
        (r"^  companyName: .*", "  companyName: Showdown"),
        (r"^  productName: .*", "  productName: Showdown Online"),
        (r"^  defaultScreenWidth: \d+", "  defaultScreenWidth: 1920"),
        (r"^  defaultScreenHeight: \d+", "  defaultScreenHeight: 1080"),
        (r"^  runInBackground: \d", "  runInBackground: 1"),
        (r"^  resizableWindow: \d", "  resizableWindow: 1"),
        (r"^    Standalone: com\..*", "    Standalone: com.showdown.online")])
    (folder / "EditorBuildSettings.asset").write_text(HEADER + f"""--- !u!1045 &1
EditorBuildSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Scenes:
  - enabled: 1
    path: {SCENE.relative_to(ROOT).as_posix()}
    guid: {guid(SCENE)}
  m_configObjects: {{}}
  m_UseUCBPForAssetBundles: 0
""")
    replace(folder / "URPProjectSettings.asset", [(r"m_LastMaterialVersion: \d+", "m_LastMaterialVersion: 10")])
    replace(ASSETS / "Settings/PC_RPAsset.asset", [
        (r"m_MSAA: \d", "m_MSAA: 4"), (r"m_RequireOpaqueTexture: \d", "m_RequireOpaqueTexture: 0"),
        (r"m_MainLightShadowmapResolution: \d+", "m_MainLightShadowmapResolution: 4096"), (r"m_ShadowDistance: \d+", "m_ShadowDistance: 60")])


def check_lamp():
    """Lamba ve yansıma GameRoot.cs içinde kuruluyor; look.json ile aynı olmalı ki önizleme doğru çıksın."""
    code = (GAME / "Game/Flow/GameRoot.cs").read_text()
    lamp = LOOK["lamp"]
    for wanted in (f"lamp.intensity = {lamp['intensity']};", f"new Vector3(0, {lamp['height']}, 0)", f"lamp.spotAngle = {lamp['angle']};", f"probe.intensity = {LOOK['probe']:g}f;"):
        if wanted not in code:
            raise SystemExit(f"GameRoot.cs ile look.json farklı: {wanted}")


if __name__ == "__main__":
    check_lamp()
    materials()
    profile()
    panel()
    scene()
    packages()
    settings()
    print(metas(), ".meta dosyası yazıldı")
