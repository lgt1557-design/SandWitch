# 고른 재만 남은 가게 A(기둥만 남은 집터, 2027-01-01)를 게임용으로 저장한다. 저장소 맨 위에서: blender -b --factory-startup -P ash_export.py -- <그림 폴더> [Assets/_Project/Art/Env/AshShop 대신 둘 폴더]
#   그림은 ash_shop.py의 scene_A 그대로이고, FBX와 재질과 프리팹을 쓰는 방법은 market.py의 것이다. 확인은 ash_check.py
#   프리팹 안의 자리가 곧 Lunch 씬의 자리다: Unity = (x-14, z+.04, y-18.3). 마루의 윗면이 사람이 서는 높이 0.05와 같다
import sys, os, re, uuid, shutil; HERE_ = os.path.dirname(os.path.abspath(__file__)).replace('\\', '/'); G0, *R_ = sys.argv[sys.argv.index('--')+1:]; os.makedirs(G0, exist_ok=True); sys.argv = ['x', '--', G0, 'A']
part = lambda f, a, b: (lambda t: t[t.index(a):t.index(b)])(open(f'{HERE_}/{f}.py', encoding='utf8').read()); exec(part('ash_shop', 'import sys, os', "globals()['scene_'+WHICH]()").replace('M, K = 72, 22', 'M, K = 48, 13'))      # 더미의 면은 줄인다. 그늘의 경계는 그림이 정해서 그대로다
U_ = {}; exec(open(HERE_+'/../unity_id.py', encoding='utf8').read(), U_); fid = U_['fid']; TO = os.path.abspath(R_[0] if R_ else ART+'Env/AshShop').replace('\\', '/'); os.makedirs(TO+'/Materials', exist_ok=True)
# ---------- 그리는 대신 모은다: (이름, 재질, 꼭짓점, 법선, uv, 그림자) ----------
N = 512; PAL = np.ones((N, N, 3), np.float32); CELL, GOT, TEX = {}, [], {}; SUN_ = np.array(SUN); EDGE = float(SUN.z)-.035; real = soup; srgb = lambda q: q*12.92 if q <= .0031308 else 1.055*q**(1/2.4)-.055
def swatch(col):      # 단색 한 칸 64x64
    if col not in CELL: i = CELL[col] = len(CELL); assert i < 32; PAL[i//8*64:i//8*64+64, i % 8*64:i % 8*64+64] = hx(col)
    i = CELL[col]; return ((i % 8+.5)/8, (i//8+.5)/8)
def strip(col):       # 더미의 두 색: 왼쪽 절반이 그늘, 오른쪽이 밝은 색. 해를 보는 정도를 u로 넘겨서, 씬의 빛이 바뀌어도 그늘의 모양이 그대로다
    y = N-64; PAL[y:] = hx(col); PAL[y:, :N//2] = [srgb(a*b) for a, b in zip(lin(hx(col)), (.80, .79, .80))]; return y/N+.0625
def soup(name, v, n, uv, mat, shadow, line=0):
    class Got: pass
    o = Got(); o.name = name; v, n = np.array(v, float), np.array(n, float)
    if mat[0] == 'heap': y = strip(mat[1]); u = np.clip(.5+(n @ SUN_-EDGE)*.5, .02, .98); GOT.append(('Heaps', 'Flat', v, n, np.stack([u, np.full(len(u), y)], 1), True))
    elif mat[0] == 'smoke': t = np.linspace(0, 1, 40); q = np.array([(s, t[i+k]) for i in range(39) for s, k in ((0, 0), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1))]); GOT.append((f'Smoke{sum(g[1] == "Smoke" for g in GOT)+1}', 'Smoke', v, n, q, False))
    else: GOT.append(('Ground', 'Flat', v, np.tile((0., 0, 1), (len(v), 1)), np.tile(swatch(mat[1]), (len(v), 1)), False))
    return o
heap_paint = lambda c: ('heap', c[0]); puff = lambda a, c: ('smoke', a, c); paint = lambda c, s=None: ('flat', c)
def give(b, name, size=2048, kind='prop', style=None, line=1.1, shadow=True): m = baked(b, name, size, style, kind, line); TEX[name] = f'{OUT}/tex_{name}_{os.getpid()}.png'; GOT.append((name, name, *m[:3], shadow))
scene_A(); soup = real
# ---------- 저장 ----------
M_ = lambda a, b: part('market', a, b).replace('Market', 'AshShop').replace('market/', 'ashshop/'); exec(M_('gid = lambda n', 'im = bpy.data.images.new')); im = bpy.data.images.new('T_AshShop_Flat', N, N); im.pixels.foreach_set(np.concatenate([PAL, np.ones((N, N, 1), np.float32)], 2).ravel()); im.filepath_raw = TO+'/T_AshShop_Flat.png'; im.file_format = 'PNG'; im.save()
MATS_ = {'Flat': ('Flat', 0), 'Hall': ('Hall', 0), 'Kitchen': ('Kitchen', 0), 'Frame': ('Frame', 1.1), 'Bits': ('Bits', 1.1)}
for t_ in MATS_:
    if t_ != 'Flat': shutil.copy(TEX[t_], f'{TO}/T_AshShop_{t_}.png')
    meta(f'T_AshShop_{t_}.png', ENV+'Castle/T_Castle_Color.png.meta', 'T_'+t_); p_ = f'{TO}/T_AshShop_{t_}.png.meta'; text(p_, re.sub(r'maxTextureSize: \d+', 'maxTextureSize: %d' % (4096 if t_ in ('Hall', 'Kitchen', 'Frame') else 512), read(p_)))
exec(M_('OLD = re.search', 'SLOT = {k:')); E0 = gid('ToonSmoke.shader')
text(TO+'/ToonSmoke.shader', '''// 재에서 가늘게 오르는 만화식 연기. 판의 uv: x = 0과 1이 양 가장자리, y = 아래에서 위로. 위로 갈수록 크게 흔들리고 옅어진다
Shader "Sandwich/Toon Smoke"
{
    Properties
    {
        _Color("연기 색", Color) = (0.945, 0.929, 0.902, 1)
        _Alpha("진하기", Range(0, 1)) = 0.34
        _Sway("흔들리는 폭 (m)", Range(0, 1)) = 0.16
        _Speed("흔들리는 빠르기", Range(0, 3)) = 0.9
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Alpha;
                float _Sway;
                float _Speed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                float phase = TransformObjectToWorld(float3(0, 0, 0)).x * 1.7;   // 줄기마다 다른 때에 흔들린다
                world.x += _Sway * v.uv.y * sin(_Time.y * _Speed + phase - v.uv.y * 4.0);
                o.positionCS = TransformWorldToHClip(world);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half alpha = _Alpha * (1 - smoothstep(0.55, 1.0, i.uv.y));
                return half4(_Color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
'''); text(TO+'/ToonSmoke.shader.meta', re.sub(r'^guid: \w+', 'guid: '+E0, read(ART+'Shaders/ToonSunbeam.shader.meta'), count=1, flags=re.M))
t = read(TO+'/Materials/M_AshShop_Flat.mat').replace('M_AshShop_Flat', 'M_AshShop_Smoke'); t = re.sub(r'(m_Shader: \{fileID: 4800000, guid: )\w+', lambda m: m[1]+E0, t); t = re.sub(r'    m_TexEnvs:\n.*?(?=    m_Ints)', '    m_TexEnvs: []\n', t, flags=re.S); t = re.sub(r'    m_Floats:\n.*?(?=  m_BuildTextureStacks)', '    m_Floats:\n    - _Alpha: 0.34\n    - _Speed: 0.9\n    - _Sway: 0.16\n    m_Colors:\n    - _Color: {r: 0.945, g: 0.929, b: 0.902, a: 1}\n', t, flags=re.S); text(TO+'/Materials/M_AshShop_Smoke.mat', t); meta('Materials/M_AshShop_Smoke.mat', ENV+'Castle/M_Castle_Wall.mat.meta', 'M_Smoke'); MATS_['Smoke'] = 0
class Part:
    def __init__(s, a): s.a = a
    def arrays(s): return s.a
exec(M_('SLOT = {k:', 'for o in list(bpy.data.objects)')); [clear_(o) for o in list(bpy.data.objects)]; HULLS.clear(); OBJ, QUIET = [], []
for name in dict.fromkeys(g[0] for g in GOT):
    L = [g for g in GOT if g[0] == name]; v, n, uv = (np.concatenate([np.array(g[i], float) for g in L]) for i in (2, 3, 4)); v = np.c_[14-v[:, 0], 18.3-v[:, 1], v[:, 2]+.04]; n = n*(-1, -1, 1)      # 가게의 좌표를 반 바퀴 돌리면 Unity의 자리가 된다
    f = np.cross(v[1::3]-v[::3], v[2::3]-v[::3]); bad = (f*n[::3]).sum(1) < 0
    for a in (v, n, uv): T = a.reshape(len(bad), 3, -1); T[bad] = T[bad][:, ::-1]
    c = v.mean(0); pivot = (0, 0, 0) if name in ('Ground', 'Hall', 'Kitchen') else (round(float(c[0]), 2), round(float(c[1]), 2), round(float(v[:, 2].min()), 3)); OBJ.append(make('Ash_'+name, pivot, [(L[0][1], Part((v, n, uv)))])); L[0][5] or QUIET.append('Ash_'+name)
save('Env_AshShop', OBJ, list(MATS_)); prefab('AshShop', 'Env_AshShop', QUIET)
for d, n in ((TO, 'AshShop'), (TO+'/Materials', 'AshShop/Materials')): text(d+'.meta', re.sub(r'^guid: \w+', 'guid: '+gid(n), read(ENV+'Castle.meta'), count=1, flags=re.M))
