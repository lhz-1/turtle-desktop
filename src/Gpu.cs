using System;
using System.Runtime.InteropServices;
using System.Text;

namespace TurtleIsle {
internal static class Gpu {
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate uint CreateObject(uint kind);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate uint CreateProgram();
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate void Source(uint shader,int count,[MarshalAs(UnmanagedType.LPArray,ArraySubType=UnmanagedType.LPStr)]string[] text,IntPtr lengths);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate void ObjectAction(uint obj);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate void ObjectPair(uint a,uint b);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate void Query(uint obj,uint name,out int value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate void Info(uint obj,int capacity,out int length,StringBuilder log);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate int Location(uint program,string name);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate void FloatValue(int location,float value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate void IntValue(int location,int value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate void Generate(int count,out uint buffer);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate void Delete(int count,ref uint buffer);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate void BufferUpload(uint target,IntPtr size,IntPtr data,uint usage);
    internal static CreateObject CreateShader;
    internal static CreateProgram NewProgram;
    internal static Source ShaderSource;
    internal static ObjectAction CompileShader,LinkProgram,UseProgram,DeleteShader,DeleteProgram;
    internal static ObjectAction GenerateMipmap;
    internal static ObjectPair AttachShader,BindBuffer;
    internal static Query ShaderStatus,ProgramStatus;
    internal static Info ShaderLog,ProgramLog;
    internal static Location Uniform;
    internal static FloatValue Uniform1f;
    internal static IntValue Uniform1i;
    internal static Generate GenBuffers;
    internal static Delete DeleteBuffers;
    internal static BufferUpload BufferData;
    static T Load<T>(string name) where T:class {
        IntPtr address=GL.wglGetProcAddress(name);
        if(address==IntPtr.Zero||address.ToInt64()<4)throw new InvalidOperationException("显卡驱动缺少 "+name+"，请确认支持 OpenGL 2.1。");
        return Marshal.GetDelegateForFunctionPointer(address,typeof(T)) as T;
    }
    internal static void Initialize() {
        CreateShader=Load<CreateObject>("glCreateShader");NewProgram=Load<CreateProgram>("glCreateProgram");
        ShaderSource=Load<Source>("glShaderSource");CompileShader=Load<ObjectAction>("glCompileShader");
        LinkProgram=Load<ObjectAction>("glLinkProgram");UseProgram=Load<ObjectAction>("glUseProgram");
        DeleteShader=Load<ObjectAction>("glDeleteShader");DeleteProgram=Load<ObjectAction>("glDeleteProgram");
        AttachShader=Load<ObjectPair>("glAttachShader");ShaderStatus=Load<Query>("glGetShaderiv");ProgramStatus=Load<Query>("glGetProgramiv");
        ShaderLog=Load<Info>("glGetShaderInfoLog");ProgramLog=Load<Info>("glGetProgramInfoLog");
        Uniform=Load<Location>("glGetUniformLocation");Uniform1f=Load<FloatValue>("glUniform1f");Uniform1i=Load<IntValue>("glUniform1i");
        GenBuffers=Load<Generate>("glGenBuffers");DeleteBuffers=Load<Delete>("glDeleteBuffers");
        BindBuffer=Load<ObjectPair>("glBindBuffer");BufferData=Load<BufferUpload>("glBufferData");
        IntPtr mip=GL.wglGetProcAddress("glGenerateMipmap");
        if(mip!=IntPtr.Zero&&mip.ToInt64()>3)GenerateMipmap=Marshal.GetDelegateForFunctionPointer(mip,typeof(ObjectAction)) as ObjectAction;
    }
    internal static uint Program(string vertex,string fragment) {
        uint v=Shader(0x8B31,vertex),f=Shader(0x8B30,fragment),program=NewProgram();
        AttachShader(program,v);AttachShader(program,f);LinkProgram(program);
        DeleteShader(v);DeleteShader(f);int status;ProgramStatus(program,0x8B82,out status);
        if(status==0){StringBuilder log=new StringBuilder(4096);int n;ProgramLog(program,4096,out n,log);throw new InvalidOperationException("着色器链接失败："+log);}
        return program;
    }
    static uint Shader(uint kind,string code) {
        uint shader=CreateShader(kind);ShaderSource(shader,1,new string[]{code},IntPtr.Zero);CompileShader(shader);
        int status;ShaderStatus(shader,0x8B81,out status);
        if(status==0){StringBuilder log=new StringBuilder(4096);int n;ShaderLog(shader,4096,out n,log);throw new InvalidOperationException("着色器编译失败："+log);}
        return shader;
    }
    internal static uint Upload(Array data,int bytes,uint target) {
        uint buffer;GenBuffers(1,out buffer);BindBuffer(target,buffer);
        GCHandle pin=GCHandle.Alloc(data,GCHandleType.Pinned);
        try{BufferData(target,new IntPtr(bytes),pin.AddrOfPinnedObject(),0x88E4);}finally{pin.Free();}
        BindBuffer(target,0);return buffer;
    }
}
}
