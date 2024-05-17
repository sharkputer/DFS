using DFSSvr.Model;
using IctSkCommon;
using IctSkCommon.Utils;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;

namespace DFSSvr.ViewModel
{
    public class MainWindowVM : Notifier
    {

        #region [ Field ]

        private String _SystemDate;
        public String SystemDate
        {
            set { _SystemDate = value; OnPropertyChanged("SystemDate"); }
            get { return _SystemDate; }
        }

        private String _SystemTime;
        public String SystemTime
        {
            set { _SystemTime = value; OnPropertyChanged("SystemTime"); }
            get { return _SystemTime; }
        }

        private ObservableCollection<SiteInfo> _Sites;
        public ObservableCollection<SiteInfo> Sites
        {
            get { return _Sites; }
            set { _Sites = value; OnPropertyChanged("Sites"); }
        }

        private SiteInfo _SelectedSite;
        public SiteInfo SelectedSite
        {
            set { _SelectedSite = value; OnPropertyChanged("SelectedSite"); }
            get { return _SelectedSite; }
        }

        private DetectCarInfo _CurSelCarInfo;
        public DetectCarInfo CurSelCarInfo
        {
            set { _CurSelCarInfo = value; OnPropertyChanged("CurSelCarInfo"); }
            get { return _CurSelCarInfo; }
        }

        private ObservableCollection<DetectCarInfo> _DetectCars;
        public ObservableCollection<DetectCarInfo> DetectCars
        {
            get { return _DetectCars; }
            set { _DetectCars = value; OnPropertyChanged("DetectCars"); }
        }

        DispatcherTimer _systemTimer = new DispatcherTimer();
        DispatcherTimer _statusTimer = new DispatcherTimer();
        private int CurDay = 0;

        #endregion


        #region [ Command ]

        private ICommand _PlatformConnectCommand;
        public ICommand PlatformConnectCommand
        {
            get { return _PlatformConnectCommand ?? new RelayCommand(OnPlatformConnect); }
        }

        public void OnPlatformConnect()
        {
            ServerInfo srv = GlobalVariable.Instance().PlatformServer;
            String strUri = $@"http://{srv.IP}:{srv.Port}/";
            System.Diagnostics.Process.Start("explorer.exe", strUri);
        }


        private ICommand _CameraConnectCommand;
        public ICommand CameraConnectCommand
        {
            get { return _CameraConnectCommand ?? new RelayCommand(OnCameraConnect, CanCameraConnect); }
        }

        public void OnCameraConnect()
        {
            CameraInfo camInfo = SelectedSite.CamInfo;
            String strUri = $@"http://{camInfo.IP}/";
            System.Diagnostics.Process.Start("explorer.exe", strUri);
        }

        public bool CanCameraConnect()
        {
            return (SelectedSite != null);
        }

        private ICommand _VideoConnectCommand;
        public ICommand VideoConnectCommand
        {
            get { return _VideoConnectCommand ?? new RelayCommand(OnVideoConnect, CanVideoConnect); }
        }

        public void OnVideoConnect()
        {
            CameraInfo camInfo = SelectedSite.CamInfo;

            if(camInfo != null)
            {
                try
                {
                    VideoViewerWin win = new VideoViewerWin(camInfo);
                    win.ShowDialog();
                }
                catch(Exception ex)
                {
                    LogFile.WriteLog(ex.Message);
                    return;
                }
                
            }
        }

        public bool CanVideoConnect()
        {
            return (SelectedSite != null);
        }


        private ICommand _SettingCommand;
        public ICommand SettingCommand
        {
            get { return _SettingCommand ?? new RelayCommand(OnSetting); }
        }

        public void OnSetting()
        {
            // For Test
            DeleteOldFolder();

        }
        #endregion

