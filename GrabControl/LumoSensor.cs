using Lumo_sensor;
using System.Runtime.InteropServices;
using System.Text;

public class LumoSensor : IDisposable
{
    private IntPtr _handle = IntPtr.Zero;

    public void Init(double frameRate, double expTime,  string licensePath = "")
    {
        Check(LumoNative.SI_Load(licensePath), "SI_Load");
        Check(LumoNative.SI_Open(1, out _handle), "SI_Open");
        Check(LumoNative.SI_Command(_handle, "Initialize"), "Initialize");
        Check(LumoNative.SI_SetFloat(_handle, "Camera.FrameRate", frameRate), "Camera.FrameRate");
        Check(LumoNative.SI_SetFloat(_handle, "Camera.ExposureTime", expTime), "Camera.ExposureTime");



    }

    /// <summary>
    /// 查询一帧图像的尺寸信息（samples / bands / frameSize）。
    /// </summary>
    public (int Samples, int Bands, long FrameSizeBytes) QueryImageInfo()
    {
        Check(LumoNative.SI_GetInt(_handle, "Camera.Image.Width", out long samples), "Get Width");
        Check(LumoNative.SI_GetInt(_handle, "Camera.Image.Height", out long height), "Get height");
        Check(LumoNative.SI_GetInt(_handle, "Camera.Image.SizeBytes", out long sizeBytes), "Get SizeBytes");

        return ((int)samples, (int)height, sizeBytes);
    }

    public byte[] GrabOne(int timeoutMs = 5000)
    {
        // 一帧多大
        Check(LumoNative.SI_GetInt(_handle, "Camera.Image.SizeBytes", out long size), "Get frame size");

        // 申请 buffer
        Check(LumoNative.SI_CreateBuffer(_handle, size, out var buf), "CreateBuffer");

        try
        {
            // 开始采集
            Check(LumoNative.SI_Command(_handle, "Acquisition.Start"), "Acquisition.Start");

            long actual = size;
            long frameNo = 0;
            Check(LumoNative.SI_Wait(_handle, buf, ref actual, ref frameNo, timeoutMs), "SI_Wait");

            // 拷出
            var data = new byte[actual];
            Marshal.Copy(buf, data, 0, (int)actual);

            // 停止
            Check(LumoNative.SI_Command(_handle, "Acquisition.Stop"), "Acquisition.Stop");

            return data;
        }
        finally
        {
            LumoNative.SI_DisposeBuffer(_handle, buf);
        }
    }

    /// <summary>
    /// 连续采集多帧，写成一个 BIL 的 raw 文件，并自动生成 ENVI hdr。
    /// lines = 采集的帧数
    /// </summary>
    public void GrabCubeToFile(int lines, string rawPath, string hdrPath, int timeoutMs = 5000)
    {
        if (lines <= 0) throw new ArgumentOutOfRangeException(nameof(lines));

        var info = QueryImageInfo();
        Console.WriteLine($"Image info: samples={info.Samples}, bands={info.Bands}, frameSize={info.FrameSizeBytes} bytes");

        // 分配native buffer
        Check(LumoNative.SI_CreateBuffer(_handle, info.FrameSizeBytes, out var buf), "CreateBuffer");

        // 复用一个托管缓冲区
        var managed = new byte[info.FrameSizeBytes];

        try
        {
            using var fs = new FileStream(rawPath, FileMode.Create, FileAccess.Write, FileShare.Read);

            // 开始采集
            Check(LumoNative.SI_Command(_handle, "Acquisition.Start"), "Acquisition.Start");

            long frameSize = info.FrameSizeBytes;
            long frameNo = 0;

            for (int i = 0; i < lines; i++)
            {
                frameSize = info.FrameSizeBytes; // 重置期望大小
                Check(LumoNative.SI_Wait(_handle, buf, ref frameSize, ref frameNo, timeoutMs), "SI_Wait");

                if (frameSize != info.FrameSizeBytes)
                    throw new Exception($"Frame {i}: size mismatch, expected {info.FrameSizeBytes}, got {frameSize}");

                Marshal.Copy(buf, managed, 0, (int)frameSize);
                fs.Write(managed, 0, (int)frameSize);

                Console.WriteLine($"Frame {i + 1}/{lines}  (No = {frameNo})");
            }

            // 停止采集
            Check(LumoNative.SI_Command(_handle, "Acquisition.Stop"), "Acquisition.Stop");
        }
        finally
        {
            LumoNative.SI_DisposeBuffer(_handle, buf);
        }

        // 生成 ENVI hdr
        WriteEnviHeader(hdrPath, info.Samples, lines, info.Bands);
    }

    /// <summary>
    /// 生成 ENVI 格式的 hdr 文件，interleave 固定 BIL，data type = 12 (uint16)。
    /// </summary>
    private static void WriteEnviHeader(string hdrPath, int samples, int lines, int bands)
    {
        using var sw = new StreamWriter(hdrPath, false, Encoding.ASCII);

        sw.WriteLine("ENVI");
        sw.WriteLine("description = {Lumo FX10 capture}");
        sw.WriteLine($"samples = {samples}");
        sw.WriteLine($"lines   = {lines}");
        sw.WriteLine($"bands   = {bands}");
        sw.WriteLine("header offset = 0");
        sw.WriteLine("file type = ENVI Standard");
        sw.WriteLine("data type = 12");   
        sw.WriteLine("interleave = bil"); 
        sw.WriteLine("byte order = 0");  

    }

    public void Dispose()
    {
        if (_handle != IntPtr.Zero)
        {
            LumoNative.SI_Close(_handle);
            _handle = IntPtr.Zero;
        }
        LumoNative.SI_Unload();
    }

    private static void Check(int err, string name)
    {
        if (err != 0)
        {
            var p = LumoNative.SI_GetErrorString(err);
            var msg = p != IntPtr.Zero ? Marshal.PtrToStringUni(p) : "";
            throw new Exception($"{name} failed: {err} {msg}");
        }
    }
}
