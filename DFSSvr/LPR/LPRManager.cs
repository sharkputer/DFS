using log4net;
using DFSSvr.Model;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Telerik.Windows.Controls;
using IctSkCommon.Utils;

namespace DFSSvr.LPR
{
    public class LPRManager : IDisposable
    {
        private readonly ILog log = LogManager.GetLogger(typeof(LPRManager));

        public long m_nInitDLL = 0; // 1:Opened..
        object LPRLock = new object();
                
        public LPRManager()
        {
            InitLPR();
        }

        public int InitLPR()
        {
            if (m_nInitDLL != 1)
            {
                int nOpenRes = ThreeModule32.SPT_EngineOpen32T();

                if (nOpenRes <= 0)
                {
                    if (nOpenRes == 0)
                    {
                        LogFile.WriteLog("번호판인식모듈 초기화 실패!\r\n\r\n동일한 증상이 반복될 경우, 모듈 공급자에게 문의하세요!!");
                        RadWindow.Alert("번호판인식모듈 초기화 실패!\r\n\r\n동일한 증상이 반복될 경우, 모듈 공급자에게 문의하세요!!");
                        return nOpenRes;
                    }

                    return nOpenRes;
                }

                m_nInitDLL = nOpenRes;
                return nOpenRes;
            }

            return -1;
        }

        public void DeinitLPR()
        {

            if (m_nInitDLL == 1)
                ThreeModule32.SPT_EngineClose32T();
        }


        unsafe public void GetLPR(DetectCarInfo detect)
        {
            String strFilename = detect.BackImagePath;
            char[] pPath = strFilename.ToCharArray();
            char[] pNums = new char[500];
            int nL, nT, nR, nB;

            int nRes = 0;
            lock (LPRLock)
            {
                nRes = ThreeModule32.SPT_Engine32T_CS(pPath, 0, 0, 0, 0, 0, 0, 0, 0, pNums, &nL, &nT, &nR, &nB);
            }

            if (nRes >= 0)
            {
                string CarNum = new string(pNums);
                CarNum = CarNum.Replace("\0", "");

                LogFile.WriteLog($"Src LPR = {detect.LPRCarNum} => Dst LPR = {CarNum}");

                if (detect.LPRCarNum != CarNum)
                {
                    LogFile.WriteLog($"Change LPR Result = {detect.LPRCarNum} => {CarNum}");
                    detect.LPRCarNum = CarNum;
                }
            }
            else
            {
                LogFile.WriteLog("Re RecogLPR = Fail!!");
            }
            return;
        }

        public String GetCarType(String lpr)
        {
            return "승용";
        }

        public string GetResultString(int nRes)
        {
            switch (nRes)
            {
                case 0: return "0.오류인식";
                case 1: return "1.성공!";     //(서울12 가1234)
                case 2: return "2.성공.OLD";  //(서울3 가1234)
                case 3: return "3.성공.2004"; //(12가 1234)
                case 4: return "4.성공.2005"; //(가로 1줄짜리 번호판, 현재 경찰차)
                case 5: return "5.성공.특장";   //(주황색 특장차 번호판)
                case 6: return "6.성공.2006"; //(가로 1줄짜리 번호판, 신번호판);
                case 7: return "7.성공.3자리";
            }

            return "인식실패";
        }

        public void Dispose()
        {
            DeinitLPR();
        }
    }
}
