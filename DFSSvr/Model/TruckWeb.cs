using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DFSSvr.LPR;
using DFSSvr.Web;
using IctSkCommon;
using IctSkCommon.Utils;
using log4net;
using Newtonsoft.Json.Linq;

namespace DFSSvr.Model
{
    public class TruckWeb
    {
        private readonly ILog log = LogManager.GetLogger(typeof(TruckWeb));

        #region [ Field ]
        public string CRTFC_ID { set; get; }        // 인증키
        public string OPERINSTT_CD { set; get; }    // 운영기관 코드
        public string REGLTSYS_SN { set; get; }     // 단속시스템 순번
        public string REGLTEQPMNTY_CD { set; get; } // 단속장비유형 코드
        public string REGLTEQPMN_ID { set; get; }   // 단속장비 ID
        public string REGLTAREA { set; get; }       // 단속 지역
        public string REGLTPLACE { set; get; }      // 단속 장소
        public string LA { set; get; }              // 위도
        public string LO { set; get; }              // 경도
        public string TruckWebIP { set; get; }      // 서버 IP
        public string TruckWebPort { set; get; }    // 서버 Port

        public bool IsCheckDetectLimitTime { set; get; }

        public enum SendMethod
        {
            Get,
            Upload,
        };

        private bool _bIsWebThreadContinue = false;
        private Thread WebWorkerThread = null;
        AutoResetEvent _webThreadEvent = new AutoResetEvent(false);
        List<DetectCarInfo> _SendList = new List<DetectCarInfo>();

        LPRManager engine = new LPRManager();
        #endregion

        public TruckWeb()
        {
            // [2018-10-11, By Pointor ] - Thread 처리
            _bIsWebThreadContinue = true;
            WebWorkerThread = new Thread(DoWebJob);
            WebWorkerThread.IsBackground = true;
            WebWorkerThread.Start();

            // LPR 
            engine.InitLPR();
        }

        ~TruckWeb()
        {
            // Thread 처리 종료
            _bIsWebThreadContinue = false;
            _webThreadEvent.Set();
            WebWorkerThread.Join();

            // LPR 
            engine.DeinitLPR();
        }

        // 못보낸 데이터 다시 전송 Thread
        private async void DoWebJob()
        {
            while(_bIsWebThreadContinue)
            {
                _webThreadEvent.WaitOne();

                if (_bIsWebThreadContinue == false)
                    break;

                int nCount = 0;
                /*
                while ((nCount = _SendList.Count) > 0)
                {
                    DetectCarInfo sendData = _SendList[0];

                    // 이미지를 무조건 업로드시킨다.
                    // 리턴값
                    // 수신완료 : 1
                    // 수신실패 : 98 (거절 - 운행제한 대상 아님)
                    // 수신실패 : 99 (장애)
                    Task<bool> webThread = UploadTruckInfoToWeb(sendData, site);

                    bool tf = await webThread;

                    if (tf)
                    {
                        _SendList.RemoveAt(0);
                    }
                }
                */
            }
        }

        public void LoadInfo()
        {
            TruckWebIP = (AppConfiguration.GetAppConfig("TruckWebIP") == null ? "" : AppConfiguration.GetAppConfig("TruckWebIP"));
            TruckWebPort = (AppConfiguration.GetAppConfig("TruckWebPort") == null ? "" : AppConfiguration.GetAppConfig("TruckWebPort"));

            CRTFC_ID = (AppConfiguration.GetAppConfig("CRTFC_ID") == null ? "" : AppConfiguration.GetAppConfig("CRTFC_ID"));
            OPERINSTT_CD = (AppConfiguration.GetAppConfig("OPERINSTT_CD") == null ? "" : AppConfiguration.GetAppConfig("OPERINSTT_CD"));
            REGLTSYS_SN = (AppConfiguration.GetAppConfig("REGLTSYS_SN") == null ? "" : AppConfiguration.GetAppConfig("REGLTSYS_SN"));
            REGLTEQPMNTY_CD = (AppConfiguration.GetAppConfig("REGLTEQPMNTY_CD") == null ? "" : AppConfiguration.GetAppConfig("REGLTEQPMNTY_CD"));
            REGLTEQPMN_ID = (AppConfiguration.GetAppConfig("REGLTEQPMN_ID") == null ? "" : AppConfiguration.GetAppConfig("REGLTEQPMN_ID"));
            REGLTAREA = (AppConfiguration.GetAppConfig("REGLTAREA") == null ? "" : AppConfiguration.GetAppConfig("REGLTAREA"));
            REGLTPLACE = (AppConfiguration.GetAppConfig("REGLTPLACE") == null ? "" : AppConfiguration.GetAppConfig("REGLTPLACE"));

            LA = (AppConfiguration.GetAppConfig("LA") == null ? "" : AppConfiguration.GetAppConfig("LA"));
            LO = (AppConfiguration.GetAppConfig("LO") == null ? "" : AppConfiguration.GetAppConfig("LO"));

             IsCheckDetectLimitTime = (AppConfiguration.GetAppConfig("IsCheckDetectLimitTime") == null ? true : Convert.ToBoolean(AppConfiguration.GetAppConfig("IsCheckDetectLimitTime").ToString()));
        }

