using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using DFSSvr.Web;
using IctSkCommon;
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

        public enum SendMethod
        {
            Get,
            Upload,
        };
        #endregion

        public TruckWeb()
        {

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
        }

        public string GetQueryString()
        {
            string strRet = "";
            
            strRet += $"CRTFC_ID={CRTFC_ID}&";
            strRet += $"OPERINSTT_CD={OPERINSTT_CD}&";
            strRet += $"REGLTSYS_SN={REGLTSYS_SN}&";
            strRet += $"REGLTEQPMNTY_CD={REGLTEQPMNTY_CD}&";
            strRet += $"REGLTEQPMN_ID={REGLTEQPMN_ID}&";
            strRet += $"REGLTAREA={REGLTAREA}&";
            strRet += $"REGLTPLACE={REGLTPLACE}&";
            strRet += $"LA={LA}&";
            strRet += $"LO={LO}";

            return strRet;
        }

        public async Task<bool> GetTruckInfoToWeb(DetectCarInfo carInfo)
        {
            String ret = "";

            try
            {
                string strUri = $"http://{TruckWebIP}:{TruckWebPort}/api/v1/getWhetherTruckLimitedOperation?";
                strUri += GetQueryString() + $"&VHCLENO={carInfo.LPRCarNum}";

                using (MyWebClient client = new MyWebClient())
                {
                    client.TimeOut = 3000;

                    Byte[] byRet = await client.UploadDataTaskAsync(new Uri(strUri), Encoding.Default.GetBytes(String.Empty));
                    ret = Encoding.Default.GetString(byRet);
                }

                JObject obj = JObject.Parse(ret);

                if(obj["result_CD"].ToString() == "1")
                {
                    if(string.Compare(obj["whether"].ToString(), "y", true) == 0)
                    {
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                log.Error(ex.Message);
                return false;
            }

            return false;
        }

        public async void DoProcWeb(DetectCarInfo carInfo, SiteInfo site)
        {
            Task<bool> webThread = GetTruckInfoToWeb(carInfo);

            if(await webThread)
            {
                if(GlobalVariable.Instance().IsSendLED)
                {
                    site.SendLEDData(carInfo);

                    Task<bool> isOk = UploadTruckInfoToWeb(carInfo);

                    if(!await isOk)
                    {
                        // TODO:
                        //AddQueue(carInfo);
                    }
                }
            }
        }

        public async Task<bool> UploadTruckInfoToWeb(DetectCarInfo carInfo)
        {
            Byte[] ret = null;

            try
            {
                string strUri = $"http://{TruckWebIP}:{TruckWebPort}/api/v1/regTruckLimitedOperation?";
                strUri += GetQueryString() + $"&VHCLENO={carInfo.LPRCarNum}";

                using (MyWebClient client = new MyWebClient())
                {

                    var multipart = new MultipartFormBuilder();
                    multipart.AddFile("VHCLENO_PHOTO_FILE", new FileInfo(carInfo.BackImagePath));
                    client.TimeOut = 3000;

                    ret = await client.UploadMultipartTaskAsync(strUri, "POST", multipart);
                    String strRet = Encoding.Default.GetString(ret);

                    JObject obj = JObject.Parse(strRet);

                    if (obj["result_CD"].ToString() == "1")
                        return true;
                }
            }
            catch (Exception ex)
            {
                log.Error(ex.Message);
                return false;
            }

            return false;
        }

    }
}
