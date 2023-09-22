using IctSkCommon.Utils;
using MySql.Data.MySqlClient;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DFSSvr.Model
{
    public class DeviceInfo
    {
        public enum DevStatus
        {
            DEV_STATUS_NONE = 0,
            DEV_STATUS_ERROR = 1,
            DEV_STATUS_CONNECTING = 2,
            DEV_STATUS_CONNECTED = 3,
        };

        

        public int DBIdx { set; get; }
        public int ServerID { set; get; }
        public String SiteID { set; get; }
        public String IP { set; get; }
        public int Port { set; get; }
        public String DevName { set; get; }
        public String DevType { set; get; }
        public String UserID { set; get; }
        public String UserPwd { set; get; }
        public String Maker { set; get; }
        public String Model { set; get; }

        // Ext 
        public int EventGroupID { set; get; }
        public String IconSource { set; get; }
        public SiteInfo Site { set; get; }
        public String DevTitle
        {
            get { return DevName + $"({IP} - {DevType})"; }
        }
        public DateTime LastRecvTime { set; get; }
        public DevStatus Status { set; get; }
        
        public DeviceInfo()
        {
            DBIdx = 0;
            ServerID = 0;
            SiteID = "";
            IP = "";
            Port = 80;
            DevName = "";
            DevType = "";
            UserID = "";
            UserPwd = "";
            Maker = "";
            Model = "";

            LastRecvTime = DateTime.Now;
            Status = DevStatus.DEV_STATUS_NONE;
        }
        
        public void LoadEventGroupID()
        {
            String strQuery = $"SELECT EVENT_GROUP_ID FROM tb_event_group_device WHERE device_id = {DBIdx} AND event_type_id='003'";

            String strCon = GlobalVariable.Instance().DBInfo.GetConnectString();

            try
            {
                using (MySqlConnection conn = new MySqlConnection(strCon))
                {
                    conn.Open();

                    if (conn.State == System.Data.ConnectionState.Open)
                    {
                        MySqlCommand cmd = new MySqlCommand(strQuery, conn);
                        MySqlDataReader reader = cmd.ExecuteReader();

                        if (reader.Read())
                        {
                            EventGroupID = reader["event_group_id"].ToInt();
                        }

                        reader.Close();

                        conn.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog($"DB exception ==> {ex.Message}");
                return;
            }
        }

        public void CheckStatus()
        {
            if (IP == "")
                Status = DevStatus.DEV_STATUS_ERROR;

            if (IctSkUtils.SendPing(IP))
            {
                //LastRecvTime = DateTime.Now;
                Status = DevStatus.DEV_STATUS_CONNECTED;
            }
            else
            {
                Status = DevStatus.DEV_STATUS_ERROR;
            }
        }

        public String GetStatus()
        {
            return ((int)Status).ToString("D3");
        }

        public virtual String MakeUpdateStatusQuery()
        {
            String strQuery = $"UPDATE tb_device_info " +
                $"SET device_con_status_cd='{GetStatus()}', " +
                $"mod_date_time='{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}', " +
                $"device_disp_status='---' " +
                $"WHERE device_id={DBIdx}";

            return strQuery;
        }

        #region [ Serialize & Deserialize ]

        public virtual JObject Serialize()
        {
            JObject json = new JObject();

            json[nameof(DBIdx)] = DBIdx.ToString();
            json[nameof(ServerID)] = ServerID.ToString();
            json[nameof(SiteID)] = SiteID.ToString();
            json[nameof(IP)] = IP.ToString();
            json[nameof(Port)] = Port.ToString();
            json[nameof(UserID)] = UserID.ToString();
            json[nameof(UserPwd)] = UserPwd.ToString();
            json[nameof(Maker)] = Maker.ToString();
            json[nameof(Model)] = Model.ToString();
            json[nameof(DevName)] = DevName.ToString();
            json[nameof(DevType)] = DevType.ToString();
            json[nameof(EventGroupID)] = EventGroupID.ToString();

            return json;
        }

        public virtual void Deserialize(JObject json, SiteInfo site)
        {
            DBIdx = json[nameof(DBIdx)].ToString().ToInt();
            ServerID = json[nameof(ServerID)].ToString().ToInt();
            SiteID = json[nameof(SiteID)].ToString();
            IP = json[nameof(IP)].ToString();
            Port = json[nameof(Port)].ToString().ToInt();
            UserID = json[nameof(UserID)].ToString();
            UserPwd = json[nameof(UserPwd)].ToString();
            Maker = json[nameof(Maker)].ToString();
            Model = json[nameof(Model)].ToString();
            DevName = json[nameof(DevName)].ToString();
            EventGroupID = json[nameof(EventGroupID)].ToString().ToInt();
            DevType = json[nameof(DevType)].ToString();
            Site = site;
        }

        #endregion

    }
}