        public string GetQueryString()
        {
            string strRet = "";
            
            strRet += $"CRTFC_ID={CRTFC_ID}";
            strRet += $"&OPERINSTT_CD={OPERINSTT_CD}";
            strRet += $"&REGLTSYS_SN={REGLTSYS_SN}";
            strRet += $"&REGLTEQPMNTY_CD={REGLTEQPMNTY_CD}";
            strRet += $"&LA={LA}";
            strRet += $"&LO={LO}";

            return strRet;
        }

        public async Task<int> GetTruckInfoToWeb(DetectCarInfo carInfo, SiteInfo siteInfo)
        {
            String ret = "";
            
            string strUri = $"http://{TruckWebIP}:{TruckWebPort}/api/v1/getVhcleOpratlmttAt?";
            strUri += GetQueryString();

            string eqmnt_id = siteInfo.SiteID.Replace("D", "L");

            strUri += $"&REGLTEQPMN_ID={eqmnt_id}";
            strUri += $"&REGLTAREA={WebUtility.UrlEncode(siteInfo.SiteName)}";
            strUri += $"&REGLTPLACE={WebUtility.UrlEncode(carInfo.CamName)}";
            strUri += $"&VHCLENO={WebUtility.UrlEncode(carInfo.LPRCarNum)}";
            strUri += $"&RCEPT_DT={carInfo.DetectTime.ToString("yyyyMMddHHmm")}";

            try
            {
                using (MyWebClient client = new MyWebClient())
                {
                    client.TimeOut = 3000;

                    Uri uri = new Uri(strUri);
                    Byte[] byRet = await client.UploadDataTaskAsync(uri, Encoding.Default.GetBytes(String.Empty));

                    ret = Encoding.GetEncoding("euc-kr").GetString(
                        Encoding.Convert(Encoding.UTF8, Encoding.GetEncoding("euc-kr"), byRet)
                    );

                    LogFile.WriteLog($"[{siteInfo.SiteName} - {carInfo.LPRCarNum}] : 차적조회 Log => {ret}");

                }

                JObject obj = JObject.Parse(ret);

                if(obj["result_CD"].ToString() == "1")
                {
                    if(string.Compare(obj["whether"].ToString(), "y", true) == 0)
                    {
                        return 1;
                    }
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"request={strUri}");
                LogFile.WriteLog(ex.Message);
                return -1;
            }

            return 0;
        }

        public async void DoProcWeb(DetectCarInfo carInfo, SiteInfo site)
        {
            engine.GetLPR(carInfo);

            Task<int> webThread = GetTruckInfoToWeb(carInfo, site);

            int nRet = await webThread;
            if(nRet == 1)
            {
                if(GlobalVariable.Instance().IsSendLED)
                {
                    carInfo.LedSendType = 1; // 화물차 운행제한용 LED 표출
                    site.SendLEDData(carInfo);

                    Task<bool> isOk = UploadTruckInfoToWeb(carInfo, site);

                    if(!await isOk)
                    {
                        //_SendList.Add(carInfo);
                        //_webThreadEvent.Set();                        
                    }
                }
            }
            else if(nRet == -1)
            {
                //_SendList.Add(carInfo);
                //_webThreadEvent.Set();
            }
        }

