using IctSkCommon;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DFSSvr.Model
{
    public class DetectCarInfo : Notifier
    {
        public String CamName { set; get; }
        public String LPRCarNum { set; get; }
        public String BackImagePath { set; get; }
        public String LPRImagePath { set; get; }
        public DateTime DetectTime { set; get; }
        public String CarSpeed { set; get; }
        public String ImgData { set; get; }

        public String Key { set; get; }
        //public USBLPRData LprData { set; get; }

        // 0: Normal (DFS)
        // 1: 화물차 운행제한
        public int LedSendType { set; get; }



        public DetectCarInfo()
        {
            LedSendType = 0;
        }

        #region [ Serialize & Deserialize ]

        public JObject Serialize()
        {
            JObject json = new JObject();

            json[nameof(CamName)] = CamName.ToString();
            json[nameof(LPRCarNum)] = LPRCarNum.ToString();
            json[nameof(DetectTime)] = DetectTime.ToString();
            json[nameof(CarSpeed)] = CarSpeed.ToString();
            json[nameof(Key)] = Key.ToString();
            json[nameof(LedSendType)] = LedSendType.ToString();

            return json;
        }

        public void Deserialize(JObject json)
        {
            CamName = json[nameof(CamName)].ToString();
            LPRCarNum = json[nameof(LPRCarNum)].ToString();
            DetectTime = DateTime.Parse(json[nameof(DetectTime)].ToString());
            CarSpeed = json[nameof(CarSpeed)].ToString();
            Key = json[nameof(Key)].ToString();
            LedSendType = int.Parse(json[nameof(LedSendType)].ToString());
        }

        #endregion
    }
}
