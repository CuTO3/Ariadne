// Adapted from bmz233/silksong-world-map @ fd82700a2bfb8e3a73fef93d4d6165942849b9cb (北墨舟_mokuto)
const SHADERS = {
  QUAD_VS: `#version 300 es
  precision highp float;
  out vec2 v_uv;
  void main() {
    vec2 p = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2);
    v_uv = p;
    gl_Position = vec4(p * 2.0 - 1.0, 0.0, 1.0);
  }`,

  OVERVIEW_VS: `#version 300 es
  precision highp float;
  layout(location=0) in vec2 a_pos;
  layout(location=1) in vec2 a_uv;
  uniform mat4 u_vp;
  out vec2 v_uv;
  void main() {
    gl_Position = u_vp * vec4(a_pos, 0.0, 1.0);
    v_uv = a_uv;
  }`,
  OVERVIEW_FS: `#version 300 es
  precision highp float;
  in vec2 v_uv;
  uniform sampler2D u_tex;
  uniform float u_alpha;
  out vec4 outColor;
  void main() {
    vec4 c = texture(u_tex, v_uv);
    float a = c.a * u_alpha;
    if (a < 0.004) discard;
    outColor = vec4(c.rgb, a);
  }`,

  // Per-room Cavity Mask Quad Shader (for gl.MAX Union World Cavity Mask!)
  MASK_VS: `#version 300 es
  precision highp float;
  uniform mat4 u_vp;
  uniform vec4 u_rect; // x, y, w, h in world space at Z=0
  out vec2 v_uv;
  void main() {
    vec2 p = vec2(gl_VertexID & 1, (gl_VertexID >> 1) & 1);
    v_uv = p;
    vec3 wp = vec3(u_rect.xy + p * u_rect.zw, 0.0);
    gl_Position = u_vp * vec4(wp, 1.0);
  }`,
  MASK_FS: `#version 300 es
  precision highp float;
  in vec2 v_uv;
  uniform sampler2D u_tex;
  out vec4 outColor;
  void main() {
    // R=bgMask, G=fgMask, B=inRoomExtSky, A=indoorSolidWallBlocker
    outColor = texture(u_tex, v_uv);
  }`,

  // Directional Seamless Exterior Sky Shader (Top / Left / Right sky zones!)
  // Blocked strictly by fboMask.a so interior walls & enclosed indoor chambers ALWAYS stay pure #000000 black!
  SKY_VS: `#version 300 es
  precision highp float;
  uniform mat4 u_vp;
  uniform vec4 u_rect; // x, y, w, h in world space
  out vec2 v_worldXY;
  void main() {
    vec2 p = vec2(gl_VertexID & 1, (gl_VertexID >> 1) & 1);
    vec2 wxy = u_rect.xy + p * u_rect.zw;
    v_worldXY = wxy;
    gl_Position = u_vp * vec4(wxy, 0.0, 1.0);
  }`,
  SKY_FS: `#version 300 es
  precision highp float;
  in vec2 v_worldXY;
  uniform vec2 u_worldSize;
  uniform vec2 u_res;
  uniform sampler2D u_skyField;
  uniform sampler2D u_worldMask;
  uniform vec4 u_solidSky;      // rgb + enable (>0.5 for outdoor Bay island sub-scenes!)
  uniform float u_mode;         // 1.0 = write sky mask into fboMask.b, 0.0 = draw live sky (masked by wm.a), -1.0 = draw LOD backdrop
  uniform float u_alpha;
  out vec4 outColor;
  void main() {
    if (u_solidSky.a > 0.5) {
      vec4 wm = texture(u_worldMask, gl_FragCoord.xy / u_res);
      float openExterior = wm.b * (1.0 - smoothstep(0.15, 0.65, wm.a));
      float sa = openExterior * u_alpha;
      if (sa < 0.004) discard;
      float vGrad = mix(0.82, 1.14, clamp(v_worldXY.y / max(1.0, u_worldSize.y), 0.0, 1.0));
      vec3 col = u_solidSky.rgb * vGrad;
      outColor = vec4(col * sa, sa);
      return;
    }
    vec2 uv = vec2(v_worldXY.x / max(1.0, u_worldSize.x), 1.0 - (v_worldXY.y / max(1.0, u_worldSize.y)));
    if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) discard;
    vec4 sf = texture(u_skyField, uv);
    float a = sf.a * u_alpha;
    if (a < 0.004) discard;
    if (u_mode > 0.5) {
      outColor = vec4(0.0, 0.0, a, 0.0);
    } else if (u_mode < -0.5) {
      outColor = vec4(sf.rgb * a, a);
    } else {
      vec4 wm = texture(u_worldMask, gl_FragCoord.xy / u_res);
      // STRICT GUARANTEE: solid black walls & enclosed indoor chambers (wm.a == 1) NEVER receive sky color!
      float openExterior = 1.0 - smoothstep(0.15, 0.65, wm.a);
      float sa = a * openExterior;
      if (sa < 0.004) discard;
      outColor = vec4(sf.rgb * sa, sa);
    }
  }`,

  // Unified Batched Room Sprite + Chains + Liquids + GPU Micro-Animations Shader
  // 15-Slot Multi-Texture + Unified Premultiplied Blend + Perspective-Locked Seam Mask!
  SPRITE_VS: `#version 300 es
  precision highp float;
  layout(location=0) in vec3 a_pos;
  layout(location=1) in vec2 a_uv;
  layout(location=2) in vec4 a_color;
  // a_meta: x = packed(matType [0..3, or -1 solid] + texSlot [0..14]*16.0),
  //         y = animType (1..4 sway, 5 lamp bug, 6 rotating gear, 7 magma tremor, 8 liquid wave),
  //         z = localV (0=bot, 1=top), w = seed
  layout(location=3) in vec4 a_meta;
  layout(location=4) in vec2 a_center; // sprite pivot center in local room coords (for gear rotation!)

  uniform mat4 u_vp;
  uniform vec2 u_roomOffset;
  uniform float u_roomScale;
  uniform float u_time;
  uniform float u_swayEnabled;

  out vec2 v_uv;
  out vec4 v_color;
  out vec3 v_worldPos;
  out vec2 v_matSlot;

  void main() {
    vec3 pos = vec3(a_pos.xy * u_roomScale + u_roomOffset, a_pos.z);
    float animType = a_meta.y;
    if (u_swayEnabled > 0.5 && animType > 0.5) {
      float pinBottom = 1.0 - a_meta.z;
      float seed = a_meta.w;
      float tSnap = floor(u_time * 12.0) / 12.0; // Authentic 12fps Team Cherry sway
      float phase = seed * 1.9 + pos.x * 0.27;
      if (animType < 1.5) {
        // 1: Grass / hanging moss 12fps sway
        float w = sin(tSnap * 1.1 + phase) * 0.30 + sin(tSnap * 2.7 + phase * 1.7) * 0.20;
        pos.x += w * 0.14 * pinBottom;
        pos.y += abs(w) * 0.03 * pinBottom;
      } else if (animType < 2.5) {
        // 2: Drapes / cloth rags
        float w = sin(u_time * 1.65 + phase) + 0.35 * sin(u_time * 2.9 + phase * 1.4);
        pos.x += w * 0.10 * pinBottom * pinBottom;
      } else if (animType < 3.5) {
        // 3: Cobweb / chain micro-sway
        pos.x += sin(tSnap * 2.2 + phase) * 0.042 * pinBottom;
      } else if (animType < 4.5) {
        // 4: Pinned banner sway
        pos.x += sin(tSnap * 2.3 + phase) * 0.082 * pinBottom;
      } else if (animType < 5.5) {
        // 5: Lamp bug fluttering & hovering organically inside the glass bulb!
        float f = u_time * (5.8 + fract(seed) * 3.5) + seed * 6.28;
        pos.x += sin(f) * 0.055 + sin(f * 2.3) * 0.022;
        pos.y += cos(f * 1.45) * 0.048;
      } else if (animType < 6.5) {
        // 6: Smooth continuous gear / cogwheel rotation around true sprite center!
        float dir = (fract(seed * 3.7) > 0.5) ? 1.0 : -1.0;
        float spd = 0.38 + fract(seed * 1.7) * 0.42;
        float ang = u_time * spd * dir + seed;
        float ca = cos(ang), sa = sin(ang);
        vec2 cWorld = a_center * u_roomScale + u_roomOffset;
        vec2 rel = pos.xy - cWorld;
        pos.xy = cWorld + vec2(rel.x * ca - rel.y * sa, rel.x * sa + rel.y * ca);
      } else if (animType < 7.5) {
        // 7: Unstable volcanic rock / explosive magma ore shiver!
        float pulse = smoothstep(0.2, 0.95, sin(u_time * 2.1 + seed * 4.0) * 0.5 + 0.5);
        float shiv = u_time * 36.0 + seed * 11.0;
        pos.x += sin(shiv) * 0.042 * pulse;
        pos.y += cos(shiv * 1.3) * 0.032 * pulse;
      } else {
        // 8: Ocean wave & molten lava surface undulation!
        float wv = sin(u_time * 1.85 + pos.x * 0.32 + seed * 2.1);
        pos.y += wv * 0.14 * a_meta.z;
        pos.x += cos(u_time * 1.25 + pos.y * 0.25 + seed) * 0.06;
      }
    }
    gl_Position = u_vp * vec4(pos, 1.0);
    v_uv = a_uv;
    v_color = a_color;
    v_worldPos = pos;
    if (a_meta.x < -0.5) {
      v_matSlot = vec2(-1.0, -1.0);
    } else {
      float slot = floor(a_meta.x / 16.0);
      float matT = a_meta.x - slot * 16.0;
      v_matSlot = vec2(matT, slot);
    }
  }`,

  SPRITE_FS: `#version 300 es
  precision highp float;
  in vec2 v_uv;
  in vec4 v_color;
  in vec3 v_worldPos;
  in vec2 v_matSlot;

  uniform sampler2D u_t0, u_t1, u_t2, u_t3, u_t4, u_t5, u_t6, u_t7;
  uniform sampler2D u_t8, u_t9, u_t10, u_t11, u_t12, u_t13, u_t14;
  uniform sampler2D u_roomMask;
  uniform vec4 u_roomMaskRect;
  uniform vec2 u_camXY;
  uniform float u_camDist;
  uniform float u_maskMode;
  uniform vec3 u_ambient;
  uniform float u_litEnabled;
  uniform vec4 u_heroLightPos;
  uniform vec4 u_heroLightCol;
  uniform int u_numLights;
  uniform vec4 u_lightPosRad[8];
  uniform vec4 u_lightColInt[8];
  uniform vec3 u_fogColor;
  uniform float u_fogStrength;

  out vec4 outColor;

  vec4 sampleSlot(int s, vec2 uv) {
    if (s < 8) {
      if (s < 4) {
        if (s < 2) return (s == 0) ? texture(u_t0, uv) : texture(u_t1, uv);
        return (s == 2) ? texture(u_t2, uv) : texture(u_t3, uv);
      } else {
        if (s < 6) return (s == 4) ? texture(u_t4, uv) : texture(u_t5, uv);
        return (s == 6) ? texture(u_t6, uv) : texture(u_t7, uv);
      }
    } else {
      if (s < 12) {
        if (s < 10) return (s == 8) ? texture(u_t8, uv) : texture(u_t9, uv);
        return (s == 10) ? texture(u_t10, uv) : texture(u_t11, uv);
      } else {
        if (s < 14) return (s == 12) ? texture(u_t12, uv) : texture(u_t13, uv);
        return texture(u_t14, uv);
      }
    }
  }

  void main() {
    float v_matType = v_matSlot.x;
    vec4 col = (v_matType < -0.5) ? v_color : (sampleSlot(int(v_matSlot.y + 0.5), v_uv) * v_color);
    if (col.a < 0.004) discard;

    if (u_maskMode > 0.5) {
      vec2 projXY = (u_camDist > 0.01)
        ? (u_camXY + (v_worldPos.xy - u_camXY) * (u_camDist / max(0.05, u_camDist + v_worldPos.z)))
        : v_worldPos.xy;
      vec2 muv = (projXY - u_roomMaskRect.xy) / u_roomMaskRect.zw;
      vec2 mval = (muv.x <= 0.0 || muv.x >= 1.0 || muv.y <= 0.0 || muv.y >= 1.0)
        ? vec2(0.0) : texture(u_roomMask, muv).rg;
      float m = (u_maskMode < 1.5) ? mval.r : mval.g;
      if (m < 0.004) discard;
      col.a *= m;
    }

    if (u_litEnabled > 0.5 && v_matType >= -0.2 && v_matType < 1.5) {
      float ambLerp = (v_matType < 0.5) ? 1.0 : 0.5;
      vec3 lit = mix(vec3(1.0), u_ambient, ambLerp);
      if (v_worldPos.z < 6.5) {
        for (int i = 0; i < 8; i++) {
          if (i >= u_numLights) break;
          vec3 d = v_worldPos - u_lightPosRad[i].xyz;
          float dist = length(vec3(d.xy, d.z * 0.45));
          float att = clamp(1.0 - dist / u_lightPosRad[i].w, 0.0, 1.0);
          lit += u_lightColInt[i].rgb * (u_lightColInt[i].a * att * att);
        }
        if (u_heroLightPos.w > 0.5) {
          float hd = length(v_worldPos.xy - u_heroLightPos.xy);
          float hatt = clamp(1.0 - hd / u_heroLightPos.z, 0.0, 1.0);
          hatt = hatt * hatt * (3.0 - 2.0 * hatt);
          float zFade = clamp(1.0 - max(0.0, v_worldPos.z - 2.0) * 0.25, 0.25, 1.0);
          lit += u_heroLightCol.rgb * (u_heroLightCol.a * hatt * zFade);
        }
      }
      col.rgb *= min(lit, vec3(1.36));
    }

    if (v_matType >= -0.2 && v_matType < 2.5 && v_worldPos.z > 3.5 && u_fogStrength > 0.001) {
      float tFog = clamp((v_worldPos.z - 3.5) / 28.0, 0.0, 1.0) * u_fogStrength;
      col.rgb = mix(col.rgb, u_fogColor, tFog);
    }

    vec3 premul = col.rgb * col.a;
    if (v_matType > 2.5) {
      float lum = dot(premul, vec3(0.299, 0.587, 0.114));
      outColor = vec4(premul, lum);
    } else {
      outColor = vec4(premul, col.a);
    }
  }`,

  PARTICLE_VS: `#version 300 es
  precision highp float;
  layout(location=0) in vec4 a_seed;
  uniform mat4 u_vp;
  uniform vec4 u_roomRect;
  uniform vec4 u_roomMaskRect;
  uniform sampler2D u_roomMask;
  uniform float u_time;
  uniform float u_pxPerUnit;
  uniform int u_biomeType;
  uniform vec4 u_pColor;
  out vec4 v_pCol;
  out float v_style;
  void main() {
    float sx = a_seed.x, sy = a_seed.y, sz = a_seed.z, ph = a_seed.w * 6.2831;
    float w = u_roomRect.z, h = u_roomRect.w;
    float vx = 0.0, vy = 0.0, worldRad = 0.14, style = 0.0;
    if (u_biomeType == 0) { vx = 0.35; vy = -0.18; worldRad = mix(0.08, 0.17, a_seed.w); }
    else if (u_biomeType == 1 || u_biomeType == 2) { vx = 0.45 * sin(u_time * 0.7 + ph); vy = 1.65; worldRad = mix(0.09, 0.21, a_seed.w); }
    else if (u_biomeType == 3) { vx = 0.32 * sin(u_time * 0.55 + ph); vy = 0.38; worldRad = mix(0.11, 0.24, a_seed.w); }
    else if (u_biomeType == 4) { vx = -1.25; vy = -2.10; worldRad = mix(0.10, 0.22, a_seed.w); style = 2.0; }
    else if (u_biomeType == 5) { vx = -1.80; vy = -8.50; worldRad = mix(0.18, 0.34, a_seed.w); style = 1.0; }
    else if (u_biomeType == 6) { vx = 0.85; vy = -0.75; worldRad = mix(0.12, 0.24, a_seed.w); style = 2.0; }
    else if (u_biomeType == 7) { vx = 2.10; vy = -0.55; worldRad = mix(0.08, 0.17, a_seed.w); }
    else if (u_biomeType == 8) { vx = 0.25; vy = 0.55; worldRad = mix(0.10, 0.22, a_seed.w); }
    else { vx = 0.18 * sin(u_time + ph); vy = 0.75; worldRad = mix(0.13, 0.28, a_seed.w); }

    float lx = mod(sx * w + u_time * vx + sin(u_time * 0.9 + ph) * 0.65, w);
    float ly = mod(sy * h + u_time * vy + cos(u_time * 0.7 + ph) * 0.45, h);
    float edgeFade = smoothstep(0.0, 2.5, lx) * smoothstep(0.0, 2.5, w - lx)
                   * smoothstep(0.0, 2.0, ly) * smoothstep(0.0, 2.0, h - ly);
    float twinkle = 0.48 + 0.52 * sin(u_time * (1.3 + a_seed.w * 1.5) + ph);
    vec3 worldPos = vec3(u_roomRect.x + lx, u_roomRect.y + ly, mix(-1.2, 3.8, sz));
    gl_Position = u_vp * vec4(worldPos, 1.0);

    vec2 muv = (worldPos.xy - u_roomMaskRect.xy) / u_roomMaskRect.zw;
    float cavMask = smoothstep(0.15, 0.55, texture(u_roomMask, muv).r);
    float depthScale = max(0.25, u_pxPerUnit / max(0.001, gl_Position.w));
    gl_PointSize = (cavMask > 0.02) ? clamp(worldRad * 1.38 * depthScale, 1.4, 42.0) : 0.0;
    v_pCol = vec4(u_pColor.rgb, min(1.0, u_pColor.a * edgeFade * twinkle * cavMask * 0.90));
    v_style = style;
  }`,
  PARTICLE_FS: `#version 300 es
  precision highp float;
  in vec4 v_pCol; in float v_style; out vec4 outColor;
  void main() {
    vec2 c = gl_PointCoord - 0.5;
    float a;
    if (v_style > 0.5 && v_style < 1.5) {
      vec2 rc = vec2(c.x * 3.8 + c.y * 0.75, c.y * 1.1);
      a = smoothstep(0.48, 0.05, length(rc));
    } else if (v_style >= 1.5) {
      vec2 fc = vec2(c.x * 1.35, c.y * 1.0);
      a = smoothstep(0.46, 0.08, length(fc));
    } else {
      float d = length(c);
      a = smoothstep(0.50, 0.0, d); a = a * a;
    }
    if (a * v_pCol.a < 0.005) discard;
    outColor = vec4(v_pCol.rgb * (a * v_pCol.a), a * v_pCol.a);
  }`,

  KAWASE_FS: `#version 300 es
  precision highp float;
  in vec2 v_uv; uniform sampler2D u_tex; uniform vec2 u_texelSize; uniform float u_offset;
  out vec4 outColor;
  void main() {
    vec2 o = u_texelSize * u_offset;
    outColor = (texture(u_tex, v_uv + vec2(-o.x,-o.y)) + texture(u_tex, v_uv + vec2(o.x,-o.y))
              + texture(u_tex, v_uv + vec2(-o.x, o.y)) + texture(u_tex, v_uv + vec2(o.x, o.y))) * 0.25;
  }`,

  KAWASE_MASK_FS: `#version 300 es
  precision highp float;
  in vec2 v_uv; uniform sampler2D u_tex; uniform sampler2D u_worldMask;
  uniform vec2 u_texelSize; uniform float u_offset;
  out vec4 outColor;
  void main() {
    vec2 o = u_texelSize * u_offset;
    vec4 s = (texture(u_tex, v_uv + vec2(-o.x,-o.y)) + texture(u_tex, v_uv + vec2(o.x,-o.y))
            + texture(u_tex, v_uv + vec2(-o.x, o.y)) + texture(u_tex, v_uv + vec2(o.x, o.y))) * 0.25;
    float cm = texture(u_worldMask, v_uv).r;
    outColor = s * cm;
  }`,

  BLOOM_PRE_FS: `#version 300 es
  precision highp float;
  in vec2 v_uv; uniform sampler2D u_tex; uniform float u_threshold; out vec4 outColor;
  void main() {
    vec3 c = texture(u_tex, v_uv).rgb;
    float br = max(c.r, max(c.g, c.b));
    float knee = 0.18;
    float soft = clamp(br - u_threshold + knee, 0.0, 2.0 * knee);
    soft = (soft * soft) / (4.0 * knee + 1e-5);
    float contrib = max(soft, br - u_threshold) / max(br, 1e-5);
    outColor = vec4(c * contrib, 1.0);
  }`,

  POST_FS: `#version 300 es
  precision highp float;
  in vec2 v_uv;
  uniform sampler2D u_scene;
  uniform sampler2D u_bloom;
  uniform sampler2D u_lut;
  uniform sampler2D u_worldMask;
  uniform float u_bloomStrength;
  uniform float u_useLut;
  uniform float u_saturation;
  out vec4 outColor;
  void main() {
    vec3 col = texture(u_scene, v_uv).rgb;
    if (u_bloomStrength > 0.001) {
      vec3 bl = texture(u_bloom, v_uv).rgb;
      col += bl * u_bloomStrength * (1.0 - col * 0.30);
    }
    col = clamp(col, 0.0, 1.0);
    if (u_useLut > 0.5) {
      float r = texture(u_lut, vec2(col.r, 0.5)).r;
      float g = texture(u_lut, vec2(col.g, 0.5)).g;
      float b = texture(u_lut, vec2(col.b, 0.5)).b;
      col = vec3(r, g, b);
      float luma = dot(col, vec3(0.2126, 0.7152, 0.0722));
      col = mix(vec3(luma), col, u_saturation);
    }
    vec4 wm = texture(u_worldMask, v_uv);
    float vis = max(wm.g, wm.b * (1.0 - smoothstep(0.15, 0.65, wm.a)));
    col *= smoothstep(0.03, 0.16, vis);
    vec2 vc = v_uv * 2.0 - 1.0;
    float vig = 1.0 - dot(vc * vec2(0.50, 0.60), vc * vec2(0.50, 0.60)) * 0.32;
    col *= clamp(vig, 0.58, 1.0);
    outColor = vec4(clamp(col, 0.0, 1.0), 1.0);
  }`
};

