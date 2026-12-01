using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace TurtleIsle {
internal sealed class ScanPart : IDisposable {
    uint vertexBuffer,indexBuffer;
    internal int Material,IndexCount;
    internal ScanPart(BinaryReader reader) {
        int vertices=reader.ReadInt32();IndexCount=reader.ReadInt32();Material=reader.ReadInt32();
        byte[] packed=reader.ReadBytes(vertices*32);
        if(packed.Length!=vertices*32)throw new InvalidDataException("模型顶点数据不完整。");
        vertexBuffer=Gpu.Upload(packed,packed.Length,0x8892);
        packed=reader.ReadBytes(IndexCount*4);
        if(packed.Length!=IndexCount*4)throw new InvalidDataException("模型索引数据不完整。");
        indexBuffer=Gpu.Upload(packed,packed.Length,0x8893);
    }
    internal void Draw() {
        Gpu.BindBuffer(0x8892,vertexBuffer);Gpu.BindBuffer(0x8893,indexBuffer);
        GL.glVertexPointer(3,0x1406,32,IntPtr.Zero);GL.glNormalPointer(0x1406,32,new IntPtr(12));
        GL.glTexCoordPointer(2,0x1406,32,new IntPtr(24));
        GL.glDrawElements(GL.TRIANGLES,IndexCount,0x1405,IntPtr.Zero);
    }
    public void Dispose(){Gpu.DeleteBuffers(1,ref vertexBuffer);Gpu.DeleteBuffers(1,ref indexBuffer);}
}
internal sealed class ScanModel : IDisposable {
    readonly List<ScanPart> parts=new List<ScanPart>();
    readonly uint[] textures=new uint[3];
    readonly uint program;
    readonly int[] uniforms=new int[10];
    internal bool InvertV;
    internal int Triangles {get {int n=0;foreach(ScanPart p in parts)n+=p.IndexCount/3;return n;}}
    internal ScanModel() {
        program=Gpu.Program(ScanShaders.Vertex,ScanShaders.Fragment);
        string[] names={"uExtension","uTurn","uLift","uStep","uMotion","uTurnEffort","uMouth","uWater","uTexture","uInvertV"};
        for(int i=0;i<names.Length;i++)uniforms[i]=Gpu.Uniform(program,names[i]);
        using(Stream stream=Asset("reeves.tmesh"))using(BinaryReader r=new BinaryReader(stream)) {
            if(r.ReadUInt32()!=0x32525554)throw new InvalidDataException("模型文件格式不正确。");
            int count=r.ReadInt32();for(int i=0;i<count;i++)parts.Add(new ScanPart(r));
        }
        for(int i=0;i<3;i++)textures[i]=LoadTexture("reeves-"+i+".jpg");
    }
    static Stream Asset(string name) {
        string file=Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets"),name);
        if(!File.Exists(file))throw new FileNotFoundException("缺少运行资源，请完整解压程序包："+name);
        return File.OpenRead(file);
    }
    static uint LoadTexture(string name) {
        uint texture;GL.glGenTextures(1,out texture);GL.glBindTexture(0xDE1,texture);
        using(Stream stream=Asset(name))using(Bitmap source=new Bitmap(stream))
        using(Bitmap bitmap=new Bitmap(source.Width,source.Height,PixelFormat.Format24bppRgb)) {
            using(Graphics g=Graphics.FromImage(bitmap))g.DrawImageUnscaled(source,0,0);
            bitmap.RotateFlip(RotateFlipType.RotateNoneFlipY);
            BitmapData data=bitmap.LockBits(new Rectangle(0,0,bitmap.Width,bitmap.Height),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
            GL.glTexImage2D(0xDE1,0,0x8051,bitmap.Width,bitmap.Height,0,0x80E0,0x1401,data.Scan0);bitmap.UnlockBits(data);
        }
        GL.glTexParameteri(0xDE1,0x2801,0x2601);GL.glTexParameteri(0xDE1,0x2800,0x2601);
        if(Gpu.GenerateMipmap!=null){Gpu.GenerateMipmap(0xDE1);GL.glTexParameteri(0xDE1,0x2801,0x2703);}
        GL.glTexParameteri(0xDE1,0x2802,0x812F);GL.glTexParameteri(0xDE1,0x2803,0x812F);
        return texture;
    }
    internal void Draw(Brain b,double time) {
        double immersion=(1-Geo.Smooth(.04,.26,b.Ground))*.12;
        GL.glPushMatrix();GL.glTranslated(b.Position.X,b.Ground+.015-immersion,b.Position.Z);
        GL.glRotated(b.Heading*180/Math.PI,0,1,0);GL.glScaled(.72,.72,.72);
        GL.glRotated(b.Pitch,1,0,0);GL.glRotated(Math.Sin(b.WalkPhase*2)*b.Motion*.55-b.TurnEffort*.65,0,0,1);
        GL.glTranslated(0,Math.Sin(time*1.65)*.004+Math.Sin(b.WalkPhase*2)*b.Motion*.006,0);
        Gpu.UseProgram(program);SetPose(b);
        GL.glEnable(0xDE1);GL.glColor4f(1,1,1,1);
        GL.glEnableClientState(0x8074);GL.glEnableClientState(0x8075);GL.glEnableClientState(0x8078);
        foreach(ScanPart part in parts) {GL.glBindTexture(0xDE1,textures[part.Material]);part.Draw();}
        GL.glDisableClientState(0x8074);GL.glDisableClientState(0x8075);GL.glDisableClientState(0x8078);
        Gpu.BindBuffer(0x8892,0);Gpu.BindBuffer(0x8893,0);
        GL.glDisable(0xDE1);Gpu.UseProgram(0);GL.glPopMatrix();
    }
    void SetPose(Brain b) {
        Gpu.Uniform1f(uniforms[0],(float)b.Extension);Gpu.Uniform1f(uniforms[1],(float)b.HeadTurn);
        Gpu.Uniform1f(uniforms[2],(float)b.LookPitch);Gpu.Uniform1f(uniforms[3],(float)b.WalkPhase);
        Gpu.Uniform1f(uniforms[4],(float)b.Motion);Gpu.Uniform1f(uniforms[5],(float)b.TurnEffort);
        Gpu.Uniform1f(uniforms[6],(float)b.Mouth);Gpu.Uniform1f(uniforms[7],b.InWater?1:0);Gpu.Uniform1i(uniforms[8],0);
        Gpu.Uniform1f(uniforms[9],InvertV?1:0);
    }
    public void Dispose() {
        foreach(ScanPart p in parts)p.Dispose();for(int i=0;i<textures.Length;i++)GL.glDeleteTextures(1,ref textures[i]);
        Gpu.DeleteProgram(program);
    }
}
}
