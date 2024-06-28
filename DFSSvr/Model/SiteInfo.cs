using DFSSvr.ViewModel;
using DFSSvr.Web;
using IctSkCommon;
using IctSkCommon.Utils;
using Newtonsoft.Json.Linq;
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


        public String SiteID { set; get; }
        public String SiteName { set; get; }
        public int ServerId { set; get; }
        public String SiteDesc { set; get; }
        public String IconSource { set; get; }

        // Ext
        public String SigugunCode { set; get; }
        public String DongCode { set; get; }

        public String Title { set; get; }

        public bool IsAlert { get; set; } = false;
        public string AlertMsg { get; set; } = null;

        public Dictionary<object, string> AlertDictionary { get; set; } = new Dictionary<object, string>();

        public static Dictionary<string, System.Threading.Timer> timers = new Dictionary<string, System.Threading.Timer>();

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

        public SiteInfo()
        {
            SiteName = "";
            ServerId = 0;
            SiteDesc = "";

            Title = "";
            OperMsg = "준비중입니다.";

            LedList = new ObservableCollection<LEDInfo>();
            DeviceList = new ObservableCollection<DeviceInfo>();
        }

        public SiteInfo(String strSiteID) : this()
        {
            SiteID = strSiteID;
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

        public void SiteTimer()
        {
            timers.Add(SiteID, new System.Threading.Timer(ContimeUpdateTimer_Tick, null, TimeSpan.FromSeconds(0), TimeSpan.FromSeconds(60)));
        }

        private void ContimeUpdateTimer_Tick(object sender)
        {
            ContimeUpdateTimer();
        }

        private void ContimeUpdateTimer()
        {
            if (CamInfo != null && IctSkUtils.SendPing(CamInfo.IP) == true)
            {
                int deviceId = CamInfo.DBIdx;
                string conTime = (DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                string siteID = SiteID;

                try
                {
                    string query = $"INSERT INTO tb_device_status_cur(site_id, device_id, con_time )" +
                                    $" VALUES ('{siteID}', {deviceId}, '{conTime}') " +
                                    $" ON DUPLICATE KEY UPDATE con_time = VALUES(con_time)";

                    GlobalVariable.Instance().ExecuteQuery(query);
                }
                catch (Exception ex)
                {
                    LogFile.WriteLog(ex.ToString());
                }
            }
            else
            {
                // 데이터 저장 X
            }
        }

        ////객체 발견시 타이머 리셋
        //internal static void ResetTimer(TimeSpan newtime, string SiteID)
        //{
        //    timers[SiteID].Change(newtime, newtime);
        //}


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
                Task.Run(() => led.SendLEDData(carInfo));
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

        #region [ Serialize & Deserialize ]

        public JObject Serialize()
        {
            JObject json = new JObject();

            json[nameof(SiteID)] = SiteID.ToString();
            json[nameof(SiteName)] = SiteName.ToString();
            json[nameof(ServerId)] = ServerId.ToString();
            json[nameof(SiteDesc)] = SiteDesc.ToString();
            json[nameof(SigugunCode)] = SigugunCode.ToString();
            json[nameof(DongCode)] = DongCode.ToString();
            json[nameof(Title)] = Title.ToString();

            JArray ledlists = new JArray();
            foreach (LEDInfo ledinfo in LedList)
            {
                ledlists.Add(ledinfo.Serialize());
            }
            json[nameof(LedList)] = ledlists;

            JArray devicelists = new JArray();
            foreach (DeviceInfo deviceinfo in DeviceList)
            {
                devicelists.Add(deviceinfo.Serialize());
            }
            json[nameof(DeviceList)] = devicelists;

            //확인
            json[nameof(CamInfo)] = CamInfo.Serialize();

            json[nameof(Radar)] = (Radar == null ? null : Radar.Serialize());

            return json;
        }

        public void Deserialize(JObject json)
        {
            SiteID = json[nameof(SiteID)].ToString();
            SiteName = json[nameof(SiteName)].ToString();
            ServerId = json[nameof(ServerId)].ToString().ToInt();
            SiteDesc = json[nameof(SiteDesc)].ToString();
            SigugunCode = json[nameof(SigugunCode)].ToString();
            DongCode = json[nameof(DongCode)].ToString();
            Title = json[nameof(Title)].ToString();

            JArray ledlists = JArray.Parse(json[LedList].ToString());
            foreach (JObject ledinfo in ledlists)
            {
                LEDInfo linfo = new LEDInfo();
                linfo.Deserialize(ledinfo, this);
                LedList.Add(linfo);
            }

            JArray devicelists = new JArray();
            foreach (JObject deviceinfo in devicelists)
            {
                DeviceInfo dinfo = new DeviceInfo(); 
                dinfo.Deserialize(deviceinfo, this);
                DeviceList.Add(dinfo);
            }

            CamInfo = new CameraInfo();
            CamInfo.Deserialize(json[nameof(CamInfo)] as JObject, this);

            Radar = new RadarInfo();
            Radar.Deserialize(json[nameof(Radar)] as JObject, this);

        }

        #endregion
    }
}
