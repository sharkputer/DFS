using DFSSvr.Model;
using DFSSvr.ViewModel;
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
using System.IO;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

namespace DFSSvr
{
    public static class PathInfo
    {
        public static class DBBackup
        {
            #region [ Prop ]

            public static readonly string Folder = $@"{AppDomain.CurrentDomain.BaseDirectory}\DBBackup";

            #endregion

            #region [ Func ]

            public static void ConfirmInit()
            {
                ServerInfo.ConfirmInit();
                SiteInfo.ConfirmInit();
            }

            #endregion

            #region [ Class ]

            public static class ServerInfo
            {
                #region [ Prop ]

                public static readonly string Folder = $@"{DBBackup.Folder}\ServerInfo";
                public static readonly string ServerInfoJson = $@"{Folder}\ServerInfo.json";

                #endregion

                #region [ Func ]

                public static void ConfirmInit()
                {
                    ConfirmAndCreateFolder(Folder);
                    ConfirmAndCreateWriteFile(ServerInfoJson, new JObject().ToString());
                }

                #endregion

            }

            public static class SiteInfo
            {
                #region [ Prop ]

                public static readonly string Folder = $@"{DBBackup.Folder}\SiteInfo";
                public static readonly string SiteInfoJson = $@"{Folder}\SiteInfo.json";

                #endregion

                #region [ Func ]

                public static void ConfirmInit()
                {
                    ConfirmAndCreateFolder(Folder);
                    ConfirmAndCreateWriteFile(SiteInfoJson, new JObject().ToString());
                }

                #endregion
            }

            #endregion
        }

        public static class Failover
        {
            #region [ Prop ]

            public static readonly string Folder = $@"{AppDomain.CurrentDomain.BaseDirectory}\Failover";

            #endregion

            #region [ Class ]

            public static class BeforeUpload
            {
                public static readonly string Folder = $@"{Failover.Folder}\BeforeUpload";
                public static string GetSaveFolderPath() { return $@"{Folder}\{DateTime.Now.ToString("yyyy-MM-dd")}"; }
            }

            public static class Log
            {
                public static readonly string Folder = $@"{Failover.Folder}\Log";
            }

            #endregion
        }

        public static class Temp
        {
            #region [ Prop ]

            public static readonly string MainFolder = $@"{AppDomain.CurrentDomain.BaseDirectory}\Temp";

            #endregion

            #region [ Func ]

            public static string SiteFolder(SiteInfo site) { return $@"{MainFolder}\{site.SiteID}"; }
            public static string SiteDayFolder(SiteInfo site) { return $@"{SiteFolder(site)}\{DateTime.Now.ToString("yyyy-MM-dd")}"; }

            #endregion
        }

        public static class Result
        {
            #region [ Prop ]

            public static readonly string MainFolder = $@"{AppDomain.CurrentDomain.BaseDirectory}\Result";

            #endregion

            #region [ Func ]

            public static string SiteFolder(SiteInfo site) { return $@"{MainFolder}\{site.SiteID}"; }
            public static string SiteDayFolder(SiteInfo site) { return $@"{SiteFolder(site)}\{DateTime.Now.ToString("yyyy-MM-dd")}"; }


            #endregion
        }

        public static void ConfirmAndCreateFolder(string Path)
        {
            if (Directory.Exists(Path) == false)
                Directory.CreateDirectory(Path);
        }

        public static void ConfirmAndDeleteFolder(string Path)
        {
            if (Directory.Exists(Path))
                Directory.Delete(Path, true);
        }

        public static void ConfirmAndCreateWriteFile(string path, string write)
        {
            if (File.Exists(path) == false)
                File.WriteAllText(path, write);
        }

