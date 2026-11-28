using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Threading;

internal sealed class NfcReader : IDisposable
{
    private readonly Thread worker;
    private readonly ManualResetEvent stopped = new ManualResetEvent(false);
    private readonly Action<string> stateChanged;
    private readonly Action<string> cardFound;
    private volatile string preferredPort;

    public NfcReader(string port, Action<string> state, Action<string> card)
    {
        preferredPort = port;
        stateChanged = state;
        cardFound = card;
        worker = new Thread(Run) { IsBackground = true, Name = "NFC reader" };
        worker.Start();
    }

    public void SelectPort(string port) { preferredPort = port; }

    public void Dispose()
    {
        stopped.Set();
        if (worker.Join(1500)) stopped.Dispose();
    }

    private void Run()
    {
        while (!stopped.WaitOne(0))
        {
            string preference = preferredPort;
            try
            {
                string[] ports = SerialPort.GetPortNames();
                string name = String.IsNullOrEmpty(preference)
                    ? (ports.Length == 1 ? ports[0] : null)
                    : ports.FirstOrDefault(p => p.Equals(preference, StringComparison.OrdinalIgnoreCase));
                if (name == null)
                    stateChanged(ports.Length > 1 && String.IsNullOrEmpty(preference) ? "检测到多个串口，请选择读写器" : "等待读写器连接");
                else
                    ReadPort(name, preference);
            }
            catch (UnauthorizedAccessException) { stateChanged("串口被占用，等待重连"); }
            catch (IOException) { stateChanged("读写器连接中断，等待重连"); }
            catch (InvalidOperationException) { stateChanged("读写器已断开，等待重连"); }
            if (stopped.WaitOne(1500)) return;
        }
    }

    private void ReadPort(string name, string preference)
    {
        using (var port = new SerialPort(name, 115200, Parity.None, 8, StopBits.One))
        {
            port.ReadTimeout = 100;
            port.WriteTimeout = 500;
            port.Open();
            var chip = new Pn532(port);
            byte[] firmware = chip.Query(0x02);
            if (firmware == null) firmware = chip.Query(0x02);
            if (firmware == null || firmware.Length < 6 || firmware[2] != 0x32 ||
                chip.Query(0x14, 1, 20, 1) == null || chip.Query(0x32, 5, 255, 1, 0) == null)
            {
                stateChanged(name + " 未回应 PN532 指令");
                return;
            }
            stateChanged(String.Format("读写器已连接  ·  {0}  ·  PN532 {1}.{2}", name, firmware[3], firmware[4]));
            string currentCard = null;
            int emptyReads = 0;
            bool seenEmpty = false;
            int failures = 0;
            while (!stopped.WaitOne(0) && preference == preferredPort)
            {
                byte[] result = chip.Query(0x4A, 1, 0);
                if (result == null || result.Length < 3)
                {
                    if (++failures >= 5) return;
                    continue;
                }
                failures = 0;
                if (result[2] == 0)
                {
                    if (++emptyReads >= 2) { currentCard = null; emptyReads = 2; seenEmpty = true; }
                    continue;
                }
                emptyReads = 0;
                if (result.Length < 8 || result[2] != 1) continue;
                int length = result[7];
                if ((length != 4 && length != 7 && length != 10) || result.Length < 8 + length) continue;
                string uid = BitConverter.ToString(result, 8, length);
                if (uid == currentCard) continue;
                bool wasClear = currentCard == null;
                currentCard = uid;
                if (wasClear && seenEmpty) cardFound(uid);
            }
        }
    }
}

internal sealed class Pn532
{
    private readonly SerialPort port;

    public Pn532(SerialPort port) { this.port = port; }

    public byte[] Query(byte operation, params byte[] arguments)
    {
        var frame = new byte[25 + arguments.Length];
        frame[0] = frame[1] = 0x55;
        frame[18] = 0xFF;
        frame[19] = (byte)(arguments.Length + 2);
        frame[20] = unchecked((byte)-frame[19]);
        frame[21] = 0xD4;
        frame[22] = operation;
        Array.Copy(arguments, 0, frame, 23, arguments.Length);
        frame[frame.Length - 2] = unchecked((byte)-(0xD4 + operation + arguments.Sum(b => (int)b)));
        port.Write(frame, 0, frame.Length);

        Thread.Sleep(285);
        var response = new List<byte>();
        while (port.BytesToRead > 0) response.Add((byte)port.ReadByte());
        for (int index = 0; index + 8 < response.Count; index++)
        {
            if (response[index] != 0 || response[index + 1] != 0 || response[index + 2] != 0xFF) continue;
            int length = response[index + 3];
            if (length < 2 || ((length + response[index + 4]) & 255) != 0 || index + 7 + length > response.Count) continue;
            if (response[index + 5] != 0xD5 || response[index + 6] != operation + 1) continue;
            int checksum = 0;
            for (int offset = 0; offset <= length; offset++) checksum += response[index + 5 + offset];
            if ((checksum & 255) == 0 && response[index + 6 + length] == 0)
                return response.GetRange(index + 5, length).ToArray();
        }
        return null;
    }
}
