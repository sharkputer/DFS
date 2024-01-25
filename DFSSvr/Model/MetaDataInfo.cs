
using IctSkCommon;
using IctSkCommon.Utils;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static DFSSvr.Model.LPRMetadata;

namespace DFSSvr.Model
{
    public class MetaDataInfo : CameraInfo
    {
        //public string Parent { get; set; }
        public string LPRCarNum { get; set; }
        public string LPRImagePath { get; set; }
        public string CarImagePath { get; set; }
        public String LPR_Image_Filename { get; set; }
        public String LPR_BackImage_Filename { get; set; }
        public bool IsRun { get; set; }

        public MetaDataInfo Run()
        {
            DateTime startTime = DateTime.Now;

            while (true)
            {
                if ((DateTime.Now - startTime).TotalSeconds >= 6.5)
                {
                    LogFile.WriteLog("MetaDataInfo.Run() ==> Time out");
                    return null;
                }

                // 데이터 수집 완료 구문
                if (LPRCarNum != null && LPRImagePath != null && CarImagePath != null)
                {
                    break;
                }

                Thread.Sleep(100);
            }

            return this;
        }

        public bool SaveBackImage()
        {
            if (LPR_BackImage_Filename == "")
                return false;

            using (WebClient client = new WebClient())
            {
                client.DownloadFile(new Uri(CarImagePath), LPR_BackImage_Filename);
            }

            return true;
        }

        public bool SaveImage()
        {
            if (LPR_Image_Filename == "")
                return false;

            using (WebClient client = new WebClient())
            {
                client.DownloadFile(new Uri(LPRImagePath), LPR_Image_Filename);
            }

            return true;
        }
    }
}
