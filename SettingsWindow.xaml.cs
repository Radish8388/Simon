using System.Windows;

namespace Simon
{
    /// <summary>
    /// Interaction logic for SettingsWindow.xaml
    /// </summary>
    public partial class SettingsWindow : Window
    {
        public GameOptions Options;

        public SettingsWindow(GameOptions options)
        {
            InitializeComponent();

            switch (options.Speed)
            {
                case 0: Increasing.IsChecked = true; break;
                case 1: Slow.IsChecked = true; break;
                case 2: Medium.IsChecked = true; break;
                case 3: Fast.IsChecked = true; break;
            }

            switch (options.Instrument)
            {
                case  0: Piano.IsChecked = true; break;
                case  9: Glockenspiel.IsChecked = true; break;
                case 11: Vibraphone.IsChecked = true; break;
                case 16: Organ.IsChecked = true; break;
                case 25: Guitar.IsChecked = true; break;
                case 80: Electronic.IsChecked = true; break;
            }

            Mistakes.IsChecked = options.AllowMistakes;
            VolumeSlider.Value = options.Volume;
        }

        private void OKButton_Click(object sender, RoutedEventArgs e)
        {
            // Read radio button states
            // Speed
            if (Increasing.IsChecked == true)
                Options.Speed = 0;
            else if (Slow.IsChecked == true)
                Options.Speed = 1;
            else if (Medium.IsChecked == true)
                Options.Speed = 2;
            else if (Fast.IsChecked == true)
                Options.Speed = 3;

            // Sound
            if (Piano.IsChecked == true)
                Options.Instrument = 0;
            else if (Glockenspiel.IsChecked == true)
                Options.Instrument = 9;
            else if (Vibraphone.IsChecked == true)
                Options.Instrument = 11;
            else if (Organ.IsChecked == true)
                Options.Instrument = 16;
            else if (Guitar.IsChecked == true)
                Options.Instrument = 25;
            else if (Electronic.IsChecked == true)
                Options.Instrument = 80;

            Options.AllowMistakes = (Mistakes.IsChecked == true);

            Options.Volume = (int)(VolumeSlider.Value + 0.5);

            // make sure Volume is in the range 0 to 127
            Options.Volume = Math.Clamp(Options.Volume, 0, 127);
            // make sure Instrument is in the range 0 to 127
            Options.Instrument = Math.Clamp(Options.Instrument, 0, 127);

            DialogResult = true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }

    public struct GameOptions
    {
        public bool AllowMistakes;
        public int Speed; // 0=increasing, 1=slow, 2=medium, 3=fast
        public int Instrument; // 0=piano, 9=glockenspiel, 11=vibraphone, 16=organ, 80=electronic
        public int Volume;
    }
}
