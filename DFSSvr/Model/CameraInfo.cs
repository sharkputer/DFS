using DFSSvr.Web;
using IctSkCommon;
using IctSkCommon.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Rtsp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using System.Xml;
using static DFSSvr.Model.RTSPLPRMetaData;
using static IctSkCommon.Client.WebClientRequest;

namespace DFSSvr.Model
{
    public class CameraInfo : DeviceInfo
    {
        #region [ Field ]

        private bool _bIsThreadContinue = false;
        private Thread WorkerThread = null;
        AutoResetEvent _threadEvent = new AutoResetEvent(false);
        //List<LPRData> _LPRInfoList = new List<LPRData>();
        private AsyncLPRSock ClientSock = null;

        DispatcherTimer _connectCheckTimer = null;

        #region [LPRInfoList]

        Queue<LPRData> _LPRInfoList = new Queue<LPRData>();

        object lockLPRInfoList = new object();

        LPRData DequeueLPRList()
        {
            lock(lockLPRInfoList)
            {
                return _LPRInfoList.Dequeue();
            }
        }

        void EnqueueLPRList(LPRData data)
        {
            lock(lockLPRInfoList)
            {
                _LPRInfoList.Enqueue(data);
            }
        }

        int CountLPRList()
        {
            lock (lockLPRInfoList)
            {
                return _LPRInfoList.Count;
            }
        }

        #endregion

        #endregion

        #region [ RTSP ]
        #region [Field]
        RTSPClient rtspClient = null;
        public const int H264_CODEC = 27;
        public const int H265_CODEC = 173;
        bool h264 = false;
        bool h265 = false;
        int nCodecID = 0;
        int IsSuccess = 0;
        bool ignoreEvent = true;
        #endregion

        #region [LPRInfoList]

        Queue<string> _LPRInfoList_RTSP = new Queue<string>();

        private ObservableCollection<RTSPLPRMetaData> _LPRList;
        public ObservableCollection<RTSPLPRMetaData> LPRList
        {
            get { return (this._LPRList) ?? (this._LPRList = new ObservableCollection<RTSPLPRMetaData>()); }
        }

        object lockLPRInfoList_RTSP = new object();

        string DequeueLPRList_RTSP()
        {
            lock (lockLPRInfoList_RTSP)
            {
                return _LPRInfoList_RTSP.Dequeue();
            }
        }

        void EnqueueLPRList_RTSP(string data)
        {
            lock (lockLPRInfoList_RTSP)
            {
                _LPRInfoList_RTSP.Enqueue(data);
            }
        }

        int CountLPRList_RTSP()
        {
            lock (lockLPRInfoList_RTSP)
            {
                return _LPRInfoList_RTSP.Count;
            }
        }

        #endregion

        public bool ConnectLPR_RTSP()
        {
            try
            {
                Disconnect();

                string rtspUrl = "";

                rtspUrl = $"rtsp://{IP}:{Port}/video1";

                if (!String.IsNullOrEmpty(rtspUrl))
                {
                    if (rtspClient != null)
                        Disconnect();

                    _bIsThreadContinue = true;
                    WorkerThread = new Thread(DoJob_RTSP);
                    WorkerThread.IsBackground = true;
                    WorkerThread.Start();

                    rtspClient = new RTSPClient();
                    rtspClient.Received_SPS_PPS += (byte[] sps, byte[] pps) =>
                    {
                        h264 = true;
                        nCodecID = H264_CODEC;      // 27 -> H.264
                    };

                    rtspClient.Received_VPS_SPS_PPS += (byte[] vps, byte[] sps, byte[] pps) =>
                    {
                        h265 = true;
                        nCodecID = H265_CODEC;     // 173 -> H.265(HEVC)
                    };

                    // Video Close Event Handler
                    rtspClient.Received_Close += RtspClient_Received_Close;

                    // Receive Metadata
                    rtspClient.Received_Meta += RtspClient_Received_Meta;

                    // Connect to RTSP Server
                    rtspClient.Connect(rtspUrl,
                        RTSPClient.RTP_TRANSPORT.TCP,
                        RTSPClient.MEDIA_REQUEST.VIDEO_ONLY,
                        UserID,
                        UserPwd);
                }

                Thread.Sleep(3000);
                ignoreEvent = false;

                return true;
            }
            catch (Exception ex)
            {
                LogFile.WriteLog(ex.Message);
                return false;
            }
        }

        private void RtspClient_Received_Meta(string xmlData)
        {
            if (xmlData != null && !ignoreEvent)
            {
                Task.Run(() => Parse(xmlData));
            }
        }

