using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Windows.Shapes;

namespace Program.ViewModel
{
    public enum IssueName
    {
        Quality,
        MC,
        Material,
        LB,
        None
    }
    public partial class Issue : ObservableObject
    {



        [ObservableProperty]

        private bool value = false;

     

        [ObservableProperty]
        private TimeSpan issueElapsed;

        [ObservableProperty]
        private TimeSpan totalIssueElapsed;



        private DateTime _issueStartTime;
        private CancellationTokenSource _timerCts;

        private bool _isRunning = false;

        public void StartIssueTimer()
        {
            if (_isRunning) return; // ✅ đang chạy rồi, bỏ qua

            _isRunning = true;
            _timerCts?.Cancel();
            _timerCts = new CancellationTokenSource();
            _issueStartTime = DateTime.Now;

            _ = Task.Run(async () =>
            {
                while (!_timerCts.Token.IsCancellationRequested)
                {
                    IssueElapsed = TotalIssueElapsed + (DateTime.Now - _issueStartTime);



                    await Task.Delay(1000, _timerCts.Token);
                }
            }, _timerCts.Token);
        }

        public void StopIssueTimer()
        {
            if (!_isRunning) return; // ✅ đang dừng rồi, bỏ qua

            _isRunning = false;
            _timerCts?.Cancel();
            TotalIssueElapsed = IssueElapsed;
        }

        public void ResetIssueTimer()
        {
            _isRunning = false;
            _timerCts?.Cancel();
            IssueElapsed = TimeSpan.Zero;
            TotalIssueElapsed = TimeSpan.Zero;
        }

    }



    public partial class Machine : ObservableObject
    {
        [ObservableProperty]

        private ProductionLine productionLine;

        [ObservableProperty]

        private string name = string.Empty;


        [ObservableProperty]

        private string issueText = string.Empty;


        [ObservableProperty]

        private bool hasIssue;

        [ObservableProperty]

        private string bellID = string.Empty;

        [ObservableProperty]

        private Issue qualityIssue = new Issue();

        [ObservableProperty]

        private Issue mcIssue = new Issue();
        [ObservableProperty]

        private Issue materialIssue = new Issue();

        [ObservableProperty]
        private Issue lbIssue = new Issue();
    }
    public partial class ProductionLine : ObservableObject
    {
        [ObservableProperty]

        private string name = string.Empty;

        [ObservableProperty]

        private Double expectWorkingTime = 0.0;



        [ObservableProperty]

        private Double percentStopTime = 0.0;

        [ObservableProperty]

        private Double totalStopTime = 0.0;


        [ObservableProperty]

        private double qualityStopTime = 0.0;

        [ObservableProperty]

        private double mcStopTime = 0.0;
        [ObservableProperty]

        private double materialStopTime = 0.0;

        [ObservableProperty]
        private double lbStopTime = 0.0;


        [ObservableProperty]

        private bool issue = false;

        [ObservableProperty]
        private TimeSpan issueElapsed;

        [ObservableProperty]
        private TimeSpan totalIssueElapsed;



        private DateTime _issueStartTime;
        private CancellationTokenSource _timerCts;

        private bool _isRunning = false;

        public void StartIssueTimer()
        {
            if (_isRunning) return; // ✅ đang chạy rồi, bỏ qua

         

            _isRunning = true;
            _timerCts?.Cancel();
            _timerCts = new CancellationTokenSource();
            _issueStartTime = DateTime.Now;

            _ = Task.Run(async () =>
            {
                while (!_timerCts.Token.IsCancellationRequested)
                {
                    IssueElapsed = TotalIssueElapsed + (DateTime.Now - _issueStartTime);
                    await Task.Delay(1000, _timerCts.Token);
                }
            }, _timerCts.Token);
        }

        public void StopIssueTimer()
        {
            if (!_isRunning) return; // ✅ đang dừng rồi, bỏ qua

            _isRunning = false;
            _timerCts?.Cancel();

            if (!Issue)
            {
                ResetIssueTimer();

            }
            else
            {
                TotalIssueElapsed = IssueElapsed;
            }
        }

        public void ResetIssueTimer()
        {
            _isRunning = false;
            _timerCts?.Cancel();
            IssueElapsed = TimeSpan.Zero;
            TotalIssueElapsed = TimeSpan.Zero;
        }


        [ObservableProperty]

        private ObservableCollection<Machine> machines = new ObservableCollection<Machine>();
    }

    public partial class ProductionProcess : ObservableObject
    {
        [ObservableProperty]

        private string name = string.Empty;

        [ObservableProperty]

        private ObservableCollection<ProductionLine> productionLines = new ObservableCollection<ProductionLine>();
    }
    public partial class Factory : ObservableObject
    {
        [ObservableProperty]