        public static void ConfirmAndDeleteFile(string path)
        {
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    public class GlobalVariable
    {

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

        private DatabaseInfo _PlatformDBInfo;
        public DatabaseInfo PlatformDBInfo
        {
            get { return (this._PlatformDBInfo) ?? (this._PlatformDBInfo = new DatabaseInfo()); }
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

        public bool IsSendTP { get; set; }
        public ServerInfo TPServer { get; set; }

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

        // 전광판에 문구 파일로 보낼지 여부
        public bool IsUseNotDetectCar { set; get; }
        public static string UseNotDetectCarImagePath = @"ImageData/DetectCar.png";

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

        // 데이터 저장 일수
        public int TempSaveDay { get; set; }
        public int ResultSaveDay { get; set; }

        // 시스템 이중화 설정
        public bool IsUseFailover { get; set; }
        public double FailoverSavePercent { get; set; }
        public bool IsConnectUpload { get; set; } = false;

        #endregion

        public GlobalVariable()
        {

        }

        public void Init()
        {
            PathInfo.DBBackup.ConfirmInit();

            LogFile.WriteLog("DFS 프로그램을 시작합니다.");

            DBInfo.LoadDBInfo();
            PlatformDBInfo.LoadDBInfo();

            LoadSettingValue();

            LoadInitWebServerInfo();
            
            LoadServerInfo();

            LoadDFSSiteInfo();

            LoadAuthInfo();

            StartCheckTempResultData();

            StartFailoverData();
        }

        public void DeInit()
        {
            
        }

        #region [ Temp & Result ]

        DateTime ThreadCheckTempResultData = DateTime.Now;

        public void StartCheckTempResultData()
        {
            Task t = Task.Run(() => CheckTempResultData());
        }

        public void StopCheckTempResultData()
        {
            ThreadCheckTempResultData = DateTime.Now;
        }

        public void RestartCheckTempResultData()
        {
            StopCheckTempResultData();
            StartCheckTempResultData();
        }

        async void CheckTempResultData()
        {
            DateTime CurrentThreadStartTime = DateTime.Now;
            await Task.Delay(TimeSpan.FromSeconds(2));

            while (DateTime.Compare(ThreadCheckTempResultData, CurrentThreadStartTime) <= 0)
            {
                try
                {
                    //DeleteTemp();

                    DeleteResult();
                }
                catch (Exception ex)
                {
                    LogFile.WriteLog($"CheckTempResultData() Error\n(Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");
                }
                finally
                {
                    await Task.Delay(TimeSpan.FromHours(1));
                }
            }

        }

        void DeleteTemp()
        {
            DirectoryInfo TempDir = new DirectoryInfo(PathInfo.Temp.MainFolder);
            DateTime RemoveStartDay = DateTime.Now.AddDays(TempSaveDay * -1);

            foreach (DirectoryInfo TempSiteDir in TempDir.GetDirectories())
            {
                foreach (DirectoryInfo TempSiteDayDir in TempSiteDir.GetDirectories())
                {
                    try
                    {
                        DateTime DirDate = DateTime.ParseExact(TempSiteDayDir.Name, "yyyy_MM_dd", null);

                        if (DateTime.Compare(RemoveStartDay, DirDate) >= 0)
                        {
                            TempSiteDayDir.Delete(true);
                        }
                    }
                    catch (Exception ex)
                    {
                        LogFile.WriteLog($"DeleteTemp() Error\n(Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");
                    }
                }
            }
        }

        void DeleteResult()
        {
            DirectoryInfo ResultDir = new DirectoryInfo(PathInfo.Result.MainFolder);
            DateTime RemoveStartDay = DateTime.Now.AddDays(ResultSaveDay * -1);

            foreach (DirectoryInfo ResultSiteDir in ResultDir.GetDirectories())
            {
                //foreach (DirectoryInfo ResultSiteDayDir in ResultSiteDir.GetDirectories())
                //{

                //}
                try
                {
                    DateTime DirDate = DateTime.ParseExact(ResultSiteDir.Name, "yyyy_MM_dd", null);

                    if (DateTime.Compare(RemoveStartDay, DirDate) >= 0)
                    {
                        ResultSiteDir.Delete(true);
                    }
                }
                catch (Exception ex)
                {
                    LogFile.WriteLog($"DeleteResult() Error\n(Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");
                }
            }
        }

        #endregion

        #region [ Failover ]

        DateTime ThreadFailoverData = DateTime.Now;

        public void StartFailoverData()
        {
            Task t = Task.Run(() => FailoverData());
        }

        public void StopFailoverData()
        {
            ThreadFailoverData = DateTime.Now;
        }

        public void RestartFailoverData()
        {
            StopFailoverData();
            StartFailoverData();
        }

        async void FailoverData()
        {
            DateTime CurrentThreadStartTime = DateTime.Now;
            await Task.Delay(TimeSpan.FromSeconds(2));

            while (DateTime.Compare(ThreadFailoverData, CurrentThreadStartTime) <= 0)
            {
                try
                {
                    CheckFailoverData();
                }
                catch (Exception ex)
                {
                    LogFile.WriteLog($"FailoverData() Error\n(Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");
                }
                finally
                {
                    await Task.Delay(TimeSpan.FromMinutes(5));
                }

            }
        }

        void CheckFailoverData()
        {
            DeleteFailoverData();

            if (IsConnectUpload)
            {
                DirectoryInfo FailoverDir = new DirectoryInfo(PathInfo.Failover.BeforeUpload.Folder);

                // 파일 쉐어링 안전 때문에 이틀 전날까지만
                DateTime SendStartDay = DateTime.Now.AddDays(-2);

                foreach (DirectoryInfo FailoverDataDir in FailoverDir.GetDirectories())
                {
                    DateTime DirDate = DateTime.ParseExact(FailoverDataDir.Name, "yyyy-MM-dd", null);

                    if (DateTime.Compare(SendStartDay, DirDate) >= 0)
                    {
                        SendFailoverData(FailoverDataDir);

                        if (FailoverDataDir.GetDirectories().Length == 0)
                            FailoverDataDir.Delete(true);
                    }
                }
            }
        }

        /// <summary>
        /// 남은 용량 체크 후 날짜 순으로 정렬 및 오래된 데이터 부터 삭제 작업 시작
        /// </summary>
        void DeleteFailoverData()
        {
            if (!IsDeleteSize())
                return;

            var OrderDir = new DirectoryInfo(PathInfo.Failover.BeforeUpload.Folder).GetDirectories().OrderBy(di => di.Name);

            foreach (DirectoryInfo di in OrderDir)
            {
                di.Delete(true);

                if (!IsDeleteSize())
                    break;
            }
        }

        bool IsDeleteSize()
        {
            bool IsDelete = false;

            string root = Path.GetPathRoot(System.Reflection.Assembly.GetEntryAssembly().Location);
            DriveInfo drive = new DriveInfo(root);

            long TotalSize = drive.TotalSize;
            long AvailableSize = drive.AvailableFreeSpace;
            double UseRatio = (double)(TotalSize - AvailableSize) / (double)TotalSize;

            if (UseRatio >= FailoverSavePercent)
                IsDelete = true;
            else
                IsDelete = false;

            return IsDelete;
        }

        void SendFailoverData(DirectoryInfo di)
        {
            foreach (DirectoryInfo FailoverData in di.GetDirectories())
            {
                try
                {
                    // 데이터 전송 부분
                    JObject Failoverjson = JObject.Parse(File.ReadAllText($@"{FailoverData.FullName}\Failover.json"));

                    SiteInfo site = new SiteInfo();
                    site.Deserialize(Failoverjson["SiteInfo"] as JObject);

                    DetectCarInfo detectinfo = new DetectCarInfo();
                    detectinfo.Deserialize(Failoverjson["DetectCarInfo"] as JObject);

                    detectinfo.LPRImagePath = $@"{FailoverData.FullName}\LPRImageFilename.jpg";
                    detectinfo.BackImagePath = $@"{FailoverData.FullName}\BackImageFilename.jpg";

                    site.CamInfo.InsertDB(detectinfo);
                    site.CamInfo.ReqUploadImageData(detectinfo);

                    //foreach (var dinfo in site.DetectDic)
                    //{
                    //    dinfo.Value.LPRImageFilename = $@"{FailoverData.FullName}\{dinfo.Key}\LPRImageFilename.jpg";
                    //    dinfo.Value.BackImageFilename = $@"{FailoverData.FullName}\{dinfo.Key}\BackImageFilename.jpg";

                    //    site.SaveDetectInfo(dinfo.Value);
                    //    site.InsertTimeLog(dinfo.Value);
                    //}

                    FailoverData.Delete(true);
                }
                catch (Exception ex)
                {
                    LogFile.WriteLog($"SendFailoverData() Error\n(Message)\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");

                }

            }
        }

        #endregion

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
            IsUseNotDetectCar = (AppConfiguration.GetAppConfig("IsUseNotDetectCar") == null ? false : Convert.ToBoolean(AppConfiguration.GetAppConfig("IsUseNotDetectCar").ToString()));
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

            // 데이터 저장 일수
            TempSaveDay = (AppConfiguration.GetAppConfig("TempSaveDay") == null ? 1 : AppConfiguration.GetAppConfig("TempSaveDay").ToInt());
            ResultSaveDay = (AppConfiguration.GetAppConfig("ResultSaveDay") == null ? 1 : AppConfiguration.GetAppConfig("ResultSaveDay").ToInt());

            // 시스템 이중화 설정
            IsUseFailover = bool.Parse((AppConfiguration.GetAppConfig("IsUseFailover") == null ? "false" : AppConfiguration.GetAppConfig("IsUseFailover")));
            FailoverSavePercent = double.Parse((AppConfiguration.GetAppConfig("FailoverSaveDataDrivePercent") == null ? "0.8" : AppConfiguration.GetAppConfig("FailoverSaveDataDrivePercent")));

            // (최대치 조정)
            FailoverSavePercent = FailoverSavePercent >= 0.8 ? 0.8 : FailoverSavePercent;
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
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));

                if (Sinfo.ContainsKey(nameof(DFSServer)))
                {
                    LogFile.WriteLog("Load Save Data => DFSServer");
                    DFSServer = JsonConvert.DeserializeObject<ServerInfo>(Sinfo[nameof(DFSServer)].ToString());
                }
                else
                {
                    DFSServer = new ServerInfo();
                }
            }
            else
            {
                // DFSServer 정보 백업
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));
                Sinfo[nameof(DFSServer)] = JObject.Parse(JsonConvert.SerializeObject(DFSServer));
                File.WriteAllText(path, Sinfo.ToString());
            }

            DFSServer.IDx = Convert.ToInt32(DFSServerId);
            LogFile.WriteLog($"DFS Server ID = {DFSServer.IDx}");

            //-----------------------------------------------------------------------------

            String PlatformServerID = (AppConfiguration.GetAppConfig("Platform_Server_ID") == null ? "23" : AppConfiguration.GetAppConfig("Platform_Server_ID"));
            PlatformServer = GetServerInfo(PlatformServerID);

            if (PlatformServer == null)
            {
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));

                if (Sinfo.ContainsKey(nameof(PlatformServer)))
                {
                    LogFile.WriteLog("Load Save Data => PlatformServer");
                    PlatformServer = JsonConvert.DeserializeObject<ServerInfo>(Sinfo[nameof(PlatformServer)].ToString());
                }
                else
                {
                    PlatformServer = new ServerInfo();
                    PlatformServer.IP = "127.0.0.1";
                    PlatformServer.Port = 8080;
                }
            }
            else
            {
                // PlatformServer 정보 백업
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));
                Sinfo[nameof(PlatformServer)] = JObject.Parse(JsonConvert.SerializeObject(PlatformServer));
                File.WriteAllText(path, Sinfo.ToString());
            }

            PlatformServer.IDx = Convert.ToInt32(PlatformServerID);
           

            if (PlatformServer.IP != "127.0.0.1")
            {
                PlatformDBInfo.DBIP = PlatformServer.IP;
                PlatformDBInfo.DBPort = "3306";
            }
            else
            {
                PlatformDBInfo.DBPort = "0";
            }

            //if (PlatformDBInfo.DBPort != "0")
            //{
            //    LogFile.WriteLog($"Platform Server ID = {PlatformServer.IDx}");
            //    LogFile.WriteLog($"Platform Server IP = {PlatformServer.IP}, Port = {PlatformServer.Port}");
            //}
            //else
            //{
            //    LogFile.WriteLog($"Platform Server is Null");

            //}


            //-----------------------------------------------------------------------------

            String ImageServerID = (AppConfiguration.GetAppConfig("Image_Server_ID") == null ? "30" : AppConfiguration.GetAppConfig("Image_Server_ID"));
            ImageServer = GetServerInfo(ImageServerID);

            if (ImageServer == null)
            {
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));

                if (Sinfo.ContainsKey(nameof(ImageServer)))
                {
                    LogFile.WriteLog("Load Save Data => ImageServer");
                    ImageServer = JsonConvert.DeserializeObject<ServerInfo>(Sinfo[nameof(ImageServer)].ToString());
                }
                else
                {
                    ImageServer = new ServerInfo();
                    ImageServer.IP = "127.0.0.1";
                    ImageServer.Port = 8080;
                }
            }
            else
            {
                // ImageServer 정보 백업
                string path = PathInfo.DBBackup.ServerInfo.ServerInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));
                Sinfo[nameof(ImageServer)] = JObject.Parse(JsonConvert.SerializeObject(ImageServer));
                File.WriteAllText(path, Sinfo.ToString());
            }

            ImageServer.IDx = Convert.ToInt32(ImageServerID);
            LogFile.WriteLog($"Image Server ID = {ImageServer.IDx}");

            //-----------------------------------------------------------------------------

            String LedServerIP = (AppConfiguration.GetAppConfig("LED_Server_IP") == null ? "127.0.0.1" : AppConfiguration.GetAppConfig("LED_Server_IP"));
            String LedServerPort = (AppConfiguration.GetAppConfig("LED_Server_Port") == null ? "4574" : AppConfiguration.GetAppConfig("LED_Server_Port"));
            LedServer = new ServerInfo();
            LedServer.IP = LedServerIP;
            LedServer.Port = Convert.ToInt32(LedServerPort);

            LogFile.WriteLog($"Led Server IP = {LedServer.IP}");
            LogFile.WriteLog($"Led Server Port = {LedServer.Port}");

            IsSendTP = bool.Parse(AppConfiguration.GetAppConfig("IsSendTP") == null ? "false" : AppConfiguration.GetAppConfig("IsSendTP"));
            if (IsSendTP)
            {
                string TPServerId = (AppConfiguration.GetAppConfig("TPServer") == null ? "40" : AppConfiguration.GetAppConfig("TPServer"));
                TPServer = GetServerInfo(TPServerId);
            }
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

                // 사이트 데이터 백업
                SaveSiteData();
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"DB exception ==> {ex.Message}");
                LogFile.WriteLog("Load Save Data => LoadDFSSiteInfo");

                string path = PathInfo.DBBackup.SiteInfo.SiteInfoJson;
                JObject Sinfo = JObject.Parse(File.ReadAllText(path));

                Sites.Clear();

                if (Sinfo.ContainsKey(nameof(Sites)))
                {
                    JArray sinfos = JArray.Parse(Sinfo[nameof(Sites)].ToString());

                    foreach (JObject sinfo in sinfos)
                    {
                        SiteInfo site = new SiteInfo();
                        site.Deserialize(sinfo);

                        Sites.Add(site);
                    }
                }
                return;
            }
        }

        public void SaveSiteData()
        {
            // 사이트 데이터 백업
            string path = PathInfo.DBBackup.SiteInfo.SiteInfoJson;
            JObject Sinfo = JObject.Parse(File.ReadAllText(path));

            JArray sinfos = new JArray();
            foreach (SiteInfo sinfo in Sites)
            {
                sinfos.Add(sinfo.Serialize());
            }

            Sinfo[nameof(Sites)] = sinfos;

            File.WriteAllText(path, Sinfo.ToString());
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
            string connStr = "";
            try
            {
                connStr = DBInfo.GetConnectString();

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
                LogFile.WriteLog($"Query Falied ===> (Conn)\n{connStr}\n(Query)\n{strQuery}\n(Message)\n{ex.Message}");
                return 0;
            }

            return ret;
        }

        public int ExecutePlatformQuery(String strQuery)
        {
            int ret = 0;
            string connStr = "";
            try
            {
                connStr = PlatformDBInfo.GetConnectString();

                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    MySqlCommand cmd = new MySqlCommand(@strQuery, conn);
                    ret = cmd.ExecuteNonQuery();
                    LogFile.WriteLog($"ExecutePlatformQuery Result : {ret} ===> {strQuery}");
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"Query ExecutePlatformQuery ===> (Conn)\n{connStr}\n(Query)\n{strQuery}\n(Message)\n{ex.Message}");
                return 0;
            }

            return ret;
        }

        #endregion
    }
}
