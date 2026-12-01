namespace TurtleIsle {
internal static class HabitatShaders {
    internal const string Vertex=@"#version 120
varying vec3 vPosition,vNormal,vView;
varying vec4 vColor;
void main() {
    vPosition=gl_Vertex.xyz;
    vNormal=normalize(gl_NormalMatrix*gl_Normal);
    vView=(gl_ModelViewMatrix*gl_Vertex).xyz;
    vColor=gl_Color;
    gl_Position=gl_ModelViewProjectionMatrix*gl_Vertex;
}";
    internal const string Fragment=@"#version 120
uniform float uMaterial,uTime;
varying vec3 vPosition,vNormal,vView;
varying vec4 vColor;
float hash(vec3 p){return fract(sin(dot(p,vec3(127.1,311.7,74.7)))*43758.5453);}
float noise(vec3 p){
    vec3 i=floor(p),f=fract(p);f=f*f*(3.0-2.0*f);
    return mix(mix(mix(hash(i),hash(i+vec3(1,0,0)),f.x),mix(hash(i+vec3(0,1,0)),hash(i+vec3(1,1,0)),f.x),f.y),
        mix(mix(hash(i+vec3(0,0,1)),hash(i+vec3(1,0,1)),f.x),mix(hash(i+vec3(0,1,1)),hash(i+vec3(1,1,1)),f.x),f.y),f.z);
}
void main(){
    vec3 p=vPosition,n=normalize(vNormal),eye=normalize(-vView);
    vec3 light=normalize(vec3(-.5,.8,.5)),base=vColor.rgb;
    float alpha=vColor.a;
    float coarse=noise(p*3.8),fine=noise(p*83.0);
    if(uMaterial>.5&&uMaterial<1.5){
        float vein=smoothstep(.76,.82,noise(p*vec3(6.0,23.0,5.0)));
        base=mix(vec3(.43,.415,.355),vec3(.58,.555,.48),coarse);
        base+=vec3(.065,.06,.045)*vein+(fine-.5)*.14;
        float moss=smoothstep(.63,.84,noise(p*4.7))*smoothstep(.24,.40,p.y);
        base=mix(base,vec3(.25,.32,.16),moss*.75);
        base*=p.y<.08?.64:1.0;
    }else if(uMaterial<.5){
        base*=.89+.14*coarse+.10*fine;
    }
    if(uMaterial>2.5){
        float wave=sin(p.x*5.0+uTime*.7)*.027+sin(p.z*7.0-uTime*.6)*.018;
        n=normalize(n+vec3(wave,0.0,wave*.7));
        float fresnel=pow(1.0-max(dot(n,eye),0.0),3.0);
        float glint=pow(max(dot(n,normalize(light+eye)),0.0),110.0);
        base=mix(vec3(.22,.50,.45),vec3(.79,.87,.79),.10+fresnel*.55)+glint*.35;
        alpha=.31+fresnel*.16;
        float caustic=pow(max(0.0,sin(p.x*9.0+p.z*4.0+uTime*.5)*sin(p.z*11.0-p.x*3.0-uTime*.4)),10.0);
        base+=caustic*.15;
    }else {
        float diffuse=max(0.0,dot(n,light));
        base*=.61+.58*diffuse;
        base+=pow(max(dot(n,normalize(light+eye)),0.0),18.0)*.025;
    }
    gl_FragColor=vec4(base,alpha);
}";
}
}
