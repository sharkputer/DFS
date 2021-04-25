using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DFSSvr.Model
{
    public class SendCarInfo : DetectCarInfo
    {
        public enum SendState
        {
            SendNotYet,
            SendForReg,
        }

        public SendCarInfo(DetectCarInfo carInfo, SendState s)
        {
            this.CamName = carInfo.CamName;
            this.LPRCarNum = carInfo.LPRCarNum;
            this.BackImagePath = carInfo.BackImagePath;
            this.LPRImagePath = carInfo.LPRImagePath;
            this.DetectTime = carInfo.DetectTime;
            this.CarSpeed = carInfo.CarSpeed;

            this.Key = carInfo.Key;

            State = s;
        }

        public SendState State { set; get; }
    }
}