        public string DrawInfoText(DetectCarInfo car, SiteInfo siteInfo)
        {
            //return car.BackImagePath;

            string strRet = car.BackImagePath.Replace(".jpg", "_upload.jpg");
            string siteCode = siteInfo.SiteID.Replace("D", "L");

            try
            {
                var srcImg = new Bitmap(car.BackImagePath);

                var graphics = Graphics.FromImage(srcImg);
                int fontSize = srcImg.Height / 30;
                var font = new Font("맑은 고딕", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);

                graphics.FillRectangle(Brushes.Black, 0, 0, srcImg.Width, srcImg.Height / 10);

                graphics.DrawString($"현장명 : 대형차량 통행제한구역 ({car.CamName})", font, Brushes.Yellow, new Point(10, 10));

                int nWidth = srcImg.Width / 3;
                graphics.DrawString($"단속날짜 : {car.DetectTime.ToString("yyyy-MM-dd")}", font, Brushes.Yellow, new Rectangle(10, 10 + fontSize + 5, nWidth, 40));
                graphics.DrawString($"단속시간 : {car.DetectTime.ToString("HH:mm:ss")}", font, Brushes.Yellow, new Rectangle(nWidth + 10, 10 + fontSize + 5, nWidth, 40));
                graphics.DrawString($"장비코드 : {siteCode}", font, Brushes.Yellow, new Rectangle((nWidth * 2) +10, 10 + fontSize + 5, nWidth, 40));

                srcImg.Save(strRet);                
            }
            catch (Exception ex)
            {
                LogFile.WriteLog(ex.Message);
                return "";
            }

            return strRet;
        }

        bool IsRunLPR = false;
        public void GetLPR(DetectCarInfo carInfo)
        {
            int nCount = 0;
            do
            {
                if (IsRunLPR)
                    Thread.Sleep(100);
                else
                    break;
                nCount++;
            }
            while (nCount < 10);

            if (engine != null)
            {
                IsRunLPR = true;
                engine.GetLPR(carInfo);
                IsRunLPR = false;
            }
        }


        public async Task<bool> UploadTruckInfoToWeb(DetectCarInfo carInfo, SiteInfo siteInfo)
        {
            Byte[] ret = null;

            string strUri = $"http://{TruckWebIP}:{TruckWebPort}/api/v1/regVhcleOpratlmtt?";
            strUri += GetQueryString();

            // 단속 자료 이미지 수정 (이미지 위에 글자 넣기)
            string strImgPath = DrawInfoText(carInfo, siteInfo);
            if (strImgPath == "")
                strImgPath = carInfo.BackImagePath;
            
            try
            {   
                string eqmnt_id = siteInfo.SiteID.Replace("D", "L");

                strUri += $"&REGLTEQPMN_ID={eqmnt_id}";
                strUri += $"&REGLTAREA={WebUtility.UrlEncode(siteInfo.SiteName)}";
                strUri += $"&REGLTPLACE={WebUtility.UrlEncode(carInfo.CamName)}";
                strUri += $"&VHCLENO={WebUtility.UrlEncode(carInfo.LPRCarNum)}";
                strUri += $"&RCEPT_DT={carInfo.DetectTime.ToString("yyyyMMddHHmm")}";

                LogFile.WriteLog($"Upload Request={strUri}");
                
                using (MyWebClient client = new MyWebClient())
                {

                    var multipart = new MultipartFormBuilder();
                    multipart.AddFile("PHOTO_FILE", new FileInfo(strImgPath));
                    client.TimeOut = 3000;

                    ret = await client.UploadMultipartTaskAsync(strUri, "POST", multipart);
                    string strRet = Encoding.GetEncoding("euc-kr").GetString(
                        Encoding.Convert(Encoding.UTF8, Encoding.GetEncoding("euc-kr"), ret)
                    );

                    LogFile.WriteLog($"[{siteInfo.SiteName} - {carInfo.LPRCarNum}] : 단속 Upload Log => {strRet}");


                    JObject obj = JObject.Parse(strRet);

                    if (obj["result_CD"].ToString() == "1")
                        return true;
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"request={strUri}");
                LogFile.WriteLog(ex.Message);
                return false;
            }

            return false;
        }

    }
}
