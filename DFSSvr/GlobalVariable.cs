using DFSSvr.Model;
using DFSSvr.ViewModel;
using log4net;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DFSSvr.Web;
using System.Net;
using IctSkCommon;
using IctSkCommon.Utils;

namespace DFSSvr
{
    public class GlobalVariable
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(GlobalVariable));

        #region [ Singleton ]

        private static GlobalVariable _Instance;
        private static readonly object locker = new object();

        public static GlobalVariable Instance()
        {
            lock (locker)
            {
                if (_Instance == null)
                    _Instance = new GlobalVariable();

                return _Instance;
            }
        }
        #endregion

        #region [ Field ]
        private DatabaseInfo _DBInfo;
        public DatabaseInfo DBInfo
        {
            get { return (this._DBInfo) ?? (this._DBInfo = new DatabaseInfo()); }
        }


        private ObservableCollection<SiteInfo> _Sites;
        public ObservableCollection<SiteInfo> Sites
        {
            get { return (this._Sites) ?? (this._Sites = new ObservableCollection<SiteInfo>()); }
        }

        private ObservableCollection<ClientInfo> _Clients;
        public ObservableCollection<ClientInfo> Clients
        {
            get { return (this._Clients) ?? (this._Clients = new ObservableCollection<ClientInfo>()); }
        }

        public String UserID { set; get; }
        public String AuthToken { set; get; }

        public ServerInfo DFSServer { set; get; }
        public ServerInfo PlatformServer { set; get; }
        public ServerInfo LedServer { set; get; }
        public ServerInfo ImageServer { set; get; }

        public int WebServerPort { set; get; }

        public MainWindowVM MainVM { set; get;}

        public int ShowLimitNum { set; get; }
        public int LimitSpeed { set; get; }

        // DB에 해당 데이터 저장 할지 유무
        public bool IsInsertDB { set; get; }

        // 전광판에 해당 데이터 전송 할지 유무
        public bool IsSendLED { set; get; }

        // DB에 해당 이미지 저장 할지 유무
        public bool IsUploadDB { set; get; }

        // 이미지 저장 일수
        public int SaveDays { set; get; }

        // 속도 보정 값
        public int FixSpeed { get; set; }

        // 속도 최대 값
        public int MaxSpeed { get; set; }

        // 레이더 속도 가져오는 시간 값
        public int RadarGetTimeMs { get; set; }

        //==============================================================================        
        // 제주 4.5톤 화물 운행 제한
        //==============================================================================
        public bool IsTruckCheck { set; get; }
        public TruckWeb JejuWeb { set; get; }
       
        #endregion

        public GlobalVariable()
        {

        }

        public void Init()
        {
            LogFile.WriteLog("DFS 프로그램을 시작합니다.");

            DBInfo.LoadDBInfo();

            LoadSettingValue();

            LoadInitWebServerInfo();
            
            LoadServerInfo();

            LoadDFSSiteInfo();

            LoadAuthInfo();

        }

        public void DeInit()
        {
            
        }

        #region [ Load Data ]

        public void LoadSettingValue()
        {
            //< add key = "Show_Limit_Num" value = "30" />
            //< add key = "Limit_Speed" value = "30" />
            ShowLimitNum = (AppConfiguration.GetAppConfig("Show_Limit_Num") == null ? 30 : AppConfiguration.GetAppConfig("Show_Limit_Num").ToInt());
            LimitSpeed = (AppConfiguration.GetAppConfig("Limit_Speed") == null ? 30 : AppConfiguration.GetAppConfig("Limit_Speed").ToInt());
            IsInsertDB = (AppConfiguration.GetAppConfig("IsInsertDB") == null ? false : Convert.ToBoolean(AppConfiguration.GetAppConfig("IsInsertDB").ToString()));
            IsSendLED = (AppConfiguration.GetAppConfig("IsSendLED") == null ? true : Convert.ToBoolean(AppConfiguration.GetAppConfig("IsSendLED").ToString()));
            IsUploadDB = (AppConfiguration.GetAppConfig("IsUploadDB") == null ? false : Convert.ToBoolean(AppConfiguration.GetAppConfig("IsUploadDB").ToString()));
            SaveDays = (AppConfiguration.GetAppConfig("Save_Days") == null ? 1 : AppConfiguration.GetAppConfig("Save_Days").ToInt());
            FixSpeed = (AppConfiguration.GetAppConfig("FixSpeed") == null ? 0 : AppConfiguration.GetAppConfig("FixSpeed").ToInt());
            MaxSpeed = (AppConfiguration.GetAppConfig("MaxSpeed") == null ? -1 : AppConfiguration.GetAppConfig("MaxSpeed").ToInt());
            RadarGetTimeMs = (AppConfiguration.GetAppConfig("RadarGetTimeMs") == null ? 2000 : AppConfiguration.GetAppConfig("RadarGetTimeMs").ToInt());

            //==============================================================================
            // 2021-04-19, By Pointor - 제주 4.5 톤 이상 연계
            //==============================================================================
            IsTruckCheck = (AppConfiguration.GetAppConfig("IsTruckCheck") == null ? false : Convert.ToBoolean(AppConfiguration.GetAppConfig("IsTruckCheck").ToString()));
            if(IsTruckCheck)
            {
                JejuWeb = new TruckWeb();
                JejuWeb.LoadInfo();
            }
        }


        public void LoadInitWebServerInfo()
        {
            WebServerPort = (AppConfiguration.GetAppConfig("WebPort") == null ? 8080 : AppConfiguration.GetAppConfig("WebPort").ToInt());
        }


        public void LoadAuthInfo()
        {
            UserID = (AppConfiguration.GetAppConfig("UserID") == null ? "SYSTEM" : AppConfiguration.GetAppConfig("UserID"));
            AuthToken = (AppConfiguration.GetAppConfig("AuthToken") == null ? "********" : AppConfiguration.GetAppConfig("AuthToken"));
        }

        public ServerInfo GetServerInfo(String id)
        {
            ServerInfo server = null;

            String strQuery = $"SELECT * FROM tb_server_info WHERE server_id='{id}' ";

            String strCon = GlobalVariable.Instance().DBInfo.GetConnectString();

            try
            {
                using (MySqlConnection conn = new MySqlConnection(strCon))
                {
                    conn.Open();

                    if (conn.State == System.Data.ConnectionState.Open)
                    {
                        MySqlCommand cmd = new MySqlCommand(strQuery, conn);
                        MySqlDataReader reader = cmd.ExecuteReader();

                        if (reader.Read())
                        {
                            server = new ServerInfo();
                            server.Type = reader["server_type_cd"].ToString();
                            server.IP = reader["server_ip"].ToString();
                            server.Port = reader["server_port"].ToInt();
                            server.ConID = reader["server_con_id"].ToString();
                            server.ConPwd = reader["server_con_pwd"].ToString();
                            server.Name = reader["server_name"].ToString();
                            server.CompanyCD = reader["company_cd"].ToString();
                        }

                        reader.Close();

                        conn.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"DB exception ==> {ex.Message}");
                return null;
            }

            return server;
        }

        public void LoadServerInfo()
        {
            String DFSServerId = (AppConfiguration.GetAppConfig("Dfs_Server_ID") == null ? "0" : AppConfiguration.GetAppConfig("Dfs_Server_ID"));
            DFSServer = GetServerInfo(DFSServerId);

            if(DFSServer == null)
            {
                DFSServer = new ServerInfo();                
            }

            DFSServer.IDx = Convert.ToInt32(DFSServerId);
            LogFile.WriteLog($"DFS Server ID = {DFSServer.IDx}");

            String PlatformServerID = (AppConfiguration.GetAppConfig("Platform_Server_ID") == null ? "0" : AppConfiguration.GetAppConfig("Platform_Server_ID"));
            PlatformServer = GetServerInfo(PlatformServerID);

            if (PlatformServer == null)
            {
                PlatformServer = new ServerInfo();
                PlatformServer.IP = "127.0.0.1";
                PlatformServer.Port = 8080;
            }

            PlatformServer.IDx = Convert.ToInt32(PlatformServerID);
            LogFile.WriteLog($"Platform Server ID = {PlatformServer.IDx}");


            String ImageServerID = (AppConfiguration.GetAppConfig("Image_Server_ID") == null ? "0" : AppConfiguration.GetAppConfig("Image_Server_ID"));
            ImageServer = GetServerInfo(ImageServerID);

            if (ImageServer == null)
            {
                ImageServer = new ServerInfo();
                ImageServer.IP = "127.0.0.1";
                ImageServer.Port = 8080;
            }

            ImageServer.IDx = Convert.ToInt32(ImageServerID);
            LogFile.WriteLog($"Image Server ID = {ImageServer.IDx}");

            String LedServerIP = (AppConfiguration.GetAppConfig("LED_Server_IP") == null ? "127.0.0.1" : AppConfiguration.GetAppConfig("LED_Server_IP"));
            String LedServerPort = (AppConfiguration.GetAppConfig("LED_Server_Port") == null ? "4574" : AppConfiguration.GetAppConfig("LED_Server_Port"));
            LedServer = new ServerInfo();
            LedServer.IP = LedServerIP;
            LedServer.Port = Convert.ToInt32(LedServerPort);

            LogFile.WriteLog($"Led Server IP = {LedServer.IP}");
            LogFile.WriteLog($"Led Server Port = {LedServer.Port}");
        }

        public void LoadDFSSiteInfo()
        {
            String strQuery = $"SELECT * FROM tb_site_info WHERE server_id={DFSServer.IDx} ORDER BY site_id ";

            String strCon = GlobalVariable.Instance().DBInfo.GetConnectString();

            try
            {
                using (MySqlConnection conn = new MySqlConnection(strCon))
                {
                    conn.Open();

                    if (conn.State == System.Data.ConnectionState.Open)
                    {
                        MySqlCommand cmd = new MySqlCommand(strQuery, conn);
                        MySqlDataReader reader = cmd.ExecuteReader();

                        while (reader.Read())
                        {
                            String siteID = reader["site_id"].ToString();

                            SiteInfo site = new SiteInfo(siteID);
                            site.SiteName = reader["site_name"].ToString();
                            site.ServerId = reader["server_id"].ToString().ToInt();
                            site.SiteDesc = reader["site_desc"].ToString();

                            site.SigugunCode = reader["sigugun_cd"].ToString();
                            site.DongCode = reader["dong_cd"].ToString();

                            site.Title = "[" + site.SiteID + "] " + site.SiteName;
                            
                            LoadDFSDeviceInfo(site);

                            Sites.Add(site);
                        }

                        reader.Close();

                        conn.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"DB exception ==> {ex.Message}");
                return;
            }
        }

        public void LoadDFSDeviceInfo(SiteInfo site)
        {
            String strQuery = $"SELECT * FROM tb_device_info WHERE site_id = '{site.SiteID}'";

            String strCon = GlobalVariable.Instance().DBInfo.GetConnectString();

            try
            {
                using (MySqlConnection conn = new MySqlConnection(strCon))
                {
                    conn.Open();

                    if (conn.State == System.Data.ConnectionState.Open)
                    {
                        MySqlCommand cmd = new MySqlCommand(strQuery, conn);
                        MySqlDataReader reader = cmd.ExecuteReader();

                        while (reader.Read())
                        {
                            String strDevType = reader["device_type_cd"].ToString();

                            DeviceInfo dev = null;


                            // 단속 카메라인 경우
                            if (strDevType == "019")
                            {
                                dev = new CameraInfo();
                                site.CamInfo = (CameraInfo)dev;
                            }
                            else if (strDevType == "020") // DFS 전광판
                            {
                                dev = new LEDInfo();
                                site.LedList.Add((LEDInfo)dev);
                            }
                            else if (strDevType == "021") // DFS 세로형 전광판
                            {
                                dev = new LEDInfo();
                                site.LedList.Add((LEDInfo)dev);
                            }
                            else if (strDevType == "027")   // 레이더
                            {
                                dev = new RadarInfo();
                                site.Radar = (RadarInfo)dev;
                            }

                            if (dev == null)
                                continue;

                            dev.DBIdx = reader["device_id"].ToString().ToInt();
                            dev.ServerID = reader["server_id"].ToString().ToInt();
                            dev.SiteID = site.SiteID;
                            dev.IP = reader["device_ip"].ToString();
                            dev.Port = reader["device_port"].ToString().ToInt();
                            dev.UserID = reader["device_con_id"].ToString();
                            dev.UserPwd = reader["device_con_pwd"].ToString();
                            dev.Maker = reader["company_cd"].ToString();
                            dev.Model = reader["model_name"].ToString();
                            dev.DevName = reader["device_name"].ToString();

                            dev.DevType = strDevType;
                            dev.Site = site;

                            site.DeviceList.Add(dev);
                        }

                        reader.Close();

                        conn.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"DB exception ==> {ex.Message}");
                return;
            }
        }
        
        public static String GetINIFilename()
        {
            return AppDomain.CurrentDomain.BaseDirectory + @"Setting\dfssvr.ini";
        }
        #endregion

        #region [ Utils ]

        public int ExecuteQuery(String strQuery)
        {
            int ret = 0;
            try
            {
                string connStr = DBInfo.GetConnectString();

                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    MySqlCommand cmd = new MySqlCommand(@strQuery, conn);
                    ret = cmd.ExecuteNonQuery();
                    LogFile.WriteLog($"Query Result : {ret} ===> {strQuery}");
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"Query Falied ===> {strQuery} : {ex.Message}");
                return 0;
            }

            return ret;
        }

        #endregion
    }
}
