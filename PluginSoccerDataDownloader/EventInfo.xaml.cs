using System.Windows;
using System.Windows.Input;

namespace PluginSoccerDataDownloader
{
    /// <summary>
    /// Interaction logic for VarInfo.xaml
    /// </summary>
    public partial class EventInfo : Window
    {
        private string id1 = "";
        private string id2 = "";
        private string id3 = "";
        public EventInfo()
        {
            InitializeComponent();
            lbl_msg3.Content = lbl_msg2.Content = lbl_msg1.Content = "";
        }

        public void SetData(string msg,string typ,string id,bool isupdate)
        {
            if (isupdate)
            {
                if (id == id1)
                {
                    lbl_msg1.Content = msg;
                }
                if (id == id2)
                {
                    lbl_msg2.Content = msg;
                }
                if (id == id3)
                {
                    lbl_msg3.Content = msg;
                }
            }
            else
            {
                lbl_msg3.Content = lbl_msg2.Content;
                lbl_msg2.Content = lbl_msg1.Content;
                lbl_msg1.Content = msg;
                id3 = id2;
                id2 = id1;
                id1 = id;
            }

        }

        private void Grd_bg_MouseUp(object sender, MouseButtonEventArgs e)
        {
            this.Hide();
        }
    }
}