        private void DoJob_RTSP()
        {
            try
            {
                while (_bIsThreadContinue)
                {
                    if (LPRList.Count > 0)
                    {
                        RTSPLPRMetaData MetaData = new RTSPLPRMetaData();
                        MetaData = LPRList[0];
                        LPRList.RemoveAt(0);

                        Stopwatch stopwatch = new Stopwatch();
                        stopwatch.Start();

                        while (true)
                        {
                            if(stopwatch.ElapsedMilliseconds >= 3000)
                            {
                                LogFile.WriteLog("stopwatch time out.");
                                break;
                            }

                            List<RTSPLPRMetaData> ChildMetaData = LPRList.Where(item => item.Parent == MetaData.Parent).ToList();

                            ChildMetaData.ToList().ForEach(item =>
                            {
                                if (!string.IsNullOrEmpty(item.LPRCarNum)) MetaData.LPRCarNum = item.LPRCarNum;
                                if (!string.IsNullOrEmpty(item.LPRImagePath)) MetaData.LPRImagePath = item.LPRImagePath;
                                if (!string.IsNullOrEmpty(item.CarImagePath)) MetaData.CarImagePath = item.CarImagePath;

                                LPRList.Remove(item);
                            });

                            if (MetaData.LPRCarNum != null && MetaData.LPRImagePath != null && MetaData.CarImagePath != null)
                            {
                                DoProcRun_RTSP(MetaData);
                                break;
                            }

                            Thread.Sleep(100);
                        }
                    }
                }
            }
            catch(Exception ex)
            {
                LogFile.WriteLog(ex.Message);
                return;
            }
        }

        public void DoProcRun_RTSP(RTSPLPRMetaData receiveData)
        {
            if (receiveData.LPRCarNum == "")
                return;

            try
            {


                int NowSpeed = 0;

                if (Site.Radar != null)
                {
                    int ThresholdTimeMs = Site.Radar.RadarGetTimeMs;
                    DateTime dt = DateTime.Now.AddMilliseconds(-1 * ThresholdTimeMs);

                    try
                    {
                        if (DateTime.Compare(dt, Site.Radar.LastRecvTime) > 0)
                        {
                            return;
                        }

                        NowSpeed = int.Parse(Site.Radar.TargetSpeed);
                    }
                    catch
                    {
                        NowSpeed = 0;
                    }

                    receiveData.CarSpeed = (short)NowSpeed;

                    if (NowSpeed == 0)
                    {
                        return;
                    }

                    if (receiveData._Direction == LPRMetadata.Direction.Out)
                    {
                        return;
                    }
                }
                else
                {
                    NowSpeed = receiveData.CarSpeed;
                }

                LogFile.WriteLog($"({SiteID}) 번호판 ->{receiveData.LPRCarNum}, 속도->{NowSpeed}, 방향->{receiveData._Direction}");

                //==============================================================================
                // ==> Data 만들기
                //==============================================================================
                string dir = AppDomain.CurrentDomain.BaseDirectory + $@"Result\{DateTime.Now.ToString("yyyy_MM_dd")}\{SiteID}";
                string limitDir = AppDomain.CurrentDomain.BaseDirectory + $@"Result\{DateTime.Now.ToString("yyyy_MM_dd")}\{SiteID}\under" + AppConfiguration.GetAppConfig("LIMIT_SPEED");
                string truckDir = AppDomain.CurrentDomain.BaseDirectory + $@"Result\{DateTime.Now.ToString("yyyy_MM_dd")}\{SiteID}\truck";
                string destFileName = "";
                string strSpeed = receiveData.CarSpeed.ToString();

                DateTime detectTime = DateTime.Now;

                if (Directory.Exists(dir) == false)
                    Directory.CreateDirectory(dir);

                if (Directory.Exists(limitDir) == false)
                    Directory.CreateDirectory(limitDir);

                if (Directory.Exists(truckDir) == false)
                    Directory.CreateDirectory(truckDir);

                if (receiveData.CarSpeed > Convert.ToInt32(
                    GlobalVariable.Instance().LimitSpeed))
                {
                    destFileName = dir;
                }
                else
                {
                    destFileName = limitDir;
                }

                destFileName += $@"\{detectTime.ToString("yyyy_MM_dd_HH_mm_ss_fff")}";
                destFileName += $@"_{strSpeed}_{receiveData.LPRCarNum}.jpg";

                String strDestLPRFileName = destFileName.Replace(".jpg", "_LPR.jpg");

                receiveData.LPR_BackImage_Filename = destFileName;
                receiveData.LPR_Image_Filename = strDestLPRFileName;

                receiveData.SaveBackImage();
                receiveData.SaveImage();

                //==============================================================================
                // [2020-12-05, By Pointor] - Site정보에 Operation Msg 전송
                //==============================================================================
                Site.OperMsg = $"[{detectTime.ToString("yyyy-MM-dd HH:mm:ss")}] - 차량번호 {receiveData.LPRCarNum} 인식되었습니다.";

                //==============================================================================
                // ==> Data 전송 및 저장
                //==============================================================================
                DetectCarInfo carInfo = new DetectCarInfo();
                carInfo.CarSpeed = strSpeed;
                carInfo.DetectTime = detectTime;
                carInfo.CamName = this.DevName;
                carInfo.BackImagePath = destFileName;
                carInfo.LPRImagePath = strDestLPRFileName;
                carInfo.LPRCarNum = receiveData.LPRCarNum;

                // DB Save
                if (GlobalVariable.Instance().IsInsertDB)
                    InsertDB(carInfo);

                // LED 전광판에 전송
                if (GlobalVariable.Instance().IsSendLED)
                    Site.SendLEDData(carInfo);

                // UI List Update
                if (GlobalVariable.Instance().MainVM != null)
                    GlobalVariable.Instance().MainVM.AddCarInfo(carInfo);

            }
            catch (Exception ex)
            {
                LogFile.WriteLog(ex.Message);
                return;
            }
        }

