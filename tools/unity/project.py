"""Project-wide files: packages, project settings, XR loaders and features, render pipeline assets, controller bindings, script ids.

Settings start from Unity's own VR Multiplayer template for this Editor version (set UNITY_TEMPLATE to its ProjectData~ folder), with
everything this game does not use removed.
"""
import json, os, re, shutil, sys
from uy import *
TPL = os.environ.get('UNITY_TEMPLATE', ''); SET = BASE + '/Settings'; VERSION = '6000.3.31f1'
def tpl(p): return open(f'{TPL}/{p}', encoding='utf-8').read()
def put(t, **f):
    """Changes `key: value` lines, and stops if one is not there."""
    for k, v in f.items():
        k = k.replace('__', ' '); t, n = re.subn(rf'(?m)^(\s*){re.escape(k)}:[^\n]*(\n\s+type: \d}})?$', lambda m: f'{m[1]}{k}: {v}', t); assert n, k
    return t
def swap(t, a, b): assert a in t, a; return t.replace(a, b)
def copy(src, dst, change=lambda t: t):
    """A template asset, keeping its id so that whatever refers to it still does."""
    write(dst, change(tpl('Assets/' + src))); m = tpl(f'Assets/{src}.meta'); write(dst + '.meta', m); return Ref(11400000, re.search(r'guid: (\w+)', m)[1], 2)

# ================================================================================================ packages
WANT = {'com.unity.ide.rider': 0, 'com.unity.ide.visualstudio': 0, 'com.unity.inputsystem': 0, 'com.unity.multiplayer.playmode': 0, 'com.unity.netcode.gameobjects': 0, 'com.unity.render-pipelines.universal': 0, 'com.unity.services.authentication': 0, 'com.unity.services.core': 0,
    'com.unity.test-framework': 0, 'com.unity.transport': 0, 'com.unity.ugui': 0, 'com.unity.xr.core-utils': 0, 'com.unity.xr.interaction.toolkit': 0, 'com.unity.xr.management': 0, 'com.unity.xr.openxr': 0}
MODULES = 'androidjni animation audio imageconversion imgui jsonserialize particlesystem physics screencapture subsystems ui uielements umbra unitywebrequest vr xr'.split()
def packages():
    lock = json.loads(tpl('Packages/packages-lock.json'))['dependencies']; want = list(WANT) + ['com.unity.modules.' + m for m in MODULES]; out = {}; todo = [(n, 0) for n in sorted(want)]
    while todo:
        n, d = todo.pop(0)
        if n in out: continue
        e = dict(lock[n]); e['depth'] = d; out[n] = e; todo += [(q, d + 1) for q in e.get('dependencies', {})]
    write('Packages/manifest.json', json.dumps(dict(dependencies={n: lock[n]['version'] for n in sorted(want)}), indent=2) + '\n'); write('Packages/packages-lock.json', json.dumps(dict(dependencies={n: out[n] for n in sorted(out)}), indent=2) + '\n'); return out

# ================================================================================================ controllers
def controls():
    """Every button the game reads. Bindings name what a control is for, so they fit Quest, Index, Vive and other SteamVR controllers alike."""
    u = lambda k: (lambda h: f'{h[:8]}-{h[8:12]}-{h[12:16]}-{h[16:20]}-{h[20:]}')(guid('controls|' + k)); maps = []
    A = [('Grip Position', 'Value', 'Vector3', 'devicePosition'), ('Grip Rotation', 'Value', 'Quaternion', 'deviceRotation'), ('Aim Rotation', 'Value', 'Quaternion', 'pointerRotation'), ('Tracking State', 'Value', 'Integer', 'trackingState'), ('Trigger', 'Value', 'Axis', '{Trigger}'), ('Grip', 'Value', 'Axis', '{Grip}'), ('Grip Click', 'Button', 'Button', '{GripButton}'),
         ('Primary', 'Button', 'Button', '{PrimaryButton}'), ('Secondary', 'Button', 'Button', '{SecondaryButton}'), ('Stick', 'Value', 'Vector2', '{Primary2DAxis}'), ('Stick Click', 'Button', 'Button', '{Primary2DAxisClick}')]
    for name, dev, acts in (('Left', '<XRController>{LeftHand}', A), ('Right', '<XRController>{RightHand}', A), ('Head', '<XRHMD>', [('Tracking State', 'Value', 'Integer', 'trackingState')])):
        maps.append(dict(name=name, id=u(name), actions=[dict(name=n, type=t, id=u(name + n), expectedControlType=c, processors='', interactions='', initialStateCheck=t == 'Value') for n, t, c, _ in acts], bindings=[dict(name='', id=u(name + n + 'b'), path=f'{dev}/{p}', interactions='', processors='', groups='', action=n, isComposite=False, isPartOfComposite=False) for n, _, _, p in acts]))
    p = SET + '/Controls.inputactions'; write(p, json.dumps(dict(version=1, name='Controls', maps=maps, controlSchemes=[]), indent=4) + '\n')
    meta(p, 'ScriptedImporter:\n  internalIDToNameTable: []\n  externalObjects: {}\n  serializedVersion: 2\n' + TAIL + "  script: {fileID: 11500000, guid: 8404be70184654265930450def6a9037, type: 3}\n  generateWrapperCode: 0\n  wrapperCodePath: \n  wrapperClassName: \n  wrapperCodeNamespace: \n")

