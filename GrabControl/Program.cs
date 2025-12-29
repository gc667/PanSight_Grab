using System;

internal class Program
{
    static void Main(string[] args)
    {
        try
        {
            using var cam = new LumoSensor();
            cam.Init(frameRate: 50.0, expTime: 9.0);                         // SI_Load + SI_Open + Initialize
            int lines = 100;
            //var frame = cam.GrabOne();          // 单帧
            var rawPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fx10.raw");
            var hdrPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fx10.hdr");

            cam.GrabCubeToFile(lines, rawPath, hdrPath);
            //File.WriteAllBytes(outPath, frame);

            //Console.WriteLine("采集完成，已保存到: " + outPath);
        }
        catch (Exception ex)
        {
            Console.WriteLine("运行失败：");
            Console.WriteLine(ex.ToString());
        }

        Console.WriteLine("按任意键退出...");
        Console.ReadKey();
    }
}