        public void Parse(string xmlData)
        {
            try
            {
                RTSPLPRMetaData metaData = new RTSPLPRMetaData();
                string Data = xmlData.Replace("tt:", "");
                Data = Data.Replace("tod:", "");

                XmlDocument doc = new XmlDocument();
                doc.LoadXml(Data);

                string jsonString = JsonConvert.SerializeXmlNode(doc);
                JObject jsonObject = JObject.Parse(jsonString);

                if (jsonObject["MetaDataStream"]["Event"] != null) return;

                bool isArray = jsonObject.SelectToken("$.MetaDataStream.VideoAnalytics.Frame.Object") is JArray;
                var Object = jsonObject["MetaDataStream"]["VideoAnalytics"]["Frame"]["Object"];

                if (isArray == false)
                {
                    // LPR Number Data

                    // 이벤트가 여러개 들어오는데, 그 중 이미 보낸 데이터를 한번 더 보내는 경우 발견. 처리 안함.
                    if (Object["@Parent"] == null) return;

                    metaData.Parent = Object["@Parent"].ToString();
                    metaData.LPRCarNum = Object["Appearance"]["LicensePlateInfo"]["PlateNumber"]["#text"].ToString();

                    LPRList.Add(metaData);
                } else if (isArray == true)
                {
                    foreach(JObject obj in Object)
                    {
                        // LPR Data
                        if (obj["@ObjectId"] != null && obj["@Parent"] != null)
                        {
                            metaData.Parent = obj["@Parent"].ToString();
                            metaData.LPRImagePath = obj["Appearance"]["ImageRef"].ToString();
                        } 
                        // Car Data
                        else if (obj["@ObjectId"] != null && obj["@Parent"] == null)
                        {
                            metaData.Parent = obj["@ObjectId"].ToString();
                            metaData.CarImagePath = obj["Appearance"]["ImageRef"].ToString();
                        } else
                        {
                            return;
                        }

                        LPRList.Add(metaData);
                    }
                }

                return;
            } catch (Exception ex)
            {
                LogFile.WriteLog(ex.Message);
                return;
            }
        }

        #region [ 데이터 가공 함수 (XML) ]
        //private RTSPLPRMetaData Parse(string xmlData)
        //{
        //    try
        //    {
        //        RTSPLPRMetaData MetaData = new RTSPLPRMetaData();

        //        string[] xmlArray = xmlData.Split(new[] { "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" }, StringSplitOptions.RemoveEmptyEntries);

        //        foreach (string xmlPart in xmlArray)
        //        {
        //            string Data = xmlPart.Replace("tt:", "");
        //            Data = Data.Replace("tod:", "");

        //            XmlDocument xmlDoc = new XmlDocument();
        //            xmlDoc.LoadXml(Data);

        //            XmlNode videoAnalyticsNode = xmlDoc.SelectSingleNode("MetaDataStream/VideoAnalytics");

        //            if (videoAnalyticsNode == null) return null;

        //            XmlNodeList Objects = videoAnalyticsNode.SelectNodes("Frame/Object");

        //            MetaData.CamName = DevName;
        //            if (Objects.Count == 1)
        //            {
        //                MetaData.Type = DataType.L;
        //                MetaData.Parent = Objects[0].Attributes["Parent"].Value;
        //                XmlNode CarNum = xmlDoc.SelectSingleNode("MetaDataStream/VideoAnalytics/Frame/Object/Appearance/LicensePlateInfo/PlateNumber");
        //                MetaData.LPRCarNum = CarNum.InnerText;

        //            }
        //            else if (Objects.Count == 2)
        //            {
        //                MetaData.Type = DataType.C;
        //                foreach (XmlNode Object in Objects)
        //                {
        //                    if (Object.Attributes["ObjectId"].Value.ToInt() < 10000)
        //                    {
        //                        MetaData.CarImagePath = Object.SelectSingleNode("Appearance/ImageRef").InnerText;
        //                        MetaData.DetectTime = Object.SelectSingleNode("Appearance/CaptureTime").InnerText;
        //                    } else
        //                    {
        //                        MetaData.Parent = Object.Attributes["Parent"].Value;
        //                        MetaData.LPRImagePath = Object.SelectSingleNode("Appearance/ImageRef").InnerText;
        //                    }
        //                }
        //            }
        //            else
        //            {
        //                System.Diagnostics.Debug.Write($"Meta Data is missing.");
        //            }
        //        }

