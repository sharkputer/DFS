using log4net;
using log4net.Config;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Telerik.Windows.Controls;
using IctSkCommon.Utils;

namespace DFSSvr
{
    /// <summary>
    /// App.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class App : Application
    {
        System.Threading.Mutex _mutex = null;
        private static readonly ILog log = LogManager.GetLogger(typeof(App));

        protected override void OnStartup(StartupEventArgs e)
        {
            XmlConfigurator.Configure(new FileInfo("logConfig.xml"));

            string mutexName = "DFSSvr";
            bool isCreatedNew = false;

            LogFile.WriteLog("프로그램을 시작 합니다.");

            try
            {
                _mutex = new Mutex(true, mutexName, out isCreatedNew);

                if (isCreatedNew)
                {
                    //if (Security.License.IsCorrectMac("ictsk@4574"))
                    //{
                    //    GlobalVariable.Instance().Init();

                    //    new MainWindow().Show();
                    //    base.OnStartup(e);
                    //}
                    //else
                    //{
                    //    RadWindow.Alert("라이센스 값이 올바르지 않습니다.");
                    //}
                    GlobalVariable.Instance().Init();

                    new MainWindow().Show();
                    base.OnStartup(e);
                }
                else
                {
                    LogFile.WriteLog("이미 프로그램이 실행 중 입니다.");
                    RadWindow.Alert("이미 프로그램이 실행중 입니다.");

                    Application.Current.Shutdown();
                }
            }
            catch (Exception ex)
            {
                LogFile.WriteLog(ex.Message);
                Application.Current.Shutdown();
            }

            this.Dispatcher.UnhandledException += Dispatcher_UnhandledException;

        }

        private void Dispatcher_UnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            LogFile.WriteLog(e.Exception.Message);
            e.Handled = true;
        }

    }
}
