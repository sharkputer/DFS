using DFSSvr.Model;
using DFSSvr.ViewModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Telerik.Windows.Controls;

namespace DFSSvr
{
    /// <summary>
    /// MainWindow.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class MainWindow : RadWindow
    {
        MainWindowVM Model = new MainWindowVM();

        public MainWindow()
        {
            StyleManager.ApplicationTheme = new GreenTheme();

            InitPalette();
            InitFont();

            InitializeComponent();

            this.DataContext = Model;

            IconTemplate = this.Resources["WindowIconTemplate"] as DataTemplate;
            HeaderTemplate = this.Resources["WindowHeaderTemplate"] as DataTemplate;
        }

        private void InitFont()
        {

            GreenPalette.Palette.FontSizeXS = 10;
            GreenPalette.Palette.FontSizeS = 11;
            GreenPalette.Palette.FontSize = 12;
            GreenPalette.Palette.FontSizeL = 13;
            GreenPalette.Palette.FontSizeXL = 14;
        }

        private void InitPalette()
        {
            GreenPalette.Palette.AccentHighColor = (Color)ColorConverter.ConvertFromString("#FF4371A9");
            GreenPalette.Palette.AccentLowColor = (Color)ColorConverter.ConvertFromString("#FF00759E");
            GreenPalette.Palette.SemiAccentLowColor = (Color)ColorConverter.ConvertFromString("#FF3F7ECC");
            GreenPalette.Palette.MouseOverColor = (Color)ColorConverter.ConvertFromString("#FF1E79E7");

            GreenPalette.Palette.DisabledOpacity = 0.6;
            GreenPalette.Palette.ReadOnlyOpacity = 0.4;
        }

        private void RadWindow_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F8)
            {
                // Test 1
                Test1();
            }

            if (e.Key == Key.F9)
            {
                // Test 2
                Test2();
            }

            if(e.Key == Key.F7)
            {
                Test3(1);
            }


            if (e.Key == Key.F10)
            {
                ;
            }

            //사이트 D0002 객체 검지
            if (e.Key == Key.F6)
            {
                Test4();
            }
        }

        private async void Test1()
        {
            /**/

            DetectCarInfo carInfo = new DetectCarInfo();
            carInfo.LPRCarNum = "********";
            carInfo.DetectTime = DateTime.Now;
            carInfo.CamName = "서초테스트1";
            SiteInfo siteInfo = new SiteInfo("D0001");
            siteInfo.SiteName = "테스트장소";

            if (GlobalVariable.Instance().IsTruckCheck)
            {
                Task<int> webThread = GlobalVariable.Instance().JejuWeb.GetTruckInfoToWeb(carInfo, siteInfo);
                int nRet = await webThread;

                RadWindow.Alert($"Return Code = {nRet}");
            }
            /**/
        }

        private async void Test2()
        {
            DetectCarInfo carInfo = new DetectCarInfo();
            carInfo.LPRCarNum = "********";
            carInfo.BackImagePath = @"C:\share\DFSSvr\Result\2021_04_24\GS25 DFS\truck\2021_04_24_06_04_07_794_32_********.jpg";
            carInfo.DetectTime = DateTime.Now;
            carInfo.CamName = "서초테스트1";

            SiteInfo siteInfo = new SiteInfo("D0001");
            siteInfo.SiteName = "테스트장소";

            if (GlobalVariable.Instance().IsTruckCheck)
            {
                Task<bool> webThread = GlobalVariable.Instance().JejuWeb.UploadTruckInfoToWeb(carInfo, siteInfo);
                bool bRet = await webThread;
                
                if (bRet)
                    RadWindow.Alert($"Upload Success!!");
                else
                    RadWindow.Alert($"Upload Fail!!");
            }
            /*
            DetectCarInfo carInfo = new DetectCarInfo();

            carInfo.LPRCarNum = "********";
            carInfo.BackImagePath = "D:\\2021_04_22_05_47_24_647_14_********.jpg";

            if (GlobalVariable.Instance().IsTruckCheck)
            {
                GlobalVariable.Instance().JejuWeb.UploadTruckInfoToWeb(carInfo, "서초등학교");
            }
            */
        }

        private void Test3(int i)
        {
            //DetectCarInfo carInfo = new DetectCarInfo();
            //carInfo.LPRCarNum = "********";
            //carInfo.BackImagePath = @"C:\share\DFSSvr\Result\2021_04_24\GS25 DFS\truck\2021_04_24_06_04_07_794_32_********.jpg";
            //carInfo.DetectTime = DateTime.Now;
            //carInfo.CamName = "서초테스트1";
            //carInfo.CarSpeed = "31";
            ////SiteInfo siteInfo = new SiteInfo("D0001");
            ////siteInfo.SiteName = "테스트장소";

            //SiteInfo siteInfo = GlobalVariable.Instance().Sites[i];

            //if (siteInfo == null)
            //    return;

            //siteInfo.SendLEDData(carInfo);
        }

        
        private void Test4()
        {
            //CameraInfo cameraInfo = new CameraInfo();
            //DetectCarInfo carInfo = new DetectCarInfo();
            //carInfo.LPRCarNum = "xxx4574";
            //carInfo.DetectTime = DateTime.Now;
            //carInfo.CarSpeed = "25";
            //carInfo.BackImagePath = "C:\\Users\\ictsk\\Desktop\\STA\\11.png";
            //carInfo.LPRImagePath = "C:\\Users\\ictsk\\Desktop\\STA\\num.jfif";

            //cameraInfo.InsertDB(carInfo);
            //cameraInfo.StateUpdate(carInfo);
        }

    }
}
