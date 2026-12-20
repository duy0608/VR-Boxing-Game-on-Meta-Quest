Shader "VRBoxing/BoxingModel"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Diffuse", 2D) = "white" {}
        _Sheen ("Sheen", Range(0,1)) = .2
        _Surface ("Surface", Float) = 0
        _Fighters ("Fighter positions", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 world : TEXCOORD1;
                float2 uv : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            half _Sheen;
            float _Surface;
            float4 _Fighters;
            sampler2D _MainTex;
            float4 _MainTex_ST;

            Varyings Vert(Vertex input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normal = normalize(input.normal);
                half3 view = normalize(UnityWorldSpaceViewDir(input.world));
                half3 light = half3(-.40, .76, -.51);
                half diffuse = saturate(dot(normal, light));
                half3 reflection = normalize(light + view);
                half shine = pow(saturate(dot(normal, reflection)), 24) * _Sheen;
                half rim = 1 - saturate(dot(view, normal));
                fixed3 albedo = tex2D(_MainTex, input.uv).rgb * _Color.rgb;
                float3 p = input.world;
                if (_Surface == 1)
                {
                    // Wall bays and indirect light from the two coloured corners.
                    float u = abs(normal.x) > .6 ? p.z - .5 : p.x;
                    float bay = abs(frac(u / 2.4 + .5) - .5) * 2.4;
                    float height = p.y;
                    half3 accent = lerp(half3(.07,.54,1),half3(1,.21,.1),smoothstep(-1,1,u));
                    half3 wall = albedo * (.34 + .32 * smoothstep(-.4,3.5,height));
                    wall *= .9 + .1 * smoothstep(.06,.1,abs(frac(u*2)-.5));
                    wall += half3(.12,.16,.23) * exp(-2*bay*bay) * smoothstep(.4,3.6,height);
                    wall *= 1 - .6 * smoothstep(1.09,1.12,bay);
                    wall *= 1 - .52 * step(height,.52);
                    float stripe = abs(height - .60);
                    wall += accent * (.64 * (1-smoothstep(.022,.04,stripe)) + .17*exp(-6*stripe));
                    float strip = max(bay-.78, abs(height-3.44)-.034);
                    wall += half3(.76,.88,1) * (.76 * (1-smoothstep(0,.018,strip)) + .2*exp(-6*max(0,strip)));
                    float bar = max(abs(bay-1.01)-.017,abs(height-1.92)-.74);
                    wall += accent * (.76 * (1-smoothstep(0,.016,bar)) + .19*exp(-10*max(0,bar)));
                    return fixed4(wall,1);
                }
                if (_Surface == 2)
                {
                    float radius = length(p.xz-float2(0,.5));
                    float2 offset = p.xz - _Fighters.xy;
                    float2 other = p.xz - _Fighters.zw;
                    float ao = exp(-6*dot(offset,offset)) + exp(-6*dot(other,other));
                    float ringMark = 1-smoothstep(.008,.014,abs(radius-.83));
                    half3 mat = lerp(albedo,half3(.57,.67,.76),ringMark*.55);
                    return fixed4(mat*(1.15-.37*smoothstep(.3,2.5,radius)) * (1-.53*saturate(ao)),1);
                }
                if (_Surface == 3) return fixed4(.88,.94,1,1);
                half edge = rim * rim;
                half3 fillLight = lerp(half3(.16,.37,.68), half3(.72,.22,.13),saturate(normal.x*.9+.5));
                half3 lighting = half3(.41,.45,.53) + diffuse * half3(.58,.56,.50);
                lighting += .15 * saturate(normal.y);
                return fixed4(albedo * lighting + shine + edge * (.04 + .32*fillLight), 1);
            }
            ENDCG
        }
    }
}
