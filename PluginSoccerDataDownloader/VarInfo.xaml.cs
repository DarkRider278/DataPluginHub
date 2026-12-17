using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PluginSoccerDataDownloader
{
    /// <summary>
    /// Interaction logic for VarInfo.xaml
    /// </summary>
    public partial class VarInfo : Window
    {
        public VarInfo()
        {
            InitializeComponent();
        }

        public void SetData(string code, string msg,Color color,string status)
        {
            lbl_code.Content = code;
            lbl_msg.Content = msg;
            lbl_status.Content = status;
            grd_bg.Background = new SolidColorBrush(color);
        }

        private void Grd_bg_MouseUp(object sender, MouseButtonEventArgs e)
        {
            this.Hide();
        }
    }
}