// ============================================================================
// 2. ZERO-SERVER DYNAMIC <SCRIPT> ASSET STREAMER
// ============================================================================
class StreamLoader {
  constructor(onAtlasReady, onRoomReady, onLod0Ready, onLodTexReady) {
    this.onAtlasReady = onAtlasReady;
    this.onRoomReady = onRoomReady;
    this.onLod0Ready = onLod0Ready;
    this.onLodTexReady = onLodTexReady;
    this.pendingAtlas = new Set();
    this.pendingRoom = new Set();
    this.pendingLod0 = new Set();
    this.pendingLodTex = new Set();
    const aCb = (id, uri) => { this.pendingAtlas.delete(id); this.onAtlasReady(id, uri); };
    window.__SS_ATLAS = aCb;
    window.__SS_A     = aCb;
    window.__SS_ROOM  = (id, data) => { this.pendingRoom.delete(id); this.onRoomReady(id, data); };
    window.__SS_L0    = (id, uri)  => { this.pendingLod0.delete(id); this.onLod0Ready(id, uri); };
    window.__SS_LT    = (id, uri)  => { this.pendingLodTex.delete(id); this.onLodTexReady(id, uri); };
    window.__SS_SKY   = (uri)      => { if (this.onSkyReady) this.onSkyReady(uri); };
  }
  _inject(src) {
    const s = document.createElement('script');
    s.src = src; s.async = true;
    s.onload = () => s.remove(); s.onerror = () => s.remove();
    document.head.appendChild(s);
  }
  requestSkyField() { this._inject('data/sky_field.js'); }
  requestAtlas(id)  { if (!this.pendingAtlas.has(id))  { this.pendingAtlas.add(id);  this._inject(`data/atlases/a_${id}.js`); } }
  requestRoom(key) {
    if (!this.pendingRoom.has(key)) {
      this.pendingRoom.add(key);
      if (key.endsWith('@act3')) {
        this._inject(`data/rooms_act3/${key.slice(0, -5)}.js`);
      } else {
        this._inject(`data/rooms/${key}.js`);
      }
    }
  }
  requestLod0(key) {
    if (!this.pendingLod0.has(key)) {
      this.pendingLod0.add(key);
      if (key.endsWith('@act3')) {
        this._inject(`data/lod0_act3/p_${key.slice(0, -5)}.js`);
      } else {
        this._inject(`data/lod0/p_${key}.js`);
      }
    }
  }
  requestLodTex(id) { if (!this.pendingLodTex.has(id)) { this.pendingLodTex.add(id); this._inject(`data/lod/lod_${id}.js`); } }
}

// ============================================================================
// 3. PHARLOOM MEGA-WORLD WEBGL2 ENGINE (Apple M5 Optimized)
// ============================================================================
class PharloomWorldEngine {
  constructor(glCanvas, ovCanvas, manifest) {
    this.canvas = glCanvas;
    this.ovCanvas = ovCanvas;
    this.ovCtx = ovCanvas.getContext('2d');
    this.M = manifest;

    const gl = glCanvas.getContext('webgl2', { alpha: false, antialias: false, powerPreference: 'high-performance' });
    if (!gl) throw new Error('WebGL2 not supported');
    this.gl = gl;

    // Anti-Thrash LRU GPU caches (Apple M5 16GB; tuned for raised Live Shader threshold H <= 190u!)
    this.MAX_ATLASES = 480;
    this.MAX_ROOMS = 180;
    this.MAX_LOD0 = 220;
    this.atlasCache = new Map();
    this.roomCache = new Map();
    this.lod0Cache = new Map();
    this.lodTexCache = new Map();
    this.frameId = 0;
    this.lang = 'zh';
    this.isInteracting = false;
    this._lastInteractAt = 0;

    this.opts = {
      dynAlign: true,       // Permanently enabled with zoom-graduated hysteresis!
      perspective: true,
      liveH: 190.0,         // Raised for Apple M5: H <= 190u ALWAYS Live Shader; H > 190u 4-Tier LOD!
      seqAnimH: 48.0,       // H <= 48u plays true sprite-sheet frame-by-frame loop animations!
      ambientBoost: 0.78,
      bloomStrength: 0.52,
      blurScale: 1.05,
    };

    this.curLutR = new Float32Array(64);
    this.curLutG = new Float32Array(64);
    this.curLutB = new Float32Array(64);
    for (let i = 0; i < 64; i++) this.curLutR[i] = this.curLutG[i] = this.curLutB[i] = i / 63.0;
    this.curSat = 0.85;
    this.curRoom = null;
    this.anchorRoom = null;
    this._lockedEdge = null; // Sticky hysteresis portal seam [uIdx, vIdx, dx, dy, px, py]
    this.activeInterior = null; // Active nested interior room (e.g. halfway_01) when camera is inside!
    this._suppressIntUntil = 0;
    this._intHits = [];
    this.hoveredInt = null;
    this.cam = { x: 0, y: 0, halfH: 1000 };
    this.camTarget = { ...this.cam };
    this.mouseWorld = { x: 0, y: 0, active: false };
    this.keysHeld = new Set();
    this._lastFrameSec = 0;

    this._initPrograms();
    this._initLutAndParticles();
    this._initLodBatcher();

    this.loader = new StreamLoader(
      (id, uri) => this._onAtlasLoaded(id, uri),
      (id, data) => this._onRoomLoaded(id, data),
      (id, uri) => this._onLod0Loaded(id, uri),
      (id, uri) => this._onLodTexLoaded(id, uri)
    );
    this.skyFieldTex = null;
    // Pure #000000 black exterior everywhere outside authentic in-game background art!

    // Preload single 6x5 UV sprite-sheet atlas for ALL 30 map pin icons!
    this.pinData = window.WORLD_MAP_PINS || { icons: {}, markers: {}, uv: {}, groups: [] };
    this.pinImgs = {};
    for (const [k, uri] of Object.entries(this.pinData.icons || {})) {
      const im = new Image(); im.src = uri; this.pinImgs[k] = im;
    }
    this.pinAtlasImg = null;
    if (this.pinData.atlas) {
      this.pinAtlasImg = new Image();
      this.pinAtlasImg.src = this.pinData.atlas;
    }
    this.enabledPins = new Set(); // Independent toggles for 29 Gamersky map pin categories
    this.showPinNames = false;
    this.enabledEnts = new Set(); // Independent toggles for in-world sprites: 'npc', 'mob', 'boss'
    this._pinHits = [];
    this.hoveredPin = null;
    this._buildSubRoomPortalIndex();

    // Dual-Act Map Switcher: actMode = 2 (第二幕 Act II) or 3 (第三幕 Act III)!
    this.actMode = 2;
    this.act3BtSet = new Set(manifest.act3BtRooms || []);
    this._act2Swap = {
      'cog_09_destroyed': 'cog_09',
      'cradle_01_destroyed': 'cradle_01',
      'cradle_03_destroyed': 'cradle_03',
      'song_tower_destroyed': 'song_tower_01',
    };
    this._act3Swap = {
      'song_tower_01': 'song_tower_destroyed',
      'cradle_01': 'cradle_01_destroyed',
    };
    this._act3OnlyDoors = new Set([
      'inl_cradle_destroyed_challenge_02', 'inl_room_diving_bell_abyss',
      'sub_memory_ant_queen', 'sub_memory_coral_tower', 'sub_shellwood_11b_memory',
      'sub_memory_red', 'sub_clover_01b',
    ]);
    this._act3OnlyRegions = new Set(['abyss', 'clover']);

    // Prepare geometry metadata for Main World + Tier-2 Inline Expandable Rooms + all Doorway Sub-Scenes!
    const allLayerObjs = [manifest.layers.main, ...Object.values(manifest.subscenes || {})];
    for (const L of allLayerObjs) {
      for (const r of L.rooms) {
        r.gx = r.x; r.gy = r.y;
        r.rx = r.x; r.ry = r.y; r.rs = 1.0;
        r.tx = r.x; r.ty = r.y; r.ts = 1.0;
      }
    }
    this.inlineByRoomId = new Map();
    for (const ig of Object.values(manifest.inlineGroups || {})) {
      for (const r of ig.rooms) {
        r.gx = r.x; r.gy = r.y;
        r.rx = r.x; r.ry = r.y; r.rs = 1.0;
        r.tx = r.x; r.ty = r.y; r.ts = 1.0;
        this.inlineByRoomId.set(r.id, r);
      }
    }
    this.expandedInlineIds = new Set();
    this.activeSubId = null;
    this.savedMainCam = null;
    this._doorHits = [];
    this.hoveredDoor = null;

    this.setLayer('main', true);
    this.resize();

    this._startBackgroundPreloader();
  }

  _buildSubRoomPortalIndex() {
    this._roomOwner = new Map();   // non-main roomId -> ownerId (inlineGroupId or subsceneId)
    this._doorBySubId = new Map(); // ownerId -> primary doorway object in M.doorways
    this._ownerParent = new Map(); // ownerId -> parent ownerId (for 2nd/3rd-tier nested sub-maps)
    for (const [inlId, ig] of Object.entries(this.M.inlineGroups || {})) {
      for (const r of (ig.rooms || [])) this._roomOwner.set(r.id, inlId);
      if (ig.layerId && ig.layerId !== 'main') this._ownerParent.set(inlId, ig.layerId);
    }
    for (const [subId, sv] of Object.entries(this.M.subscenes || {})) {
      for (const r of (sv.rooms || [])) this._roomOwner.set(r.id, subId);
      if (sv.parentSub) this._ownerParent.set(subId, sv.parentSub);
    }
    for (const d of (this.M.doorways || [])) {
      if (d.mode === 'return') continue;
      if (!this._doorBySubId.has(d.subId)) this._doorBySubId.set(d.subId, d);
      if (d.parentInline && !this._ownerParent.has(d.subId)) this._ownerParent.set(d.subId, d.parentInline);
    }
  }

  // Resolves a hidden sub-map roomId up to the currently visible doorway portal on this.layerId (supports Tier-2 & Tier-3 nesting!)
  _resolvePinDoorway(roomId) {
    let cur = this._roomOwner && this._roomOwner.get(roomId);
    let guard = 0;
    while (cur && guard++ < 8) {
      const d = this._doorBySubId.get(cur);
      if (d && (d.layerId || 'main') === this.layerId) {
        if (!d.parentInline || this.expandedInlineIds.has(d.parentInline)) {
          if (this._isDoorwayVisibleInAct(d)) {
            const host = this.roomById.get(d.mainRoom);
            if (host && this._isRoomVisibleInAct(host)) return { d, host };
          }
          return null;
        }
        cur = d.parentInline;
        continue;
      }
      cur = this._ownerParent.get(cur);
    }
    return null;
  }

  setLayer(layerId, fit = true) {
    const L = (layerId === 'main') ? this.M.layers.main : (this.M.subscenes && this.M.subscenes[layerId]);
    if (!L) return;
    this.layerId = layerId;
    this.activeSubId = (layerId === 'main') ? null : layerId;
    this.L = L;
    this.roomById = new Map();
    this.roomByIdx = new Map();
    for (const r of L.rooms) {
      r.rx = r.tx = r.gx; r.ry = r.ty = r.gy;
      this.roomById.set(r.id, r);
      this.roomByIdx.set(r.idx, r);
    }
    for (const inlId of this.expandedInlineIds) {
      const ig = this.M.inlineGroups && this.M.inlineGroups[inlId];
      if (!ig || (ig.layerId || 'main') !== layerId) continue;
      for (const r of ig.rooms) this.roomById.set(r.id, r);
    }
    this.edges = L.edges || {};
    this.conflictSet = new Set();
    for (const [ca, cb] of (L.conflicts || [])) {
      this.conflictSet.add(ca < cb ? (ca * 65536 + cb) : (cb * 65536 + ca));
    }
    this.anchorRoom = null;
    this._lockedEdge = null;
    this.activeInterior = null;
    this.curRoom = null;

    // Immediately stream LOD3 + LOD2 + LOD1 atlases for instant zero-lag browsing!
    for (const tier of ['l3', 'l2', 'l1']) {
      for (const tid of (L.lod[tier]?.atlases || [])) {
        if (!this.lodTexCache.has(tid)) this.loader.requestLodTex(tid);
      }
    }
    if (fit) this.fitWorld(true);
  }

  toggleInlineGroup(inlId, forceState = null) {
    const ig = this.M.inlineGroups && this.M.inlineGroups[inlId];
    if (!ig) return false;
    const willOpen = (forceState !== null) ? !!forceState : !this.expandedInlineIds.has(inlId);
    if (willOpen) {
      this.expandedInlineIds.add(inlId);
      const host = this.roomById.get(ig.mainRoom);
      for (const r of ig.rooms) {
        if (host) { r.rx = r.tx = host.rx + r.relX; r.ry = r.ty = host.ry + r.relY; }
        this.roomById.set(r.id, r);
        const dkey = this._roomDataKey(r);
        if (!this.roomCache.has(dkey)) this.loader.requestRoom(dkey);
        if (!this.lod0Cache.has(dkey)) this.loader.requestLod0(dkey);
      }
    } else {
      this.expandedInlineIds.delete(inlId);
      for (const r of ig.rooms) {
        if (this.roomById.get(r.id) === r) this.roomById.delete(r.id);
      }
    }
    return willOpen;
  }

  enterSubscene(subId, focusRoomId = null, entryLx = null, entryLy = null) {
    const sub = this.M.subscenes && this.M.subscenes[subId];
    if (!sub) return;
    if (this.layerId === 'main') {
      this.savedMainCam = { x: this.camTarget.x, y: this.camTarget.y, halfH: this.camTarget.halfH };
    }
    this.setLayer(subId, false);
    const targetRoomId = (focusRoomId && this.roomById.has(focusRoomId)) ? focusRoomId : (sub.entry || (sub.rooms[0] && sub.rooms[0].id));
    const r = targetRoomId ? this.roomById.get(targetRoomId) : sub.rooms[0];
    if (r && entryLx !== null && entryLy !== null && isFinite(entryLx) && isFinite(entryLy)) {
      this.camTarget = { x: r.rx + entryLx, y: r.ry + entryLy, halfH: 28.0 };
      this.cam = { ...this.camTarget };
      this._updateDynamicLayout(true);
    } else if (sub.entryFocus && r && (!focusRoomId || focusRoomId === sub.entry)) {
      const [fx, fy] = sub.entryFocus;
      this.camTarget = { x: r.rx + fx, y: r.ry + fy, halfH: 28.0 };
      this.cam = { ...this.camTarget };
      this._updateDynamicLayout(true);
    } else if (r) {
      this.focusRoom(r.id, true);
    } else {
      this.fitWorld(true);
    }
  }

  returnViaDoorway(d) {
    if (!d) return;
    const tgtLayer = d.returnLayer || 'main';
    this.setLayer(tgtLayer, false);
    if (d.returnExpand) {
      this.toggleInlineGroup(d.returnExpand, true);
    }
    const rm = d.returnRoom ? this.roomById.get(d.returnRoom) : null;
    if (rm && isFinite(d.returnLx) && isFinite(d.returnLy)) {
      this._syncInlineRooms();
      this.camTarget = { x: rm.rx + d.returnLx, y: rm.ry + d.returnLy, halfH: 32.0 };
      this.cam = { ...this.camTarget };
      this._updateDynamicLayout(true);
    } else if (rm) {
      this.focusRoom(rm.id, true);
    } else if (tgtLayer === 'main' && this.savedMainCam) {
      this.cam = { ...this.savedMainCam };
      this.camTarget = { ...this.savedMainCam };
      this._updateDynamicLayout(true);
    } else {
      this.fitWorld(true);
    }
  }

  exitSubscene() {
    if (this.layerId === 'main') return;
    if (this.L && this.L.parentSub && this.M.subscenes && this.M.subscenes[this.L.parentSub]) {
      const pSub = this.L.parentSub;
      this.enterSubscene(pSub, this.M.subscenes[pSub].entry || null);
      return;
    }
    this.exitToMain();
  }

  exitToMain() {
    if (this.layerId === 'main') return;
    this.setLayer('main', false);
    if (this.savedMainCam) {
      this.cam = { ...this.savedMainCam };
      this.camTarget = { ...this.savedMainCam };
      this._updateDynamicLayout(true);
    } else {
      this.fitWorld(true);
    }
  }

