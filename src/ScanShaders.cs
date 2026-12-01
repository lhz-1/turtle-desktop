namespace TurtleIsle {
internal static class ScanShaders {
    internal const string Vertex=@"#version 120
uniform float uExtension, uTurn, uLift, uStep, uMotion, uTurnEffort, uMouth, uWater;
varying vec2 vUv;
varying vec3 vNormal, vView;
varying float vShell;
void main() {
    vec3 p=gl_Vertex.xyz;
    float head=smoothstep(.42,.84,p.z)*(1.0-smoothstep(.25,.43,abs(p.x)));
    float leg=smoothstep(.39,.65,abs(p.x))*(1.0-smoothstep(.30,.54,p.y));
    float side=p.x>0.0?1.0:-1.0;
    float front=p.z>-.30?1.0:0.0;
    float cycle=sin(uStep+((side>0.0)==(front>0.0)?0.0:3.14159265));
    vec3 h=p-vec3(0.0,.48,.43);
    h.xz=mat2(cos(uTurn),-sin(uTurn),sin(uTurn),cos(uTurn))*h.xz;
    h.yz=mat2(cos(uLift),-sin(uLift),sin(uLift),cos(uLift))*h.yz;
    h+=vec3(0.0,.48,.43-(1.0-uExtension)*.87);
    p=mix(p,h,head);
    float amplitude=uMotion*mix(.09,.15,uWater);
    p.z+=(cycle*amplitude+uTurnEffort*side*mix(.085,.12,front)*sin(uStep))*leg;
    p.y+=(max(0.0,-cycle)*amplitude*.55+abs(uTurnEffort)*max(0.0,-cycle)*.025)*leg;
    p.x+=side*(cos(uStep+(front>0.0?0.0:3.14159))*amplitude*.4-(1.0-uExtension)*.11)*leg;
    if(p.z>1.0&&p.y<.50)p.y-=uMouth*.04;
    float tail=smoothstep(1.0,1.40,-p.z)*(1.0-smoothstep(.09,.22,abs(p.x)));
    p.x-=tail*(sin(uStep-.55)*uMotion*.025+uTurnEffort*.035);
    vShell=smoothstep(.45,.75,gl_Vertex.y)*(1.0-smoothstep(.50,.80,gl_Vertex.z));
    vUv=gl_MultiTexCoord0.xy;
    vNormal=normalize(gl_NormalMatrix*gl_Normal);
    vView=(gl_ModelViewMatrix*vec4(p,1.0)).xyz;
    gl_Position=gl_ModelViewProjectionMatrix*vec4(p,1.0);
}";
    internal const string Fragment=@"#version 120
uniform sampler2D uTexture;
uniform float uWater;
uniform float uInvertV;
varying vec2 vUv;
varying vec3 vNormal,vView;
varying float vShell;
void main() {
    vec2 uv=vec2(vUv.x,uInvertV>.5?1.0-vUv.y:vUv.y);
    vec3 c=texture2D(uTexture,uv).rgb;
    c=pow(max(c,vec3(0.0)),vec3(.90))*1.12;
    c*=mix(vec3(1.0),vec3(1.13,1.0,.91),vShell);
    vec3 n=normalize(vNormal),eye=normalize(-vView),light=normalize(vec3(-.5,.8,.5));
    float diffuse=max(0.0,dot(n,light));
    c*=.83+.26*diffuse;
    float spec=pow(max(0.0,dot(n,normalize(light+eye))),mix(22.0,48.0,uWater));
    c+=spec*mix(.005,.035,uWater)*vShell;
    gl_FragColor=vec4(c,1.0);
}";
}
}