# ================================================================================================ rendering
def pipelines():
    """URP Forward, 4x MSAA, no post-processing: one asset for standalone headsets and one for PCs. The shaders do their own film curve."""
    D = SET + '/Rendering'; r = f'{D}/Forward.asset'; write(r, swap(swap(tpl('Assets/VRMPAssets/Settings/URP-Performant-Renderer.asset'), 'm_Name: URP-Performant-Renderer', 'm_Name: Forward'), '{fileID: 11400000, guid: 60e1133243b97e347b653163a8c01b64, type: 2}', '{fileID: 0}')); meta_native(r, 11400000)
    for n, f in dict(Quest=dict(m_ShadowDistance=16, m_AdditionalLightsShadowmapResolution=1024, m_AdditionalLightsShadowResolutionTierLow=256, m_AdditionalLightsShadowResolutionTierMedium=512, m_AdditionalLightsShadowResolutionTierHigh=1024, m_SoftShadowsSupported=0), PC=dict(m_ShadowDistance=22, m_AdditionalLightsShadowmapResolution=4096, m_AdditionalLightsShadowResolutionTierLow=512, m_AdditionalLightsShadowResolutionTierMedium=1024, m_AdditionalLightsShadowResolutionTierHigh=2048, m_SoftShadowsSupported=1, m_SoftShadowQuality=2)).items():
        t = swap(tpl('Assets/VRMPAssets/Settings/URP-Performant.asset'), 'guid: 707360a9c581a4bd7aa53bfeb1429f71', f'guid: {guid(r)}')
        t = put(t, m_Name=n, m_MainLightRenderingMode=0, m_MainLightShadowsSupported=0, m_AdditionalLightsRenderingMode=1, m_AdditionalLightsPerObjectLimit=4, m_AdditionalLightShadowsSupported=1, m_AnyShadowsSupported=1, m_ShadowCascadeCount=1, m_EnableLODCrossFade=0, m_SupportsLightCookies=0, m_MixedLightingSupported=0, m_SupportDataDrivenLensFlare=0, m_SupportScreenSpaceLensFlare=0, m_UseAdaptivePerformance=0, m_PrefilteringModeMainLightShadows=0, m_PrefilterSoftShadows=int(n == 'Quest'), m_PrefilterSoftShadowsQualityLow=int(n == 'Quest'), m_PrefilterSoftShadowsQualityMedium=int(n == 'Quest'), **f); p = f'{D}/{n}.asset'; write(p, t); meta_native(p, 11400000)
    copy('DefaultVolumeProfile.asset', D + '/DefaultVolumeProfile.asset'); return copy('VRMPAssets/Settings/UniversalRenderPipelineGlobalSettings.asset', D + '/UniversalRenderPipelineGlobalSettings.asset')

