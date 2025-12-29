using System;
using System.Runtime.InteropServices;

namespace Lumo_sensor
{
    internal static class LumoNative
    {
        private const string Dll = "SpecSensor.dll";

        //[DllImport(Dll)]
        //public static extern int SI_SYTEM();

        [DllImport(Dll, CharSet = CharSet.Unicode)]
        public static extern int SI_Load(string licensePath);

        [DllImport(Dll)]
        public static extern int SI_Unload();

        [DllImport(Dll)]
        public static extern int SI_Open(int deviceIndex, out IntPtr handle);

        [DllImport(Dll)]
        public static extern int SI_Close(IntPtr handle);

        [DllImport(Dll, CharSet = CharSet.Unicode)]
        public static extern int SI_GetInt(IntPtr handle, string feature, out long value);

        [DllImport(Dll, CharSet = CharSet.Unicode)]
        public static extern int SI_Command(IntPtr handle, string feature);

        [DllImport(Dll, CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)]
        public static extern int SI_SetFloat(IntPtr handle, string feature, double value);

        [DllImport(Dll)]
        public static extern int SI_CreateBuffer(IntPtr handle, long size, out IntPtr buffer);

        [DllImport(Dll)]
        public static extern int SI_DisposeBuffer(IntPtr handle, IntPtr buffer);

        [DllImport(Dll)]
        public static extern int SI_Wait(IntPtr handle, IntPtr buffer,
            ref long frameSize, ref long frameNumber, int timeoutMs);

        [DllImport(Dll, CharSet = CharSet.Unicode)]
        public static extern IntPtr SI_GetErrorString(int errorCode);
    }
}