  _compile(type, src) {
    const gl = this.gl;
    const s = gl.createShader(type);
    gl.shaderSource(s, src); gl.compileShader(s);
    if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(s));
    return s;
  }
  _link(vs, fs) {
    const gl = this.gl;
    const p = gl.createProgram();
    gl.attachShader(p, this._compile(gl.VERTEX_SHADER, vs));
    gl.attachShader(p, this._compile(gl.FRAGMENT_SHADER, fs));
    gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(p));
    return p;
  }
  _uni(prog, names) {
    const o = {};
    for (const n of names) o[n] = this.gl.getUniformLocation(prog, n);
    return o;
  }

  _initPrograms() {
    const gl = this.gl;
    this.progOv = this._link(SHADERS.OVERVIEW_VS, SHADERS.OVERVIEW_FS);
    this.uOv = this._uni(this.progOv, ['u_vp','u_tex','u_alpha']);

    this.progMask = this._link(SHADERS.MASK_VS, SHADERS.MASK_FS);
    this.uMask = this._uni(this.progMask, ['u_vp','u_rect','u_tex']);

    this.progSky = this._link(SHADERS.SKY_VS, SHADERS.SKY_FS);
    this.uSky = this._uni(this.progSky, ['u_vp','u_rect','u_worldSize','u_res','u_skyField','u_worldMask','u_solidSky','u_mode','u_alpha']);

    this.progSprite = this._link(SHADERS.SPRITE_VS, SHADERS.SPRITE_FS);
    this.uSprite = this._uni(this.progSprite, [
      'u_vp','u_roomOffset','u_roomScale','u_time','u_swayEnabled',
      'u_t0','u_t1','u_t2','u_t3','u_t4','u_t5','u_t6','u_t7',
      'u_t8','u_t9','u_t10','u_t11','u_t12','u_t13','u_t14','u_roomMask',
      'u_roomMaskRect','u_camXY','u_camDist','u_maskMode',
      'u_ambient','u_litEnabled','u_heroLightPos','u_heroLightCol',
      'u_numLights','u_lightPosRad','u_lightColInt','u_fogColor','u_fogStrength'
    ]);
    gl.useProgram(this.progSprite);
    for (let i = 0; i < 15; i++) gl.uniform1i(this.uSprite['u_t' + i], i);
    gl.uniform1i(this.uSprite.u_roomMask, 15);

    this.blankTex = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D, this.blankTex);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, 1, 1, 0, gl.RGBA, gl.UNSIGNED_BYTE, new Uint8Array([0,0,0,0]));

    this.progPart = this._link(SHADERS.PARTICLE_VS, SHADERS.PARTICLE_FS);
    this.uPart = this._uni(this.progPart, [
      'u_vp','u_roomRect','u_roomMaskRect','u_roomMask','u_time','u_pxPerUnit','u_biomeType','u_pColor'
    ]);

    this.progKawase = this._link(SHADERS.QUAD_VS, SHADERS.KAWASE_FS);
    this.uKawase = this._uni(this.progKawase, ['u_tex','u_texelSize','u_offset']);

    this.progKawaseMask = this._link(SHADERS.QUAD_VS, SHADERS.KAWASE_MASK_FS);
    this.uKawaseMask = this._uni(this.progKawaseMask, ['u_tex','u_worldMask','u_texelSize','u_offset']);

    this.progBloomPre = this._link(SHADERS.QUAD_VS, SHADERS.BLOOM_PRE_FS);
    this.uBloomPre = this._uni(this.progBloomPre, ['u_tex','u_threshold']);

    this.progPost = this._link(SHADERS.QUAD_VS, SHADERS.POST_FS);
    this.uPost = this._uni(this.progPost, [
      'u_scene','u_bloom','u_lut','u_worldMask','u_bloomStrength','u_useLut','u_saturation'
    ]);

    this.emptyVao = gl.createVertexArray();
  }

  _initLutAndParticles() {
    const gl = this.gl;
    this.lutTex = gl.createTexture();
    this.lutPixels = new Uint8Array(64 * 4);
    gl.bindTexture(gl.TEXTURE_2D, this.lutTex);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, 64, 1, 0, gl.RGBA, gl.UNSIGNED_BYTE, this.lutPixels);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);

    const N = 260;
    const seeds = new Float32Array(N * 4);
    let s = 1337;
    const rnd = () => { s = (s * 16807) % 2147483647; return (s - 1) / 2147483646; };
    for (let i = 0; i < N * 4; i++) seeds[i] = rnd();
    this.partVao = gl.createVertexArray();
    gl.bindVertexArray(this.partVao);
    const pvbo = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER, pvbo);
    gl.bufferData(gl.ARRAY_BUFFER, seeds, gl.STATIC_DRAW);
    gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 4, gl.FLOAT, false, 0, 0);
    gl.bindVertexArray(null);
    this.maxParticlesPerRoom = N;
  }

  _initLodBatcher() {
    const gl = this.gl;
    this.lodBuf = new Float32Array(600 * 6 * 4); // up to 600 aligned room quads per batch (x, y, u, v)
    this.lodVao = gl.createVertexArray();
    gl.bindVertexArray(this.lodVao);
    this.lodVbo = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER, this.lodVbo);
    gl.bufferData(gl.ARRAY_BUFFER, this.lodBuf.byteLength, gl.DYNAMIC_DRAW);
    gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 16, 0);
    gl.enableVertexAttribArray(1); gl.vertexAttribPointer(1, 2, gl.FLOAT, false, 16, 8);
    gl.bindVertexArray(null);
  }

  _uploadTextureFromUri(uri, mipmap = true) {
    return new Promise((resolve) => {
      const img = new Image();
      img.onload = () => {
        const gl = this.gl;
        const tex = gl.createTexture();
        gl.bindTexture(gl.TEXTURE_2D, tex);
        gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false);
        gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, img);
        if (mipmap) {
          gl.generateMipmap(gl.TEXTURE_2D);
          gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR);
        } else {
          gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
        }
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
        resolve(tex);
      };
      img.src = uri;
    });
  }

  _onLod0Loaded(id, uri) {
    this._uploadTextureFromUri(uri, true).then((tex) => {
      this.lod0Cache.set(id, { tex, lastUsed: this.frameId });
      this._evictCaches();
    });
  }

  _onLodTexLoaded(id, uri) {
    this._uploadTextureFromUri(uri, true).then((tex) => {
      this.lodTexCache.set(id, tex);
    });
  }

  _onAtlasLoaded(id, uri) {
    this._uploadTextureFromUri(uri, true).then((tex) => {
      this.atlasCache.set(id, { tex, lastUsed: this.frameId });
      this._evictCaches();
    });
  }

  // Non-blocking background preloader: while viewing LOD 3/2/1, silently streams LOD0 + Live rooms & atlases
  // nearest to the current camera so zooming into H<=110u Live Mode is instant with ZERO stutter!
  _startBackgroundPreloader() {
    setInterval(() => {
      if (!this.L || this.isInteracting || (performance.now() - this._lastInteractAt) < 280) return;
      if (this.loader.pendingRoom.size >= 3 || this.loader.pendingAtlas.size >= 6 || this.loader.pendingLod0.size >= 4) return;

      // Sort rooms closest to current camera focus (or center of kingdom if far zoomed out)
      const cx = this.cam.x, cy = this.cam.y;
      const rooms = this.L.rooms;
      const nearest = [];
      for (let i = 0; i < rooms.length; i++) {
        const r = rooms[i];
        if (!this._isRoomVisibleInAct(r)) continue;
        const [ax0, ay0, ax1, ay1] = r.ab;
        const d = Math.hypot((r.rx + (ax0 + ax1) * 0.5) - cx, (r.ry + (ay0 + ay1) * 0.5) - cy);
        nearest.push([d, r]);
      }
      nearest.sort((a, b) => a[0] - b[0]);

      // 1. Preload up to 2 nearest LOD 0 plates (within 48 nearest rooms)
      let reqL0 = 0;
      if (this.lod0Cache.size < this.MAX_LOD0 - 24) {
        for (let i = 0; i < Math.min(48, nearest.length) && reqL0 < 2; i++) {
          const r = nearest[i][1];
          const dkey = this._roomDataKey(r);
          if (!this.lod0Cache.has(dkey) && !this.loader.pendingLod0.has(dkey)) {
            this.loader.requestLod0(dkey);
            reqL0++;
          }
        }
      }
      // 2. Preload up to 1 nearest Live room + 2 of its atlases (within 28 nearest rooms)
      let reqR = 0, reqA = 0;
      if (this.roomCache.size < this.MAX_ROOMS - 24 && this.atlasCache.size < this.MAX_ATLASES - 40) {
        for (let i = 0; i < Math.min(28, nearest.length); i++) {
          const r = nearest[i][1];
          const dkey = this._roomDataKey(r);
          if (!this.roomCache.has(dkey) && !this.loader.pendingRoom.has(dkey) && reqR < 1) {
            this.loader.requestRoom(dkey);
            reqR++;
          }
          if (reqA < 3) {
            for (const aid of r.atl) {
              if (!this.atlasCache.has(aid) && !this.loader.pendingAtlas.has(aid)) {
                this.loader.requestAtlas(aid);
                reqA++;
                if (reqA >= 3) break;
              }
            }
          }
          if (reqR >= 1 && reqA >= 3) break;
        }
      }
    }, 130);
  }

  // Per-Room 4-Channel Mask Texture (<0.3ms):
  //   R (bgMask): open cavities + portal feather wings
  //   G (fgMask): open cavities + 3.5u rock wall rims
  //   B (extSky): BFS flood-fill from sky-exposed outer edges ONLY (stops dead at every solid TileMap wall!)
  //   A (indoorBlocker): 1 inside ALL solid walls & enclosed indoor chambers -> guarantees pure black interior walls!
  _buildRoomMask(w, h, tiles, portals, actBox, skySpec, hardBorder = false, roomId = '') {
    const gl = this.gl;
    const PAD = 4;
    const iw = Math.max(1, Math.ceil(w)), ih = Math.max(1, Math.ceil(h));
    const gw = iw + PAD * 2, gh = ih + PAD * 2;
    const open = new Float32Array(gw * gh);
    const solid = new Uint8Array(gw * gh); // 1 = solid TileMap rock inside actBox

    const ax0 = actBox ? Math.max(0, Math.floor(actBox[0])) : 0;
    const ay0 = actBox ? Math.max(0, Math.floor(actBox[1])) : 0;
    const ax1 = actBox ? Math.min(iw, Math.ceil(actBox[2])) : iw;
    const ay1 = actBox ? Math.min(ih, Math.ceil(actBox[3])) : ih;
    const smask = skySpec ? (skySpec[3] || 0) : 0;

    // 1. Mark active box as open, then carve out TileMap solid rock!
    for (let y = ay0; y < ay1; y++) {
      const row = (y + PAD) * gw + PAD;
      for (let x = ax0; x < ax1; x++) open[row + x] = 1.0;
    }
    for (const [tx0, ty0, tx1, ty1] of tiles) {
      const x0 = Math.max(ax0, Math.floor(tx0)), x1 = Math.min(ax1, Math.ceil(tx1));
      const y0 = Math.max(ay0, Math.floor(ty0)), y1 = Math.min(ay1, Math.ceil(ty1));
      for (let y = y0; y < y1; y++) {
        const row = (y + PAD) * gw + PAD;
        for (let x = x0; x < x1; x++) { open[row + x] = 0.0; solid[row + x] = 1; }
      }
    }

    // 1A-0. Preserve Halfway Home's solid-backed exterior tavern facade in greymoor_03 (x=41..73, y=13..28)
    //       so fgMask never cuts a black hole across the front wall between its upper and lower windows!
    if (roomId === 'greymoor_03') {
      for (let y = Math.max(ay0, 13); y < Math.min(ay1, 29); y++) {
        const row = (y + PAD) * gw + PAD;
        for (let x = Math.max(ax0, 41); x < Math.min(ax1, 74); x++) {
          open[row + x] = 1.0; solid[row + x] = 0;
        }
      }
    }

    // 1A-1. Trim dead beyond-portal transition stubs on INSET edge portals globally (Main World + Bay Sea maps)!
    //       Per-portal local BFS (works even in multi-chamber rooms like shadow_19 where another chamber exists
    //       at a different Y/X!). Also records trimmed portal planes so fgMask never bleeds black exit-chute
    //       foreground rocks across the doorway onto the neighboring room!
    const trimmedPlanes = []; // [side, cutCoord, centerAlong]
    if (!hardBorder && portals && portals.length) {
      const vis = new Uint8Array(gw * gh);
      const qx = new Int32Array(gw * gh), qy = new Int32Array(gw * gh);
      for (const p of portals) {
        const [side, px, py] = p;
        const isL = side === 0 && (px - ax0) >= 6.0;
        const isR = side === 1 && (ax1 - px) >= 6.0;
        const isB = side === 2 && (py - ay0) >= 6.0;
        const isT = side === 3 && (ay1 - py) >= 6.0;
        if (!isL && !isR && !isB && !isT) continue;

        let bx0 = ax0, bx1 = ax1, by0 = ay0, by1 = ay1;
        let cut = 0;
        if (isL) { cut = Math.floor(px) - 1; if (cut <= ax0 + 2) continue; bx1 = cut; }
        else if (isR) { cut = Math.ceil(px) + 1; if (cut >= ax1 - 2) continue; bx0 = cut; }
        else if (isB) { cut = Math.floor(py) - 1; if (cut <= ay0 + 2) continue; by1 = cut; }
        else { cut = Math.ceil(py) + 1; if (cut >= ay1 - 2) continue; by0 = cut; }

        // Seed BFS along the portal's beyond-side plane within ±9u of portal center
        let qh = 0, qt = 0;
        const comp = [];
        const tryPush = (x, y) => {
          if (x < bx0 || x >= bx1 || y < by0 || y >= by1) return;
          const idx = (y + PAD) * gw + PAD + x;
          if (vis[idx] || open[idx] <= 0.5) return;
          vis[idx] = 1;
          qx[qt] = x; qy[qt] = y; qt++;
          comp.push(idx);
        };
        if (isL || isR) {
          const sx = isL ? (cut - 1) : cut;
          for (let y = Math.max(by0, Math.floor(py) - 9); y <= Math.min(by1 - 1, Math.ceil(py) + 9); y++) {
            tryPush(sx, y);
          }
        } else {
          const sy = isB ? (cut - 1) : cut;
          for (let x = Math.max(bx0, Math.floor(px) - 9); x <= Math.min(bx1 - 1, Math.ceil(px) + 9); x++) {
            tryPush(x, sy);
          }
        }
        let onlyStub = comp.length > 0;
        while (qh < qt && onlyStub) {
          const cx = qx[qh], cy = qy[qh]; qh++;
          if ((isL || isR) && Math.abs(cy - py) > 10.0) { onlyStub = false; break; }
          if ((isB || isT) && Math.abs(cx - px) > 10.0) { onlyStub = false; break; }
          // Do not trim if this beyond-portal cavity reaches another portal!
          for (const op of portals) {
            if (op === p) continue;
            if (Math.hypot(cx - op[1], cy - op[2]) <= 6.0) { onlyStub = false; break; }
          }
          if (!onlyStub) break;
          tryPush(cx - 1, cy); tryPush(cx + 1, cy);
          tryPush(cx, cy - 1); tryPush(cx, cy + 1);
        }
        // Clear vis flags for next portal
        for (const idx of comp) vis[idx] = 0;
        if (onlyStub) {
          for (const idx of comp) { open[idx] = 0.0; solid[idx] = 1; }
          trimmedPlanes.push([side, (isL || isR) ? px : py, (isL || isR) ? py : px]);
        }
      }
    }

    // 1A. For enclosed small interiors (hardBorder: shops, huts, submarine, prison cells), seal off empty outer doorway exit chutes
    //     (narrow <=5u horizontal tunnels touching ax0/ax1 before the room cavity widens) so doorway glow never leaks into black void!
    if (hardBorder) {
      const sealEdgeChute = (startX, stepX, maxCols) => {
        for (let k = 0; k < maxCols; k++) {
          const x = startX + k * stepX;
          if (x < ax0 || x >= ax1) break;
          let openCnt = 0;
          for (let y = ay0; y < ay1; y++) {
            if (open[(y + PAD) * gw + PAD + x] > 0.5) openCnt++;
          }
          if (openCnt > 5) break; // Reached the actual room dome/interior!
          if (openCnt > 0) {
            for (let y = ay0; y < ay1; y++) {
              const idx = (y + PAD) * gw + PAD + x;
              open[idx] = 0.0; solid[idx] = 1;
            }
          }
        }
      };
      const maxC = Math.min(14, Math.floor((ax1 - ax0) * 0.35));
      sealEdgeChute(ax0, 1, maxC);
      sealEdgeChute(ax1 - 1, -1, maxC);
    }

    // 1B. BFS flood-fill exterior sky air ONLY starting from open cells on sky-exposed sides (T/L/R)!
    //     Stops dead at every solid TileMap wall -> sky NEVER enters indoor corridors or wall gaps!
    const extAir = new Uint8Array(gw * gh);
    if (smask > 0) {
      const qx = new Int32Array(gw * gh), qy = new Int32Array(gw * gh);
      let qh = 0, qt = 0;
      const pushSeed = (x, y) => {
        const idx = (y + PAD) * gw + (x + PAD);
        if (!extAir[idx] && !solid[idx] && open[idx] > 0.5) {
          extAir[idx] = 1; qx[qt] = x; qy[qt] = y; qt++;
        }
      };
      if (smask & 1) for (let x = ax0; x < ax1; x++) pushSeed(x, ay1 - 1); // Top
      if (smask & 2) for (let y = ay0; y < ay1; y++) pushSeed(ax0, y);     // Left
      if (smask & 4) for (let y = ay0; y < ay1; y++) pushSeed(ax1 - 1, y); // Right
      while (qh < qt) {
        const cx = qx[qh], cy = qy[qh]; qh++;
        if (cx > ax0)     pushSeed(cx - 1, cy);
        if (cx + 1 < ax1) pushSeed(cx + 1, cy);
        if (cy > ay0)     pushSeed(cx, cy - 1);
        if (cy + 1 < ay1) pushSeed(cx, cy + 1);
      }
    }

    // 2. Portal band detector using EXACT (side, px, py) so even inset portals get smooth cross-fade!
    const nearPortal = (side, x, y) => {
      if (!portals || !portals.length) return 0.0;
      let best = 0.0;
      for (const p of portals) {
        if (p[0] !== side) continue;
        const dAlong = (side <= 1) ? Math.abs(y - p[2]) : Math.abs(x - p[1]);
        const dPerp  = (side <= 1) ? Math.abs(x - p[1]) : Math.abs(y - p[2]);
        if (dAlong < 8.5 && dPerp < 6.0) {
          const wgt = dAlong <= 5.0 ? 1.0 : (1.0 - (dAlong - 5.0) / 3.5);
          if (wgt > best) best = wgt;
        }
      }
      return best;
    };

    // Soft inward fade (4.5u) on open non-portal outer boundaries (skip sky-exposed sides!)
    const FEATH = 4.5;
    for (let y = ay0; y < ay1; y++) {
      const row = (y + PAD) * gw + PAD;
      for (let x = ax0; x < ax1; x++) {
        if (open[row + x] <= 0.0) continue;
        let f = 1.0;
        const dxL = x - ax0, dxR = (ax1 - 1) - x, dyB = y - ay0, dyT = (ay1 - 1) - y;
        if (dxL < FEATH && !(smask & 2)) {
          const pL = nearPortal(0, x + 0.5, y + 0.5);
          if (pL < 0.99) { const t = (dxL + 0.5) / FEATH; f = Math.min(f, pL + (1 - pL) * (t*t*(3-2*t))); }
        }
        if (dxR < FEATH && !(smask & 4)) {
          const pR = nearPortal(1, x + 0.5, y + 0.5);
          if (pR < 0.99) { const t = (dxR + 0.5) / FEATH; f = Math.min(f, pR + (1 - pR) * (t*t*(3-2*t))); }
        }
        if (dyB < FEATH) {
          const pB = nearPortal(2, x + 0.5, y + 0.5);
          if (pB < 0.99) { const t = (dyB + 0.5) / FEATH; f = Math.min(f, pB + (1 - pB) * (t*t*(3-2*t))); }
        }
        if (dyT < FEATH && !(smask & 1)) {
          const pT = nearPortal(3, x + 0.5, y + 0.5);
          if (pT < 0.99) { const t = (dyT + 0.5) / FEATH; f = Math.min(f, pT + (1 - pT) * (t*t*(3-2*t))); }
        }
        open[row + x] = f;
      }
    }

    // Add smooth +2.5u cross-fade wings protruding ONLY through exact portal openings (skip for hardBorder enclosed interiors!)
    if (!hardBorder && portals && portals.length) {
      for (const [ps, px, py] of portals) {
        if (ps === 0 || ps === 1) {
          const edgeX = Math.max(1, Math.min(gw - 2, Math.round(px) + PAD));
          const dir = (ps === 0) ? -1 : 1;
          for (let dy = -7; dy <= 7; dy++) {
            const gy = Math.round(py) + dy + PAD;
            if (gy < 1 || gy >= gh - 1) continue;
            const probeX = Math.max(1, Math.min(gw - 2, edgeX - dir));
            if (open[gy * gw + probeX] < 0.35 && open[gy * gw + edgeX] < 0.35) continue;
            const yW = Math.abs(dy) <= 4 ? 1.0 : Math.max(0, 1.0 - (Math.abs(dy) - 4) / 3.5);
            for (let step = 0; step <= 3; step++) {
              const gx = edgeX + dir * step;
              if (gx < 1 || gx >= gw - 1) continue;
              const v = Math.max(0, 1.0 - step / 3.2) * yW;
              if (v > open[gy * gw + gx]) open[gy * gw + gx] = v;
            }
          }
        } else {
          const edgeY = Math.max(1, Math.min(gh - 2, Math.round(py) + PAD));
          const dir = (ps === 2) ? -1 : 1;
          for (let dx = -7; dx <= 7; dx++) {
            const gx = Math.round(px) + dx + PAD;
            if (gx < 1 || gx >= gw - 1) continue;
            const probeY = Math.max(1, Math.min(gh - 2, edgeY - dir));
            if (open[probeY * gw + gx] < 0.35 && open[edgeY * gw + gx] < 0.35) continue;
            const xW = Math.abs(dx) <= 4 ? 1.0 : Math.max(0, 1.0 - (Math.abs(dx) - 4) / 3.5);
            for (let step = 0; step <= 3; step++) {
              const gy = edgeY + dir * step;
              if (gy < 1 || gy >= gh - 1) continue;
              const v = Math.max(0, 1.0 - step / 3.2) * xW;
              if (v > open[gy * gw + gx]) open[gy * gw + gx] = v;
            }
          }
        }
      }
    }

    // 3. Smooth bgMask (3x3 tent filter)
    const bgMask = new Float32Array(gw * gh);
    for (let y = 1; y < gh - 1; y++) {
      const r0 = (y - 1) * gw, r1 = y * gw, r2 = (y + 1) * gw;
      for (let x = 1; x < gw - 1; x++) {
        bgMask[r1 + x] = (
          open[r0+x-1] + 2*open[r0+x] + open[r0+x+1] +
          2*open[r1+x-1] + 4*open[r1+x] + 2*open[r1+x+1] +
          open[r2+x-1] + 2*open[r2+x] + open[r2+x+1]
        ) * 0.0625;
      }
    }

    // 4. Chamfer distance dilation (~3.5u into rock rim) for fgMask
    const INF = 99.0;
    const dist = new Float32Array(gw * gh);
    for (let i = 0; i < gw * gh; i++) dist[i] = (open[i] > 0.12) ? 0.0 : INF;
    for (let y = 1; y < gh - 1; y++) {
      const r = y * gw, rp = (y - 1) * gw;
      for (let x = 1; x < gw - 1; x++) {
        let d = dist[r + x]; if (d === 0.0) continue;
        const a = dist[r+x-1]+1, b = dist[rp+x]+1, c = dist[rp+x-1]+1.414, e = dist[rp+x+1]+1.414;
        if (a<d) d=a; if (b<d) d=b; if (c<d) d=c; if (e<d) d=e; dist[r + x] = d;
      }
    }
    for (let y = gh - 2; y >= 1; y--) {
      const r = y * gw, rn = (y + 1) * gw;
      for (let x = gw - 2; x >= 1; x--) {
        let d = dist[r + x]; if (d === 0.0) continue;
        const a = dist[r+x+1]+1, b = dist[rn+x]+1, c = dist[rn+x-1]+1.414, e = dist[rn+x+1]+1.414;
        if (a<d) d=a; if (b<d) d=b; if (c<d) d=c; if (e<d) d=e; dist[r + x] = d;
      }
    }

    const pix = new Uint8Array(gw * gh * 4);
    for (let y = 0; y < gh; y++) {
      for (let x = 0; x < gw; x++) {
        const idx = y * gw + x;
        const bg = Math.max(0, Math.min(1, bgMask[idx]));
        const d = dist[idx];
        let fg;
        if (hardBorder) {
          // Strict black-border clipping for enclosed small interiors (submarine, shops, huts): zero spill past outer black rim!
          fg = d <= 0.35 ? 1.0 : (d >= 0.95 ? 0.0 : (1.0 - (d - 0.35) / 0.60));
        } else {
          fg = d <= 1.8 ? 1.0 : (d >= 3.8 ? 0.0 : (1.0 - (d - 1.8) / 2.0));
        }
        fg = fg * fg * (3.0 - 2.0 * fg);
        const ox = Math.max(0, (PAD + ax0) - x, x - (PAD + ax1 - 1));
        const oy = Math.max(0, (PAD + ay0) - y, y - (PAD + ay1 - 1));
        const outD = Math.hypot(ox, oy);
        if (hardBorder) {
          if (outD > 0.05) fg = 0.0;
        } else if (outD > 1.2 && open[idx] < 0.05) {
          fg *= Math.max(0, 1.0 - (outD - 1.2) / 1.8);
        }
        if (trimmedPlanes.length && fg > 0.0) {
          const lx = x - PAD + 0.5, ly = y - PAD + 0.5;
          for (const [tside, tcut, talong] of trimmedPlanes) {
            if (tside <= 1) {
              if (Math.abs(ly - talong) <= 13.0) {
                const beyond = (tside === 0) ? (tcut - lx) : (lx - tcut);
                if (beyond > -0.5) fg *= Math.max(0, 1.0 - (beyond + 0.5) / 1.5);
              }
            } else {
              if (Math.abs(lx - talong) <= 13.0) {
                const beyond = (tside === 2) ? (tcut - ly) : (ly - tcut);
                if (beyond > -0.5) fg *= Math.max(0, 1.0 - (beyond + 0.5) / 1.5);
              }
            }
          }
        }
        const edgeZero = (x === 0 || x === gw - 1 || y === 0 || y === gh - 1) ? 0 : 1;
        const inActive = (x >= PAD + ax0 && x < PAD + ax1 && y >= PAD + ay0 && y < PAD + ay1);
        const isExtSky = extAir[idx] ? 1 : 0;
        // indoorBlocker (A): 1 inside ANY solid TileMap rock cell (enclosed indoor chambers are already alpha=0 in sky_field!)
        const isBlocker = (inActive && solid[idx] === 1) ? 1 : 0;
        pix[idx*4]   = Math.round(bg * 255) * edgeZero;
        pix[idx*4+1] = Math.round(Math.max(bg, fg) * 255) * edgeZero;
        pix[idx*4+2] = isExtSky * 255 * edgeZero;
        pix[idx*4+3] = isBlocker * 255 * edgeZero;
      }
    }

    const tex = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D, tex);
    gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gw, gh, 0, gl.RGBA, gl.UNSIGNED_BYTE, pix);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
    return { tex, pad: PAD, gw, gh };
  }

  _isRoomVisibleInAct(r) {
    if (this.actMode === 3) return true;
    const id = r.id;
    if (id.startsWith('abyss_') || id.startsWith('cradle_destroyed') || id.startsWith('clover_')
        || id === 'abandoned_town' || id === 'room_diving_bell_abyss' || id === 'cog_10_destroyed'
        || id === 'room_crowcourt_02') {
      return false;
    }
    return true;
  }

  _isDoorwayVisibleInAct(d) {
    if (this.actMode === 3) return true;
    if (this._act3OnlyDoors.has(d.subId)) return false;
    return true;
  }

  _roomDataKey(r) {
    const id = r.id;
    if (this.actMode === 2) {
      return this._act2Swap[id] || id;
    }
    const base = this._act3Swap[id] || id;
    return this.act3BtSet.has(base) ? `${base}@act3` : base;
  }

  setAct(act) {
    const next = (act === 3) ? 3 : 2;
    if (this.actMode === next) return;
    this.actMode = next;
    if (next === 2) {
      this.expandedInlineIds.delete('inl_cradle_destroyed_challenge_02');
      this.expandedInlineIds.delete('inl_room_diving_bell_abyss');
    }
  }

  _onRoomLoaded(key, data) {
    const gl = this.gl;
    const baseId = key.endsWith('@act3') ? key.slice(0, -5) : key;
    // Also map swapped Act-2/3 data keys back to the host meta slot!
    const swapRev = { 'cog_09': 'cog_09_destroyed', 'cog_10': 'cog_10_destroyed', 'cradle_03': 'cradle_03_destroyed', 'cradle_01_destroyed': 'cradle_01', 'song_tower_destroyed': 'song_tower_01' };
    const findMeta = (id) => {
      let m = this.roomById.get(id) || this.M.layers.main.rooms.find(r=>r.id===id) || (this.inlineByRoomId && this.inlineByRoomId.get(id));
      if (!m && this.M.subscenes) {
        for (const s of Object.values(this.M.subscenes)) {
          m = s.rooms.find(r => r.id === id);
          if (m) break;
        }
      }
      return m;
    };
    let meta = findMeta(baseId) || (swapRev[baseId] ? findMeta(swapRev[baseId]) : null);
    if (!meta) return;
    const id = key;

    const blurZ = (data.blurZ < 100) ? data.blurZ : 5.7;
    const quads = data.q || [];
    const tiles = data.tiles || [];
    const animByOrig = new Map();
    if (data.anims && data.anims.length) {
      for (const [qi, fps, frames] of data.anims) animByOrig.set(qi, { fps, frames });
    }

    const s0 = [], s1 = [], s2 = [], s3 = [], s4 = [];
    for (let i = 0; i < quads.length; i++) {
      const q = quads[i], z = q[4], item = { q, anim: animByOrig.get(i) || null };
      if (z >= blurZ) s0.push(item);
      else if (z > 0.5) s1.push(item);
      else if (z > 0.005) s2.push(item);
      else if (z > -0.35) s3.push(item);
      else s4.push(item);
    }

    const rawEnts = data.ents || [];
    const eNpc = [], eMob = [], eBoss = [], eFlea = [];
    for (let i = 0; i < rawEnts.length; i++) {
      const [ecat, eq, eanim] = rawEnts[i];
      const item = { q: eq, anim: eanim ? { fps: eanim[0], frames: eanim[1] } : null };
      if (ecat === 1) eNpc.push(item);
      else if (ecat === 2) eMob.push(item);
      else if (ecat === 3) eBoss.push(item);
      else if (ecat === 4) eFlea.push(item);
    }

    const totalQuads = quads.length + rawEnts.length;
    const STRIDE = 15; // pos(3) + uv(2) + col(4) + meta(4) + center(2)
    const vData = new Float32Array(Math.max(1, totalQuads) * 4 * STRIDE);
    const iData = new Uint32Array(Math.max(1, totalQuads) * 6);
    const animTracks = [];
    let qIdx = 0;

    const pushQ = (q, slot) => {
      const [ai, mat, sway, seed, wz,
             u0,v0, u1,v1, u2,v2, u3,v3,
             r,g,b,a,
             x0,y0,z0, x1,y1,z1, x2,y2,z2, x3,y3,z3] = q;
      const bv = qIdx * 4, bf = bv * STRIDE;
      const packedMat = (ai < 0 || mat < 0) ? -1.0 : (mat + slot * 16.0);
      const cx = (x0 + x1 + x2 + x3) * 0.25;
      const cy = (y0 + y1 + y2 + y3) * 0.25;
      const verts = [
        [x0,y0,z0, u0,v0, 1.0],
        [x1,y1,z1, u1,v1, 1.0],
        [x2,y2,z2, u2,v2, 0.0],
        [x3,y3,z3, u3,v3, 0.0],
      ];
      for (let k = 0; k < 4; k++) {
        const o = bf + k * STRIDE, v = verts[k];
        vData[o]=v[0]; vData[o+1]=v[1]; vData[o+2]=v[2];
        vData[o+3]=v[3]; vData[o+4]=v[4];
        vData[o+5]=r; vData[o+6]=g; vData[o+7]=b; vData[o+8]=a;
        vData[o+9]=packedMat; vData[o+10]=sway; vData[o+11]=v[5]; vData[o+12]=seed;
        vData[o+13]=cx; vData[o+14]=cy;
      }
      const io = qIdx * 6;
      iData[io]=bv; iData[io+1]=bv+1; iData[io+2]=bv+2;
      iData[io+3]=bv; iData[io+4]=bv+2; iData[io+5]=bv+3;
      const outIdx = qIdx;
      qIdx++;
      return outIdx;
    };

    const buildRuns = (list) => {
      const runs = [];
      let cur = null;
      for (const item of list) {
        const q = item.q, anim = item.anim;
        const ai = q[0];
        // Gather all atlases required by this quad (including all sequence-frame atlases!)
        const reqSet = new Set();
        if (ai >= 0) reqSet.add(ai);
        if (anim) {
          for (const fr of anim.frames) { if (fr[0] >= 0) reqSet.add(fr[0]); }
        }
        const reqList = [...reqSet];
        if (reqList.length > 0) {
          let missing = cur ? reqList.filter(a => cur.atlases.indexOf(a) < 0) : reqList;
          if (!cur || cur.atlases.length + missing.length > 15) {
            cur = { atlases: [], offset: qIdx * 6, count: 0 };
            runs.push(cur);
            missing = reqList.slice(0, 15);
          }
          for (const a of missing) {
            if (cur.atlases.length < 15 && cur.atlases.indexOf(a) < 0) cur.atlases.push(a);
          }
        } else if (!cur) {
          cur = { atlases: [], offset: qIdx * 6, count: 0 };
          runs.push(cur);
        }
        const slot = ai >= 0 ? Math.max(0, cur.atlases.indexOf(ai)) : 0;
        const myQIdx = pushQ(q, slot);
        if (anim && q[1] >= 0) {
          const mat = q[1];
          const compiled = [];
          for (const fr of anim.frames) {
            const fSlot = cur.atlases.indexOf(fr[0]);
            if (fSlot >= 0) {
              if (fr.length >= 17) {
                compiled.push([mat + fSlot * 16.0, fr[1], fr[2], fr[3], fr[4], fr[5], fr[6], fr[7], fr[8],
                               fr[9], fr[10], fr[11], fr[12], fr[13], fr[14], fr[15], fr[16]]);
              } else {
                compiled.push([mat + fSlot * 16.0, fr[1], fr[2], fr[3], fr[4], fr[5], fr[6], fr[7], fr[8]]);
              }
            }
          }
          if (compiled.length >= 2) {
            animTracks.push({ qIdx: myQIdx, fps: anim.fps, seed: q[3] * 1.7, frames: compiled, curFrame: -1 });
          }
        }
        cur.count += 6;
      }
      return runs;
    };

    const runsS0 = buildRuns(s0);
    const runsS1 = buildRuns(s1);
    const runsS2 = buildRuns(s2);
    const runsS3 = buildRuns(s3);
    const runsS4 = buildRuns(s4);
    const runsNpc = buildRuns(eNpc);
    const runsMob = buildRuns(eMob);
    const runsBoss = buildRuns(eBoss);
    const runsFlea = buildRuns(eFlea);

    const vao = gl.createVertexArray();
    gl.bindVertexArray(vao);
    const vbo = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER, vbo);
    gl.bufferData(gl.ARRAY_BUFFER, vData, animTracks.length ? gl.DYNAMIC_DRAW : gl.STATIC_DRAW);
    const ebo = gl.createBuffer();
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, ebo);
    gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, iData, gl.STATIC_DRAW);
    const B = STRIDE * 4;
    gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 3, gl.FLOAT, false, B, 0);
    gl.enableVertexAttribArray(1); gl.vertexAttribPointer(1, 2, gl.FLOAT, false, B, 12);
    gl.enableVertexAttribArray(2); gl.vertexAttribPointer(2, 4, gl.FLOAT, false, B, 20);
    gl.enableVertexAttribArray(3); gl.vertexAttribPointer(3, 4, gl.FLOAT, false, B, 36);
    gl.enableVertexAttribArray(4); gl.vertexAttribPointer(4, 2, gl.FLOAT, false, B, 52);
    gl.bindVertexArray(null);

    const rawLights = (data.lights || []).slice(0, 8);
    const lightPosRad = new Float32Array(32);
    const lightColInt = new Float32Array(32);
    const numLights = rawLights.length;
    for (let i = 0; i < numLights; i++) {
      const l = rawLights[i];
      lightColInt.set([l[4], l[5], l[6], l[7]], i * 4);
    }

    const isHardBorder = (meta.id === 'bay_submersible' || !!meta.inlineId ||
      (this.M.subscenes && Object.values(this.M.subscenes).some(s => s.rooms.length <= 2 && s.rooms.some(rm => rm.id === id)) && meta.w <= 115 && meta.h <= 65));
    const mask = this._buildRoomMask(meta.w, meta.h, tiles, meta.p, data.actBox || meta.ab, meta.sky || null, isHardBorder, meta.id);

    this.roomCache.set(id, {
      meta, data, vao, vbo, ebo, mask,
      vData: animTracks.length ? vData : null,
      animTracks,
      runsS0, runsS1, runsS2, runsS3, runsS4, runsNpc, runsMob, runsBoss, runsFlea,
      rawLights, lightPosRad, lightColInt, numLights, lastUsed: this.frameId
    });
    this._evictCaches();
  }

  // Anti-Thrash LRU Cache Eviction: NEVER evicts assets used within the last 5 frames!
  _evictCaches() {
    const gl = this.gl;
    const safeFrame = this.frameId - 5;
    if (this.roomCache.size > this.MAX_ROOMS) {
      const entries = [...this.roomCache.entries()]
        .filter(([, v]) => v.lastUsed < safeFrame)
        .sort((a, b) => a[1].lastUsed - b[1].lastUsed);
      while (this.roomCache.size > this.MAX_ROOMS - 12 && entries.length) {
        const [k, v] = entries.shift();
        gl.deleteVertexArray(v.vao); gl.deleteBuffer(v.vbo); gl.deleteBuffer(v.ebo);
        if (v.mask && v.mask.tex) gl.deleteTexture(v.mask.tex);
        this.roomCache.delete(k);
      }
    }
    if (this.atlasCache.size > this.MAX_ATLASES) {
      const entries = [...this.atlasCache.entries()]
        .filter(([, v]) => v.lastUsed < safeFrame)
        .sort((a, b) => a[1].lastUsed - b[1].lastUsed);
      while (this.atlasCache.size > this.MAX_ATLASES - 24 && entries.length) {
        const [k, v] = entries.shift();
        gl.deleteTexture(v.tex);
        this.atlasCache.delete(k);
      }
    }
    if (this.lod0Cache.size > this.MAX_LOD0) {
      const entries = [...this.lod0Cache.entries()]
        .filter(([, v]) => v.lastUsed < safeFrame)
        .sort((a, b) => a[1].lastUsed - b[1].lastUsed);
      while (this.lod0Cache.size > this.MAX_LOD0 - 20 && entries.length) {
        const [k, v] = entries.shift();
        gl.deleteTexture(v.tex);
        this.lod0Cache.delete(k);
      }
    }
  }

  // Update true sprite-sheet frame-by-frame sequence animations when H <= 40u!
  _updateRoomSeqAnims(rc, timeSec, active) {
    if (!rc.animTracks || !rc.animTracks.length || !rc.vData) return;
    const STRIDE = 15;
    const vd = rc.vData;
    let dirty = false;
    for (let i = 0; i < rc.animTracks.length; i++) {
      const tr = rc.animTracks[i];
      const fi = active ? (Math.floor(timeSec * tr.fps + tr.seed) % tr.frames.length) : 0;
      if (fi === tr.curFrame) continue;
      tr.curFrame = fi;
      const fr = tr.frames[fi]; // [packedMat, u0,v0, u1,v1, u2,v2, u3,v3]
      const bf = tr.qIdx * 4 * STRIDE;
      const pm = fr[0];
      vd[bf + 3] = fr[1]; vd[bf + 4] = fr[2]; vd[bf + 9] = pm;
      vd[bf + STRIDE + 3] = fr[3]; vd[bf + STRIDE + 4] = fr[4]; vd[bf + STRIDE + 9] = pm;
      vd[bf + STRIDE*2 + 3] = fr[5]; vd[bf + STRIDE*2 + 4] = fr[6]; vd[bf + STRIDE*2 + 9] = pm;
      vd[bf + STRIDE*3 + 3] = fr[7]; vd[bf + STRIDE*3 + 4] = fr[8]; vd[bf + STRIDE*3 + 9] = pm;
      if (fr.length >= 17) {
        vd[bf] = fr[9]; vd[bf + 1] = fr[10];
        vd[bf + STRIDE] = fr[11]; vd[bf + STRIDE + 1] = fr[12];
        vd[bf + STRIDE*2] = fr[13]; vd[bf + STRIDE*2 + 1] = fr[14];
        vd[bf + STRIDE*3] = fr[15]; vd[bf + STRIDE*3 + 1] = fr[16];
      }
      dirty = true;
    }
    if (dirty) {
      const gl = this.gl;
      gl.bindBuffer(gl.ARRAY_BUFFER, rc.vbo);
      gl.bufferSubData(gl.ARRAY_BUFFER, 0, vd);
    }
  }

  _makeFBO(w, h) {
    const gl = this.gl;
    const tex = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D, tex);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, w, h, 0, gl.RGBA, gl.UNSIGNED_BYTE, null);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
    const fbo = gl.createFramebuffer();
    gl.bindFramebuffer(gl.FRAMEBUFFER, fbo);
    gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, tex, 0);
    gl.bindFramebuffer(gl.FRAMEBUFFER, null);
    return { fbo, tex, w, h };
  }
  _destroyFBO(o) { if (o) { this.gl.deleteFramebuffer(o.fbo); this.gl.deleteTexture(o.tex); } }

  resize() {
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    const cw = Math.max(2, this.canvas.clientWidth), ch = Math.max(2, this.canvas.clientHeight);
    const w = Math.floor(cw * dpr), h = Math.floor(ch * dpr);
    if (this.w === w && this.h === h) return;
    this.w = w; this.h = h; this.dpr = dpr;
    this.canvas.width = w; this.canvas.height = h;
    this.ovCanvas.width = w; this.ovCanvas.height = h;
    this._destroyFBO(this.fboScene); this._destroyFBO(this.fboMask);
    this._destroyFBO(this.fboHalfA); this._destroyFBO(this.fboHalfB);
    this._destroyFBO(this.fboQtrA);  this._destroyFBO(this.fboQtrB);
    this.fboScene = this._makeFBO(w, h);
    this.fboMask  = this._makeFBO(w, h);
    this.fboHalfA = this._makeFBO(Math.max(2, w>>1), Math.max(2, h>>1));
    this.fboHalfB = this._makeFBO(Math.max(2, w>>1), Math.max(2, h>>1));
    this.fboQtrA  = this._makeFBO(Math.max(2, w>>2), Math.max(2, h>>2));
    this.fboQtrB  = this._makeFBO(Math.max(2, w>>2), Math.max(2, h>>2));
  }

  _buildVPMatrix(forceOrtho = false) {
    const aspect = this.w / Math.max(1, this.h);
    const { x, y, halfH } = this.cam;
    const halfW = halfH * aspect;
    const usePersp = !forceOrtho && this.opts.perspective && (halfH * 2.0) <= 200.0;
    if (!usePersp) {
      this._curCamDist = 0.0;
      const sx = 1 / halfW, sy = 1 / halfH, n = -80.0, f = 1600.0;
      return new Float32Array([sx,0,0,0, 0,sy,0,0, 0,0,2/(f-n),0, -x*sx,-y*sy,-(f+n)/(f-n),1]);
    }
    const f = 1.0 / Math.tan(19.0 * Math.PI / 180.0);
    const camDist = halfH * f;
    this._curCamDist = camDist;
    // Far plane +2000u preserves all distant monumental vistas (bay_01 z=958, bay_island_pillars z=1047, bay_02 z=663)!
    const near = Math.max(0.5, camDist * 0.06), far = camDist + 2000.0;
    const a = f / aspect, b = f, c = (far + near) / (far - near), d = (-2.0 * far * near) / (far - near);
    return new Float32Array([a,0,0,0, 0,b,0,0, 0,0,c,1, -x*a,-y*b,camDist*c+d,camDist]);
  }

  // OVERLAP-FREE DEFAULT LAYOUT + SMOOTH ZOOM-IN SEAM-JOINING + CASCADING MONOTONIC MINIMAL-YIELD
  // 1. Default (H >= 165u): Every room sits rock-steady at its overlap-free global coordinate (gx, gy) — ZERO overlap, ZERO jumping!
  // 2. Zooming in (165u -> 85u): Smoothly draws the connected seam under your camera together to 0.000u exact alignment!
  // 3. Cascading Minimal-Yield: If joining a seam would graze an unrelated room, neighbors yield monotonically along their
  //    ORIGINAL relative order (NEVER flying over each other!) by the EXACT minimal contact clearance (0.5u, never pulled far away!).
  _updateDynamicLayout(instant = false) {
    const rooms = this.L.rooms;
    const viewH = this.cam.halfH * 2.0;

    // 0. Smooth zoom-in seam-joining activation: 0.0 at H >= 165u, smoothly ramping to 1.0 at H <= 85u!
    let dynStrength = 0.0;
    if (viewH < 165.0) {
      const t = Math.max(0.0, Math.min(1.0, (165.0 - viewH) / 80.0));
      dynStrength = t * t * (3.0 - 2.0 * t);
    }

    if (dynStrength < 0.005) {
      this.anchorRoom = null;
      this._lockedEdge = null;
      this._anchorPinX = null;
      this._anchorPinY = null;
      const rate = instant ? 1.0 : 0.11;
      for (const r of rooms) {
        r.tx = r.gx; r.ty = r.gy; r.ts = 1.0;
        if (instant) { r.rx = r.gx; r.ry = r.gy; r.rs = 1.0; }
        else { r.rx += (r.tx - r.rx) * rate; r.ry += (r.ty - r.ry) * rate; r.rs += (1.0 - (r.rs || 1.0)) * rate; }
      }
      this._syncInlineRooms();
      return;
    }

    // 1. Stateless Screen-Center-Anchored Room Selection (using FIXED global gx/gy with 6u hysteresis
    //    so anchor NEVER oscillates/flips back and forth when surrounding rooms adjust!)
    let anchor = this.anchorRoom;
    if (anchor && (anchor.nested && this.activeInterior !== anchor)) anchor = null;
    if (anchor) {
      const [ax0, ay0, ax1, ay1] = anchor.ab;
      const padH = 6.0;
      if (!(this.cam.x >= anchor.gx + ax0 - padH && this.cam.x <= anchor.gx + ax1 + padH &&
            this.cam.y >= anchor.gy + ay0 - padH && this.cam.y <= anchor.gy + ay1 + padH)) {
        anchor = null;
      }
    }
    if (!anchor) {
      let bestArea = 1e18;
      for (const r of rooms) {
        if (r.nested && this.activeInterior !== r) continue;
        const [ax0, ay0, ax1, ay1] = r.ab;
        if (this.cam.x >= r.gx + ax0 && this.cam.x <= r.gx + ax1 && this.cam.y >= r.gy + ay0 && this.cam.y <= r.gy + ay1) {
          const area = (ax1 - ax0) * (ay1 - ay0);
          if (area < bestArea) { bestArea = area; anchor = r; }
        }
      }
    }
    if (!anchor) {
      let bestD = 1e18;
      for (const r of rooms) {
        if (r.nested && this.activeInterior !== r) continue;
        const [ax0, ay0, ax1, ay1] = r.ab;
        const dx = Math.max(0, (r.gx + ax0) - this.cam.x, this.cam.x - (r.gx + ax1));
        const dy = Math.max(0, (r.gy + ay0) - this.cam.y, this.cam.y - (r.gy + ay1));
        const d = Math.hypot(dx, dy);
        if (d < bestD) { bestD = d; anchor = r; }
      }
    }
    if (!anchor) return;
    if (anchor !== this.anchorRoom || this._anchorPinX === null || instant) {
      this.anchorRoom = anchor;
      // Latch screen-center room within +-10u of its optimal static (gx, gy) so it stays 100% rock-steady!
      const baseX = instant ? anchor.gx : anchor.rx;
      const baseY = instant ? anchor.gy : anchor.ry;
      this._anchorPinX = Math.max(anchor.gx - 10.0, Math.min(anchor.gx + 10.0, baseX));
      this._anchorPinY = Math.max(anchor.gy - 10.0, Math.min(anchor.gy + 10.0, baseY));
    }
    const pinX = anchor.gx + (this._anchorPinX - anchor.gx) * dynStrength;
    const pinY = anchor.gy + (this._anchorPinY - anchor.gy) * dynStrength;

    // 2. Viewport-Optimal Multi-Portal Weighted Solver (ALWAYS optimizes what's actually on screen!)
    //    - Scores EVERY individual portal edge (supporting all 114+ multi-portal pairs like greymoor_07<->greymoor_06
    //      and coral_12<->coral_03 independently!) strictly by visibility inside the current viewport.
    //    - Off-screen portals get near-zero weight so they NEVER distort an on-screen corridor!
    //    - Screen-center `anchor` stays strictly stationary at (pinX, pinY).
    //    - Minor non-connected overlaps (<= 10u) are freely tolerated rather than tearing an on-screen seam apart;
    //      only severe overlaps (> 10u) receive a gentle monotonic push weaker than on-screen seams.
    const aspect = (this.canvas.clientWidth || 1600) / Math.max(1, (this.canvas.clientHeight || 900));
    const halfH = this.cam.halfH;
    const halfW = halfH * aspect;
    const vPad = Math.max(42.0, halfH * 1.15);
    const vx0 = this.cam.x - halfW, vx1 = this.cam.x + halfW;
    const vy0 = this.cam.y - halfH, vy1 = this.cam.y + halfH;
    const vRad = Math.max(18.0, Math.hypot(halfW, halfH));
    const activeRadX = halfW + 240.0, activeRadY = halfH + 240.0;

    // Collect local active rooms and initialize solver positions from current rendered coordinates (or gx/gy if instant)
    const activeRooms = [];
    const activeSet = new Set();
    for (const r of rooms) {
      if (r.nested && this.activeInterior !== r) {
        r.tx = r.gx; r.ty = r.gy;
        continue;
      }
      const [ax0, ay0, ax1, ay1] = r.ab;
      const rx0 = r.gx + ax0, rx1 = r.gx + ax1;
      const ry0 = r.gy + ay0, ry1 = r.gy + ay1;
      if (r === anchor || (rx1 >= this.cam.x - activeRadX && rx0 <= this.cam.x + activeRadX &&
                           ry1 >= this.cam.y - activeRadY && ry0 <= this.cam.y + activeRadY)) {
        activeRooms.push(r);
        activeSet.add(r.idx);
        // ALWAYS initialize from FIXED static (gx, gy) -> 100% stateless pure function -> ZERO feedback jitter!
        r._sx = (r === anchor) ? pinX : r.gx;
        r._sy = (r === anchor) ? pinY : r.gy;
        r._sc = 1.0;
      } else {
        r.tx = r.gx; r.ty = r.gy; r.ts = 1.0;
      }
    }

    // Build weighted portal constraints (one per distinct portal between u and v!)
    const constraints = new Map(); // uIdx -> array of [vRoom, dx, dy, weight]
    const directSet = new Set();
    const seenUndirPortal = new Set();
    const onScreenIdx = new Set([anchor.idx]);
    for (const u of activeRooms) {
      const nbs = this.edges[String(u.idx)];
      if (!nbs) continue;
      for (let i = 0; i < nbs.length; i++) {
        const [vIdx, dx, dy, px, py] = nbs[i];
        if (!activeSet.has(vIdx)) continue;
        const v = this.roomByIdx.get(vIdx);
        if (!v) continue;
        const pairKey = u.idx < vIdx ? (u.idx * 65536 + vIdx) : (vIdx * 65536 + u.idx);
        directSet.add(pairKey);
        // Process each reciprocal portal pair exactly once (u.idx < vIdx) — keeps ALL distinct multi-portals cleanly!
        if (u.idx > vIdx) continue;
        // Compute portal world position using FIXED static (gx, gy) so weights NEVER oscillate frame-to-frame!
        const epx = u.gx + px;
        const epy = u.gy + py;

        // Distance outside viewport rectangle (0 if strictly inside viewport!)
        const outX = Math.max(0.0, vx0 - epx, epx - vx1);
        const outY = Math.max(0.0, vy0 - epy, epy - vy1);
        const outD = Math.hypot(outX, outY);
        const dCam = Math.hypot(epx - this.cam.x, epy - this.cam.y);
        let w = 0.0;
        if (outD <= 0.01) {
          // Strictly inside viewport: high weight, peaking at screen center!
          w = (220.0 / (0.10 + (dCam / vRad) * (dCam / vRad))) * dynStrength;
          onScreenIdx.add(u.idx);
          onScreenIdx.add(vIdx);
        } else if (outD < vPad) {
          // Smoothly pre-align portals just outside viewport edge
          const t = 1.0 - outD / vPad;
          w = (14.0 * t * t) * dynStrength;
        } else {
          // Far off-screen: tiny structural cohesion only so distant rooms follow smoothly without pulling on-screen seams
          w = 0.04 * dynStrength;
        }
        if (w <= 1e-4) continue;
        // Bay Fortress special-case: soften sandwiched horizontal pull from bay_fort_05 (140u) vs 02+03+09 (199u)
        if (this.layerId === 'sub_bay_fort' && (u.id === 'bay_fort_05' || v.id === 'bay_fort_05') && outD > 0.01) {
          w *= 0.12;
        }
        if (!constraints.has(u.idx)) constraints.set(u.idx, []);
        if (!constraints.has(vIdx)) constraints.set(vIdx, []);
        constraints.get(u.idx).push([v, -dx, -dy, w]); // u wants to be at v - (dx, dy)
        constraints.get(vIdx).push([u,  dx,  dy, w]);  // v wants to be at u + (dx, dy)
      }
    }

    // PHASE 1: Pure Multi-Portal Weighted Alignment (16 Gauss-Seidel passes — zero de-overlap interference!)
    const wPrior = 0.06 + (1.0 - dynStrength) * 8.0;
    const doOverlap = (dynStrength > 0.35 && halfH < 120.0 && !this.activeInterior);
    const ovStr = doOverlap ? Math.min(1.0, (120.0 - halfH) / 50.0) : 0.0;
    const ITERS = 16;
    for (let it = 0; it < ITERS; it++) {
      for (let i = 0; i < activeRooms.length; i++) {
        const u = activeRooms[i];
        if (u === anchor) { u._sx = pinX; u._sy = pinY; continue; }
        let sumX = u.gx * wPrior, sumY = u.gy * wPrior, sumW = wPrior;
        const cs = constraints.get(u.idx);
        if (cs) {
          for (let j = 0; j < cs.length; j++) {
            const [v, odx, ody, w] = cs[j];
            sumX += (v._sx + odx) * w;
            sumY += (v._sy + ody) * w;
            sumW += w;
          }
        }
        if (sumW > 0) {
          u._sx = sumX / sumW;
          u._sy = sumY / sumW;
        }
      }
    }

    // Build `coreSet`: anchor + all rooms directly connected to anchor via on-screen/near-screen portals.
    // Core rooms stay at 1.0x scale and locked together so the passage you are viewing is ALWAYS seamless!
    const coreSet = new Set([anchor.idx]);
    const coreQ = [anchor.idx];
    for (let hop = 0; hop < 2 && coreQ.length; hop++) {
      const len = coreQ.length;
      for (let k = 0; k < len; k++) {
        const uid = coreQ.shift();
        const cs = constraints.get(uid);
        if (!cs) continue;
        for (let j = 0; j < cs.length; j++) {
          const [v, , , w] = cs[j];
          if (w >= 4.0 && !coreSet.has(v.idx)) {
            coreSet.add(v.idx);
            coreQ.push(v.idx);
          }
        }
      }
    }

    // Helper: effective scaled world open-cavity box of room r (tight TileMap `ob` when available, else `ab`)
    const effBox = (r) => {
      const s = r._sc || 1.0;
      const [x0, y0, x1, y1] = r.ob || r.ab;
      return [r._sx + x0 * s, r._sy + y0 * s, r._sx + x1 * s, r._sy + y1 * s];
    };

    // PHASE 2: Stateless, Collision-Free Visual Relief ONLY for non-core rooms overlapping `coreSet`!
    //   - Rooms are free to pass smoothly across each other during transitions (NO room-vs-room physics collisions!).
    //   - First absorbs overlap via gentle far-edge scale-down (0.78..1.00), then applies ONE single bounded offset
    //     (<= 14u from gx/gy) directly away from the focused core room so nothing EVER twitches or flies far!
    const relievedSet = new Set();
    if (doOverlap) {
      const SHRINK_TOL = 2.0;
      const MIN_SC = 0.78;
      const MAX_SHIFT = 26.0 * ovStr;
      for (let i = 0; i < activeRooms.length; i++) {
        const b = activeRooms[i];
        if (b === anchor || coreSet.has(b.idx)) continue;
        const [bx0l, by0l, bx1l, by1l] = b.ob || b.ab;
        const bSpanX = Math.max(8.0, bx1l - bx0l), bSpanY = Math.max(8.0, by1l - by0l);
        const gBx = b.gx + (bx0l + bx1l) * 0.5, gBy = b.gy + (by0l + by1l) * 0.5;
        // Find the single most-overlapping non-connected core room (deterministic!)
        let bestA = null, bestArea = 0, bestOx = 0, bestOy = 0;
        const [bx0, by0, bx1, by1] = effBox(b);
        if (bx1 < vx0 - 25 || bx0 > vx1 + 25 || by1 < vy0 - 25 || by0 > vy1 + 25) continue;
        for (const aid of coreSet) {
          const a = this.roomByIdx.get(aid);
          if (!a) continue;
          const pairKey = a.idx < b.idx ? (a.idx * 65536 + b.idx) : (b.idx * 65536 + a.idx);
          if (directSet.has(pairKey)) continue;
          // STRICTLY ONLY relieve TRUE open-cavity visual conflicts (never touch 120+ jigsaw/solid-rock actBox pairs!)
          if (!this.conflictSet.has(pairKey)) continue;
          const [ax0, ay0, ax1, ay1] = effBox(a);
          const ox = Math.min(ax1, bx1) - Math.max(ax0, bx0);
          const oy = Math.min(ay1, by1) - Math.max(ay0, by0);
          if (ox > SHRINK_TOL && oy > SHRINK_TOL && ox * oy > bestArea) {
            bestArea = ox * oy; bestA = a; bestOx = ox; bestOy = oy;
          }
        }
        if (!bestA) continue;
        relievedSet.add(b.idx);
        const [ax0l, ay0l, ax1l, ay1l] = bestA.ob || bestA.ab;
        const gAx = bestA.gx + (ax0l + ax1l) * 0.5, gAy = bestA.gy + (ay0l + ay1l) * 0.5;
        // Prefer separating along a 1-portal leaf room's own portal axis so it stays aligned with its portal!
        const bp = (b.p && b.p.length === 1) ? b.p[0] : null;
        const sepX = (bp && bp[0] <= 1) ? (bestOx <= bestOy * 1.4)
                   : (bp && bp[0] >= 2) ? (bestOx * 1.4 < bestOy)
                   : (bestOx <= bestOy);
        // Step A: Gentle far-edge uniform scale-down (0.78..1.00)
        if (sepX) {
          const sgn = (gBx >= gAx) ? 1.0 : -1.0;
          const pivX = (sgn > 0) ? bx1l : bx0l;
          const pivY = (bp && bp[0] <= 1) ? bp[2] : (by0l + by1l) * 0.5;
          const red = Math.max(0.0, bestOx - 2.0) * ovStr;
          const newS = Math.max(MIN_SC, 1.0 - red / (bSpanX * 1.05));
          const ds = 1.0 - newS;
          b._sx += pivX * ds;
          b._sy += pivY * ds;
          b._sc = newS;
          // Step B: Full bounded residual clearance (+3u margin so foreground gears/moss never spill into playable area!)
          const rem = Math.max(0.0, bestOx + 3.0 - ds * bSpanX);
          if (rem > 0.5) b._sx += sgn * Math.min(MAX_SHIFT, rem);
        } else {
          const sgn = (gBy >= gAy) ? 1.0 : -1.0;
          const pivX = (bp && bp[0] >= 2) ? bp[1] : (bx0l + bx1l) * 0.5;
          const pivY = (sgn > 0) ? by1l : by0l;
          const red = Math.max(0.0, bestOy - 2.0) * ovStr;
          const newS = Math.max(MIN_SC, 1.0 - red / (bSpanY * 1.05));
          const ds = 1.0 - newS;
          b._sx += pivX * ds;
          b._sy += pivY * ds;
          b._sc = newS;
          const rem = Math.max(0.0, bestOy + 3.0 - ds * bSpanY);
          if (rem > 0.5) b._sy += sgn * Math.min(MAX_SHIFT, rem);
        }
      }
    }

    // PHASE 3: Final On-Screen Seam Lock (6 fast passes ONLY for coreSet connected portals -> 0.000u seamless joins!)
    for (let it = 0; it < 6; it++) {
      for (const uid of coreSet) {
        const u = this.roomByIdx.get(uid);
        if (!u || u === anchor) { if (u) { u._sx = pinX; u._sy = pinY; } continue; }
        const cs = constraints.get(uid);
        if (!cs) continue;
        let sumX = 0, sumY = 0, sumW = 0;
        for (let j = 0; j < cs.length; j++) {
          const [v, odx, ody, w] = cs[j];
          if (w < 4.0 || !coreSet.has(v.idx)) continue;
          sumX += (v._sx + odx) * w;
          sumY += (v._sy + ody) * w;
          sumW += w;
        }
        if (sumW > 0) {
          u._sx = sumX / sumW;
          u._sy = sumY / sumW;
        }
      }
    }

    // Special-case vertical separation for belltown vs belltown_shrine:
    // Tight spatial/zoom window centered ONLY on the overlapping middle (x < 1396, H < 140u) so the right-side
    // belltown_06 junction (x >= 1402) stays 100% flush, and minimal push (just barely non-overlapping).
    if (this.layerId === 'main' && doOverlap && halfH < 72.0) {
      let rTown = null, rShrine = null, rB04 = null, rB07 = null;
      for (let i = 0; i < activeRooms.length; i++) {
        const rid = activeRooms[i].id;
        if (rid === 'belltown') rTown = activeRooms[i];
        else if (rid === 'belltown_shrine') rShrine = activeRooms[i];
        else if (rid === 'belltown_04') rB04 = activeRooms[i];
        else if (rid === 'belltown_07') rB07 = activeRooms[i];
      }
      if (rTown && rShrine) {
        const tx0 = rTown._sx + rTown.ab[0], tx1 = rTown._sx + rTown.ab[2], ty1 = rTown._sy + rTown.ab[3] - 3.0;
        const sx0 = rShrine._sx + rShrine.ab[0], sx1 = rShrine._sx + rShrine.ab[2], sy0 = rShrine._sy + rShrine.ab[1] + 2.0;
        const ovX = Math.min(tx1, sx1) - Math.max(tx0, sx0);
        const ovY = ty1 - sy0;
        // Smooth spatial fade: 1.0 when cam.x <= 1384, fades cleanly to 0.0 by cam.x >= 1400 (right-side belltown_06 seam!)
        const xFade = Math.max(0.0, Math.min(1.0, (1400.0 - this.cam.x) / 16.0));
        const yFade = Math.max(0.0, Math.min(1.0, 1.0 - Math.max(0.0, Math.abs(this.cam.y - 1894.0) - 26.0) / 24.0));
        const zFade = Math.max(0.0, Math.min(1.0, (72.0 - halfH) / 18.0));
        const spW = xFade * yFade * zFade;
        if (spW > 0.01 && ovX > 2.0 && ovY > 0.0) {
          const push = Math.min(12.0, ovY * spW);
          if (anchor === rShrine || anchor === rB04) {
            rTown._sy -= push;
            relievedSet.add(rTown.idx);
            if (rB07 && rB07 !== anchor) { rB07._sy -= push; relievedSet.add(rB07.idx); }
          } else {
            rShrine._sy += push;
            relievedSet.add(rShrine.idx);
            if (rB04 && rB04 !== anchor) { rB04._sy += push; relievedSet.add(rB04.idx); }
          }
        }
      }
    }

    // Tight global displacement clamp around optimal static (gx, gy) so NO room can EVER fly far!
    for (const r of activeRooms) {
      if (r === anchor) {
        r.tx = pinX; r.ty = pinY; r.ts = 1.0;
      } else {
        const isCore = coreSet.has(r.idx);
        const cap = isCore ? 22.0 : (relievedSet.has(r.idx) ? 28.0 : 16.0);
        r.tx = Math.max(r.gx - cap, Math.min(r.gx + cap, r._sx));
        r.ty = Math.max(r.gy - cap, Math.min(r.gy + cap, r._sy));
        r.ts = isCore ? 1.0 : (r._sc || 1.0);
      }
    }

    const rate = instant ? 1.0 : 0.12;
    for (const r of rooms) {
      if (instant || r === anchor) { r.rx = r.tx; r.ry = r.ty; r.rs = r.ts || 1.0; }
      else {
        r.rx += (r.tx - r.rx) * rate;
        r.ry += (r.ty - r.ry) * rate;
        r.rs = (r.rs || 1.0) + ((r.ts || 1.0) - (r.rs || 1.0)) * rate;
      }
    }
    this._syncInlineRooms();
  }

  _syncInlineRooms() {
    if (this.expandedInlineIds.size) {
      for (const inlId of this.expandedInlineIds) {
        const ig = this.M.inlineGroups && this.M.inlineGroups[inlId];
        if (!ig || (ig.layerId || 'main') !== this.layerId) continue;
        const host = this.roomById.get(ig.mainRoom);
        if (!host) continue;
        for (const ir of ig.rooms) {
          ir.rx = ir.tx = host.rx + ir.relX;
          ir.ry = ir.ty = host.ry + ir.relY;
        }
      }
    }
  }

  focusRoom(roomId, instant = false) {
    // Automatically jump into the right Main World or Doorway Sub-Scene!
    let r = this.roomById.get(roomId);
    if (!r) {
      if (this.M.layers.main.rooms.some(x => x.id === roomId)) {
        this.setLayer('main', false);
        r = this.roomById.get(roomId);
      } else if (this.inlineByRoomId && this.inlineByRoomId.has(roomId)) {
        const ir = this.inlineByRoomId.get(roomId);
        this.setLayer('main', false);
        this.toggleInlineGroup(ir.inlineId, true);
        r = this.roomById.get(roomId);
      } else {
        for (const [sid, sub] of Object.entries(this.M.subscenes || {})) {
          if (sub.rooms.some(x => x.id === roomId)) {
            this.enterSubscene(sid, roomId);
            return;
          }
        }
      }
    }
    if (!r) return;
    if (instant) {
      for (const rm of this.L.rooms) { rm.rx = rm.tx = rm.gx; rm.ry = rm.ty = rm.gy; }
      this.anchorRoom = r;
    }
    this.activeInterior = r.nested ? r : null;
    const [ax0, ay0, ax1, ay1] = r.ab;
    const aw = Math.max(10, ax1 - ax0), ah = Math.max(10, ay1 - ay0);
    const aspect = (this.canvas.clientWidth || 1600) / Math.max(1, (this.canvas.clientHeight || 900));
    const targetHalfH = Math.max(11.0, Math.min(r.nested ? 28.0 : 46.0, Math.max(ah * 0.56, (aw * 0.54) / aspect)));
    this.camTarget = { x: r.rx + (ax0 + ax1) * 0.5, y: r.ry + (ay0 + ay1) * 0.5, halfH: targetHalfH };
    if (instant) {
      this.cam = { ...this.camTarget };
      this._updateDynamicLayout(true);
    }
  }

  focusRegion(regObj) { this.camTarget = { x: regObj.cx, y: regObj.cy, halfH: 78.0 }; }

  fitWorld(instant = false) {
    const [mx0, my0, mx1, my1] = this.L.mainBBox;
    const aspect = (this.canvas.clientWidth || 1600) / Math.max(1, (this.canvas.clientHeight || 900));
    const hh = Math.max((my1 - my0) * 0.54, ((mx1 - mx0) * 0.54) / aspect);
    this.camTarget = { x: (mx0 + mx1) * 0.5, y: (my0 + my1) * 0.5, halfH: hh };
    if (instant) this.cam = { ...this.camTarget };
  }

  _updateActiveLut(room) {
    const targetLut = (room && room.lut >= 0) ? this.M.luts[room.lut] : null;
    const targetSat = room ? room.sat : 0.90;
    const rate = 0.12;
    this.curSat += (targetSat - this.curSat) * rate;
    let changed = false;
    for (let i = 0; i < 64; i++) {
      const tr = targetLut ? targetLut[0][i] : (i / 63.0);
      const tg = targetLut ? targetLut[1][i] : (i / 63.0);
      const tb = targetLut ? targetLut[2][i] : (i / 63.0);
      if (Math.abs(tr - this.curLutR[i]) > 0.001 || Math.abs(tg - this.curLutG[i]) > 0.001 || Math.abs(tb - this.curLutB[i]) > 0.001) {
        this.curLutR[i] += (tr - this.curLutR[i]) * rate;
        this.curLutG[i] += (tg - this.curLutG[i]) * rate;
        this.curLutB[i] += (tb - this.curLutB[i]) * rate;
        changed = true;
      }
      this.lutPixels[i*4]   = Math.max(0, Math.min(255, Math.round(this.curLutR[i] * 255)));
      this.lutPixels[i*4+1] = Math.max(0, Math.min(255, Math.round(this.curLutG[i] * 255)));
      this.lutPixels[i*4+2] = Math.max(0, Math.min(255, Math.round(this.curLutB[i] * 255)));
      this.lutPixels[i*4+3] = 255;
    }
    if (changed || this.frameId < 3) {
      const gl = this.gl;
      gl.bindTexture(gl.TEXTURE_2D, this.lutTex);
      gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, 64, 1, gl.RGBA, gl.UNSIGNED_BYTE, this.lutPixels);
    }
  }

  _kawasePass(srcTex, dstFbo, offset) {
    const gl = this.gl;
    gl.bindFramebuffer(gl.FRAMEBUFFER, dstFbo.fbo);
    gl.viewport(0, 0, dstFbo.w, dstFbo.h);
    gl.useProgram(this.progKawase);
    gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, srcTex);
    gl.uniform1i(this.uKawase.u_tex, 0);
    gl.uniform2f(this.uKawase.u_texelSize, 1.0 / dstFbo.w, 1.0 / dstFbo.h);
    gl.uniform1f(this.uKawase.u_offset, offset);
    gl.bindVertexArray(this.emptyVao);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
    this.dc++;
  }

  _kawaseMaskPass(srcTex, dstFbo, offset) {
    const gl = this.gl;
    gl.bindFramebuffer(gl.FRAMEBUFFER, dstFbo.fbo);
    gl.viewport(0, 0, dstFbo.w, dstFbo.h);
    gl.useProgram(this.progKawaseMask);
    gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, srcTex);
    gl.uniform1i(this.uKawaseMask.u_tex, 0);
    gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, this.fboMask.tex);
    gl.uniform1i(this.uKawaseMask.u_worldMask, 1);
    gl.uniform2f(this.uKawaseMask.u_texelSize, 1.0 / dstFbo.w, 1.0 / dstFbo.h);
    gl.uniform1f(this.uKawaseMask.u_offset, offset);
    gl.bindVertexArray(this.emptyVao);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
    this.dc++;
  }

  _drawRoomRuns(rc, runs) {
    const gl = this.gl;
    gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
    for (const r of runs) {
      if (r.count <= 0) continue;
      for (let s = 0; s < r.atlases.length; s++) {
        const ai = r.atlases[s];
        const ae = this.atlasCache.get(ai);
        gl.activeTexture(gl.TEXTURE0 + s);
        if (ae) {
          ae.lastUsed = this.frameId;
          gl.bindTexture(gl.TEXTURE_2D, ae.tex);
        } else {
          this.loader.requestAtlas(ai);
          gl.bindTexture(gl.TEXTURE_2D, this.blankTex);
        }
      }
      gl.drawElements(gl.TRIANGLES, r.count, gl.UNSIGNED_INT, r.offset * 4);
      this.dc++;
    }
  }

  // Draw packed LOD1/LOD2/LOD3 atlas tier at each room's live Dijkstra-aligned (r.rx, r.ry) -> 1 DC per atlas!
  _drawLodPackedTier(vp, roomsList, tierKey, alpha = 1.0) {
    const gl = this.gl;
    const tier = this.L.lod && this.L.lod[tierKey];
    if (!tier || !tier.atlases.length) return 0;
    const byAtlas = new Map();
    for (let i = 0; i < roomsList.length; i++) {
      const r = roomsList[i];
      const dkey = this._roomDataKey(r);
      const uv = tier.uv[dkey] || tier.uv[r.id];
      if (!uv) continue;
      const tid = tier.atlases[uv[0]];
      const tex = this.lodTexCache.get(tid);
      if (!tex) { this.loader.requestLodTex(tid); continue; }
      let arr = byAtlas.get(tid);
      if (!arr) { arr = { tex, list: [] }; byAtlas.set(tid, arr); }
      arr.list.push([r, uv, dkey]);
    }
    if (!byAtlas.size) return 0;
    gl.useProgram(this.progOv);
    gl.uniformMatrix4fv(this.uOv.u_vp, false, vp);
    gl.uniform1i(this.uOv.u_tex, 0);
    gl.uniform1f(this.uOv.u_alpha, alpha);
    gl.blendFunc(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA);
    gl.bindVertexArray(this.lodVao);
    let drawn = 0;
    for (const { tex, list } of byAtlas.values()) {
      let ptr = 0;
      const buf = this.lodBuf;
      const maxQ = Math.floor(buf.length / 24);
      const n = Math.min(list.length, maxQ);
      for (let i = 0; i < n; i++) {
        const [r, uv, dkey] = list[i];
        const [ax0, ay0, ax1, ay1] = (this.M.lodAb && this.M.lodAb[dkey]) || r.ab;
        const sc = r.rs || 1.0;
        const x0 = r.rx + ax0 * sc, y0 = r.ry + ay0 * sc, x1 = r.rx + ax1 * sc, y1 = r.ry + ay1 * sc;
        const u0 = uv[1], v0 = uv[2], u1 = uv[3], v1 = uv[4];
        buf[ptr++]=x0; buf[ptr++]=y1; buf[ptr++]=u0; buf[ptr++]=v0;
        buf[ptr++]=x1; buf[ptr++]=y1; buf[ptr++]=u1; buf[ptr++]=v0;
        buf[ptr++]=x1; buf[ptr++]=y0; buf[ptr++]=u1; buf[ptr++]=v1;
        buf[ptr++]=x0; buf[ptr++]=y1; buf[ptr++]=u0; buf[ptr++]=v0;
        buf[ptr++]=x1; buf[ptr++]=y0; buf[ptr++]=u1; buf[ptr++]=v1;
        buf[ptr++]=x0; buf[ptr++]=y0; buf[ptr++]=u0; buf[ptr++]=v1;
      }
      if (n > 0) {
        gl.bindBuffer(gl.ARRAY_BUFFER, this.lodVbo);
        gl.bufferSubData(gl.ARRAY_BUFFER, 0, buf.subarray(0, ptr));
        gl.activeTexture(gl.TEXTURE0);
        gl.bindTexture(gl.TEXTURE_2D, tex);
        gl.drawArrays(gl.TRIANGLES, 0, n * 6);
        this.dc++;
        drawn += n;
      }
    }
    return drawn;
  }

  // Draw ultra-sharp LOD 0 (7.5 px/u) standalone room plates at each room's live Dijkstra (r.rx, r.ry)!
  _drawLod0Plates(vp, roomsList, alpha = 1.0) {
    const gl = this.gl;
    gl.useProgram(this.progOv);
    gl.uniformMatrix4fv(this.uOv.u_vp, false, vp);
    gl.uniform1i(this.uOv.u_tex, 0);
    gl.uniform1f(this.uOv.u_alpha, alpha);
    gl.blendFunc(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA);
    gl.bindVertexArray(this.lodVao);
    const buf = this.lodBuf;
    let drawn = 0;
    for (let i = 0; i < roomsList.length; i++) {
      const r = roomsList[i];
      const dkey = this._roomDataKey(r);
      const entry = this.lod0Cache.get(dkey);
      if (!entry) {
        this.loader.requestLod0(dkey);
        continue;
      }
      entry.lastUsed = this.frameId;
      const [ax0, ay0, ax1, ay1] = (this.M.lodAb && this.M.lodAb[dkey]) || r.ab;
      const sc = r.rs || 1.0;
      const x0 = r.rx + ax0 * sc, y0 = r.ry + ay0 * sc, x1 = r.rx + ax1 * sc, y1 = r.ry + ay1 * sc;
      buf[0]=x0;  buf[1]=y1;  buf[2]=0;  buf[3]=0;
      buf[4]=x1;  buf[5]=y1;  buf[6]=1;  buf[7]=0;
      buf[8]=x1;  buf[9]=y0;  buf[10]=1; buf[11]=1;
      buf[12]=x0; buf[13]=y1; buf[14]=0; buf[15]=0;
      buf[16]=x1; buf[17]=y0; buf[18]=1; buf[19]=1;
      buf[20]=x0; buf[21]=y0; buf[22]=0; buf[23]=1;
      gl.bindBuffer(gl.ARRAY_BUFFER, this.lodVbo);
      gl.bufferSubData(gl.ARRAY_BUFFER, 0, buf.subarray(0, 24));
      gl.activeTexture(gl.TEXTURE0);
      gl.bindTexture(gl.TEXTURE_2D, entry.tex);
      gl.drawArrays(gl.TRIANGLES, 0, 6);
      this.dc++;
      drawn++;
    }
    return drawn;
  }

  // Clean 2D Overlay:
  //   - Expanded Tier-2 Inline Rooms: glowing dashed connector tether from doorway to expanded room!
  //   - Interactive Doorway Pins (user's glossy blue arrow icon): click to expand/collapse inline OR enter secondary page!
  //   - 7 Toggleable World Map Pin Layers (bench, elevator, station, merchant, mask_shard, silk_spool, boss)!
  //   - When zoomed out (H > 280u): collision-free grand region titles!
  _drawOverlay2D() {
    const ctx = this.ovCtx;
    ctx.clearRect(0, 0, this.w, this.h);
    this._doorHits = [];
    this._pinHits = [];
    this._intHits = [];
    const viewH = this.cam.halfH * 2.0;
    const aspect = this.w / Math.max(1, this.h);
    const halfW = this.cam.halfH * aspect;
    const x0 = this.cam.x - halfW, y0 = this.cam.y - this.cam.halfH;
    const sx = this.w / (halfW * 2), sy = this.h / (this.cam.halfH * 2);
    const isEn = (this.lang === 'en');
    const dpr = this.dpr;

    // 1. Subtle glowing connector tethers & outlines for currently expanded Tier-2 Inline Rooms!
    if (this.expandedInlineIds.size) {
      ctx.save();
      for (const inlId of this.expandedInlineIds) {
        const ig = this.M.inlineGroups && this.M.inlineGroups[inlId];
        if (!ig || (ig.layerId || 'main') !== this.layerId) continue;
        const host = this.roomById.get(ig.mainRoom);
        if (!host) continue;
        const dwx = host.rx + ig.lx, dwy = host.ry + ig.ly;
        const [bx0r, by0r, bx1r, by1r] = ig.bboxRel;
        const bx0 = host.rx + bx0r, by0 = host.ry + by0r, bx1 = host.rx + bx1r, by1 = host.ry + by1r;
        const nearX = Math.max(bx0, Math.min(dwx, bx1));
        const nearY = Math.max(by0, Math.min(dwy, by1));
        const p0x = (dwx - x0) * sx, p0y = this.h - (dwy - y0) * sy;
        const p1x = (nearX - x0) * sx, p1y = this.h - (nearY - y0) * sy;
        const rx0 = (bx0 - x0) * sx, ry0 = this.h - (by1 - y0) * sy;
        const rw_px = (bx1 - bx0) * sx, rh_px = (by1 - by0) * sy;
        // Subtle dashed sapphire-blue connector tether
        ctx.strokeStyle = 'rgba(104, 178, 250, 0.72)';
        ctx.lineWidth = 1.8 * dpr;
        ctx.setLineDash([5 * dpr, 4 * dpr]);
        ctx.beginPath(); ctx.moveTo(p0x, p0y); ctx.lineTo(p1x, p1y); ctx.stroke();
        ctx.setLineDash([]);
        // Soft subtle frame border around expanded room
        ctx.strokeStyle = 'rgba(92, 162, 238, 0.42)';
        ctx.lineWidth = 1.2 * dpr;
        ctx.strokeRect(rx0 - 2 * dpr, ry0 - 2 * dpr, rw_px + 4 * dpr, rh_px + 4 * dpr);
      }
      ctx.restore();
    }

    // 2. Interactive Main-World Doorway Portals (Glossy Blue Arrow Button!)
    //    - Collapsed/unexpanded arrows hide when zoomed out (viewH > 260u).
    //    - EXPANDED inline arrows STAY VISIBLE at ALL zoom levels so you can always collapse them even when zoomed out!
    {
      const doors = this.M.doorways || [];
      const arrowImg = this.pinImgs && this.pinImgs.blue_arrow;
      const arrowReady = !!(arrowImg && arrowImg.complete && arrowImg.naturalWidth > 0);
      ctx.save();
      ctx.textAlign = 'center';
      ctx.textBaseline = 'middle';
      const fSize = Math.round(11 * dpr);
      ctx.font = `600 ${fSize}px "PingFang SC", "Songti SC", sans-serif`;
      for (const d of doors) {
        if ((d.layerId || 'main') !== this.layerId) continue;
        if (!this._isDoorwayVisibleInAct(d)) continue;
        if (d.parentInline && !this.expandedInlineIds.has(d.parentInline)) continue;
        const isInline = (d.mode === 'inline');
        const isReturn = (d.mode === 'return');
        const isExpanded = isInline && this.expandedInlineIds.has(d.subId);
        // Only collapsed / non-expanded arrows fade out when zoomed out past 380u! (Return arrows stay visible up to 460u!)
        if (!isExpanded && !isReturn && viewH > 380) continue;
        if (isReturn && viewH > 460) continue;
        // Hide unrelated doorway arrows when inside an isolated nested interior
        if (this.activeInterior && d.mainRoom !== this.activeInterior.id) continue;
        const rm = this.roomById.get(d.mainRoom);
        if (!rm || !this._isRoomVisibleInAct(rm)) continue;
        const wx = rm.rx + d.lx;
        const wy = rm.ry + d.ly;
        const px = (wx - x0) * sx;
        const py = this.h - (wy - y0) * sy;
        if (px < -60 || px > this.w + 60 || py < -40 || py > this.h + 40) continue;
        const isHov = (this.hoveredDoor && this.hoveredDoor.subId === d.subId && this.hoveredDoor.mainRoom === d.mainRoom && this.hoveredDoor.lx === d.lx);
        const sz = (isHov ? 30 : (isExpanded ? (viewH > 380 ? 22 : 26) : 24)) * dpr;
        const rad = sz * 0.5;

        // Subtle aura ring when hovered, expanded, or return exit portal
        if (isHov || isExpanded || isReturn) {
          const grad = ctx.createRadialGradient(px, py, rad * 0.3, px, py, rad * 1.9);
          if (isReturn) {
            grad.addColorStop(0, isHov ? 'rgba(255, 214, 108, 0.78)' : 'rgba(240, 188, 92, 0.42)');
            grad.addColorStop(1, 'rgba(240, 188, 92, 0.0)');
          } else {
            grad.addColorStop(0, isHov ? 'rgba(116, 198, 255, 0.72)' : 'rgba(84, 168, 245, 0.45)');
            grad.addColorStop(1, 'rgba(64, 148, 235, 0.0)');
          }
          ctx.fillStyle = grad;
          ctx.beginPath(); ctx.arc(px, py, rad * 1.9, 0, Math.PI * 2); ctx.fill();
        }

        if (arrowReady) {
          ctx.save();
          ctx.translate(px, py);
          if (isExpanded || isReturn) ctx.rotate(Math.PI); // Flip arrow 180° when expanded OR return exit!
          ctx.drawImage(arrowImg, -rad, -rad, sz, sz);
          ctx.restore();
        } else {
          ctx.fillStyle = '#153872'; ctx.strokeStyle = isReturn ? '#ffd86b' : '#6fb8ff'; ctx.lineWidth = 2 * dpr;
          ctx.beginPath(); ctx.arc(px, py, rad * 0.75, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
        }

        const showLabel = isHov || (isExpanded && viewH <= 420) || (isReturn && viewH <= 150) || viewH <= 95;
        let hitW = sz * 1.25, hitH = sz * 1.25;
        if (showLabel) {
          const title = isEn ? d.en : d.cn;
          const cntTxt = (!isInline && !isReturn && d.count > 1) ? (isEn ? ` (${d.count})` : ` (${d.count}厅)`) : '';
          let prefTxt = '';
          if (isInline) prefTxt = isExpanded ? (isEn ? 'Collapse · ' : '收起 · ') : (isHov ? (isEn ? 'Expand · ' : '展开 · ') : '');
          else if (!isReturn && isHov) prefTxt = isEn ? 'Enter · ' : '进入 · ';
          const lbl = `${prefTxt}${title}${cntTxt}`;
          const tw = ctx.measureText(lbl).width + 14 * dpr;
          const th = fSize * 1.72;
          const ly = py - rad - th * 0.62 - 2 * dpr;
          ctx.fillStyle = isHov ? 'rgba(18, 36, 66, 0.96)' : (isReturn ? 'rgba(28, 22, 12, 0.88)' : (isExpanded ? 'rgba(14, 30, 56, 0.90)' : 'rgba(10, 14, 22, 0.84)'));
          ctx.fillRect(px - tw * 0.5, ly - th * 0.5, tw, th);
          ctx.strokeStyle = isHov ? '#8cc9ff' : (isReturn ? 'rgba(246, 206, 118, 0.72)' : (isExpanded ? '#5da8f2' : 'rgba(102, 164, 228, 0.55)'));
          ctx.lineWidth = 1 * dpr;
          ctx.strokeRect(px - tw * 0.5, ly - th * 0.5, tw, th);
          ctx.fillStyle = isHov ? '#ffffff' : (isReturn ? '#fff2cc' : '#e4f0fb');
          ctx.fillText(lbl, px, ly);
          hitW = Math.max(hitW, tw);
        }
        this._doorHits.push({ d, px: px / dpr, py: py / dpr, rx: hitW / (2 * dpr), ry: (rad * 1.35) / dpr });
      }
      ctx.restore();
    }

    // 2B. Subtle Exterior-to-Interior Cue Badges for Nested Buildings (e.g. Halfway Home, Bellshrines)
    //     Shown when observing Exterior at viewH <= 185u; zoom/pan in OR click to enter Interior View!
    if (!this.activeInterior && viewH <= 185) {
      ctx.save();
      ctx.textAlign = 'center';
      ctx.textBaseline = 'middle';
      const fSize = Math.round(10.5 * dpr);
      ctx.font = `600 ${fSize}px "PingFang SC", sans-serif`;
      for (const r of this.L.rooms) {
        if (!r.nested) continue;
        const [ax0, ay0, ax1, ay1] = r.ab;
        const wx = r.rx + (ax0 + ax1) * 0.5, wy = r.ry + (ay0 + ay1) * 0.5;
        const px = (wx - x0) * sx, py = this.h - (wy - y0) * sy;
        if (px < -80 || px > this.w + 80 || py < -40 || py > this.h + 40) continue;
        const isHov = (this.hoveredInt === r);
        const lbl = isEn ? `Interior · ${r.nested.en}` : `室内 · ${r.nested.cn}`;
        const tw = ctx.measureText(lbl).width + 14 * dpr;
        const th = fSize * 1.68;
        ctx.fillStyle = isHov ? 'rgba(20, 48, 86, 0.94)' : 'rgba(10, 18, 30, 0.80)';
        ctx.fillRect(px - tw * 0.5, py - th * 0.5, tw, th);
        ctx.strokeStyle = isHov ? '#8cc9ff' : 'rgba(108, 174, 240, 0.55)';
        ctx.lineWidth = 1 * dpr;
        ctx.strokeRect(px - tw * 0.5, py - th * 0.5, tw, th);
        ctx.fillStyle = isHov ? '#ffffff' : '#cfe6ff';
        ctx.fillText(lbl, px, py);
        this._intHits.push({ r, px: px / dpr, py: py / dpr, rx: tw / (2 * dpr), ry: th / (2 * dpr) });
      }
      ctx.restore();
    }

    // 3. All 29 Gamersky Toggleable World Map Pin Layers (rendered from 1 single UV sprite-sheet atlas!)
    //    - Pins in currently visible rooms (main + expanded inline + active subscene) render at EXACT coordinates.
    //    - Pins inside collapsed inline rooms or deeper subscenes (Tier 2 / Tier 3) automatically project onto their
    //      visible doorway portal arrow on the current map, and jump to their exact sub-map coordinates once opened!
    if (this.enabledPins && this.enabledPins.size > 0) {
      const mDict = (this.pinData && this.pinData.markers) || {};
      const uvDict = (this.pinData && this.pinData.uv) || {};
      const cell = (this.pinData && this.pinData.cell) || 76;
      const atlasOk = !!(this.pinAtlasImg && this.pinAtlasImg.complete && this.pinAtlasImg.naturalWidth > 0);
      const baseSz = (viewH > 1200 ? 18 : (viewH > 400 ? 22 : 26)) * dpr;
      ctx.save();
      ctx.textAlign = 'center';
      ctx.textBaseline = 'middle';
      const fSize = Math.round(10.5 * dpr);
      ctx.font = `600 ${fSize}px "PingFang SC", "Songti SC", sans-serif`;
      let hovDraw = null;
      // Collect projected pins for hidden sub-maps grouped by doorway -> category
      const doorProxies = new Map(); // doorKey -> { d, host, wx, wy, cats: Map<cat, items[]> }
      for (const cat of this.enabledPins) {
        const list = mDict[cat] || [];
        const uv = uvDict[cat];
        const sx0 = uv ? uv[4] * cell : 0, sy0 = uv ? uv[5] * cell : 0;
        for (let i = 0; i < list.length; i++) {
          const m = list[i]; // [roomId, lx, ly, cn, en, act]
          const mAct = m[5] || 0;
          if (mAct !== 0 && mAct !== this.actMode) continue;
          const rm = this.roomById.get(m[0]);
          if (rm) {
            if (!this._isRoomVisibleInAct(rm)) continue;
            const wx = rm.rx + m[1], wy = rm.ry + m[2];
            const px = (wx - x0) * sx, py = this.h - (wy - y0) * sy;
            if (px < -30 || px > this.w + 30 || py < -30 || py > this.h + 30) continue;
            const isHov = (this.hoveredPin && !this.hoveredPin.proxyDoor && this.hoveredPin.cat === cat && this.hoveredPin.m === m);
            const sz = isHov ? baseSz * 1.28 : baseSz;
            const r = sz * 0.5;
            if (atlasOk && uv) {
              ctx.drawImage(this.pinAtlasImg, sx0, sy0, cell, cell, px - r, py - r, sz, sz);
            } else {
              ctx.fillStyle = '#3a86e8'; ctx.beginPath(); ctx.arc(px, py, r * 0.6, 0, Math.PI * 2); ctx.fill();
            }
            if (this.showPinNames && !isHov && viewH <= 260) {
              const lbl = isEn ? m[4] : m[3];
              const tw = ctx.measureText(lbl).width + 8 * dpr;
              const th = fSize * 1.48;
              const ly = py - r - th * 0.55;
              ctx.fillStyle = 'rgba(10, 14, 22, 0.80)';
              ctx.fillRect(px - tw * 0.5, ly - th * 0.5, tw, th);
              ctx.fillStyle = '#e8eef8';
              ctx.fillText(lbl, px, ly);
            }
            if (isHov) hovDraw = { lbl: isEn ? m[4] : m[3], px, py, r };
            this._pinHits.push({ cat, m, wx, wy, px: px / dpr, py: py / dpr, r: Math.max(12, r / dpr) });
          } else {
            // Room is inside a collapsed inline group or deeper subscene -> project onto its visible doorway arrow!
            const res = this._resolvePinDoorway(m[0]);
            if (!res) continue;
            const { d, host } = res;
            const dkey = `${d.subId}|${d.mainRoom}|${d.lx}|${d.ly}`;
            let entry = doorProxies.get(dkey);
            if (!entry) {
              entry = { d, host, wx: host.rx + d.lx, wy: host.ry + d.ly, cats: new Map() };
              doorProxies.set(dkey, entry);
            }
            let arr = entry.cats.get(cat);
            if (!arr) { arr = []; entry.cats.set(cat, arr); }
            arr.push(m);
          }
        }
      }

      // Render doorway-projected pins neatly at/around each doorway portal arrow
      const badgeFont = `700 ${Math.round(9 * dpr)}px "PingFang SC", sans-serif`;
      for (const [dkey, entry] of doorProxies) {
        const { d, wx, wy, cats } = entry;
        const basePx = (wx - x0) * sx, basePy = this.h - (wy - y0) * sy;
        if (basePx < -60 || basePx > this.w + 60 || basePy < -60 || basePy > this.h + 60) continue;
        const catEntries = Array.from(cats.entries());
        const nCat = catEntries.length;
        const arrowVisible = (viewH <= 380) || (d.mode === 'inline' && this.expandedInlineIds.has(d.subId));
        const pSzBase = baseSz * (arrowVisible ? 0.86 : 0.96);
        for (let ci = 0; ci < nCat; ci++) {
          const [cat, items] = catEntries[ci];
          const uv = uvDict[cat];
          const sx0 = uv ? uv[4] * cell : 0, sy0 = uv ? uv[5] * cell : 0;
          let ox = 0, oy = 0;
          if (arrowVisible) {
            // Tuck neatly on the rim of the blue doorway arrow so BOTH arrow & pin are crisp and clickable!
            const orbit = Math.max(pSzBase * 0.78, 17 * dpr);
            const ang = (nCat === 1) ? (-Math.PI * 0.22) : (-Math.PI * 0.75 + (ci / Math.max(1, nCat - 1)) * Math.PI * 1.5);
            ox = Math.cos(ang) * orbit;
            oy = Math.sin(ang) * orbit;
          } else if (nCat > 1) {
            const orbit = pSzBase * 0.62;
            const ang = (ci / nCat) * Math.PI * 2 - Math.PI * 0.5;
            ox = Math.cos(ang) * orbit;
            oy = Math.sin(ang) * orbit;
          }
          const px = basePx + ox, py = basePy + oy;
          const isHov = (this.hoveredPin && this.hoveredPin.proxyDoor === d && this.hoveredPin.cat === cat);
          const sz = isHov ? pSzBase * 1.28 : pSzBase;
          const r = sz * 0.5;
          if (atlasOk && uv) {
            ctx.drawImage(this.pinAtlasImg, sx0, sy0, cell, cell, px - r, py - r, sz, sz);
          } else {
            ctx.fillStyle = '#3a86e8'; ctx.beginPath(); ctx.arc(px, py, r * 0.6, 0, Math.PI * 2); ctx.fill();
          }
          // Mini count pill when >1 pin of the same category lies inside this sub-map
          if (items.length > 1) {
            ctx.save();
            ctx.font = badgeFont;
            const cntStr = `${items.length}`;
            const bw = Math.max(13 * dpr, ctx.measureText(cntStr).width + 6 * dpr);
            const bh = 12 * dpr;
            const bx = px + r * 0.62, by = py - r * 0.62;
            ctx.fillStyle = 'rgba(12, 22, 40, 0.94)';
            ctx.beginPath(); ctx.roundRect(bx - bw * 0.5, by - bh * 0.5, bw, bh, bh * 0.5); ctx.fill();
            ctx.strokeStyle = '#ffd86b'; ctx.lineWidth = 1.1 * dpr; ctx.stroke();
            ctx.fillStyle = '#fff5cc';
            ctx.fillText(cntStr, bx, by + 0.5 * dpr);
            ctx.restore();
          }
          // Build clear tooltip showing the sub-map doorway name + contained items
          const dName = isEn ? d.en : d.cn;
          const uniqNames = [];
          for (const it of items) {
            const nm = isEn ? it[4] : it[3];
            if (!uniqNames.includes(nm)) uniqNames.push(nm);
          }
          const preview = uniqNames.slice(0, 3).join(isEn ? ', ' : '、') + (uniqNames.length > 3 ? (isEn ? ` (+${uniqNames.length - 3})` : ` 等${items.length}处`) : (items.length > uniqNames.length ? ` ×${items.length}` : ''));
          const tip = isEn ? `[${dName}] ${preview}` : `【${dName}内】${preview}`;
          if (this.showPinNames && !isHov && viewH <= 260) {
            ctx.font = `600 ${fSize}px "PingFang SC", "Songti SC", sans-serif`;
            const tw = ctx.measureText(tip).width + 8 * dpr;
            const th = fSize * 1.48;
            const ly = py - r - th * 0.55;
            ctx.fillStyle = 'rgba(10, 14, 22, 0.82)';
            ctx.fillRect(px - tw * 0.5, ly - th * 0.5, tw, th);
            ctx.fillStyle = '#e8eef8';
            ctx.fillText(tip, px, ly);
          }
          if (isHov) hovDraw = { lbl: tip, px, py, r };
          this._pinHits.push({ cat, m: items[0], proxyDoor: d, wx, wy, px: px / dpr, py: py / dpr, r: Math.max(12, r / dpr) });
        }
      }

      if (hovDraw) {
        const { lbl, px, py, r } = hovDraw;
        ctx.font = `600 ${fSize}px "PingFang SC", "Songti SC", sans-serif`;
        const tw = ctx.measureText(lbl).width + 14 * dpr;
        const th = fSize * 1.72;
        const ly = py - r - th * 0.65 - 3 * dpr;
        ctx.fillStyle = 'rgba(12, 18, 28, 0.94)';
        ctx.fillRect(px - tw * 0.5, ly - th * 0.5, tw, th);
        ctx.strokeStyle = '#8cc9ff'; ctx.lineWidth = 1 * dpr;
        ctx.strokeRect(px - tw * 0.5, ly - th * 0.5, tw, th);
        ctx.fillStyle = '#ffffff';
        ctx.fillText(lbl, px, ly);
      }
      ctx.restore();
    }

    if (viewH <= 280 || this.layerId !== 'main') return;
    const isMap = viewH >= 1400;

    ctx.save();
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    const fs = Math.round((viewH > 1200 ? 12.5 : 14.5) * this.dpr);
    ctx.font = isEn ? `600 ${Math.round(fs*0.92)}px "Palatino", "Georgia", serif` : `700 ${fs}px "Songti SC", "PingFang SC", serif`;
    const bh = fs * 1.72;
    const placed = [];
    for (const reg of this.L.regions) {
      if (this.actMode === 2 && this._act3OnlyRegions.has(reg.id)) continue;
      if (reg.count < 2 && this.layerId === 'main') continue;
      const label = isEn ? reg.en : reg.cn;
      const px = (reg.cx - x0) * sx;
      let py = this.h - (reg.cy - y0) * sy;
      if (px < -120 || px > this.w + 120 || py < -40 || py > this.h + 40) continue;
      const tw = ctx.measureText(label).width + 16 * this.dpr;
      for (let iter = 0; iter < 6; iter++) {
        let hit = false;
        for (const b of placed) {
          if (Math.abs(px - b.px) < (tw + b.tw) * 0.5 + 4 * this.dpr && Math.abs(py - b.py) < bh + 3 * this.dpr) {
            py += (py >= b.py ? 1 : -1) * (bh + 4 * this.dpr - Math.abs(py - b.py));
            hit = true;
          }
        }
        if (!hit) break;
      }
      placed.push({ px, py, tw });
      if (isMap) {
        // Authentic Silksong cartographic map typography (clean shadowed ivory lettering over map!)
        ctx.fillStyle = 'rgba(8, 10, 16, 0.72)';
        ctx.fillRect(px - tw * 0.5, py - bh * 0.48, tw, bh * 0.96);
        ctx.fillStyle = '#f5efe2';
        ctx.fillText(label, px, py);
      } else {
        ctx.fillStyle = 'rgba(8, 7, 6, 0.78)';
        ctx.fillRect(px - tw * 0.5, py - bh * 0.5, tw, bh);
        ctx.strokeStyle = 'rgba(212, 177, 120, 0.45)';
        ctx.lineWidth = 1;
        ctx.strokeRect(px - tw * 0.5, py - bh * 0.5, tw, bh);
        ctx.fillStyle = '#f6ead4';
        ctx.fillText(label, px, py);
      }
    }
    ctx.restore();
  }

  renderFrame(timeSec) {
    this.resize();
    this.frameId++;
    this.dc = 0;
    const gl = this.gl;

    const dt = this._lastFrameSec ? Math.min(0.05, Math.max(0.001, timeSec - this._lastFrameSec)) : 0.016;
    this._lastFrameSec = timeSec;
    if (this.keysHeld.size) {
      let kx = 0, ky = 0;
      if (this.keysHeld.has('ArrowLeft'))  kx -= 1;
      if (this.keysHeld.has('ArrowRight')) kx += 1;
      if (this.keysHeld.has('ArrowUp'))    ky += 1;
      if (this.keysHeld.has('ArrowDown'))  ky -= 1;
      if (kx !== 0 || ky !== 0) {
        const len = Math.hypot(kx, ky);
        const speed = this.cam.halfH * (this.keysHeld.has('Shift') ? 2.6 : 1.25);
        this.camTarget.x += (kx / len) * speed * dt;
        this.camTarget.y += (ky / len) * speed * dt;
        this._lastInteractAt = performance.now();
      }
    }

    this.cam.x     += (this.camTarget.x     - this.cam.x)     * 0.16;
    this.cam.y     += (this.camTarget.y     - this.cam.y)     * 0.16;
    this.cam.halfH += (this.camTarget.halfH - this.cam.halfH) * 0.16;

    this._updateDynamicLayout(false);

    const viewH = this.cam.halfH * 2.0;
    // Camera-Driven Interior/Exterior Layer Switching for nested buildings (Halfway Home, Bellshrines, etc.):
    // - Observing exterior: hide nested interior room so exterior facade renders 100% cleanly.
    // - Zooming/panning inside nested interior (H <= 76u): turn outside pure #000000 black & render ONLY interior!
    if (this.activeInterior) {
      const ir = this.activeInterior;
      const [ix0, iy0, ix1, iy1] = ir.ab;
      const outZoom = (viewH > 115.0);
      const outPos = (this.cam.x < ir.rx + ix0 - 5.0 || this.cam.x > ir.rx + ix1 + 5.0 ||
                      this.cam.y < ir.ry + iy0 - 5.0 || this.cam.y > ir.ry + iy1 + 5.0);
      if (outZoom || outPos) {
        this.activeInterior = null;
      }
    } else if (viewH <= 76.0 && performance.now() > this._suppressIntUntil) {
      for (const r of this.L.rooms) {
        if (!r.nested) continue;
        const [ix0, iy0, ix1, iy1] = r.ab;
        if (this.cam.x >= r.rx + ix0 + 2.0 && this.cam.x <= r.rx + ix1 - 2.0 &&
            this.cam.y >= r.ry + iy0 + 2.0 && this.cam.y <= r.ry + iy1 - 2.0) {
          this.activeInterior = r;
          break;
        }
      }
    }

    const aspect = this.w / Math.max(1, this.h);
    const halfW = this.cam.halfH * aspect;
    const vx0 = this.cam.x - halfW, vx1 = this.cam.x + halfW;
    const vy0 = this.cam.y - this.cam.halfH, vy1 = this.cam.y + this.cam.halfH;

    const pad = 22.0;
    const visibleRooms = [];
    let centerRoom = null;
    if (this.activeInterior) {
      // Interior Mode: ONLY render the active interior room; everything outside stays pure #000000 black!
      visibleRooms.push(this.activeInterior);
      centerRoom = this.activeInterior;
    } else {
      for (const r of this.L.rooms) {
        if (r.nested) continue; // Exterior Mode: hide nested interior rooms so exterior facade is 100% pure!
        if (!this._isRoomVisibleInAct(r)) continue;
        const [ax0, ay0, ax1, ay1] = r.ab;
        if (r.rx + ax1 >= vx0 - pad && r.rx + ax0 <= vx1 + pad && r.ry + ay1 >= vy0 - pad && r.ry + ay0 <= vy1 + pad) {
          visibleRooms.push(r);
          if (this.cam.x >= r.rx + ax0 && this.cam.x <= r.rx + ax1 && this.cam.y >= r.ry + ay0 && this.cam.y <= r.ry + ay1) {
            centerRoom = r;
          }
        }
      }
      // Include currently expanded Tier-2 Inline Rooms right beside their doorways (on main OR any subscene!)
      if (this.expandedInlineIds.size) {
        for (const inlId of this.expandedInlineIds) {
          const ig = this.M.inlineGroups && this.M.inlineGroups[inlId];
          if (!ig || (ig.layerId || 'main') !== this.layerId) continue;
          for (const r of ig.rooms) {
            const [ax0, ay0, ax1, ay1] = r.ab;
            if (r.rx + ax1 >= vx0 - pad && r.rx + ax0 <= vx1 + pad && r.ry + ay1 >= vy0 - pad && r.ry + ay0 <= vy1 + pad) {
              visibleRooms.push(r);
              if (!centerRoom && this.cam.x >= r.rx + ax0 && this.cam.x <= r.rx + ax1 && this.cam.y >= r.ry + ay0 && this.cam.y <= r.ry + ay1) {
                centerRoom = r;
              }
            }
          }
        }
      }
    }
    if (!centerRoom && visibleRooms.length) {
      let bestD = 1e18;
      for (const r of visibleRooms) {
        const [ax0, ay0, ax1, ay1] = r.ab;
        const d = Math.hypot((r.rx + (ax0+ax1)*0.5) - this.cam.x, (r.ry + (ay0+ay1)*0.5) - this.cam.y);
        if (d < bestD) { bestD = d; centerRoom = r; }
      }
    }
    this.curRoom = centerRoom;

    // APPLE M5 TUNED UNIFIED GLOBAL ZOOM THRESHOLDS:
    //   H <= 48u:          Live WebGL2 Shaders + True Loop Sequence-Frame Sprite Animations + Particles + Micro-Anims!
    //   48u < H <= 190u:   Live WebGL2 Shaders + GPU Micro-Anims + Particles (sequence frames paused on frame 0)
    //   190u < H <= 420u:  LOD 0 Ultra-Sharp (7.5 px/u)
    //   420u < H <= 900u:  LOD 1 Medium-Sharp (3.0 px/u)
    //   900u < H <= 1650u: LOD 2 Coarse Bird's-Eye (1.15 px/u)
    //   H > 1650u:         LOD 3 Authentic Silksong Hand-Drawn Orthographic Game Map (cross-fade 1550..1750u)!
    const wantLive = (viewH <= this.opts.liveH);
    const playSeqAnims = (viewH <= this.opts.seqAnimH);
    const isAnimActive = wantLive;

    const readyLiveRooms = [];
    if (wantLive) {
      for (const r of visibleRooms) {
        const dkey = this._roomDataKey(r);
        const rc = this.roomCache.get(dkey);
        if (rc) {
          rc.meta = r;
          rc.lastUsed = this.frameId;
          this._updateRoomSeqAnims(rc, timeSec, playSeqAnims);
          readyLiveRooms.push(rc);
          const atlList = (rc.data && rc.data.atlases && rc.data.atlases.length) ? rc.data.atlases : r.atl;
          for (const aid of atlList) {
            const ae = this.atlasCache.get(aid);
            if (ae) ae.lastUsed = this.frameId;
            else this.loader.requestAtlas(aid);
          }
        } else {
          this.loader.requestRoom(dkey);
        }
      }
      readyLiveRooms.sort((a, b) => {
        const da = Math.hypot((a.meta.rx + a.meta.w*0.5) - this.cam.x, (a.meta.ry + a.meta.h*0.5) - this.cam.y);
        const db = Math.hypot((b.meta.rx + b.meta.w*0.5) - this.cam.x, (b.meta.ry + b.meta.h*0.5) - this.cam.y);
        return db - da;
      });
    }

    const vp = this._buildVPMatrix(!wantLive);
    const usePost = wantLive && readyLiveRooms.length > 0;

    // Pure #000000 black exterior everywhere outside authentic in-game background textures (no synthetic sky!)
    const drawSkyField = () => {};

    if (!usePost) {
      // ---- 4-TIER REAL-TIME-ALIGNED THUMBNAIL LOD + HAND-DRAWN SILKSONG GAME MAP (LOD 0..3) ----
      const mapBlend = (this.layerId === 'main') ? Math.max(0.0, Math.min(1.0, (viewH - 1550.0) / 200.0)) : 0.0;
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      gl.viewport(0, 0, this.w, this.h);
      gl.disable(gl.DEPTH_TEST);
      gl.enable(gl.BLEND);
      // Deep pure #000000 for LOD 0..2, smoothly transitioning to Silksong map slate (#0b0e16) for LOD 3!
      gl.clearColor(0.043 * mapBlend, 0.055 * mapBlend, 0.086 * mapBlend, 1.0);
      gl.clear(gl.COLOR_BUFFER_BIT);

      // Draw seamless Global Sky Gradient Field behind LOD 0..2 so exterior sky valleys match Live Mode 100%!
      if (mapBlend < 0.999) {
        gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
        drawSkyField(-1.0, 1.0 - mapBlend);
      }

      // Sort visible rooms far-from-center first so center room renders crispest on top
      const sortedVis = visibleRooms.slice().sort((a, b) => {
        const da = Math.hypot((a.rx + a.w*0.5) - this.cam.x, (a.ry + a.h*0.5) - this.cam.y);
        const db = Math.hypot((b.rx + b.w*0.5) - this.cam.x, (b.ry + b.h*0.5) - this.cam.y);
        return db - da;
      });

      if (viewH <= 420.0) {
        // LOD 0 (Ultra-Sharp 7.5px/u) with instant LOD 1 fallback
        this._drawLodPackedTier(vp, sortedVis, 'l1', 1.0);
        this._drawLod0Plates(vp, sortedVis, 1.0);
        this._lastLodTag = 'LOD0';
      } else if (viewH <= 900.0) {
        // LOD 1 (Medium-Sharp 3.0px/u) with instant LOD 2 fallback
        this._drawLodPackedTier(vp, sortedVis, 'l2', 1.0);
        this._drawLodPackedTier(vp, sortedVis, 'l1', 1.0);
        this._lastLodTag = 'LOD1';
      } else if (mapBlend < 0.999) {
        // LOD 2 (Coarse 1.15px/u) -> smooth cross-fade into LOD 3 Hand-Drawn Map
        this._drawLodPackedTier(vp, sortedVis, 'l2', 1.0 - mapBlend);
        if (mapBlend > 0.001) this._drawLodPackedTier(vp, sortedVis, 'l3', mapBlend);
        this._lastLodTag = mapBlend > 0.5 ? 'LOD3' : 'LOD2';
      } else {
        // LOD 3 (Authentic Silksong Hand-Drawn White-Outline Orthographic Game Map!)
        this._drawLodPackedTier(vp, sortedVis, 'l3', 1.0);
        this._lastLodTag = 'LOD3';
      }
    } else {
      // ---- LIVE REAL-TIME WEBGL2 SEAMLESS MULTI-ROOM RENDERER ----
      this._updateActiveLut(centerRoom);
      const swayOn = isAnimActive ? 1.0 : 0.0;
      const blurOn = isAnimActive && this.opts.blurScale > 0.02;

      // PASS 0: Union 4-Channel World Mask (fboMask) via gl.MAX!
      //   R = bgMask (open walkable cavities), G = fgMask (cavities + rock rims),
      //   B = global exterior sky field mask, A = solid black walls & enclosed indoor chambers!
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.fboMask.fbo);
      gl.viewport(0, 0, this.w, this.h);
      gl.disable(gl.DEPTH_TEST);
      gl.clearColor(0.0, 0.0, 0.0, 0.0);
      gl.clear(gl.COLOR_BUFFER_BIT);
      gl.enable(gl.BLEND);
      gl.blendEquation(gl.MAX);
      gl.blendFunc(gl.ONE, gl.ONE);
      gl.useProgram(this.progMask);
      gl.uniformMatrix4fv(this.uMask.u_vp, false, vp);
      gl.uniform1i(this.uMask.u_tex, 0);
      gl.bindVertexArray(this.emptyVao);
      for (const rc of readyLiveRooms) {
        const rm = rc.meta, mk = rc.mask;
        gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, mk.tex);
        gl.uniform4f(this.uMask.u_rect, rm.rx - mk.pad, rm.ry - mk.pad, mk.gw, mk.gh);
        gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
        this.dc++;
      }
      // Write global exterior sky field mask strictly into Channel B (never touching R, G, or A!)
      gl.colorMask(false, false, true, false);
      drawSkyField(1.0, 1.0);
      gl.colorMask(true, true, true, true);
      gl.blendEquation(gl.FUNC_ADD);

      // Clear live scene FBO to TRANSPARENT BLACK (0,0,0,0) so DST_OVER places exterior sky cleanly behind!
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.fboScene.fbo);
      gl.viewport(0, 0, this.w, this.h);
      gl.disable(gl.DEPTH_TEST);
      gl.enable(gl.BLEND);
      gl.clearColor(0.0, 0.0, 0.0, 0.0);
      gl.clear(gl.COLOR_BUFFER_BIT);

      const setupSpriteUniforms = (rc, maskMode) => {
        const rm = rc.meta, mk = rc.mask, sc = rm.rs || 1.0;
        gl.useProgram(this.progSprite);
        gl.uniformMatrix4fv(this.uSprite.u_vp, false, vp);
        gl.uniform2f(this.uSprite.u_roomOffset, rm.rx, rm.ry);
        gl.uniform1f(this.uSprite.u_roomScale, sc);
        gl.uniform1f(this.uSprite.u_time, timeSec);
        gl.uniform1f(this.uSprite.u_swayEnabled, swayOn);
        gl.uniform1f(this.uSprite.u_litEnabled, 1.0);

        gl.activeTexture(gl.TEXTURE15);
        gl.bindTexture(gl.TEXTURE_2D, mk.tex);
        gl.uniform4f(this.uSprite.u_roomMaskRect, rm.rx - mk.pad * sc, rm.ry - mk.pad * sc, mk.gw * sc, mk.gh * sc);
        gl.uniform2f(this.uSprite.u_camXY, this.cam.x, this.cam.y);
        gl.uniform1f(this.uSprite.u_camDist, this._curCamDist);
        gl.uniform1f(this.uSprite.u_maskMode, maskMode);

        const amb = this.opts.ambientBoost, ra = rm.amb;
        gl.uniform3f(this.uSprite.u_ambient,
          Math.max(0.45, amb * (0.72 + 0.45 * ra[0])),
          Math.max(0.45, amb * (0.72 + 0.45 * ra[1])),
          Math.max(0.45, amb * (0.72 + 0.45 * ra[2])));
        gl.uniform3f(this.uSprite.u_fogColor, 0.030, 0.028, 0.026);
        gl.uniform1f(this.uSprite.u_fogStrength, 0.40);

        const hlx = this.mouseWorld.active ? this.mouseWorld.x : this.cam.x;
        const hly = this.mouseWorld.active ? this.mouseWorld.y : this.cam.y;
        const hlRad = Math.max(9.5, this.cam.halfH * 0.68);
        const hl = rm.hl;
        gl.uniform4f(this.uSprite.u_heroLightPos, hlx, hly, hlRad, isAnimActive ? 1.0 : 0.0);
        gl.uniform4f(this.uSprite.u_heroLightCol, hl[0], hl[1], hl[2], hl[3] * 0.62);

        for (let i = 0; i < rc.numLights; i++) {
          const l = rc.rawLights[i];
          rc.lightPosRad[i*4]   = l[0] * sc + rm.rx;
          rc.lightPosRad[i*4+1] = l[1] * sc + rm.ry;
          rc.lightPosRad[i*4+2] = l[2] * sc;
          rc.lightPosRad[i*4+3] = l[3];
        }
        gl.uniform1i(this.uSprite.u_numLights, rc.numLights);
        gl.uniform4fv(this.uSprite.u_lightPosRad, rc.lightPosRad);
        gl.uniform4fv(this.uSprite.u_lightColInt, rc.lightColInt);
      };

      const drawStratumAcrossRooms = (runProp, maskMode) => {
        for (const rc of readyLiveRooms) {
          const runs = rc[runProp];
          if (!runs || !runs.length) continue;
          setupSpriteUniforms(rc, maskMode);
          gl.bindVertexArray(rc.vao);
          this._drawRoomRuns(rc, runs);
        }
      };

      // ---- 5-STRATA CROSS-ROOM UNIFIED DEPTH LAYERING ----
      drawStratumAcrossRooms('runsS0', 1.0);
      if (blurOn) {
        gl.disable(gl.BLEND);
        const bs = this.opts.blurScale;
        this._kawasePass(this.fboScene.tex, this.fboHalfA, 0.8 * bs);
        this._kawasePass(this.fboHalfA.tex, this.fboHalfB, 1.75 * bs);
        this._kawaseMaskPass(this.fboHalfB.tex, this.fboScene, 0.5 * bs);
        gl.enable(gl.BLEND);
      }
      drawStratumAcrossRooms('runsS1', 1.0);
      drawStratumAcrossRooms('runsS2', 1.0);
      drawStratumAcrossRooms('runsS3', 2.0);
      if (this.enabledEnts.has('npc'))  drawStratumAcrossRooms('runsNpc', 1.0);
      if (this.enabledEnts.has('mob'))  drawStratumAcrossRooms('runsMob', 1.0);
      if (this.enabledEnts.has('boss')) drawStratumAcrossRooms('runsBoss', 1.0);
      if (this.enabledEnts.has('flea')) drawStratumAcrossRooms('runsFlea', 1.0);
      drawStratumAcrossRooms('runsS4', 2.0);

      // PASS 6.5: Composite Seamless Global Sky Gradient Field BEHIND all architecture via DST_OVER!
      // Strictly blocked by fboMask.a so EVERY solid wall & enclosed interior gap stays pure #000000 black!
      gl.blendFunc(gl.ONE_MINUS_DST_ALPHA, gl.ONE);
      drawSkyField(0.0, 1.0);

      // PASS 7: World-Space Per-Room Biome Particles (masked inside open cavities)
      if (isAnimActive) {
        gl.useProgram(this.progPart);
        gl.uniformMatrix4fv(this.uPart.u_vp, false, vp);
        const pxPerUnit = (this.opts.perspective && this.cam.halfH < 180.0)
          ? (this.h * 0.5) / Math.tan(19.0 * Math.PI / 180.0)
          : (this.h / (this.cam.halfH * 2.0));
        gl.uniform1f(this.uPart.u_pxPerUnit, pxPerUnit);
        gl.uniform1f(this.uPart.u_time, timeSec);
        gl.uniform1i(this.uPart.u_roomMask, 0);
        gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_COLOR);
        gl.bindVertexArray(this.partVao);
        for (const rc of readyLiveRooms) {
          const rm = rc.meta, mk = rc.mask, sc = rm.rs || 1.0;
          const count = Math.max(36, Math.min(this.maxParticlesPerRoom, Math.floor((rm.w * rm.h) / 42)));
          gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, mk.tex);
          gl.uniform4f(this.uPart.u_roomRect, rm.rx, rm.ry, rm.w * sc, rm.h * sc);
          gl.uniform4f(this.uPart.u_roomMaskRect, rm.rx - mk.pad * sc, rm.ry - mk.pad * sc, mk.gw * sc, mk.gh * sc);
          gl.uniform1i(this.uPart.u_biomeType, rm.pt);
          gl.uniform4fv(this.uPart.u_pColor, rm.pc);
          gl.drawArrays(gl.POINTS, 0, count);
          this.dc++;
        }
      }

      // PASS 8: Quarter-Res Filmic Bloom
      gl.disable(gl.BLEND);
      gl.bindFramebuffer(gl.FRAMEBUFFER, this.fboQtrA.fbo);
      gl.viewport(0, 0, this.fboQtrA.w, this.fboQtrA.h);
      gl.useProgram(this.progBloomPre);
      gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, this.fboScene.tex);
      gl.uniform1i(this.uBloomPre.u_tex, 0);
      gl.uniform1f(this.uBloomPre.u_threshold, 0.30);
      gl.bindVertexArray(this.emptyVao);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
      this.dc++;
      this._kawasePass(this.fboQtrA.tex, this.fboQtrB, 1.20);
      this._kawasePass(this.fboQtrB.tex, this.fboQtrA, 2.30);

      // PASS 9: Final Screen Composite (Bloom + Per-Room RGB LUT + Pure-Black Exterior)
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      gl.viewport(0, 0, this.w, this.h);
      gl.useProgram(this.progPost);
      gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, this.fboScene.tex);
      gl.uniform1i(this.uPost.u_scene, 0);
      gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, this.fboQtrA.tex);
      gl.uniform1i(this.uPost.u_bloom, 1);
      gl.activeTexture(gl.TEXTURE2); gl.bindTexture(gl.TEXTURE_2D, this.lutTex);
      gl.uniform1i(this.uPost.u_lut, 2);
      gl.activeTexture(gl.TEXTURE3); gl.bindTexture(gl.TEXTURE_2D, this.fboMask.tex);
      gl.uniform1i(this.uPost.u_worldMask, 3);
      gl.uniform1f(this.uPost.u_bloomStrength, this.opts.bloomStrength);
      gl.uniform1f(this.uPost.u_useLut, 1.0);
      gl.uniform1f(this.uPost.u_saturation, this.curSat);
      gl.bindVertexArray(this.emptyVao);
      gl.drawArrays(gl.TRIANGLES, 0, 3);
      this.dc++;
      this._lastLodTag = playSeqAnims ? 'LIVE_ANIM' : 'LIVE';
    }

    this._drawOverlay2D();
  }
}