# ================================================================================================ XR
ON = {'Standalone': {'oculustouch', 'valveindex', 'htcvive', 'hpreverb', 'microsoftmotioncontroller', 'metaquestplus', 'metaquestpro'}, 'Android': {'oculustouch', 'metaquestplus', 'metaquestpro', 'metaquest', 'foveatedrendering', 'performance_settings'}}
UNUSED = ('OpenXRCompositionLayers', 'ConformanceAutomation', 'MockRuntime', 'RuntimeDebugger', 'OculusQuestFeature')   # need another package, only for testing, or replaced by Meta Quest Support
def xr():
    here = {m[1] for dp, _, fn in os.walk(os.environ['UNITY_OPENXR']) for f in fn if f.endswith('.cs.meta') for m in [re.search(r'guid: (\w+)', open(os.path.join(dp, f)).read())]}
    def features(t):
        head, *docs = t.split('\n--- !u!114 &'); docs = [d if d.endswith('\n') else d + '\n' for d in docs]; name = lambda d: re.search(r'm_Name: (.*)', d)[1]; keep = [d for d in docs if re.search(r'm_Script: .*guid: (\w+)', d)[1] in here and not name(d).endswith('WebGL') and not name(d).startswith(UNUSED)]; ids = {d.split('\n')[0] for d in keep}; seen = set()
        for i, d in enumerate(keep):
            n = name(d); m = re.search(r'featureIdInternal: (\S+)', d)
            if m: s = m[1].split('.')[-1]; on = s in ON[n.split()[-1]]; d = put(d, m_enabled=int(on)); seen |= {(n.split()[-1], s)} if on else set()
            if n == 'MetaQuestFeature Android':
                d = put(d, forceRemoveInternetPermission=0)
                for old in ('Quest', 'Quest Pro'): d = re.sub(rf'(visibleName: {old}\n\s+manifestName: \w+\n\s+enabled: )1', r'\g<1>0', d)   # Quest 2, 3 and 3S only
            if n in ('Standalone', 'Android'): d = ''.join(l + '\n' for l in d.split('\n')[:-1] if not re.fullmatch(r'  - \{fileID: (-?\d+)\}', l) or re.search(r'-?\d+', l)[0] in ids); d = put(d, m_renderMode=1)
            if n == 'OpenXR Package Settings': d = put(d, Keys='0100000007000000'); d = ''.join(l + '\n' for l in d.split('\n')[:-1] if not re.fullmatch(r'  - \{fileID: (-?\d+)\}', l) or re.search(r'-?\d+', l)[0] in ids)
            keep[i] = d
        assert seen == {(a, b) for a in ON for b in ON[a]}, {(a, b) for a in ON for b in ON[a]} - seen; return head + '\n' + ''.join('--- !u!114 &' + d for d in keep)
    s = copy('XR/Settings/OpenXR Package Settings.asset', 'Assets/XR/Settings/OpenXR Package Settings.asset', features)
    copy('XR/Settings/OpenXR Editor Settings.asset', 'Assets/XR/Settings/OpenXR Editor Settings.asset', lambda t: re.sub(r'  Keys: .*?(?=  m_vulkan)', '  Keys: \n  Values: []\n', t, flags=re.S)); copy('XR/Loaders/OpenXRLoader.asset', 'Assets/XR/Loaders/OpenXRLoader.asset')
    def general(t):
        head, *docs = t.split('\n--- !u!114 &'); docs = [d if d.endswith('\n') else d + '\n' for d in docs]; docs = [d for d in docs if 'WebGL' not in re.search(r'm_Name: (.*)', d)[1]]; ids = {d.split('\n')[0] for d in docs}
        return head + '\n' + ''.join('--- !u!114 &' + (put(''.join(l + '\n' for l in d.split('\n')[:-1] if not re.fullmatch(r'  - \{fileID: (-?\d+)\}', l) or re.search(r'-?\d+', l)[0] in ids), Keys='0100000007000000') if 'Keys:' in d else d) for d in docs)
    g = copy('XR/XRGeneralSettingsPerBuildTarget.asset', 'Assets/XR/XRGeneralSettingsPerBuildTarget.asset', general)
    copy('XRI/Settings/XRInteractionEditorSettings.asset', 'Assets/XRI/Settings/XRInteractionEditorSettings.asset')
    for n in ('InteractionLayerSettings', 'XRDeviceSimulatorSettings', 'XRInteractionRuntimeSettings'): copy(f'XRI/Settings/Resources/{n}.asset', f'Assets/XRI/Settings/Resources/{n}.asset')
    for d in ('Assets/XR', 'Assets/XR/Loaders', 'Assets/XR/Settings', 'Assets/XRI', 'Assets/XRI/Settings', 'Assets/XRI/Settings/Resources'): write(d + '.meta', tpl(d + '.meta'))
    return g, s

