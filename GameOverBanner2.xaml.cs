using System.Windows;

namespace Simon
{
    /// <summary>
    /// Interaction logic for GameOverBanner2.xaml
    /// </summary>
    public partial class GameOverBanner2 : Window
    {
        public GameOverBanner2(string t1, string t2, string t3)
        {
            InitializeComponent();
            Text1.Text = t1;
            Text2.Text = t2;
            Text3.Text = t3;
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }
    }
}
