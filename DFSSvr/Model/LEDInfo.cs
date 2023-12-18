using DFSSvr.Web;
using IctSkCommon.Utils;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace DFSSvr.Model
{
    public class LEDInfo : DeviceInfo
    {
        

        public override String MakeUpdateStatusQuery()
        {
            String strQuery = $"UPDATE tb_device_info " +
                $"SET device_con_status_cd='{GetStatus()}', " +
                $"mod_date_time='{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}', " +
                $"device_disp_status='표출중' " +
                $"WHERE device_id={DBIdx}";

            return strQuery;
        }

        public String MakeJsonData(DetectCarInfo carInfo)
        {
            JObject root = new JObject();

            int nowspeed = 0;

            if (GlobalVariable.Instance().MaxSpeed != -1)
            {
                nowspeed = (int.Parse(carInfo.CarSpeed) + GlobalVariable.Instance().FixSpeed) > GlobalVariable.Instance().MaxSpeed ? GlobalVariable.Instance().MaxSpeed : (int.Parse(carInfo.CarSpeed) + GlobalVariable.Instance().FixSpeed);
            }
            else
            {
                nowspeed = int.Parse(carInfo.CarSpeed + GlobalVariable.Instance().FixSpeed;
            }

            if (GlobalVariable.Instance().IsTruckCheck && carInfo.LedSendType == 1)
            {
                // Full Color LED ( 차량이미지 표시용)
                Byte[] imgData = File.ReadAllBytes(carInfo.BackImagePath);
                String strEncode = Convert.ToBase64String(imgData);
                
                //String strCarNum = Encoding.GetEncoding("euc-kr").GetString(Encoding.GetEncoding("euc-kr").GetBytes(carInfo.LPRCarNum));
                String strTmpCarNum = carInfo.LPRCarNum;

                // 번호앞자리 XX 표시 
                //strTmpCarNum = "xx" + strTmpCarNum.Substring(strTmpCarNum.Length - 5, 1) + "xx" + strTmpCarNum.Substring(strTmpCarNum.Length - 2);
                strTmpCarNum = "xx" + strTmpCarNum.Substring(strTmpCarNum.Length - 5);

                String strCarNum = Convert.ToBase64String(Encoding.Default.GetBytes(strTmpCarNum));

                root.Add("event_code", "22");
                root.Add("car_image", strEncode);
                root.Add("car_text", strCarNum);                
            }
            else if (DevType == "020")
            {
                // Full Color LED ( 차량이미지 표시용)
                Byte[] imgData = File.ReadAllBytes(carInfo.BackImagePath);
                String strEncode = Convert.ToBase64String(imgData);
                JObject obj = new JObject();

                //String strCarNum = Encoding.GetEncoding("euc-kr").GetString(Encoding.GetEncoding("euc-kr").GetBytes(carInfo.LPRCarNum));
                String strTmpCarNum = carInfo.LPRCarNum;

                //// 번호앞자리 XX 표시 
                //strTmpCarNum = "xx" + strTmpCarNum.Substring(strTmpCarNum.Length - 5, 1) + "xx" + strTmpCarNum.Substring(strTmpCarNum.Length - 2);
                //String strCarNum = Convert.ToBase64String(Encoding.Default.GetBytes(strTmpCarNum));

                // 번호앞자리 XX 표시 
                //strTmpCarNum = "xx" + strTmpCarNum.Substring(strTmpCarNum.Length - 5, 1) + "xx" + strTmpCarNum.Substring(strTmpCarNum.Length - 2);
                strTmpCarNum = "xx" + strTmpCarNum.Substring(strTmpCarNum.Length - 5);
                String strCarNum = Convert.ToBase64String(Encoding.Default.GetBytes(strTmpCarNum));

                obj.Add("Road_pic", strEncode);
                obj.Add("Road_text", strCarNum);
                obj.Add("Road_speed", nowspeed);

                JArray jArray = new JArray();
                jArray.Add(obj);
                root.Add("Road", jArray);
            }
            else if(DevType == "021")
            {
                String strMsg = $"속도 : {nowspeed}km/h";

                // 세로 전광판 (DFS Lite)
                root["ip"] = this.IP;
                root["port"] = Port.ToString();
                root["led_type"] = "1";
                root["cmd"] = "event";
                root["text"] = Convert.ToBase64String(Encoding.Default.GetBytes(strMsg));

                String fg = "", bg = "";
                foreach(char c in strMsg)
                {
                    fg += "r";
                    bg += "B";
                }
                root["fg"] = fg;
                root["bg"] = bg;
                root["time"] = "2";
                root["font_weight"] = "32";
            }

            return root.ToString(Newtonsoft.Json.Formatting.Indented);
        }

        /// <summary>
        /// Radar용 json
        /// </summary>
        /// <param name="carspeed"></param>
        /// <returns></returns>
        public String MakeJsonData(int carspeed)
        {
            JObject root = new JObject();

            JObject obj = new JObject();

            obj.Add("Road_speed", carspeed);

            JArray jArray = new JArray();
            jArray.Add(obj);
            root.Add("Road", jArray);

            return root.ToString(Newtonsoft.Json.Formatting.Indented);

        }

        public async void SendLEDRadarData(int carspeed)
        {
            String ret = "";
            string strUri = "";

            try
            {
                String strSendData = MakeJsonData(carspeed);

                strUri = $"http://{IP}:{Port}";

                //using (MyWebClient client = new MyWebClient())
                //{
                //    client.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                //    client.TimeOut = 3000;

                //    ret = await client.UploadStringTaskAsync(new Uri(strUri), strSendData);
                //}

                //LogFile.WriteLog($"[전광판 레이더 데이터 전송] - {strUri} : {ret}");

                WebRequest request = WebRequest.Create(strUri);
                request.Timeout = 3000;
                request.Method = "POST";
                request.ContentType = "application/json";

                using (StreamWriter writer = new StreamWriter(request.GetRequestStream()))
                {
                    writer.Write(strSendData);
                    writer.Flush();
                }

                using (WebResponse response = request.GetResponse())
                using (Stream dataStream = response.GetResponseStream())
                using (StreamReader reader = new StreamReader(dataStream))
                {
                    ret = reader.ReadToEnd();

                    JObject Resp = JObject.Parse(ret);

                    if (Resp != null)
                    {
                        LogFile.WriteLog($"[전광판 레이더 데이터 전송] - {strUri} : {ret}");
                    }
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"[SendLEDRadarData] Error =>  URL : {strUri}\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");
                return;
            }

        }


        public async void SendLEDData(DetectCarInfo carInfo)
        {
            String ret = "";
            string strUri = "";
            try
            {
                String strSendData = MakeJsonData(carInfo);

                strUri = $"http://{IP}:{Port}";

                if (DevType == "021")
                {
                    ServerInfo LedServerInfo = GlobalVariable.Instance().LedServer;
                    strUri = $"http://{LedServerInfo.IP}:{LedServerInfo.Port}";
                }

                /*

                // UploadStringTaskAsync Lock 오류로 인한 사용안함

                using (MyWebClient client = new MyWebClient())
                {
                    client.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                    client.TimeOut = 3000;

                    ret = await client.UploadStringTaskAsync(new Uri(strUri), strSendData);
                }

                */

                WebRequest request = WebRequest.Create(strUri);
                request.Timeout = 3000;
                request.Method = "POST";
                request.ContentType = "application/json";

                using (StreamWriter writer = new StreamWriter(request.GetRequestStream()))
                {
                    writer.Write(strSendData);
                    writer.Flush();
                }

                using (WebResponse response = request.GetResponse())
                using (Stream dataStream = response.GetResponseStream())
                using (StreamReader reader = new StreamReader(dataStream))
                {
                    ret = reader.ReadToEnd();

                    JObject Resp = JObject.Parse(ret);

                    if (Resp != null)
                    {
                        LogFile.WriteLog($"[전광판전송] - {strUri} : {ret}");
                    }
                }

                
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"[SendLEDData] Error => URL : {strUri}\n{ex.Message}\n(StackTrace)\n{ex.StackTrace}");
                return;
            }

        }

    }
}
