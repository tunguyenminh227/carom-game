using System;
using System.Linq;
using System.Threading.Tasks;
using Carom.Server;

// --selftest: tự kiểm tra trong một tiến trình, không cần máy thật (xem SelfTest.cs).
// --client: nối vào server đang chạy để tự thử bằng tay (xem InteractiveClient.cs).
// --loadtest: nối nhiều cặp giả vào server đang chạy để đo độ trễ (xem LoadTest.cs).
// Không có tham số: chạy server thật, nghe cổng --port= (mặc định 7890).
if (args.Contains("--selftest")) return await SelfTest.Run();
if (args.Contains("--client")) return await InteractiveClient.Run(args);
if (args.Contains("--loadtest")) return await LoadTest.Run(args);
return await CaromServerHost.Run(args);