        //        return MetaData;
        //    }
        //    catch (XmlException e)
        //    {
        //        System.Diagnostics.Debug.Write($"XML 파싱 오류: {e.Message}");
        //        return null;
        //    }
        //}
        #endregion

        public void Disconnect()
        {
            LogFile.WriteLog("Camera Disconnect !!!!");

            if (rtspClient != null)
            {
                if (IsSuccess == 1)
                {
                    rtspClient.Stop();
                    rtspClient.Stop();
                }
                rtspClient.Stop();
                rtspClient.Stop();
            }
        }

        private void RtspClient_Received_Close()
        {
            h264 = false;
            h265 = false;

            nCodecID = 0;
            IsSuccess = 0;

            rtspClient.Received_Close -= RtspClient_Received_Close;
            rtspClient.Received_Meta -= RtspClient_Received_Meta;
        }
        #endregion [ RTSP ]

        public CameraInfo() : 
            base()
        {
            _connectCheckTimer = new DispatcherTimer();
            _connectCheckTimer.Tick += _connectCheckTimer_Tick;
            _connectCheckTimer.Interval = TimeSpan.FromMinutes(3);
            _connectCheckTimer.Start();
        }

        public bool ConnectLPR()
        {
            DisconnectLPR();

            if (IP == "")
                return false;

            // [2018-10-11, By Pointor ] - Thread 처리
            _bIsThreadContinue = true;
            WorkerThread = new Thread(DoJob);
            WorkerThread.IsBackground = true;
            WorkerThread.Start();

            if (IctSkUtils.SendPing(IP) == true)
            {
                if (ClientSock != null)
                    DisconnectLPR();

                ClientSock = new AsyncLPRSock(IP, 3344);
                ClientSock.OnConnect += ClientSock_OnConnect;
                ClientSock.OnDisconnect += ClientSock_OnDisconnect;
                ClientSock.OnReceive += ClientSock_OnReceive;

                ClientSock.Connect();
            }
            else
                return false;

            return true;
        }

        private void _connectCheckTimer_Tick(object sender, EventArgs e)
        {
            if (ClientSock != null && ClientSock.Connected)
            {
                ClientSock.Login(UserID, UserPwd);
            }

            TimeSpan ts = DateTime.Now - LastRecvTime;

            if (ts.TotalMinutes > 30)
            {
                LogFile.WriteLog($"({SiteID}) ({DevName}) - 지정시간동안 데이터가 들어오지 않아 재접속을 수행합니다.");

                // 3분 동안 들어온 LPR 데이터가 없으면 재접속 한다.
                // 20211209 shark 30분으로 변경
                ReconnectSock();
            }
        }

        public void ReconnectSock()
        {
            // Close Connection
            if (ClientSock != null)
            {
                ClientSock.OnReceive -= ClientSock_OnReceive;

                ClientSock.Close();
                ClientSock.OnConnect -= ClientSock_OnConnect;
                ClientSock.OnDisconnect -= ClientSock_OnDisconnect;
                ClientSock.OnReceive -= ClientSock_OnReceive;

                ClientSock = null;
            }

            // Connect 
            if (IctSkUtils.SendPing(IP) == true)
            {
                ClientSock = new AsyncLPRSock(IP, 3344);
                ClientSock.OnConnect += ClientSock_OnConnect;
                ClientSock.OnDisconnect += ClientSock_OnDisconnect;
                ClientSock.OnReceive += ClientSock_OnReceive;

                ClientSock.Connect();
            }
            else
            {

            }

            // 받은 시간 초기화
            LastRecvTime = DateTime.Now;
        }

        void ClientSock_OnReceive(LPRData receiveData)
        {
            if (receiveData != null)
            {
                if (receiveData.Command == -30719)
                {
                    receiveData.CamName = DevName;
                    EnqueueLPRList(receiveData);
                    _threadEvent.Set();
                    LastRecvTime = DateTime.Now;
                }
                else if (receiveData.Command == -32767)
                {
                    // Logon Message
                    // Do Nothing
                    LogFile.WriteLog($"({SiteID}) Login 정보를 수신했습니다");
                }

                //LastRecvTime = DateTime.Now;
            }
        }

        void ClientSock_OnDisconnect(AsyncLPRSock sender)
        {
            LogFile.WriteLog($"({SiteID}) LPR Socket Disconnect!!!");

            ClientSock.Login(UserID, UserPwd);
        }

        void ClientSock_OnConnect(AsyncLPRSock sender, bool connected)
        {
            LogFile.WriteLog($"({SiteID}) LPR Socket Connect!!!");

            //Site.AlertDictionary.ContainsKey(this) ? Site.AlertDictionary.Remove(this) : ();
            ClientSock.Login(UserID, UserPwd);
        }

