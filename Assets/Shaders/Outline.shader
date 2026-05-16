Shader "Custom/Outline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Main texture Tint", Color) = (1,1,1,1)

        [Header(General Settings)]
        [MaterialToggle] _OutlineEnabled ("Outline Enabled", Float) = 1
        [MaterialToggle] _ConnectedAlpha ("Connected Alpha", Float) = 0
        [HideInInspector] _AlphaThreshold ("Alpha clean", Range (0, 1)) = 0
        _Thickness ("Width (Max recommended 100)", Float) = 10
        [KeywordEnum(Solid, Gradient, Image)] _OutlineMode("Outline mode", Float) = 0
        [KeywordEnum(Contour, Frame)] _OutlineShape("Outline shape", Float) = 0
        [KeywordEnum(Inside under sprite, Inside over sprite, Outside)] _OutlinePosition("Outline Position (Frame Only)", Float) = 0

        [Header(Solid Settings)]
        _SolidOutline ("Outline Color Base", Color) = (1,1,1,1)

        [Header(Gradient Settings)]
        _GradientOutline1 ("Outline Color 1", Color) = (1,1,1,1)
        _GradientOutline2 ("Outline Color 2", Color) = (1,1,1,1)
        _Weight ("Weight", Range (0, 1)) = 0.5
        _Angle ("Gradient Angle (General gradient Only)", Float) = 45

        [Header(Image Settings)]
        _FrameTex ("Frame Texture", 2D) = "white" {}
        _ImageOutline ("Outline Color Base", Color) = (1,1,1,1)
        [KeywordEnum(Stretch, Tile)] _TileMode("Frame mode", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ PIXELSNAP_ON
            #pragma exclude_renderers d3d11_9x

            #include "UnityCG.cginc"

            // ---------- 샘플 수 설정 ----------
            // 성능과 품질 트레이드오프: 16이면 대부분 충분, 필요 시 24~32로 올릴 것
            #define OUTLINE_SAMPLES 16

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            float4 _Color;
            float _Thickness;
            float _OutlineEnabled;
            float _ConnectedAlpha;
            float _OutlineShape;
            float _OutlinePosition;
            float _OutlineMode;

            float4 _SolidOutline;

            float4 _GradientOutline1;
            float4 _GradientOutline2;
            float _Weight;
            float _AlphaThreshold;
            float _Angle;

            float4 _ImageOutline;
            float _TileMode;

            sampler2D _MainTex;
            sampler2D _AlphaTex;
            float _AlphaSplitEnabled;
            float4 _MainTex_TexelSize;

            sampler2D _FrameTex;
            float4 _FrameTex_TexelSize;
            float4 _FrameTex_ST;

            // ---------- 미리 계산된 sin/cos 테이블 (컴파일 타임 상수) ----------
            // OUTLINE_SAMPLES=16 기준, 22.5도 간격
            // 변경 시 아래 테이블도 갱신 필요
            static const float2 _SampleDirs[OUTLINE_SAMPLES] =
            {
                float2( 1.00000,  0.00000), // 0
                float2( 0.92388,  0.38268), // 22.5
                float2( 0.70711,  0.70711), // 45
                float2( 0.38268,  0.92388), // 67.5
                float2( 0.00000,  1.00000), // 90
                float2(-0.38268,  0.92388), // 112.5
                float2(-0.70711,  0.70711), // 135
                float2(-0.92388,  0.38268), // 157.5
                float2(-1.00000,  0.00000), // 180
                float2(-0.92388, -0.38268), // 202.5
                float2(-0.70711, -0.70711), // 225
                float2(-0.38268, -0.92388), // 247.5
                float2( 0.00000, -1.00000), // 270
                float2( 0.38268, -0.92388), // 292.5
                float2( 0.70711, -0.70711), // 315
                float2( 0.92388, -0.38268), // 337.5
            };

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color;
                #ifdef PIXELSNAP_ON
                OUT.vertex = UnityPixelSnap(OUT.vertex);
                #endif
                return OUT;
            }

            // ---------- 텍스처 샘플링 ----------
            // Outside/Contour 모드일 때는 thickness만큼 UV를 스케일링해서
            // 원본 스프라이트가 축소된 영역에 그려지도록 함
            float4 SampleSprite(float2 uv)
            {
                float2 offsets;
                if ((_OutlinePosition != 2 && _OutlineShape == 1) || _OutlineEnabled == 0)
                {
                    offsets = float2(0, 0);
                }
                else
                {
                    offsets = float2(_Thickness * 2, _Thickness * 2);
                }

                float2 bigsize = float2(_MainTex_TexelSize.z, _MainTex_TexelSize.w);
                float2 smallsize = bigsize - offsets;

                float2 uv_changed = uv * bigsize / smallsize - 0.5 * offsets / smallsize;

                if (any(uv_changed < 0) || any(uv_changed > 1))
                    return float4(0, 0, 0, 0);

                float4 color = tex2Dlod(_MainTex, float4(uv_changed, 0, 0));

#if UNITY_TEXTURE_ALPHASPLIT_ALLOWED
                if (_AlphaSplitEnabled)
                    color.a = tex2Dlod(_AlphaTex, float4(uv, 0, 0)).r;
#endif
                return color;
            }

            // ---------- 아웃라인 판정 ----------
            // ifZero=true:  주변에 투명 픽셀이 alphaCount개 이상이면 outline (inside 용)
            // ifZero=false: 주변에 불투명 픽셀이 하나라도 있으면 outline (outside 용)
            bool CheckOutline(float2 uv, bool ifZero)
            {
                float thicknessX = _Thickness / _MainTex_TexelSize.z;
                float thicknessY = _Thickness / _MainTex_TexelSize.w;
                float alphaThreshold = _AlphaThreshold / 10.0;
                float alphaCount = _AlphaThreshold * 10.0;
                float alphaCounter = 0;

                [unroll(OUTLINE_SAMPLES)]
                for (int i = 0; i < OUTLINE_SAMPLES; i++)
                {
                    float2 offset = float2(thicknessX * _SampleDirs[i].x,
                                           thicknessY * _SampleDirs[i].y);
                    float a = SampleSprite(uv + offset).a;

                    if (ifZero)
                    {
                        if (a == 0)
                        {
                            alphaCounter++;
                            if (alphaCounter >= alphaCount)
                                return true;
                        }
                    }
                    else
                    {
                        if (a > alphaThreshold)
                            return true;
                    }
                }
                return false;
            }

            // ---------- 그라디언트 색상 계산 ----------
            float4 CalcGradientColor(float2 texcoord)
            {
                float angle = fmod(_Angle, 360.0) * (2.0 * 3.14159265 / 360.0);
                float cosA = cos(angle);
                float sinA = sin(angle);

                float ratio1 = (0.5 - texcoord.x) * cosA + (0.5 - texcoord.y) * sinA + 0.5;
                float ratio2 = (texcoord.x - 0.5) * cosA + (texcoord.y - 0.5) * sinA + 0.5;
                ratio1 *= 2.0 * _Weight;
                ratio2 *= 2.0 * (1.0 - _Weight);

                float4 g1 = _GradientOutline1;
                float4 g2 = _GradientOutline2;

                if (_ConnectedAlpha != 0)
                {
                    g1.a *= _Color.a;
                    g2.a *= _Color.a;
                }
                g1.rgb *= g1.a;
                g2.rgb *= g2.a;

                return g1 * ratio1 + g2 * ratio2;
            }

            // ---------- 프레임 그라디언트 색상 계산 ----------
            float4 CalcFrameGradientColor(float2 texcoord, float thicknessX, float thicknessY)
            {
                float x = texcoord.x;
                float y = texcoord.y;
                float ratio1 = 0;
                float ratio2 = 0;

                // 프레임의 어느 변에 있는지에 따라 gradient 비율 결정
                float crossA = y * thicknessX - x * thicknessY;
                float crossB = y * thicknessX + x * thicknessY;

                if (crossA > 0 && crossB < thicknessX && x < 0.5)
                {
                    // 좌변
                    ratio1 = 1.0 - x / thicknessX;
                    ratio2 = x / thicknessX;
                }
                else if (crossA < 0 && crossB < thicknessY && y < 0.5)
                {
                    // 하변
                    ratio1 = 1.0 - y / thicknessY;
                    ratio2 = y / thicknessY;
                }
                else if (crossA - thicknessX + thicknessY < 0 && crossB > thicknessY && x > 0.5)
                {
                    // 우변
                    ratio1 = (x - 1.0) / thicknessX + 1.0;
                    ratio2 = -(x - 1.0) / thicknessX;
                }
                else if (crossA - thicknessX + thicknessY > 0 && crossB > thicknessX && y > 0.5)
                {
                    // 상변
                    ratio1 = (y - 1.0) / thicknessY + 1.0;
                    ratio2 = -(y - 1.0) / thicknessY;
                }

                ratio1 *= 2.0 * _Weight;
                ratio2 *= 2.0 * (1.0 - _Weight);

                float4 g1 = _GradientOutline1;
                float4 g2 = _GradientOutline2;

                if (_ConnectedAlpha != 0)
                {
                    g1.a *= _Color.a;
                    g2.a *= _Color.a;
                }
                g1.rgb *= g1.a;
                g2.rgb *= g2.a;

                return g1 * ratio1 + g2 * ratio2;
            }

            // ---------- Fragment Shader ----------
            fixed4 frag(v2f IN) : SV_Target
            {
                float thicknessX = _Thickness / _MainTex_TexelSize.z;
                float thicknessY = _Thickness / _MainTex_TexelSize.w;

                float4 c = SampleSprite(IN.texcoord) * IN.color;
                c.rgb *= c.a;

                // 아웃라인 비활성화
                if (_OutlineEnabled == 0 || _Thickness <= 0)
                    return c;

                // 프레임 영역 판정 (테두리에서 thickness 이내인지)
                bool inFrameEdge = IN.texcoord.y + thicknessY > 1 ||
                                   IN.texcoord.y - thicknessY < 0 ||
                                   IN.texcoord.x + thicknessX > 1 ||
                                   IN.texcoord.x - thicknessX < 0;

                // ===== Frame 모드 =====
                if (_OutlineShape == 1)
                {
                    if (inFrameEdge)
                    {
                        float4 outlineC = float4(0, 0, 0, 1);

                        if (_OutlineMode == 0) // Solid
                        {
                            outlineC = _SolidOutline;
                            if (_ConnectedAlpha != 0)
                                outlineC.a *= _Color.a;
                            outlineC.rgb *= outlineC.a;
                        }
                        else if (_OutlineMode == 1) // Gradient
                        {
                            outlineC = CalcFrameGradientColor(IN.texcoord, thicknessX, thicknessY);
                        }
                        else // Image
                        {
                            float2 frame_coord = IN.texcoord;
                            if (_TileMode == 1)
                            {
                                frame_coord = float2(
                                    frac(_FrameTex_ST.x * IN.texcoord.x * _MainTex_TexelSize.z / _FrameTex_TexelSize.z - _FrameTex_ST.z),
                                    frac(_FrameTex_ST.y * IN.texcoord.y * _MainTex_TexelSize.w / _FrameTex_TexelSize.w - _FrameTex_ST.w)
                                );
                            }
                            float4 frameTex = tex2Dlod(_FrameTex, float4(frame_coord, 0, 0));
                            frameTex.rgb *= frameTex.a;
                            outlineC = _ImageOutline;
                            outlineC.rgb *= frameTex.rgb;
                            outlineC.a *= frameTex.a;
                            if (_ConnectedAlpha != 0)
                                outlineC.a *= _Color.a;
                            outlineC.rgb *= outlineC.a;
                        }

                        // Inside under sprite: 스프라이트가 있으면 스프라이트 우선
                        if (_OutlinePosition == 0 && c.a != 0)
                            return c;
                        else
                            return outlineC;
                    }
                    else
                    {
                        return c;
                    }
                }

                // ===== Contour 모드 =====
                // 현재 픽셀이 투명이고, 주변에 불투명이 있으면 → 아웃라인
                if (c.a == 0 && CheckOutline(IN.texcoord, false))
                {
                    float4 outlineC = float4(0, 0, 0, 1);

                    if (_OutlineMode == 0) // Solid
                    {
                        outlineC = _SolidOutline;
                        if (_ConnectedAlpha != 0)
                            outlineC.a *= _Color.a;
                        outlineC.rgb *= outlineC.a;
                    }
                    else if (_OutlineMode == 1) // Gradient
                    {
                        outlineC = CalcGradientColor(IN.texcoord);
                    }
                    else // Image
                    {
                        float2 frame_coord = IN.texcoord;
                        if (_TileMode == 1)
                        {
                            frame_coord = float2(
                                frac(_FrameTex_ST.x * IN.texcoord.x * _MainTex_TexelSize.z / _FrameTex_TexelSize.z - _FrameTex_ST.z),
                                frac(_FrameTex_ST.y * IN.texcoord.y * _MainTex_TexelSize.w / _FrameTex_TexelSize.w - _FrameTex_ST.w)
                            );
                        }
                        float4 frameTex = tex2Dlod(_FrameTex, float4(frame_coord, 0, 0));
                        frameTex.rgb *= frameTex.a;
                        outlineC = _ImageOutline;
                        outlineC.rgb *= frameTex.rgb;
                        outlineC.a *= frameTex.a;
                        if (_ConnectedAlpha != 0)
                            outlineC.a *= _Color.a;
                        outlineC.rgb *= outlineC.a;
                    }

                    return outlineC;
                }

                return c;
            }
        ENDCG
        }
    }
}
