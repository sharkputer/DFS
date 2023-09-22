using RadarLib;
using RadarLib.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using IctSkCommon.Utils;
using Newtonsoft.Json.Linq;

namespace DFSSvr.Model
{
    public class RadarInfo : DeviceInfo
    {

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

                    Site.OperMsg = $"레이더 방향 -> Comming, 속도 -> {TargetSpeed}";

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

        #region [ Serialize & Deserialize ]

        public override JObject Serialize()
        {
            JObject json = base.Serialize();

            json[nameof(FixSpeed)] = FixSpeed.ToString();
            json[nameof(MaxSpeed)] = MaxSpeed.ToString();
            json[nameof(RadarGetTimeMs)] = RadarGetTimeMs.ToString();

            return json;
        }

        public override void Deserialize(JObject json, SiteInfo site)
        {
            if (json == null)
                return;

            FixSpeed = int.Parse(json[nameof(FixSpeed)].ToString());
            MaxSpeed = int.Parse(json[nameof(MaxSpeed)].ToString());
            RadarGetTimeMs = int.Parse(json[nameof(RadarGetTimeMs)].ToString());

            base.Deserialize(json, site);
        }

        #endregion
    }
}
