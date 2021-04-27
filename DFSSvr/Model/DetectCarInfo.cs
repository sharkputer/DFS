using IctSkCommon;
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

        public String Key { set; get; }
        //public USBLPRData LprData { set; get; }

        // 0: Normal (DFS)
        // 1: 화물차 운행제한
        public int LedSendType { set; get; }

        public DetectCarInfo()
        {
            LedSendType = 0;
        }
    }
}
