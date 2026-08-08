using System.Windows;

namespace Simon
{
    /// <summary>
    /// Interaction logic for GameOverBanner3.xaml
    /// </summary>
    public partial class GameOverBanner3 : Window
    {
        public GameOverBanner3(string t1, string t2, string t3)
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