# ================================================================================================ ProjectSettings
LAYERS = {0: 'Default', 1: 'TransparentFX', 2: 'Ignore Raycast', 4: 'Water', 5: 'UI', 6: 'World', 7: 'See Through', 8: 'Player', 9: 'Own Head', 10: 'Loading', 11: 'Mirror'}   # = World/Layers.cs
SCENES = ('Boot', 'Lobby', 'YellowHalls', 'Pipeworks', 'DrownedBaths', 'Sandbox', 'Sanctuary', 'PartyRoom', 'SimonSays', 'RedLight', 'FloorIsLava', 'HotPotato', 'NightHouse', 'HollowHarvest')
def collisions():
    m = [0xffffffff] * 32
    def off(a, b): m[a] &= ~(1 << b) & 0xffffffff; m[b] &= ~(1 << a) & 0xffffffff
    for a in (4, 9, 10, 11): [off(a, b) for b in range(32)]
    off(8, 8); off(8, 5); return ''.join(v.to_bytes(4, 'little').hex() for v in m)
def settings(rp, general, openxr):
    P = 'ProjectSettings/'; keep = lambda n: write(P + n, tpl(P + n))
    for n in ('InputManager.asset', 'MemorySettings.asset', 'NavMeshAreas.asset', 'Physics2DSettings.asset', 'PresetManager.asset', 'VFXManager.asset', 'VersionControlSettings.asset', 'UnityConnectSettings.asset', 'EditorSettings.asset', 'MultiplayerManager.asset', 'URPProjectSettings.asset', 'ShaderGraphSettings.asset', 'XRSettings.asset', 'XRPackageSettings.asset', 'NetcodeForGameObjects.asset'): keep(n)
    write(P + 'ProjectVersion.txt', f'm_EditorVersion: {VERSION}\n')
    write(P + 'TagManager.asset', re.sub(r'  tags:.*?  m_SortingLayers', lambda m: '  tags: []\n  layers:\n' + ''.join(f'  - {LAYERS.get(i, "")}\n' for i in range(32)) + '  m_SortingLayers', tpl(P + 'TagManager.asset'), flags=re.S))
    write(P + 'EditorBuildSettings.asset', HEAD + '--- !u!1045 &1\nEditorBuildSettings:\n  m_ObjectHideFlags: 0\n  serializedVersion: 2\n  m_Scenes:\n' + ''.join(f'  - enabled: 1\n    path: {BASE}/Scenes/{s}.unity\n    guid: {guid(f"{BASE}/Scenes/{s}.unity")}\n' for s in SCENES) + f'  m_configObjects:\n    com.unity.xr.management.loader_settings: {general}\n    com.unity.xr.openxr.settings4: {openxr}\n  m_UseUCBPForAssetBundles: 0\n')
    # The last line names the physics engine, PhysX. Unity has a setting for none at all, and a file that does not say leaves the choice to Unity.
    write(P + 'DynamicsManager.asset', put(tpl(P + 'DynamicsManager.asset'), m_LayerCollisionMatrix=collisions(), m_SimulationMode=1, m_ReuseCollisionCallbacks=1).rstrip('\n') + '\n  m_CurrentBackendId: 4072204805\n')
    write(P + 'TimeManager.asset', put(tpl(P + 'TimeManager.asset'), Maximum__Allowed__Timestep=.05)); write(P + 'AudioManager.asset', put(tpl(P + 'AudioManager.asset'), m_DSPBufferSize=512, m_RequestedDSPBufferSize=512, m_RealVoiceCount=48, m_VirtualVoiceCount=256))
    t = tpl(P + 'QualitySettings.asset'); L = t[t.index('  - serializedVersion: 3\n    name: Balanced'):t.index('  - serializedVersion: 3\n    name: High Fidelity')]; head = t[:t.index('  - serializedVersion: 3\n')]; q = ''
    for n, a, pl, f in (('Standalone Headset', 'Quest', ('Standalone', 'Server'), dict(anisotropicTextures=1, skinWeights=4, lodBias=1)), ('PC VR', 'PC', ('Android', 'Server'), dict(anisotropicTextures=2, skinWeights=4, lodBias=2, asyncUploadTimeSlice=4, asyncUploadBufferSize=64))):
        l = put(L, name=n, shadows=2, realtimeReflectionProbes=1, vSyncCount=0, enableLODCrossFade=0, customRenderPipeline=Ref(11400000, guid(f'{SET}/Rendering/{a}.asset'), 2), pixelLightCount=4, **f); q += re.sub(r'    excludedTargetPlatforms:.*', '    excludedTargetPlatforms:\n' + ''.join(f'    - {p}\n' for p in pl), l, flags=re.S)
    tail = '  m_TextureMipmapLimitGroupNames: []\n  m_PerPlatformDefaultQuality:\n    Android: 0\n    Standalone: 1\n'; write(P + 'QualitySettings.asset', head + q + tail)
    g = tpl(P + 'GraphicsSettings.asset'); g = put(g, m_CustomRenderPipeline=Ref(11400000, guid(SET + '/Rendering/PC.asset'), 2)); g = put(g, **{'UnityEngine.Rendering.Universal.UniversalRenderPipeline': rp}); write(P + 'GraphicsSettings.asset', g)
    icon = SET + '/Icon.png'; shutil.copyfile(os.path.join(PROJ, '..', 'client/public/icons/icon-512.png'), full(icon)); written.add(icon); meta_tex(icon, 'color', size=512, wrap=1, mips=0)
    s = tpl(P + 'ProjectSettings.asset'); s = put(s, productGUID=guid('product|Beyond Ape'), companyName='Beyond Ape', productName='Beyond Ape', m_ShowUnitySplashScreen=0, m_ShowUnitySplashLogo=0, m_VirtualRealitySplashScreen='{fileID: 0}', bundleVersion='5.0', enableFrameTimingStats=1, AndroidMinSdkVersion=32, AndroidTargetSdkVersion=34, ForceInternetPermission=1, StripUnusedMeshComponents=0, VertexChannelCompressionMask=0, clonedFromGUID='', templatePackageId='', templateDefaultScene='',
        gcIncremental=1, metroPackageName='Beyond Ape', metroApplicationDescription='Beyond Ape', cloudProjectId='', projectName='', organizationId='', cloudEnabled=0, microphoneUsageDescription='Lets you talk to nearby players.', submitAnalytics=0, activeInputHandler=1, m_StaticBatching=0, Android='@@'); s = re.sub(r'(applicationIdentifier:\n)(    .*\n)+', '\\1    Android: com.beyondape.game\n    Standalone: com.beyondape.game\n', s)
    s = re.sub(r'(  AndroidBundleVersionCode)', r'\1', s); o = tpl(P + 'ProjectSettings.asset').split('\n'); s = '\n'.join(o[i] if l.strip() == 'Android: @@' and 'Default' not in o[i] else l for i, l in enumerate(s.split('\n'))) if len(s.split('\n')) == len(o) else android(s, o)
    s = re.sub(r'm_Icon: \{fileID: 2800000, guid: \w+, type: 3\}', f'm_Icon: {{fileID: 2800000, guid: {guid(icon)}, type: 3}}', s); s = re.sub(r'(  m_BuildTargetBatching:\n)', r'\1  - m_BuildTarget: Standalone\n    m_StaticBatching: 0\n    m_DynamicBatching: 0\n', s); assert '@@' not in s; write(P + 'ProjectSettings.asset', s)
