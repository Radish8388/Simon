using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Simon
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        MidiKeyboard _myKeyboard = new MidiKeyboard();
        DispatcherTimer _timer1 = new DispatcherTimer();
        DispatcherTimer _timer2 = new DispatcherTimer();
        DispatcherTimer _timer3 = new DispatcherTimer();
        DispatcherTimer _timer4 = new DispatcherTimer();
        DispatcherTimer _timer5 = new DispatcherTimer();
        GameOptions _gameOptions;
        Random random = new Random();
        Border greenQuadrant2 = new Border();
        Border redQuadrant2 = new Border();
        Border yellowQuadrant2 = new Border();
        Border blueQuadrant2 = new Border();
        Path greenQuadrant1 = new Path();
        Path redQuadrant1 = new Path();
        Path yellowQuadrant1 = new Path();
        Path blueQuadrant1 = new Path();
        double centerX = 0;
        double centerY = 0;
        List<int> sequence = new List<int>(); // 0=Green, 1=Red, 2=Yellow, 3=Blue
        int sequenceIndex = 0;
        int currentLevel = 0;
        int highestLevel = 0;
        int timer1wait = 500;
        int timer2wait = 100;
        int timer3wait = 1000;
        enum GameState { Idle, ShowingSequence, WaitingForInput, GameOver }
        GameState _state = GameState.Idle;
        int playerInput = -1;
        bool NewHighScore = false;
        bool FirstTimeToPlay = false;

        public MainWindow()
        {
            InitializeComponent();
            _timer1.Interval = TimeSpan.FromMilliseconds(timer1wait);
            _timer1.Tick += Timer_Tick1;
            _timer2.Interval = TimeSpan.FromMilliseconds(timer2wait);
            _timer2.Tick += Timer_Tick2;
            _timer3.Interval = TimeSpan.FromMilliseconds(timer3wait);
            _timer3.Tick += Timer_Tick3;
            _timer4.Interval = TimeSpan.FromMilliseconds(timer3wait);
            _timer4.Tick += Timer_Tick4;
            _timer5.Interval = TimeSpan.FromMilliseconds(timer3wait);
            _timer5.Tick += Timer_Tick5;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // load the properties from disk
            Properties.Settings.Default.Reload();

            // check for upgrade
            if (Properties.Settings.Default.UpgradeRequired)
            {
                Properties.Settings.Default.Upgrade();
                Properties.Settings.Default.UpgradeRequired = false;
                Properties.Settings.Default.Save();
            }

            this.Left = Properties.Settings.Default.WindowLeft;
            this.Top = Properties.Settings.Default.WindowTop;
            this.Width = Properties.Settings.Default.WindowWidth;
            this.Height = Properties.Settings.Default.WindowHeight;

            double screenWidth = SystemParameters.WorkArea.Width;
            double screenHeight = SystemParameters.WorkArea.Height;

            // ensure window size doesn't exceed screen size
            if (this.Width > screenWidth) this.Width = screenWidth;
            if (this.Height > screenHeight) this.Height = screenHeight;

            // ensure window is not off the left or top
            if (this.Left < 0) this.Left = 0;
            if (this.Top < 0) this.Top = 0;

            // ensure window is not off the right or bottom
            if (this.Left + this.Width > screenWidth)
                this.Left = screenWidth - this.Width;
            if (this.Top + this.Height > screenHeight)
                this.Top = screenHeight - this.Height;

            if (Properties.Settings.Default.WindowState == "Maximized")
                this.WindowState = WindowState.Maximized;

            // load other properties here
            _gameOptions.Speed = Properties.Settings.Default.Speed;
            _gameOptions.Volume = Properties.Settings.Default.Volume;
            _gameOptions.Instrument = Properties.Settings.Default.Instrument;
            _gameOptions.AllowMistakes = Properties.Settings.Default.AllowMistakes;

            _gameOptions.Volume = Math.Clamp(_gameOptions.Volume, 0, 127);
            _gameOptions.Instrument = Math.Clamp(_gameOptions.Instrument, 0, 127);
            SetFixedSpeed();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Properties.Settings.Default.WindowState = this.WindowState.ToString();
            if (this.WindowState == WindowState.Normal)
            {
                Properties.Settings.Default.WindowLeft = this.Left;
                Properties.Settings.Default.WindowTop = this.Top;
                Properties.Settings.Default.WindowWidth = this.Width;
                Properties.Settings.Default.WindowHeight = this.Height;
            }

            // save other properties here
            Properties.Settings.Default.Speed = _gameOptions.Speed;
            Properties.Settings.Default.Volume = _gameOptions.Volume;
            Properties.Settings.Default.Instrument = _gameOptions.Instrument;
            Properties.Settings.Default.AllowMistakes = _gameOptions.AllowMistakes;

            Properties.Settings.Default.Save();
        }

        private void Window_Deactivated(object sender, EventArgs e)
        {
            _state = GameState.Idle;
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (_state == GameState.Idle || _state == GameState.WaitingForInput)
            {
                switch (e.Key)
                {
                    case Key.G: GreenDown(); break;
                    case Key.H: RedDown(); break;
                    case Key.B: YellowDown(); break;
                    case Key.N: BlueDown(); break;
                }
            }
        }

        private void Window_KeyUp(object sender, KeyEventArgs e)
        {
            if (_state == GameState.Idle || _state == GameState.WaitingForInput)
            {
                AllUp();
                CheckInput();
            }
        }

        private async void Start_Click(object sender, RoutedEventArgs e)
        {
            sequence.Clear();
            FirstTimeToPlay = (highestLevel == 0);
            NewHighScore = false;
            currentLevel = 0;
            Score.Text = $"Score: {currentLevel}";
            Sequence.Text = "-/-";
            if (_state == GameState.ShowingSequence)
            {
                AllUp();
                await Pause(timer3wait);
            }
            PlaySequence2(false);
        }

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            _state = GameState.Idle;

            SettingsWindow dialog = new SettingsWindow(_gameOptions);
            dialog.Owner = this;
            bool? result = dialog.ShowDialog(); // Modal dialog

            if (result == true)  // User clicked OK
            {
                _gameOptions = dialog.Options;
                SetFixedSpeed();
            }
        }

        private void canvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_state == GameState.Idle || _state == GameState.WaitingForInput)
            {
                Point pointClicked = e.GetPosition(canvas);
                if (pointClicked.X < centerX && pointClicked.Y < centerY) { GreenDown(); }
                if (pointClicked.X > centerX && pointClicked.Y < centerY) { RedDown(); }
                if (pointClicked.X < centerX && pointClicked.Y > centerY) { YellowDown(); }
                if (pointClicked.X > centerX && pointClicked.Y > centerY) { BlueDown(); }

                // Capture the mouse to ensure we track it even if it leaves the window
                canvas.CaptureMouse();
            }
        }

        private void canvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            canvas.ReleaseMouseCapture();
            if (_state == GameState.Idle || _state == GameState.WaitingForInput)
            {
                AllUp();
                CheckInput();
            }
        }

        private void canvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            DrawBoard1();
        }

        private void DrawBoard2()
        {
            canvas.Children.Clear();
            centerX = canvas.ActualWidth / 2;
            centerY = canvas.ActualHeight / 2;
            double radius = Math.Min(centerX, centerY) * 0.9;
            double border = radius / 10.0;

            Ellipse circle = new Ellipse();
            circle.Width = radius * 2;
            circle.Height = radius * 2;
            circle.Fill = Brushes.Gray;
            Canvas.SetLeft(circle, centerX - radius);
            Canvas.SetTop(circle, centerY - radius);
            canvas.Children.Add(circle);

            greenQuadrant2.Width = radius - border * 2;
            greenQuadrant2.Height = radius - border * 2;
            greenQuadrant2.Background = Brushes.Green;
            //greenQuadrant2.BorderBrush = Brushes.Gray;
            //greenQuadrant2.BorderThickness = new Thickness(20);
            greenQuadrant2.CornerRadius = new CornerRadius(radius, 0, 0, 0); // TopLeft, TopRight, BottomRight, BottomLeft
            Canvas.SetLeft(greenQuadrant2, centerX - radius + border);
            Canvas.SetTop(greenQuadrant2, centerY - radius + border);
            canvas.Children.Add(greenQuadrant2);

            redQuadrant2.Width = radius - border * 2;
            redQuadrant2.Height = radius - border * 2;
            redQuadrant2.Background = Brushes.Red;
            //redQuadrant2.BorderBrush = Brushes.Gray;
            //redQuadrant2.BorderThickness = new Thickness(20);
            redQuadrant2.CornerRadius = new CornerRadius(0, radius, 0, 0); // TopLeft, TopRight, BottomRight, BottomLeft
            Canvas.SetLeft(redQuadrant2, centerX + border);
            Canvas.SetTop(redQuadrant2, centerY - radius + border);
            canvas.Children.Add(redQuadrant2);

            yellowQuadrant2.Width = radius - border * 2;
            yellowQuadrant2.Height = radius - border * 2;
            yellowQuadrant2.Background = Brushes.Yellow;
            //yellowQuadrant2.BorderBrush = Brushes.Gray;
            //yellowQuadrant2.BorderThickness = new Thickness(20);
            yellowQuadrant2.CornerRadius = new CornerRadius(0, 0, 0, radius); // TopLeft, TopRight, BottomRight, BottomLeft
            Canvas.SetLeft(yellowQuadrant2, centerX - radius + border);
            Canvas.SetTop(yellowQuadrant2, centerY + border);
            canvas.Children.Add(yellowQuadrant2);

            blueQuadrant2.Width = radius - border * 2;
            blueQuadrant2.Height = radius - border * 2;
            blueQuadrant2.Background = Brushes.Blue;
            //blueQuadrant2.BorderBrush = Brushes.Gray;
            //blueQuadrant2.BorderThickness = new Thickness(20);
            blueQuadrant2.CornerRadius = new CornerRadius(0, 0, radius, 0); // TopLeft, TopRight, BottomRight, BottomLeft
            Canvas.SetLeft(blueQuadrant2, centerX + border);
            Canvas.SetTop(blueQuadrant2, centerY + border);
            canvas.Children.Add(blueQuadrant2);
        }

        private void DrawBoard1()
        {
            canvas.Children.Clear();
            centerX = canvas.ActualWidth / 2;
            centerY = canvas.ActualHeight / 2;
            double radius = Math.Min(centerX, centerY) * 0.9;
            double border = radius / 10.0;
            Point center = new Point(centerX, centerY);  // Center of your Simon board

            // draw green quarter circle
            //Path greenPath = new Path();
            PathGeometry geometry = new PathGeometry();

            PathFigure figure = new PathFigure();
            figure.StartPoint = new Point(centerX - radius, centerY);   // Start at edge
            figure.IsClosed = true;                    // Automatically closes back to StartPoint

            ArcSegment arc = new ArcSegment();
            arc.Point = new Point(centerX, centerY - radius);          // End of arc
            arc.Size = new Size(radius, radius);
            arc.SweepDirection = SweepDirection.Clockwise;
            arc.IsLargeArc = false;

            LineSegment lineToCenter = new LineSegment();
            lineToCenter.Point = center;              // Draw line to center

            figure.Segments.Add(arc);
            figure.Segments.Add(lineToCenter);
            // IsClosed=true then draws the final line back to StartPoint automatically

            geometry.Figures.Add(figure);
            greenQuadrant1.Data = geometry;
            greenQuadrant1.Fill = Brushes.Green;
            greenQuadrant1.Stroke = Brushes.Gray;
            greenQuadrant1.StrokeThickness = border;

            canvas.Children.Add(greenQuadrant1);
            // end green quarter cirle

            // draw red quarter circle
            //redPath = new Path();
            geometry = new PathGeometry();

            figure = new PathFigure();
            figure.StartPoint = new Point(centerX, centerY - radius);   // Start at edge
            figure.IsClosed = true;                    // Automatically closes back to StartPoint

            arc = new ArcSegment();
            arc.Point = new Point(centerX + radius, centerY);          // End of arc
            arc.Size = new Size(radius, radius);
            arc.SweepDirection = SweepDirection.Clockwise;
            arc.IsLargeArc = false;

            lineToCenter = new LineSegment();
            lineToCenter.Point = center;              // Draw line to center

            figure.Segments.Add(arc);
            figure.Segments.Add(lineToCenter);
            // IsClosed=true then draws the final line back to StartPoint automatically

            geometry.Figures.Add(figure);
            redQuadrant1.Data = geometry;
            redQuadrant1.Fill = Brushes.Red;
            redQuadrant1.Stroke = Brushes.Gray;
            redQuadrant1.StrokeThickness = border;

            canvas.Children.Add(redQuadrant1);
            // end red quarter cirle

            // draw yellow quarter circle
            //yellowPath = new Path();
            geometry = new PathGeometry();

            figure = new PathFigure();
            figure.StartPoint = new Point(centerX, centerY + radius);   // Start at edge
            figure.IsClosed = true;                    // Automatically closes back to StartPoint

            arc = new ArcSegment();
            arc.Point = new Point(centerX - radius, centerY);          // End of arc
            arc.Size = new Size(radius, radius);
            arc.SweepDirection = SweepDirection.Clockwise;
            arc.IsLargeArc = false;

            lineToCenter = new LineSegment();
            lineToCenter.Point = center;              // Draw line to center

            figure.Segments.Add(arc);
            figure.Segments.Add(lineToCenter);
            // IsClosed=true then draws the final line back to StartPoint automatically

            geometry.Figures.Add(figure);
            yellowQuadrant1.Data = geometry;
            yellowQuadrant1.Fill = Brushes.Yellow;
            yellowQuadrant1.Stroke = Brushes.Gray;
            yellowQuadrant1.StrokeThickness = border;

            canvas.Children.Add(yellowQuadrant1);
            // end yellow quarter cirle

            // draw blue quarter circle
            //bluePath = new Path();
            geometry = new PathGeometry();

            figure = new PathFigure();
            figure.StartPoint = new Point(centerX + radius, centerY);   // Start at edge
            figure.IsClosed = true;                    // Automatically closes back to StartPoint

            arc = new ArcSegment();
            arc.Point = new Point(centerX, centerY + radius);          // End of arc
            arc.Size = new Size(radius, radius);
            arc.SweepDirection = SweepDirection.Clockwise;
            arc.IsLargeArc = false;

            lineToCenter = new LineSegment();
            lineToCenter.Point = center;              // Draw line to center

            figure.Segments.Add(arc);
            figure.Segments.Add(lineToCenter);
            // IsClosed=true then draws the final line back to StartPoint automatically

            geometry.Figures.Add(figure);
            blueQuadrant1.Data = geometry;
            blueQuadrant1.Fill = Brushes.Blue;
            blueQuadrant1.Stroke = Brushes.Gray;
            blueQuadrant1.StrokeThickness = border;

            canvas.Children.Add(blueQuadrant1);
            // end blue quarter cirle

            //Debug.WriteLine($"radius = {radius}");
            //Debug.WriteLine($"border = {border}");
            double offset = border * 1.5;

            // draw green key name
            TextBlock label = new TextBlock();
            label.Text = "G";
            label.FontSize = border;
            Canvas.SetLeft(label, centerX - offset - border);
            Canvas.SetTop(label, centerY - offset - border);
            canvas.Children.Add(label);

            // draw red key name
            label = new TextBlock();
            label.Text = "H";
            label.FontSize = border;
            Canvas.SetLeft(label, centerX + offset);
            Canvas.SetTop(label, centerY - offset - border);
            canvas.Children.Add(label);

            // draw yellow key name
            label = new TextBlock();
            label.Text = "B";
            label.FontSize = border;
            Canvas.SetLeft(label, centerX - offset - border);
            Canvas.SetTop(label, centerY + offset - border / 2);
            canvas.Children.Add(label);

            // draw blue key name
            label = new TextBlock();
            label.Text = "N";
            label.FontSize = border;
            Canvas.SetLeft(label, centerX + offset);
            Canvas.SetTop(label, centerY + offset - border / 2);
            canvas.Children.Add(label);
        }

        private void Timer_Tick1(object? sender, EventArgs e)
        {
            Debug.WriteLine("Timer_Tick1 called.");
            _timer1.Stop();
            AllUp();
            _timer2.Start();
        }

        private void Timer_Tick2(object? sender, EventArgs e)
        {
            Debug.WriteLine("Timer_Tick2 called.");
            _timer2.Stop();
            PlayNextNote();
        }

        private void Timer_Tick3(object? sender, EventArgs e)
        {
            Debug.WriteLine("Timer_Tick3 called.");
            _timer3.Stop();
            AllUp();
            _timer4.Start();
        }

        private void Timer_Tick4(object? sender, EventArgs e)
        {
            Debug.WriteLine("Timer_Tick4 called.");
            _timer4.Stop();
            if (_state != GameState.GameOver)
                PlaySequence1(true);
            else
                DisplayBanner();
        }

        private void Timer_Tick5(object? sender, EventArgs e)
        {
            Debug.WriteLine("Timer_Tick5 called.");
            _timer5.Stop();
            PlaySequence1(false);
        }

        private async void GreenDown()
        {
            greenQuadrant1.Fill = Brushes.LightGreen;
            _myKeyboard.ChangeInstrument(_gameOptions.Instrument);
            await _myKeyboard.NoteDown(52, _gameOptions.Volume); // E
            playerInput = 0;
            //CheckInput(0);
        }

        private async void RedDown()
        {
            redQuadrant1.Fill = Brushes.Pink;
            _myKeyboard.ChangeInstrument(_gameOptions.Instrument);
            await _myKeyboard.NoteDown(57, _gameOptions.Volume); // A
            playerInput = 1;
            //CheckInput(1);
        }

        private async void YellowDown()
        {
            yellowQuadrant1.Fill = Brushes.LightYellow;
            _myKeyboard.ChangeInstrument(_gameOptions.Instrument);
            await _myKeyboard.NoteDown(61, _gameOptions.Volume); // C#
            playerInput = 2;
            //CheckInput(2);
        }

        private async void BlueDown()
        {
            blueQuadrant1.Fill = Brushes.LightBlue;
            _myKeyboard.ChangeInstrument(_gameOptions.Instrument);
            await _myKeyboard.NoteDown(64, _gameOptions.Volume); // E
            playerInput = 3;
            //CheckInput(3);
        }

        private async void AllUp()
        {
            greenQuadrant1.Fill = Brushes.Green;
            redQuadrant1.Fill = Brushes.Red;
            yellowQuadrant1.Fill = Brushes.Yellow;
            blueQuadrant1.Fill = Brushes.Blue;
            await _myKeyboard.NoteUp(52);
            await _myKeyboard.NoteUp(57);
            await _myKeyboard.NoteUp(61);
            await _myKeyboard.NoteUp(64);
            await _myKeyboard.NoteUp(40);
        }

        private void SetFixedSpeed()
        {
            if (_gameOptions.Speed == 3)
            {
                timer1wait = 150;
                timer2wait = 50;
            }
            else if (_gameOptions.Speed == 2)
            {
                timer1wait = 500;
                timer2wait = 100;
            }
            else if (_gameOptions.Speed == 1 || _gameOptions.Speed == 0)
            {
                timer1wait = 1000;
                timer2wait = 200;
            }
            _timer1.Interval = TimeSpan.FromMilliseconds(timer1wait);
            _timer2.Interval = TimeSpan.FromMilliseconds(timer2wait);
        }

        private void SetVariableSpeed(int level)
        {
            if (_gameOptions.Speed == 0)
            {
                double my = (150 - 1000) / (15.0 - 1.0);
                double mz = (50 - 200) / (15.0 - 1.0);
                timer1wait = (int)Math.Round(my * (level - 1) + 1000);
                timer2wait = (int)Math.Round(mz * (level - 1) + 200);
                timer1wait = Math.Clamp(timer1wait, 150, 1000);
                timer2wait = Math.Clamp(timer2wait, 50, 200);
                _timer1.Interval = TimeSpan.FromMilliseconds(timer1wait);
                _timer2.Interval = TimeSpan.FromMilliseconds(timer2wait);
            }
        }

        private void PlaySequence1(bool repeat)
        {
            Sequence.Text = "-/-";
            if (!repeat)
            {
                sequence.Add(random.Next(4));
                SetVariableSpeed(sequence.Count);
                //Debug.WriteLine($"t1={timer1wait}, t2={timer2wait}");
            }
            _state = GameState.ShowingSequence;
            sequenceIndex = -1;
            PlayNextNote();
        }

        private void PlayNextNote()
        {
            if (_state != GameState.ShowingSequence) return;
            sequenceIndex++;
            if (sequenceIndex >= 0 && sequenceIndex < sequence.Count)
            {
                switch (sequence[sequenceIndex])
                {
                    case 0: GreenDown(); break;
                    case 1: RedDown(); break;
                    case 2: YellowDown(); break;
                    case 3: BlueDown(); break;
                }
                _timer1.Start();
            }
            else
            {
                _state = GameState.WaitingForInput;
                sequenceIndex = 0;
                Sequence.Text = $"{sequenceIndex}/{sequence.Count}";
            }
        }

        private async void PlaySequence2(bool repeat)
        {
            _state = GameState.ShowingSequence;
            Sequence.Text = "-/-";
            if (!repeat)
            {
                sequence.Add(random.Next(4));
                SetVariableSpeed(sequence.Count);
            }
            for (int i=0; i<sequence.Count; i++)
            {
                if (_state != GameState.ShowingSequence) return;
                switch (sequence[i])
                {
                    case 0: GreenDown(); break;
                    case 1: RedDown(); break;
                    case 2: YellowDown(); break;
                    case 3: BlueDown(); break;
                }
                await Pause(timer1wait);
                AllUp();
                await Pause(timer2wait);
            }
            sequenceIndex = 0;
            Sequence.Text = $"{sequenceIndex}/{sequence.Count}";
            _state = GameState.WaitingForInput;
        }

        private async void CheckInput()
        {
            //Debug.WriteLine($"Count = {sequence.Count}, Index = {sequenceIndex}");
            if (_state != GameState.WaitingForInput) return;
            if (playerInput == sequence[sequenceIndex])
            {
                Sequence.Text = $"{sequenceIndex+1}/{sequence.Count}";
                sequenceIndex++;
                if (sequenceIndex >= sequence.Count)
                {
                    if (sequence.Count > highestLevel)
                    {
                        highestLevel = sequence.Count;
                        HighScore.Text = $"High Score: {highestLevel}";
                        NewHighScore = true;
                    }
                    currentLevel = sequence.Count;
                    Score.Text = $"Score: {currentLevel}";
                    _state = GameState.ShowingSequence;
                    //_timer5.Start();
                    await Pause(timer3wait);
                    PlaySequence2(false);
                }
            }
            else
            {
                if (!_gameOptions.AllowMistakes)
                    _state = GameState.GameOver;
                else
                    _state = GameState.ShowingSequence;
                PlayErrorSound2();
            }
        }

        private async void PlayErrorSound1()
        {
            AllUp();
            _myKeyboard.ChangeInstrument(56);
            await _myKeyboard.NoteDown(40, _gameOptions.Volume);
            _timer3.Start();
        }

        private async void PlayErrorSound2()
        {
            AllUp();
            _myKeyboard.ChangeInstrument(56);
            await _myKeyboard.NoteDown(40, _gameOptions.Volume);
            await Pause(timer3wait);
            AllUp();
            if (_state != GameState.GameOver)
            {
                await Pause(timer3wait);
                PlaySequence1(true);
            }
            else
                DisplayBanner();
        }

        private void DisplayBanner()
        {
            if (currentLevel == 0)
            {
                GameOverBanner3 dialog = new GameOverBanner3("OOPS!", "Try again.", "");
                dialog.Owner = this;
                bool? result = dialog.ShowDialog();
            }
            else if (currentLevel < 4)
            {
                GameOverBanner3 dialog = new GameOverBanner3("YOUR SCORE", $"You completed a series of {currentLevel}.", "Try again.");
                dialog.Owner = this;
                bool? result = dialog.ShowDialog();
            }
            else if (FirstTimeToPlay)
            {
                GameOverBanner1 dialog = new GameOverBanner1("WELL DONE!", $"You completed a series of {currentLevel}.", "That's a great start.");
                dialog.Owner = this;
                bool? result = dialog.ShowDialog();
            }
            else if (NewHighScore)
            {
                GameOverBanner1 dialog = new GameOverBanner1("CONGRATULATIONS!", "You just broke your record!", $"Your high score is now {highestLevel}.");
                dialog.Owner = this;
                bool? result = dialog.ShowDialog();
            }
            else
            {
                GameOverBanner2 dialog = new GameOverBanner2("YOUR SCORE", $"You completed a series of {currentLevel}.", $"Your high score is {highestLevel}.");
                dialog.Owner = this;
                bool? result = dialog.ShowDialog();
            }
        }

        private void Info_Click(object sender, RoutedEventArgs e)
        {
            InfoWindow dialog = new InfoWindow();
            dialog.Owner = this;
            bool? result = dialog.ShowDialog(); // Modal dialog
        }

        private async Task Pause(int durationMs)
        {
            await Task.Delay(durationMs);
        }
    }
}