using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace DFSSvr.LPR
{
    public class ThreeModule32
    {
        [DllImport(@".\LPR\StRecThreeModule32.dll")]
        public static extern int SPT_EngineOpen32T();

        [DllImport(@".\LPR\StRecThreeModule32.dll")]
        public static extern int SPT_EngineClose32T();

        [DllImport(@".\LPR\StRecThreeModule32.dll")]
        public static extern int SPT_SetTimeLimit(int nMillisecond);

        [DllImport(@".\LPR\StRecThreeModule32.dll")]
        unsafe public static extern int SPT_Engine32T_CS(
                          char[] psFilePath
                        , int nVLeft, int nVTop, int nVRight, int nVBottom
                        , int nRatioX, int nRatioY, int nDegreeX, int nDegreeY
                        , [In, Out] char[] result
                        , int* nLeft, int* nTop, int* nRight, int* nBottom);

        [DllImport(@".\LPR\StRecThreeModule32.dll")]
        unsafe public static extern int SPT_Engine32T_Buffer_Revise(
                          IntPtr pImage, int nBPL, int nBPP, int nWidth, int nHeight
                        , int nVLeft, int nVTop, int nVRight, int nVBottom
                        , int nRatioX, int nRatioY, int nDegreeX, int nDegreeY
                        , [In, Out] char[] result
                        , int* nLeft, int* nTop, int* nRight, int* nBottom);

    }
}
