using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DFSSvr.Model
{
    public class ServerInfo
    {
        public int IDx { set; get; }
        public String Type { set; get; }
        public String IP { set; get; }
        public int Port { set; get; }
        public String ConID { set; get; }
        public String ConPwd { set; get; }
        public String Name { set; get; }
        public String CompanyCD { set; get; }
    }
}