        //==============================================================================
        // [2020-05-11, By Pointor] - 실제 카메라에서 들어온 데이터 처리부
        //==============================================================================
        private void DoJob()
        {
            while (_bIsThreadContinue)
            {
                _threadEvent.WaitOne();
                if (_bIsThreadContinue == false)
                    break;

                while (CountLPRList() > 0) 
                {
                    LPRData receiveData = DequeueLPRList();

                    // Parse Data
                    receiveData.DataParse(receiveData.Data, receiveData.DataSize - 2);

                    #region [ UnUsed ]
                    /*
                    // Make LPR Folder
                    DateTime detectTime = IctSkUtils.EpochFromLong(receiveData.MetaData.LPRTime);
                    String dir = AppDomain.CurrentDomain.BaseDirectory + @"\LPR\";
                    dir += detectTime.ToString("yyyy_MM") + @"\";
                    dir += detectTime.ToString("dd");

                    Directory.CreateDirectory(dir);

                    // Make Filename
                    receiveData.LPR_Image_Filename = dir + @"\" + detectTime.ToString("yyyy_MM_dd_HH_mm_ss_");
                    receiveData.LPR_Image_Filename += DateTime.Now.ToString("fff");
                    receiveData.LPR_BackImage_Filename = receiveData.LPR_Image_Filename;

                    receiveData.LPR_Image_Filename += receiveData.LPRCarNum + ".jpg";
                    receiveData.LPR_BackImage_Filename += receiveData.LPRCarNum + "_back.jpg";

                    // Save Image Data
                    receiveData.SaveImage();
                    receiveData.SaveBackImage();

                    // Display Viewer
                    if (File.Exists(receiveData.LPR_BackImage_Filename) &&
                        File.Exists(receiveData.LPR_Image_Filename))
                    {
                        ImageInfo _ImageInfo = new ImageInfo();
                        _ImageInfo.Data = File.ReadAllBytes(receiveData.LPR_BackImage_Filename);
                        _ImageInfo.LPRData = File.ReadAllBytes(receiveData.LPR_Image_Filename);
                        DateTime newDate = detectTime;

                        Dispatcher.Invoke(_onImagereceived, new Object[] { _ImageInfo });
                    }

                    // Display ListBox
                    if (MainWin != null)
                        MainWin.AddLPRResult(receiveData);

                    // Save LPR Log
                    lock (writeLock)
                    {
                        File.AppendAllText(GlobalVariable.LPRResultLogFilename, receiveData.ToLogString() + Environment.NewLine);
                    }

                    // Insert DB
                    InsertDB(receiveData);
                    */
                    #endregion
                    DoProcRun(receiveData);

                    //_LPRInfoList.RemoveAt(0);
                }
            }
        }