        public MainWindowVM()
        {
            _systemTimer.Interval = TimeSpan.FromMilliseconds(1000);
            _systemTimer.Tick += _systemTimer_Tick;
            _systemTimer.Start();

            // 상태 체크 타이머
            _statusTimer.Interval = TimeSpan.FromMinutes(3);
            _statusTimer.Tick += _statusTimer_Tick;
            _statusTimer.Start();

            Sites = GlobalVariable.Instance().Sites;
            DetectCars = new ObservableCollection<DetectCarInfo>();

            GlobalVariable.Instance().MainVM = this;


            foreach (SiteInfo s in Sites)
            {
                s.ConnectDev();
            }

            // 타이머에서 자동으로 실행 됨
            DeleteOldFolder();

            _ContimeUpdateTimer = new System.Threading.Timer(ContimeUpdateTimer_Tick, null, TimeSpan.FromSeconds(0), TimeSpan.FromSeconds(60));

        }

        #region [ 타이머, 데이터 전송 ]
        private static System.Threading.Timer _ContimeUpdateTimer;

        internal static void ResetTimer(TimeSpan newtime)
        {
            _ContimeUpdateTimer.Change(TimeSpan.FromSeconds(60), newtime);
        }

        private void ContimeUpdateTimer_Tick(object sender)
        {
            ContimeUpdateTimer();
        }

        private void ContimeUpdateTimer()
        {
            ServerInfo serin = GlobalVariable.Instance().DFSServer;
            ObservableCollection<SiteInfo> SiteLi = GlobalVariable.Instance().Sites;
            SiteInfo SiteSel = SiteLi[0];
            int deviceId = serin.IDx;
            string curTime = (DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            string siteID = SiteSel.SiteID;

            try
            {

                string query = $"INSERT INTO tb_device_status_cur(site_id, device_id, con_time, text_data )" +
                                $" VALUES ('{siteID}', {deviceId}, '{curTime}', " +
                                $"'자동갱신 정보입니다') " +
                                $" ON DUPLICATE KEY UPDATE con_time = VALUES(con_time), text_data = VALUES(text_data)";

                GlobalVariable.Instance().ExecuteQuery(query);

            }
            catch (Exception ex)
            {
                LogFile.WriteLog(ex.ToString());
            }
        }
            #endregion

        private void _statusTimer_Tick(object sender, EventArgs e)
        {
            foreach (SiteInfo s in Sites)
            {
                s.UpdateStatus();
            }

            // 이전 데이터 삭제
            if (CurDay != DateTime.Now.Day)
            {
                CurDay = DateTime.Now.Day;

                DeleteOldFolder();
            }
        }

        public async void DeleteOldFolder()
        {
            LogFile.WriteLog("=====================================================");
            LogFile.WriteLog("이전 데이터 삭제 시작");
            LogFile.WriteLog("=====================================================");

            await Task.Run(() =>
            {
                string dir = AppDomain.CurrentDomain.BaseDirectory + $@"Result\";

                String[] folders = Directory.GetDirectories(dir);

                foreach (String f in folders)
                {
                    string[] dayDir = f.Split(new char[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);

                    DateTime oldDay = DateTime.Now - TimeSpan.FromDays(GlobalVariable.Instance().SaveDays);

                    if (dayDir[dayDir.Length - 1].CompareTo(oldDay.ToString("yyyy_MM_dd")) < 0)
                    {
                        try
                        {
                            GC.Collect();
                            GC.WaitForPendingFinalizers();
                            DirectoryInfo di = new DirectoryInfo(f);
                            di.Delete(true);   // true 넣으면 파일 존재시에도 무조건 삭제
                        }
                        catch (Exception ex)
                        {
                            LogFile.WriteLog(ex.Message);
                            return;
                        }
                    }
                }
            });

            LogFile.WriteLog("=====================================================");
            LogFile.WriteLog("이전 데이터 삭제 종료");
            LogFile.WriteLog("=====================================================");

            return;
        }

        private void _systemTimer_Tick(object sender, EventArgs e)
        {
            SystemDate = DateTime.Now.ToString("yyyy-MM-dd");
            SystemTime = DateTime.Now.ToString("HH:mm:ss");
        }

        private object AddLock = new object();

        public void AddCarInfo(DetectCarInfo info)
        {
            lock(AddLock)
            {
                CurSelCarInfo = info;

                if (DetectCars.Count > GlobalVariable.Instance().ShowLimitNum)
                    DetectCars.RemoveAt(GlobalVariable.Instance().ShowLimitNum);

                DetectCars.Insert(0, info);
            }
        }

    }
}
