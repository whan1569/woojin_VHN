using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using BR.AN.PviServices;

// All data access is read-only. No value assignments, force, downloads or PLC control.
internal sealed class PviProbe
{
    private readonly Options options;
    private Service service;
    private Cpu cpu;
    private Variable variable;
    private string error;
    private int cleanupErrors;

    private PviProbe(Options options) { this.options = options; }

    private sealed class Completion
    {
        private int done;
        public string Value;
        public DateTimeOffset ReceivedAt;
        public bool Done { get { return Interlocked.CompareExchange(ref done, 0, 0) == 1; } }
        public void Complete() { Interlocked.Exchange(ref done, 1); }
    }

    private void Fail(string stage, object code)
    {
        Interlocked.CompareExchange(ref error, stage + " PVI error " + code, null);
    }

    private void WaitFor(string stage, Completion completion)
    {
        Stopwatch watch = Stopwatch.StartNew();
        while (true)
        {
            // PVI callbacks may use Windows message dispatch; keep STA messages flowing.
            Application.DoEvents();
            string current = Interlocked.CompareExchange(ref error, null, null);
            if (current != null) throw new InvalidOperationException(current);
            if (completion.Done) return;
            if (watch.ElapsedMilliseconds >= options.TimeoutMs)
                throw new TimeoutException(stage + " response timed out.");
            Thread.Sleep(10);
        }
    }

    private void Observe(Completion completion, string stage, object code)
    {
        if (Convert.ToInt32(code) != 0) Fail(stage, code);
        else completion.Complete();
    }

    private void ConnectAndRead()
    {
        // Unique service name prevents collision with another instance.
        service = new Service("VhnReader_" + Process.GetCurrentProcess().Id);
        var serviceReady = new Completion();
        service.Connected += (sender, e) => Observe(serviceReady, "SERVICE", e.ErrorCode);
        service.Error += (sender, e) => Fail("SERVICE", e.ErrorCode);
        service.Connect();
        WaitFor("SERVICE", serviceReady);
        Console.WriteLine("[SERVICE] Connected.");

        cpu = new Cpu(service, "Cpu");
        cpu.Connection.DeviceType = DeviceType.ANSLTcp;
        cpu.Connection.ANSLTcp.DestinationIpAddress = options.Ip;
        // ResponseTimeout in the vendor example is in seconds; application additionally
        // enforces the configured millisecond event-wait budget for each stage.
        var timeoutProperty = cpu.Connection.GetType().GetProperty("ResponseTimeout");
        if (timeoutProperty == null || !timeoutProperty.CanWrite)
            throw new NotSupportedException("Check installed PVI Connection.ResponseTimeout API.");
        timeoutProperty.SetValue(cpu.Connection,
            Convert.ChangeType(Math.Ceiling(options.TimeoutMs / 1000.0), timeoutProperty.PropertyType), null);
        var cpuReady = new Completion();
        cpu.Connected += (sender, e) => Observe(cpuReady, "CPU", e.ErrorCode);
        cpu.Error += (sender, e) => Fail("CPU", e.ErrorCode);
        cpu.Connect();
        WaitFor("CPU", cpuReady);
        Console.WriteLine("[CPU] Connected via ANSL.");

        if (options.Variable == null)
        {
            Console.WriteLine("[READ] Not requested; CPU connection only.");
            return;
        }

        // CPU parent = global variable. Task-local variable support is M1-B.
        variable = new Variable(cpu, options.Variable);
        variable.WriteValueAutomatic = false;
        variable.Active = true;
        var variableReady = new Completion();
        variable.Connected += (sender, e) => Observe(variableReady, "VARIABLE", e.ErrorCode);
        variable.Error += (sender, e) => Fail("VARIABLE", e.ErrorCode);
        variable.Connect();
        WaitFor("VARIABLE", variableReady);
        Console.WriteLine("[VARIABLE] Connected.");

        var valueReady = new Completion();
        variable.ValueRead += (sender, e) =>
        {
            if (Convert.ToInt32(e.ErrorCode) != 0) { Fail("READ", e.ErrorCode); return; }
            try
            {
                if (variable.Value == null) { Fail("READ", "empty value"); return; }
                valueReady.Value = variable.Value.ToString();
                valueReady.ReceivedAt = DateTimeOffset.UtcNow;
                valueReady.Complete();
            }
            catch (Exception ex) { Fail("READ", ex.Message); }
        };
        variable.ReadValue();
        WaitFor("READ", valueReady);
        Console.WriteLine("[PLC VALUE / UTC PC RECEIPT] {0} {1} = {2}",
            valueReady.ReceivedAt.ToString("o"), options.Variable, valueReady.Value);
        // The value is only a display string, not yet a typed or validated engineering sample.
    }

    private void Cleanup(string stage, System.Action disconnect)
    {
        try { disconnect(); Application.DoEvents(); Console.WriteLine("[CLEANUP] " + stage + " disconnect requested."); }
        catch (Exception ex) { cleanupErrors++; Console.Error.WriteLine("[CLEANUP] " + stage + ": " + ex.Message); }
    }

    public static int Run(Options options)
    {
        var p = new PviProbe(options);
        int exit = 0;
        try { p.ConnectAndRead(); }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[PVI] " + ex.GetType().Name + ": " + ex.Message);
            exit = 4;
        }
        finally
        {
            if (p.variable != null) p.Cleanup("VARIABLE", () => p.variable.Disconnect());
            if (p.cpu != null) p.Cleanup("CPU", () => p.cpu.Disconnect());
            if (p.service != null) p.Cleanup("SERVICE", () => p.service.Disconnect());
        }
        // Asynchronous disconnect confirmation remains an on-target verification item.
        if (p.cleanupErrors != 0) return 5;
        return exit;
    }
}