        private bool IsTruckDateTimeCheck()
        {
            if (GlobalVariable.Instance().JejuWeb.IsCheckDetectLimitTime == false)
                return true;

            if (DateTime.Now.DayOfWeek == DayOfWeek.Saturday ||
                DateTime.Now.DayOfWeek == DayOfWeek.Sunday)
                return false;

            DateTime st1 = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 07, 30, 00);
            DateTime en1 = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 09, 00, 00);
            DateTime st2 = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 13, 30, 00);
            DateTime en2 = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 16, 00, 00);

            DateTime cur = DateTime.Now;

            if((st1 <= cur && cur < en1) ||  (st2 <= cur && cur < en2))
            {
                return true;
            }

            return false;
        }

        public void DoProcRun(LPRData receiveData)
        {
            if (receiveData.LPRCarNum == "")
                return;
            
            try
            {
               

                int NowSpeed = 0;

                if (Site.Radar != null)
                {
                    int ThresholdTimeMs = Site.Radar.RadarGetTimeMs;
                    DateTime dt = DateTime.Now.AddMilliseconds(-1 * ThresholdTimeMs);

                    try
                    {
                        if (DateTime.Compare(dt, Site.Radar.LastRecvTime) > 0)
                        {
                            return;
                        }

                        NowSpeed = int.Parse(Site.Radar.TargetSpeed);
                    }
                    catch
                    {
                        NowSpeed = 0;
                    }

                    receiveData.MetaData.CarSpeed = (short)NowSpeed;

                    if (NowSpeed == 0)
                    {
                        return;
                    }

                    if (receiveData.MetaData._Direction == LPRMetadata.Direction.Out)
                    {
                        return;
                    }
                }
                else
                {
                    NowSpeed = receiveData.MetaData.CarSpeed;
                }
                



                LogFile.WriteLog($"({SiteID}) 번호판 ->{receiveData.MetaData.CarNum}, 속도->{NowSpeed}, 방향->{receiveData.MetaData._Direction}");


                //==============================================================================
                // ==> Data 만들기
                //==============================================================================
                string dir = AppDomain.CurrentDomain.BaseDirectory + $@"Result\{DateTime.Now.ToString("yyyy_MM_dd")}\{SiteID}";
                string limitDir = AppDomain.CurrentDomain.BaseDirectory + $@"Result\{DateTime.Now.ToString("yyyy_MM_dd")}\{SiteID}\under" + AppConfiguration.GetAppConfig("LIMIT_SPEED");
                string truckDir = AppDomain.CurrentDomain.BaseDirectory + $@"Result\{DateTime.Now.ToString("yyyy_MM_dd")}\{SiteID}\truck";
                string destFileName = "";
                string strSpeed = receiveData.MetaData.CarSpeed.ToString();

                // 카메라에서 받은 시간
                //DateTime detectTime = IctSkUtils.Utils.IctSkUtils.EpochFromLong_millisec(receiveData.MetaData.LPRTime);
                // 현재 시간으로 적용
                DateTime detectTime = DateTime.Now;

                if (Directory.Exists(dir) == false)
                    Directory.CreateDirectory(dir);

                if (Directory.Exists(limitDir) == false)
                    Directory.CreateDirectory(limitDir);

                if (Directory.Exists(truckDir) == false)
                    Directory.CreateDirectory(truckDir);

                if (receiveData.MetaData.CarSpeed > Convert.ToInt32(
                    GlobalVariable.Instance().LimitSpeed))
                {
                    destFileName = dir;
                }
                else
                {
                    destFileName = limitDir;
                }

                destFileName += $@"\{detectTime.ToString("yyyy_MM_dd_HH_mm_ss_fff")}";
                destFileName += $@"_{strSpeed}_{receiveData.LPRCarNum}.jpg";

                String strDestLPRFileName = destFileName.Replace(".jpg", "_LPR.jpg");

                receiveData.LPR_BackImage_Filename = destFileName;
                receiveData.LPR_Image_Filename = strDestLPRFileName;

                receiveData.SaveBackImage();
                receiveData.SaveImage();

                //==============================================================================
                // [2020-12-05, By Pointor] - Site정보에 Operation Msg 전송
                //==============================================================================
                Site.OperMsg = $"[{detectTime.ToString("yyyy-MM-dd HH:mm:ss")}] - 차량번호 {receiveData.LPRCarNum} 인식되었습니다.";

                //==============================================================================
                // ==> Data 전송 및 저장
                //==============================================================================
                DetectCarInfo carInfo = new DetectCarInfo();
                carInfo.CarSpeed = strSpeed;
                carInfo.DetectTime = detectTime;
                carInfo.CamName = this.DevName;
                carInfo.BackImagePath = destFileName;
                carInfo.LPRImagePath = strDestLPRFileName;
                carInfo.LPRCarNum = receiveData.LPRCarNum;

                // For Test
                //GlobalVariable.Instance().JejuWeb.DrawInfoText(carInfo, Site);

                // DB Save
                if (GlobalVariable.Instance().IsInsertDB)
                    InsertDB(carInfo);

                // 제주 화물차 운행제한
                if (GlobalVariable.Instance().IsTruckCheck && 
                    GlobalVariable.Instance().JejuWeb != null)
                {
                    if (IsTruckDateTimeCheck() == false)
                    {
                        LogFile.WriteLog($"{carInfo.LPRCarNum} => 단속시간이 아닙니다.");

                    }
                    else
                    {

                        // 화물차 판별
                        bool bIsTruck = false;

                        // 번호 인식 한번 더함
                        GlobalVariable.Instance().JejuWeb.GetLPR(carInfo);

                        if (carInfo.LPRCarNum.Contains("대구"))
                        {
                            carInfo.LPRCarNum = carInfo.LPRCarNum.Replace("대구", "제주");
                            LogFile.WriteLog("대구 => 제주 변환");
                        }

                        //if (carInfo.LPRCarNum.Contains("광주"))
                        //{
                        //    carInfo.LPRCarNum = carInfo.LPRCarNum.Replace("광주", "제주");
                        //    LogFile.WriteLog("광주 => 제주 변환");
                        //}

                        //if (carInfo.LPRCarNum.Contains("서울"))
                        //{
                        //    carInfo.LPRCarNum = carInfo.LPRCarNum.Replace("서울", "제주");
                        //    LogFile.WriteLog("서울 => 제주 변환");
                        //}

                        if (carInfo.LPRCarNum.Contains("세종"))
                        {
                            carInfo.LPRCarNum = carInfo.LPRCarNum.Replace("세종", "제주");
                            LogFile.WriteLog("세종 => 제주 변환");
                        }

                        // 승용 3자리 번호판 제외 (XXX가YYYYY)
                        if (carInfo.LPRCarNum.Length >= 7 && carInfo.LPRCarNum.Length != 8)
                        {
                            string strTmpLPR = carInfo.LPRCarNum.Substring(carInfo.LPRCarNum.Length - 7, 2);
                            int nTmpLPR = Convert.ToInt32(strTmpLPR);

                            // 화물차(특수차 포함) 체크
                            if (nTmpLPR >= 80 && nTmpLPR <= 99)
                            {
                                bIsTruck = true;
                                string truckFilename = truckDir;

                                truckFilename += $@"\{detectTime.ToString("yyyy_MM_dd_HH_mm_ss_fff")}";
                                truckFilename += $@"_{strSpeed}_{carInfo.LPRCarNum}.jpg";

                                String strTruckDestLPRFileName = truckFilename.Replace(".jpg", "_LPR.jpg");

                                // 파일 이동
                                File.Copy(carInfo.BackImagePath, truckFilename);
                                File.Copy(carInfo.LPRImagePath, strTruckDestLPRFileName);

                                // 차량 이미지 변경
                                carInfo.BackImagePath = truckFilename;
                                carInfo.LPRImagePath = strTruckDestLPRFileName;
                            }
                        }

                        // 화물차(특수차 포함) 체크
                        if (bIsTruck)
                        {
                            // 차적 조회 연계 -> 전광판 전송까지
                            GlobalVariable.Instance().JejuWeb.DoProcWeb(carInfo, Site);
                        }
                    }
                }
                else
                {
                    // LED 전광판에 전송
                    if (GlobalVariable.Instance().IsSendLED)
                        Site.SendLEDData(carInfo);
                }                

                // UI List Update
                if (GlobalVariable.Instance().MainVM != null)
                    GlobalVariable.Instance().MainVM.AddCarInfo(carInfo);

                // 이미지 서버에 업로드
                if (GlobalVariable.Instance().IsUploadDB)
                    if (!ReqUploadImageData(carInfo))
                        MakeFailOverFile(carInfo);

            }
            catch( Exception ex)
            {
                LogFile.WriteLog(ex.Message);
                return;
            }
        }

        //public async void UploadDfsData(DetectCarInfo carInfo)
        //{
        //    Byte[] ret = null;

        //    try
        //    {
        //        string strUri = $"http://{GlobalVariable.Instance().ImageServer.IP}:" +
        //            $"{GlobalVariable.Instance().ImageServer.Port}/platform/saveDfsImg.req";

        //        using (MyWebClient client = new MyWebClient())
        //        {

        //            var multipart = new MultipartFormBuilder();

        //            multipart.AddField("access_id", GlobalVariable.Instance().UserID);
        //            multipart.AddField("access_token", GlobalVariable.Instance().AuthToken);
        //            multipart.AddField("event_id", carInfo.Key);
        //            multipart.AddField("site_id", this.SiteID);
        //            multipart.AddField("device_id", $"{this.DBIdx}");

        //            multipart.AddField("enf_img_se_cd_1", "001");
        //            multipart.AddField("event_date_time1", carInfo.DetectTime.ToString("yyyy-MM-dd HH:mm:ss"));
        //            multipart.AddField("ord_1", "1");
        //            multipart.AddFile("image_1", new FileInfo(carInfo.LPRImagePath));

        //            multipart.AddField("enf_img_se_cd_2", "001");
        //            multipart.AddField("event_date_time2", carInfo.DetectTime.ToString("yyyy-MM-dd HH:mm:ss"));
        //            multipart.AddField("ord_2", "2");
        //            multipart.AddFile("image_2", new FileInfo(carInfo.BackImagePath));
        //            client.TimeOut = 3000;

        //            ret = await client.UploadMultipartTaskAsync(strUri, "POST", multipart);
        //            String strRet = Encoding.Default.GetString(ret);

        //            LogFile.WriteLog($"({SiteID}) 이미지 서버 업로드 성공 : {strRet}");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        LogFile.WriteLog($"({SiteID}) 이미지 서버 업로드 실패 Exception ==> " + ex.Message);
        //        return;
        //    }

        //}


        /// <summary>
        /// Image Server Upload 대체 by Shark
        /// </summary>
        /// <param name="carInfo"></param>
        /// <returns></returns>
        public bool ReqUploadImageData(DetectCarInfo carInfo)
        {
            bool Result = false;

            ServerInfo ImageServer = GlobalVariable.Instance().ImageServer;
            string URL = $"http://{ImageServer.IP}:{ImageServer.Port}/platform/saveDfsImg.req";

            string strID = GlobalVariable.Instance().UserID;
            string strAuth = GlobalVariable.Instance().AuthToken;

            RequestMultipart multipart = new RequestMultipart(URL);

            // Access id
            multipart.AddParam("access_id", new FormText() { Text = strID });

            // Access Token
            multipart.AddParam("access_token", new FormText() { Text = strAuth });

            // event_id
            multipart.AddParam("event_id", new FormText() { Text = carInfo.Key });

            // site_id
            multipart.AddParam("site_id", new FormText() { Text = SiteID });

            // device_id
            multipart.AddParam("device_id", new FormText() { Text = DBIdx.ToString() });

            multipart.AddParam("enf_img_se_cd_1", new FormText() { Text = "001" });
            multipart.AddParam("event_date_time1", new FormText() { Text = carInfo.DetectTime.ToString("yyyy-MM-dd HH:mm:ss") });
            multipart.AddParam("ord_1", new FormText() { Text = "1" });
            multipart.AddParam("image_1", new FormFile()
            {
                ContentType = ContentTypes.JPEG,
                FilePath = carInfo.LPRImagePath
            });

            multipart.AddParam("enf_img_se_cd_2", new FormText() { Text = "001" });
            multipart.AddParam("event_date_time2", new FormText() { Text = carInfo.DetectTime.ToString("yyyy-MM-dd HH:mm:ss") });
            multipart.AddParam("ord_2", new FormText() { Text = "2" });
            multipart.AddParam("image_2", new FormFile()
            {
                ContentType = ContentTypes.JPEG,
                FilePath = carInfo.BackImagePath
            });

            ResponseData ResData = multipart.Send();

            if (ResData.IsSuccess)
            {
                try
                {
                    JObject ResJson = JObject.Parse(ResData.Response);
                    if (ResJson.ContainsKey("result_code"))
                    {
                        if (int.Parse(ResJson["result_code"].ToString()) == 0)
                        {
                            Result = true;
                        }
                        else
                            Result = false;

                    }
                    else
                        Result = false;

                }
                catch
                {
                    Result = false;

                }
            }
            else
            {
                LogFile.WriteLog($"ReqUploadImageData Request Error\n(Exception)\n{ResData.Ex.Message}");
                Result = false;
            }

            return Result;
        }

        public void InsertDB(DetectCarInfo recvData)
        {
            String strFileBack = recvData.BackImagePath.Replace(@"\", @"\\");
            String strFileLPR = recvData.LPRImagePath.Replace(@"\", @"\\");

            String strKey = DateTime.Now.ToString("yyyyyMMddHHmmssfff");
            recvData.Key = strKey;

            String strQuery = $"INSERT INTO tb_dfs_lpr_log(id, site_id, device_id, cam_ip, cam_name, car_number, detect_time, car_speed, back_path, lpr_path)" +
                $" VALUES ('{strKey}', '{Site.SiteID}', {this.DBIdx}, '{this.IP}', " +
                $"'{this.DevName}', '{recvData.LPRCarNum}', '{recvData.DetectTime.ToString("yyyy-MM-dd HH:mm:ss")}', " +
                $"{recvData.CarSpeed}, '{recvData.BackImagePath}', '{recvData.LPRImagePath}');";

            int ret = GlobalVariable.Instance().ExecuteQuery(strQuery);

            if(ret == 1)
            {
                LogFile.WriteLog($"({SiteID}) DB 업로드 성공 Query : \n{strQuery}");
            }
            else
            {
                LogFile.WriteLog($"({SiteID}) DB 업로드 실패 Query : \n{strQuery}");
            }
        }


        public void DisconnectLPR()
        {
            if (WorkerThread != null)
            {
                _bIsThreadContinue = false;
                _threadEvent.Set();
                WorkerThread.Join();
            }

            if (ClientSock != null)
            {
                ClientSock.OnReceive -= ClientSock_OnReceive;

                ClientSock.Close();
                ClientSock.OnConnect -= ClientSock_OnConnect;
                ClientSock.OnDisconnect -= ClientSock_OnDisconnect;
                ClientSock = null;

            }
        }

        public String GetRtspURL()
        {
            String url = "";

            if (DevType == "032")
            {
                url = $"rtsp://{IP}:{Port}/video1";
            } else
            {
                url = $"rtsp://{IP}/sub";
            }

            return url;
        }

        public String GetRtspURLWithAuthInfo()
        {
            String url = $"rtsp://{UserID}:{UserPwd}@{IP}/sub";

            return url;
        }

        public override String MakeUpdateStatusQuery()
        {
            String strQuery = $"UPDATE tb_device_info " +
                $"SET device_con_status_cd='{GetStatus()}', " +
                $"mod_date_time='{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}', " +
                $"device_disp_status='검지중' " +
                $"WHERE device_id={DBIdx}";

            return strQuery;
        }

        public void MakeFailOverFile(DetectCarInfo detectinfo)
        {
            string SaveFolderPath = $@"{PathInfo.Failover.BeforeUpload.GetSaveFolderPath()}\{DateTime.Now.ToString("HH-mm-ss-fff")}_{SiteID}";

            JObject FailoverData = new JObject();

            FailoverData["SiteInfo"] = Site.Serialize();
            FailoverData["DetectCarInfo"] = detectinfo.Serialize();

            PathInfo.ConfirmAndCreateFolder(SaveFolderPath);

            // Save Serialize
            string SerializePath = $@"{SaveFolderPath}\Failover.json";
            File.WriteAllText(SerializePath, FailoverData.ToString());

            // Save Image
            string LPRImageFilePath = $@"{SaveFolderPath}\LPRImageFilename.jpg";
            string BackImageFilenamePath = $@"{SaveFolderPath}\BackImageFilename.jpg";

            File.Copy(detectinfo.LPRImagePath, LPRImageFilePath, true);
            File.Copy(detectinfo.BackImagePath, BackImageFilenamePath, true);
        }
    }
}
