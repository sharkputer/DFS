using DFSSvr.Model;
using DFSSvr.ViewModel;
using System;
using System.Collections.Generic;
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
using System.Windows.Shapes;
using Telerik.Windows.Controls;

namespace DFSSvr
{
    /// <summary>
    /// VideoViewerWin.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class VideoViewerWin : RadWindow
    {
        VideoViewerWinVM Model = null;

        public VideoViewerWin(CameraInfo camInfo)
        {
            InitializeComponent();

            Model = new VideoViewerWinVM(this);

            this.DataContext = Model;

            if(camInfo != null)
                Model.Connect(camInfo);

            this.Closed += VideoViewerWin_Closed;
        }

        private void VideoViewerWin_Closed(object sender, WindowClosedEventArgs e)
        {
            if (Model != null)
                Model.Dispose();
        }
    }
}
