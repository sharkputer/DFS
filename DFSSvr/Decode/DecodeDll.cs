using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace DFSSvr.Decode
{
    public class DecodeDll
    {
        // dll의 클래스 생성
        [DllImport("libH26xDec.dll", EntryPoint = "GetInstance", CallingConvention = CallingConvention.StdCall)]
        [return: MarshalAs(UnmanagedType.I4)]
        public extern static int GetInstance(ref IntPtr ppv/*생성된 클래스의 주소*/, int nCodecID);

        //생성된 dll의 클래스 해제
        [DllImport("libH26xDec.dll", EntryPoint = "DeleteInstance", CallingConvention = CallingConvention.StdCall)]
        public extern static bool DeleteInstance(ref IntPtr ppv/*생성된 클래스의 주소*/);

        // Decode 
        [DllImport("libH26xDec.dll", EntryPoint = "DecodeH26x", CallingConvention = CallingConvention.StdCall)]
        public extern static int DecodeH26x(ref IntPtr ppv/*생성된 클래스의 주소*/, [In] Byte[] pEndData, int nSize,
            [Out] Byte[] pDecData, ref int nWidth, ref int nHeight, ref int nLineSize);


        [DllImport("kernel32.dll")]
        public extern static short QueryPerformanceCounter(ref long x);
        [DllImport("kernel32.dll")]
        public extern static short QueryPerformanceFrequency(ref long x);
        [DllImport("Kernel32.dll", EntryPoint = "RtlMoveMemory")]
        public static extern void CopyMemory(IntPtr Destination, IntPtr Source, int Length);


        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr hObject);
    }
}