        private string name = string.Empty;

        [ObservableProperty]

        private ObservableCollection<ProductionProcess> productionProcesses = new ObservableCollection<ProductionProcess>();
    }


    public partial class MainViewModel : ObservableObject
    {
        [ObservableProperty]

        private string hostIP = "192.168.11 .171";

        [ObservableProperty]

        private string hostPort = "5000";

        [ObservableProperty]

        private int selectedTabIndex = 1;

        [ObservableProperty]

        private string issueText = string.Empty;

        [ObservableProperty]

        private Factory factory;

        [ObservableProperty]

        private string dateTimeNow = string.Empty;

 
        public void ProcessBellData(byte[] data)
        {
            byte keyPressed = data[24];
            Debug.WriteLine($"Phím nhấn: {keyPressed}");

            // Lấy 4 byte từ index 20->23 là ID của remote
            byte[] remoteId = data.Skip(20).Take(4).ToArray();

            string remoteIdHex = BitConverter.ToString(remoteId); // VD: "A1-B2-C3-D4"

            var machine = Factory.ProductionProcesses.SelectMany(item => item.ProductionLines).SelectMany(item => item.Machines).Where(item => item.BellID == remoteIdHex).FirstOrDefault();
            if (machine != null)
            {
                if (keyPressed == 0x02)
                {
                    machine.QualityIssue.Value = true;

                }
                if (keyPressed == 0x03)
                {
                    machine.McIssue.Value = true;

                }
                if (keyPressed == 0x04)
                {
                    machine.MaterialIssue.Value = true;
                }
                if (keyPressed == 0x05)
                {
                    machine.LbIssue.Value = true;

                }
                if (keyPressed == 0x06)
                {
                    machine.QualityIssue.Value = false;
                }
                if (keyPressed == 0x08)
                {
                    machine.McIssue.Value = false;

                }
                if (keyPressed == 0x09)
                {
                    machine.MaterialIssue.Value = false;
                }
                if (keyPressed == 0x0A)
                {
                    machine.LbIssue.Value = false;

                }

                machine.HasIssue = (machine.MaterialIssue.Value || machine.McIssue.Value || machine.QualityIssue.Value || machine.LbIssue.Value);

                machine.ProductionLine.Issue = machine.ProductionLine.Machines.Any(item => item.HasIssue);


                if (machine.ProductionLine.Issue)
                {
                    machine.ProductionLine.StartIssueTimer(); // true -> đếm
                }
                else
                {
                    machine.ProductionLine.StopIssueTimer(); // false -> pause
                }

                if (machine.MaterialIssue.Value)
                {
                    machine.MaterialIssue.StartIssueTimer(); // true -> đếm


                }
                else
                {
                    machine.MaterialIssue.StopIssueTimer(); // false -> pause
                }


                if (machine.McIssue.Value)
                {
                    machine.McIssue.StartIssueTimer(); // true -> đếm
                }
                else
                {
                    machine.McIssue.StopIssueTimer(); // false -> pause
                }


                if (machine.QualityIssue.Value)
                {
                    machine.QualityIssue.StartIssueTimer(); // true -> đếm
                }
                else
                {
                    machine.QualityIssue.StopIssueTimer(); // false -> pause
                }

                if (machine.LbIssue.Value)
                {
                    machine.LbIssue.StartIssueTimer(); // true -> đếm
                }
                else
                {
                    machine.LbIssue.StopIssueTimer(); // false -> pause
                }


                if (Factory.ProductionProcesses.SelectMany(item => item.ProductionLines).SelectMany(item => item.Machines).Any(item => item.HasIssue))
                {
                    SelectedTabIndex = 0;

                }
                else
                {
                    SelectedTabIndex = 1;

                }

                if (machine.HasIssue)
                {

                    var issues = new[]
                       {
                        machine.MaterialIssue.Value ? "Material" : null,
                        machine.McIssue.Value       ? "M/C"      : null,
                        machine.QualityIssue.Value  ? "Quality"  : null,
                        machine.LbIssue.Value      ? "L/B"      : null,
                    }
                       .Where(x => x != null);

                    machine.IssueText = $"{machine.ProductionLine.Name} / {machine.Name} / [{string.Join(", ", issues)}]";



                }
                else
                {

                    machine.IssueText = string.Empty;
                }



                var aMachineIssue = Factory.ProductionProcesses.SelectMany(item => item.ProductionLines).SelectMany(item => item.Machines).Where(item => !string.IsNullOrEmpty(item.IssueText)).LastOrDefault();

                if (aMachineIssue != null)
                {
                    IssueText = aMachineIssue.IssueText;

                }
                else
                {
                    IssueText = string.Empty;
                }



            }
        }
    }
}
