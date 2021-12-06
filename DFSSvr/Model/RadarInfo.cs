using RadarLib;
using RadarLib.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using log4net;
using IctSkCommon.Utils;

namespace DFSSvr.Model
{
    public class RadarInfo : DeviceInfo
    {
        private readonly ILog log = LogManager.GetLogger(typeof(RadarInfo));

        #region [ Field ]
        public LiveSecuRadar Radar { set; get; }
        public bool IsConnected { set; get; }

        public string TargetSpeed { set; get; }
        public int FixSpeed { get; set; }
        public int MaxSpeed { get; set; }

        public int RadarGetTimeMs { get; set; }

        #endregion

        public RadarInfo()
        {
            Radar = new LiveSecuRadar();
            FixSpeed = GlobalVariable.Instance().FixSpeed;
            MaxSpeed = GlobalVariable.Instance().MaxSpeed;
            RadarGetTimeMs = GlobalVariable.Instance().RadarGetTimeMs;
        }

        public void Connect()
        {
            Radar.onStatusChanged += OnStatusChanged;
            Radar.onReceiveDataCallback += OnRecvData;

            Radar.ConnectRadar(IP, Port, LvscRadarConnectType.Ls2dr);
        }

        public void Disconnect()
        {
            Radar.onStatusChanged -= OnStatusChanged;
            Radar.onReceiveDataCallback -= OnRecvData;

            Radar.DisconnectRadar();            
        }

        private void OnStatusChanged(bool isConnect)
        {
            IsConnected = isConnect;
        }

        private void OnRecvData(RadarObjectDetectInfo data)
        {
            try
            {
                if (data is null)
                {
                    return;
                }

                if (data.TargetSpeed is null)
                {
                    return;
                }

                if (data.Direction.Equals("None") || data.TargetSpeed.Equals("0"))
                {
                    return;
                }
                

                if (data.Direction == RadarDir.Comming)
                {
                    // 보정 값 추가

                    int nowspeed = 0;

                    if (MaxSpeed != -1)
                    {
                        nowspeed = (int.Parse(data.TargetSpeed) + FixSpeed) > MaxSpeed ? MaxSpeed : (int.Parse(data.TargetSpeed) + FixSpeed);
                    }
                    else
                    {
                        nowspeed = int.Parse(data.TargetSpeed) + FixSpeed;
                    }


                    TargetSpeed = nowspeed.ToString();

                    Site.OperMsg = $"Radar 방향 -> Comming, 속도 -> {TargetSpeed}";

                    try
                    {
                        int speed = int.Parse(TargetSpeed);
                        Site.SendLEDRadarData(speed);

                    }
                    catch { }


                    LastRecvTime = DateTime.Now;
                }
                
            }
            catch (Exception ex)
            {
                LogFile.WriteLog(ex.Message);
                return;
            }
        }
    }
}