def android(s, o):
    """`Android:` appears under many headings; put back every one but the app's id."""
    vals = [l for l in o if re.match(r'\s+Android: ', l) and 'DefaultCompany' not in l]; i = iter(vals); return '\n'.join(next(i) if l.strip() == 'Android: @@' else l for l in s.split('\n'))

# ================================================================================================ ids for scripts, shaders and folders
def metas():
    for dp, dn, fn in os.walk(full('Assets')):
        for f in fn:
            p = os.path.relpath(os.path.join(dp, f), PROJ)
            if os.path.exists(full(p) + '.meta') and not f.endswith('.cs'): continue
            if f.endswith('.cs'): meta_cs(p)
            elif f.endswith('.asmdef'): meta_asmdef(p)
            elif f.endswith(('.shader', '.hlsl')): meta_shader(p)
            elif not f.endswith('.meta'): raise ValueError('no importer chosen for ' + p)
    for dp, dn, fn in os.walk(full('Assets')):
        for d in dn:
            p = os.path.relpath(os.path.join(dp, d), PROJ)
            if not os.path.exists(full(p) + '.meta'): meta_folder(p)
def build(): packages(); controls(); g, s = xr(); settings(pipelines(), g, s); metas()
if __name__ == '__main__': build(); print(len(written), 'files')
