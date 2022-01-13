using DFSSvr.Web;
using IctSkCommon;
using IctSkCommon.Utils;
using log4net;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace DFSSvr.Model
{
    public class SiteInfo : Notifier
    {

        private static readonly ILog log = LogManager.GetLogger(typeof(SiteInfo));


        public String SiteID { set; get; }
        public String SiteName { set; get; }
        public int ServerId { set; get; }
        public String SiteDesc { set; get; }
        public String IconSource { set; get; }

        // Ext
        public String SigugunCode { set; get; }
        public String DongCode { set; get; }

        public String Title { set; get; }

        private String _OperMsg;
        public String OperMsg
        {
            set { _OperMsg = value; OnPropertyChanged("OperMsg"); }
            get { return _OperMsg; }
        }

        public ObservableCollection<LEDInfo> LedList { set; get; }
        public ObservableCollection<DeviceInfo> DeviceList { set; get; }
        public CameraInfo CamInfo { set; get; }
        public RadarInfo Radar { set; get; }
        
        public SiteInfo(String strSiteID)
        {
            SiteID = strSiteID;
            SiteName = "";
            ServerId = 0;
            SiteDesc = "";

            Title = "";
            OperMsg = "준비중입니다.";

            LedList = new ObservableCollection<LEDInfo>();
            DeviceList = new ObservableCollection<DeviceInfo>();
        }

        public DeviceInfo FindDevByIP(String ip)
        {
            if (DeviceList == null)
                return null;

            return DeviceList.FirstOrDefault(x => x.IP == ip);
        }
        
        public async Task<String> SendJsonData(String uri, String jsonData)
        {
            String ret = "";

            try
            {
                using (MyWebClient client = new MyWebClient())
                {
                    client.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                    client.TimeOut = 3000;

                    ret = await client.UploadStringTaskAsync(new Uri(uri), jsonData);
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"[SendJsonData] uri={uri} => {ex.Message}");
                return "";
            }


            return ret;
        }

        public void ConnectDev()
        {
            if (CamInfo != null)
            {
                CamInfo.ConnectLPR();
            }

            if (Radar != null)
            {
                Radar.Connect();
            }
        }

        public void UpdateStatus()
        {
            if(CamInfo != null)
            {
                CamInfo.CheckStatus();
                String strQuery = CamInfo.MakeUpdateStatusQuery();

                GlobalVariable.Instance().ExecuteQuery(strQuery);
            }

            if(Radar != null)
            {
                Radar.CheckStatus();
                String strQuery = Radar.MakeUpdateStatusQuery();

                GlobalVariable.Instance().ExecuteQuery(strQuery);
            }

            foreach(LEDInfo led in LedList)
            {
                led.CheckStatus();
                String strQuery = led.MakeUpdateStatusQuery();

                GlobalVariable.Instance().ExecuteQuery(strQuery);
            }

            OperMsg = $"[{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}] - 상태값이 없데이트 되었습니다.";
        }

        public void SendLEDData(DetectCarInfo carInfo)
        {
            LogFile.WriteLog($"send led data -> {carInfo.LPRCarNum}");

            foreach (LEDInfo led in LedList)
            {
                Action act = () =>
                {
                    led.SendLEDData(carInfo);
                };
                Task t = new Task(act);
                t.Start();
            }
        }

        public void SendLEDRadarData(int carspeed)
        {
            LogFile.WriteLog($"send led radar data -> {carspeed}");

            foreach (LEDInfo led in LedList)
            {
                Action act = () =>
                {
                    led.SendLEDRadarData(carspeed);
                };
                Task t = new Task(act);
                t.Start();
            }
        }
    }
}
