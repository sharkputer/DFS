using DFSSvr.Decode;
using DFSSvr.Model;
using IctSkCommon;
using Rtsp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DFSSvr.ViewModel
{
    static class ScreenInfo
    {
        public static readonly double DpiX;
        public static readonly double DpiY;

        static ScreenInfo()
        {
            const double defaultDpi = 96.0;

            PropertyInfo dpiXProperty =
                typeof(SystemParameters).GetProperty("DpiX", BindingFlags.NonPublic | BindingFlags.Static);
            PropertyInfo dpiYProperty =
                typeof(SystemParameters).GetProperty("Dpi", BindingFlags.NonPublic | BindingFlags.Static);

            DpiX = dpiXProperty != null ? (int)dpiXProperty.GetValue(null, null) : defaultDpi;
            DpiY = dpiYProperty != null ? (int)dpiYProperty.GetValue(null, null) : defaultDpi;
        }
    }

    public class VideoViewerWinVM : Notifier, IDisposable
    {
        #region [ delegate ]
        public delegate void OnReceivedVideo();
        public event OnReceivedVideo OnRecvVideo = null;
        #endregion

        #region [ Field ]
        VideoViewerWin ViewCtrl = null;

        public DateTime LastRecvTime { set; get; }

        public RelayCommand DisconnectCommand { set; get; }
        public RelayCommand PingCommand { set; get; }

        private WriteableBitmap _VideoImage;
        public WriteableBitmap VideoImage
        {
            set { _VideoImage = value; OnPropertyChanged("VideoImage"); }
            get { return _VideoImage; }
        }

        private String _ConnectImg;
        public String ConnectImg
        {
            get { return _ConnectImg; }
            set { _ConnectImg = value; OnPropertyChanged("ConnectImg"); }
        }

        private String _ConnectString;
        public String ConnectString
        {
            get { return _ConnectString; }
            set
            {
                _ConnectString = value;
                OnPropertyChanged("ConnectString");
            }
        }

        private string _cameraName;
        public string CameraName
        {
            get { return _cameraName; }
            set
            {
                _cameraName = value;
                OnPropertyChanged("CameraName");
            }
        }

        private CameraInfo _camInfo;
        public CameraInfo CamInfo
        {
            set
            {
                _camInfo = value;
                if (_camInfo != null)
                    CameraName = _camInfo.DevName;
            }
            get
            {
                return _camInfo;
            }
        }

        #endregion

        #region IsBusy
        private bool isBusy;
        public bool IsBusy
        {
            get { return this.isBusy; }
            set
            {
                if (isBusy != value)
                {
                    this.isBusy = value;
                    OnPropertyChanged("IsBusy");
                }
            }
        }
        #endregion

        #region [ rtsp field ]
        public const int H264_CODEC = 27;
        public const int H265_CODEC = 173;

        RTSPClient rtspClient = null;

        private IntPtr _dllClassPtr = IntPtr.Zero;
        public Byte[] pDecData = new Byte[1920 * 1080 * 3]; // Decode Buffer
        private Thread receivedThread = null;
        #endregion

        public VideoViewerWinVM(VideoViewerWin _viewer)
        {
            IsBusy = false;

            ViewCtrl = _viewer;

            CameraName = "No Video";
            ConnectString = "연결 X";

            ConnectImg = @"/DFSSvr;component/Images/Circle/circle_gray.png";
            
            DisconnectCommand = new RelayCommand(OnDisconnect);
            PingCommand = new RelayCommand(OnPing);
        }

        public CameraInfo CurCamInfo { set; get; }

        public async void Connect(CameraInfo camInfo)
        {
            Disconnect();

            CurCamInfo = camInfo;
            CameraName = camInfo.DevName;
            ConnectString = "연결중...";
            ConnectImg = @"/DFSSvr;component/Images/Circle/circle_yellow.png";

            receivedThread = new Thread(DoConnect);
            receivedThread.Start();

            this.OnRecvVideo += VideoViewerVM_OnRecvVideo;
        }

        private void VideoViewerVM_OnRecvVideo()
        {

            if (VideoImage == null ||
                VideoImage.Width != VideoWidth ||
                VideoImage.Height != VideoHeight)
            {
                VideoImage = new WriteableBitmap(
                    VideoWidth,
                    VideoHeight,
                    ScreenInfo.DpiX,
                    ScreenInfo.DpiY,
                    PixelFormats.Rgb24,
                    null);
            }

            VideoImage.Lock();
            DecodeDll.CopyMemory(VideoImage.BackBuffer, Marshal.UnsafeAddrOfPinnedArrayElement(pDecData, 0)
                , VideoLineSize * VideoHeight);

            VideoImage.AddDirtyRect(new Int32Rect(0, 0, VideoWidth, VideoHeight));
            VideoImage.Unlock();

        }

        public int VideoWidth = 0;
        public int VideoHeight = 0;
        public int VideoLineSize = 0;

        private void DoConnect()
        {
            String rtspString = CurCamInfo.GetRtspURL();
            //String rtspString = "rtsp://192.168.219.123:8554/proxy_105_sub";
            // be advised this file holds 1440 frames 

            if (!String.IsNullOrEmpty(rtspString))
            {
                bool h264 = false;
                bool h265 = false;

                if (rtspClient != null)
                    Disconnect();

                // Create a RTSP Client
                rtspClient = new RTSPClient();

                int nCodecID = 0;

                // The SPS/PPS comes from the SDP data
                // or it is the first SPS/PPS from the H264 video stream
                rtspClient.Received_SPS_PPS += (byte[] sps, byte[] pps) => {
                    h264 = true;
                    nCodecID = H264_CODEC;      // 27 -> H.264
                };

                rtspClient.Received_VPS_SPS_PPS += (byte[] vps, byte[] sps, byte[] pps) => {
                    h265 = true;
                    nCodecID = H265_CODEC;     // 173 -> H.265(HEVC)
                };

                int IsSuccess = 0;

                // Video NALs. May also include the SPS and PPS in-band for H264
                rtspClient.Received_NALs += (List<byte[]> nal_units) => {

                    if ((h264 || h265) && _dllClassPtr == IntPtr.Zero)
                    {
                        ConnectString = "연결";
                        ConnectImg = @"/DFSSvr;component/Images/Circle/circle_green.png";

                        // 연결 완료 -> 데이터 수신중...
                        IsSuccess = DecodeDll.GetInstance(ref _dllClassPtr/*생성된 클래스의 주소*/, nCodecID);//dll의 클래스 인스턴스 생성                        
                    }

                    if (_dllClassPtr != IntPtr.Zero && IsSuccess == 1)
                    {
                        foreach (byte[] nal_unit in nal_units)
                        {
                            /**/
                            byte[] tmpBuf = new byte[nal_unit.Length + 4];
                            tmpBuf[0] = 0x00;
                            tmpBuf[1] = 0x00;
                            tmpBuf[2] = 0x00;
                            tmpBuf[3] = 0x01;
                            Buffer.BlockCopy(nal_unit, 0, tmpBuf, 4, nal_unit.Length);

                            int nRet = 0;

                            nRet = DecodeDll.DecodeH26x(ref _dllClassPtr, tmpBuf, tmpBuf.Length, pDecData,
                                ref VideoWidth, ref VideoHeight, ref VideoLineSize);


                            if (nRet > 0)
                            {
                                if (VideoWidth == 0 ||
                                        VideoHeight == 0 ||
                                        VideoLineSize == 0)
                                    return;

                                ViewCtrl.Dispatcher.BeginInvoke(OnRecvVideo);
                            }

                        }
                    }

                };


                // Connect to RTSP Server
                //ConnectString = "Connecting...";

                rtspClient.Connect(rtspString,
                    RTSPClient.RTP_TRANSPORT.TCP,
                    RTSPClient.MEDIA_REQUEST.VIDEO_ONLY,
                    CurCamInfo.UserID,
                    CurCamInfo.UserPwd);
            }

        }

        public async void Disconnect()
        {
            this.OnRecvVideo -= VideoViewerVM_OnRecvVideo;

            if (CurCamInfo != null)
            {
                await Task.Run(() =>
                {
                    if (rtspClient != null)
                        rtspClient.Stop();

                    if (receivedThread != null &&
                        receivedThread.IsAlive)
                    {
                        receivedThread.Join();
                        receivedThread = null;
                    }

                    if (_dllClassPtr != IntPtr.Zero)
                    {
                        DecodeDll.DeleteInstance(ref _dllClassPtr);
                        _dllClassPtr = IntPtr.Zero;
                    }
                });

                CurCamInfo = null;
            }

            CameraName = "No Video";
            ConnectString = "연결 X";
            ConnectImg = @"/DFSSvr;component/Images/Circle/circle_gray.png";

            return;
        }

        #region [ Popup Menu ]
        public void OnPing()
        {
            if (CurCamInfo == null || CurCamInfo.IP == "")
                return;

            ProcessStartInfo cmdProcess = new ProcessStartInfo();
            cmdProcess.CreateNoWindow = true;
            cmdProcess.FileName = "cmd";
            cmdProcess.Arguments = String.Format("/c ping.exe {0} -t", CurCamInfo.IP);

            Process pro = new Process();
            pro.StartInfo = cmdProcess;
            pro.Start();
        }

        public void OnDisconnect()
        {
            Disconnect();
        }

        public void Dispose()
        {
            Disconnect();
        }
        #endregion

    }
}
