using Program.ViewModel;
using System.Collections.ObjectModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Program
{

    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        MainViewModel mainViewModel = new MainViewModel();

        AndonTcpServer andonTcpServer;
        Factory factory;


        private CancellationTokenSource _ctsClock = new CancellationTokenSource();

        private async Task UpdateTimeAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    mainViewModel.DateTimeNow = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
                });
                await Task.Delay(1000, token);
            }
        }

        private async Task UpdateStopTimeAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    foreach (var productionProcess in mainViewModel.Factory.ProductionProcesses)
                    {
                        foreach (var productionLine in productionProcess.ProductionLines)
                        {
                            productionLine.MaterialStopTime = Math.Round(productionLine.Machines
                            .Sum(machine => machine.MaterialIssue.IssueElapsed.TotalMinutes), 2);

                            productionLine.QualityStopTime = Math.Round(productionLine.Machines
                                .Sum(machine => machine.QualityIssue.IssueElapsed.TotalMinutes), 2);

                            productionLine.McStopTime = Math.Round(productionLine.Machines
                                .Sum(machine => machine.McIssue.IssueElapsed.TotalMinutes), 2);

                            productionLine.LbStopTime = Math.Round(productionLine.Machines
                                .Sum(machine => machine.LbIssue.IssueElapsed.TotalMinutes), 2);
                            productionLine.TotalStopTime = productionLine.MaterialStopTime + productionLine.QualityStopTime + productionLine.McStopTime + productionLine.LbStopTime;
                            productionLine.PercentStopTime = Math.Round(productionLine.TotalStopTime / productionLine.ExpectWorkingTime * 100, 2);

                        }
                    }
                });
                await Task.Delay(1000, token);
            }
        }
        public  MainWindow()
        {

            factory = new Factory() { Name = "Factory 1", ProductionProcesses = new ObservableCollection<ProductionProcess>() };
            ProductionProcess productionProcess1 = new ProductionProcess() { Name = "MANUAL" };

            for (int i = 0; i < 7; i++)
            {
                ProductionLine productionLine = new ProductionLine() { Name = $"Line {i + 1}" };


                for (int j = 0; j < 7; j++)
                {
                    Machine machine = new Machine() { Name = $"M {j + 1}" };

                    machine.ProductionLine = productionLine;
                    productionLine.Machines.Add(machine);
                }

                productionProcess1.ProductionLines.Add(productionLine);
            }
            factory.ProductionProcesses.Add(productionProcess1);

            factory.ProductionProcesses[0].ProductionLines[0].Machines[0].BellID = "65-09-23-17";
            factory.ProductionProcesses[0].ProductionLines[0].ExpectWorkingTime = 8 * 60;

            factory.ProductionProcesses[0].ProductionLines[1].Machines[5].BellID = "65-09-2E-97";
            factory.ProductionProcesses[0].ProductionLines[1].ExpectWorkingTime = 8 * 60;


            InitializeComponent();
            this.DataContext = mainViewModel;
            mainViewModel.Factory = factory;

            // Khởi động
            Task.Run(() => UpdateTimeAsync(_ctsClock.Token));


            andonTcpServer = new AndonTcpServer();

            andonTcpServer.OnBellFrameReceived += mainViewModel.ProcessBellData;

            _ = andonTcpServer.StartAsync(port: 5000);

            Task.Run(() => UpdateStopTimeAsync(_ctsClock.Token));


        }

        private void WindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _ctsClock.Cancel();

            andonTcpServer.Stop();


        }
    }
}