using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Program
{
    public class AndonTcpServer
    {
        private TcpListener _listener;
        private CancellationTokenSource _cts = new CancellationTokenSource();

        // Frame 2: SERVER phản hồi kết nối
        private byte[] BuildFrame2()
        {
            byte[] frame = new byte[]
            {
            0x02, // Phiên bản giao thức
            0x02, // Phân biệt Ethernet(UDP)/UART
            0x00, 
            0x08,
            0xC5, // Độ dài toàn bộ gói tin
            0x01, // OPTION (lệnh)
            0x00, // RESULT
            0x2E  // CHECK SUM
            };
            return frame;
        }

        private byte[] BuildFrame4()
        {
            byte[] frame = new byte[]
            {
            0x02, // Phiên bản giao thức
            0x02, // Phân biệt Ethernet(UDP)/UART
            0x00,
            0x08,
            0xC5, // Độ dài toàn bộ gói tin
            0x05, // OPTION (lệnh)
            0x00, // RESULT
            0x2A  // CHECK SUM
            };
            return frame;
        }


        // Kiểm tra có phải Frame 1 không (byte đầu = 0x02, byte 4 = 0xA5, byte 5 = 0x01)
        private bool IsFrame1(byte[] data, int length)
        {
            if (length < 6) return false;
            return data[0] == 0x02 && data[4] == 0xA5 && data[5] == 0x01;
        }

        private bool IsBellFrame(byte[] data, int length)
        {
            if (length < 6) return false;
            return data[0] == 0x02 && data[4] == 0xA5 && data[5] == 0x05;
        }

        public async Task StartAsync(int port = 5000)
        {
            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
            Debug.WriteLine($"Server đang lắng nghe cổng {port}...");

            while (!_cts.Token.IsCancellationRequested)
            {
                TcpClient client = await _listener.AcceptTcpClientAsync();
                Debug.WriteLine($"Client kết nối: {client.Client.RemoteEndPoint}");
                _ = HandleClientAsync(client, _cts.Token);
            }
        }

        public event Action<byte[]> OnBellFrameReceived;

        private async Task HandleClientAsync(TcpClient client, CancellationToken token)
        {
            using (client)
            {
                NetworkStream stream = client.GetStream();
                byte[] buffer = new byte[1024];
                bool connected = false;
                CancellationTokenSource keepAliveCts = null;

                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, token);
                        if (bytesRead == 0) break;

                        Debug.WriteLine($"[RX] {BitConverter.ToString(buffer, 0, bytesRead)}");

                        // Nhận Frame 1 -> gửi Frame 2 + bắt đầu keepalive 45s
                        if (IsFrame1(buffer, bytesRead))
                        {
                            Debug.WriteLine(">> Nhận Frame 1 (yêu cầu kết nối)");

                            // Gửi Frame 2 ngay lập tức
                            await SendFrame2Async(stream);

                            connected = true;

                            // Hủy keepalive cũ nếu có
                            keepAliveCts?.Cancel();
                            keepAliveCts = CancellationTokenSource.CreateLinkedTokenSource(token);

                            // Bắt đầu gửi Frame 2 mỗi 45 giây
                            _ = KeepAliveAsync(stream, keepAliveCts.Token);
                        }
                        else if (IsBellFrame(buffer, bytesRead))
                        {
                            Debug.WriteLine(">> Nhận Frame 3 chứa dữ liệu về phím được nhấn");
                            await SendFrame4Async(stream);

                            byte[] frameData = buffer.Take(bytesRead).ToArray();
                            OnBellFrameReceived?.Invoke(frameData);

                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Lỗi: {ex.Message}");
                }
                finally
                {
                    keepAliveCts?.Cancel();
                    Debug.WriteLine("Client ngắt kết nối.");
                }
            }
        }

        private async Task KeepAliveAsync(NetworkStream stream, CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromSeconds(45), token);

                    if (!token.IsCancellationRequested)
                    {
                        Console.WriteLine(">> Gửi lại Frame 2 (keepalive 45s)");
                        await SendFrame2Async(stream);
                    }
                }
            }
            catch (TaskCanceledException) { }
            catch (Exception ex)
            {
                Console.WriteLine($"KeepAlive lỗi: {ex.Message}");
            }
        }

        private async Task SendFrame2Async(NetworkStream stream)
        {
            byte[] frame2 = BuildFrame2();
            await stream.WriteAsync(frame2, 0, frame2.Length);
            Console.WriteLine($"[TX] {BitConverter.ToString(frame2)}");
        }
        private async Task SendFrame4Async(NetworkStream stream)
        {
            byte[] frame4 = BuildFrame4();
            await stream.WriteAsync(frame4, 0, frame4.Length);
            Console.WriteLine($"[TX] {BitConverter.ToString(frame4)}");
        }

        public void Stop()
        {
            _cts.Cancel();
            _listener?.Stop();
        }
    }
}
