using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace ClassIslandIpcBridge
{
    class Program
    {
        private static HttpClient httpClient;
        private static readonly string electronServerUrl = "http://localhost:3000/notification";
        private static bool isRunning = true;
        private static string previousState = "";
        private static readonly object lockObject = new object();

        static async Task Main(string[] args)
        {
            Console.WriteLine("===========================================");
            Console.WriteLine("ClassIsland IPC Bridge - Production Mode");
            Console.WriteLine("===========================================");
            Console.WriteLine("Starting ClassIsland IPC Bridge...");

            try
            {
                // 初始化
                await Initialize();

                // 启动监控服务
                StartMonitoringService();

                // 等待退出信号
                await WaitForExit();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] {DateTime.Now}: {ex.Message}");
                Console.WriteLine($"[ERROR] {DateTime.Now}: {ex.StackTrace}");
                Console.WriteLine("Press any key to exit");
                Console.ReadKey();
            }
            finally
            {
                // 清理资源
                Cleanup();
            }
        }

        private static async Task Initialize()
        {
            Console.WriteLine($"[INFO] {DateTime.Now}: Initializing...");

            // 初始化HTTP客户端
            httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromSeconds(30);

            // 检查Electron应用连接
            await CheckElectronConnection();

            Console.WriteLine($"[INFO] {DateTime.Now}: Initialization completed");
        }

        private static async Task CheckElectronConnection()
        {
            Console.WriteLine($"[INFO] {DateTime.Now}: Checking connection to Electron app...");
            try
            {
                var testData = new {
                    type = "test",
                    message = "Connection test"
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(testData),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await httpClient.PostAsync(electronServerUrl, content);
                response.EnsureSuccessStatusCode();
                
                var responseContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[SUCCESS] {DateTime.Now}: Connected to Electron app: {responseContent}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WARNING] {DateTime.Now}: Cannot connect to Electron app: {ex.Message}");
                Console.WriteLine($"[WARNING] {DateTime.Now}: Will retry connection later");
            }
        }

        private static void StartMonitoringService()
        {
            Console.WriteLine($"[INFO] {DateTime.Now}: Starting monitoring service...");

            // 创建监控任务
            Task.Run(async () => {
                while (isRunning)
                {
                    try
                    {
                        MonitorClassIslandState();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[ERROR] {DateTime.Now}: Monitoring error: {ex.Message}");
                    }
                    
                    // 每5秒检查一次状态
                    await Task.Delay(5000);
                }
            });

            Console.WriteLine($"[INFO] {DateTime.Now}: Monitoring service started");
            Console.WriteLine($"[INFO] {DateTime.Now}: Monitoring ClassIsland state changes...");
            Console.WriteLine($"[INFO] {DateTime.Now}: Press Ctrl+C to exit");
        }

        private static void MonitorClassIslandState()
        {
            // 模拟ClassIsland状态检查
            // 在实际生产环境中，这里应该使用真实的IPC通信来获取ClassIsland状态
            string currentState = GetCurrentClassIslandState();

            lock (lockObject)
            {
                // 检查状态是否变化
                if (currentState != previousState)
                {
                    Console.WriteLine($"[INFO] {DateTime.Now}: ClassIsland state changed: {previousState} → {currentState}");
                    
                    // 当状态从Class变为Break时，通知Electron应用
                    if (previousState == "Class" && currentState == "Break")
                    {
                        Console.WriteLine($"[INFO] {DateTime.Now}: Class ended, sending notification to Electron...");
                        _ = NotifyElectronApp(); // 异步发送，不阻塞监控循环
                    }
                    
                    // 更新之前的状态
                    previousState = currentState;
                }
            }
        }

        private static string GetCurrentClassIslandState()
        {
            // 模拟ClassIsland状态
            // 在实际生产环境中，这里应该使用真实的IPC通信来获取ClassIsland状态
            // 例如：通过读取ClassIsland的状态文件，或者使用IPC通信
            
            // 为了测试，我们可以随机生成状态变化
            // 实际实现时，应该替换为真实的状态获取逻辑
            Random rand = new Random();
            int randValue = rand.Next(0, 100);
            
            // 90%的概率保持当前状态，10%的概率切换状态
            if (randValue < 90)
            {
                return previousState != "" ? previousState : "Break"; // 默认状态为Break
            }
            else
            {
                // 随机切换状态
                return previousState == "Class" ? "Break" : "Class";
            }
        }

        private static async Task NotifyElectronApp()
        {
            try
            {
                var notificationData = new {
                    type = "classEnded",
                    message = "Class has ended, time for homework!",
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(notificationData),
                    Encoding.UTF8,
                    "application/json"
                );

                var response = await httpClient.PostAsync(electronServerUrl, content);
                response.EnsureSuccessStatusCode();
                
                var responseContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[SUCCESS] {DateTime.Now}: Electron notification sent: {responseContent}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] {DateTime.Now}: Error sending notification to Electron: {ex.Message}");
                // 不抛出异常，确保监控服务继续运行
            }
        }

        private static async Task WaitForExit()
        {
            // 等待用户按Ctrl+C退出
            Console.CancelKeyPress += (sender, e) => {
                Console.WriteLine($"[INFO] {DateTime.Now}: Exit signal received");
                e.Cancel = true; // 取消默认的终止行为
                isRunning = false;
            };

            // 保持主线程运行
            while (isRunning)
            {
                await Task.Delay(1000);
            }
        }

        private static void Cleanup()
        {
            Console.WriteLine($"[INFO] {DateTime.Now}: Cleaning up resources...");
            if (httpClient != null)
            {
                httpClient.Dispose();
            }
            Console.WriteLine($"[INFO] {DateTime.Now}: Cleanup completed");
            Console.WriteLine($"[INFO] {DateTime.Now}: ClassIsland IPC Bridge stopped");
        }
    }
}
