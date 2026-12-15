using System.Diagnostics;
using System.Text;
using DevHangar.Core.Abstractions;

namespace DevHangar.Core.Infrastructure;

public sealed class ProcessRunner : IProcessRunner
{
    public async Task<ProcessResult> RunAsync(ProcessRequest request, ILogSink log, CancellationToken cancellationToken)
    {
        var startInfo = CreateStartInfo(request);
        var stdout = new StringBuilder();
        var outputLock = new object();

        using var process = new Process { StartInfo = startInfo };

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null)
            {
                return;
            }

            lock (outputLock)
            {
                stdout.AppendLine(e.Data);
                log.Write(new LogLine(LogChannel.Stdout, e.Data));
            }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is null)
            {
                return;
            }

            // git, docker and the devcontainer CLI send progress to stderr, so it is not an error signal.
            // The Stderr channel is kept for failures that DevHangar itself reports.
            lock (outputLock)
            {
                log.Write(new LogLine(LogChannel.Stdout, e.Data));
            }
        };

        process.Start();
        process.StandardInput.Close();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var killOnCancel = cancellationToken.Register(() => KillProcessTree(process));
        await process.WaitForExitAsync(CancellationToken.None);

        cancellationToken.ThrowIfCancellationRequested();

        return new ProcessResult(process.ExitCode, stdout.ToString());
    }

    private static ProcessStartInfo CreateStartInfo(ProcessRequest request)
    {
        var startInfo = new ProcessStartInfo(request.FileName)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            WorkingDirectory = request.WorkingDirectory ?? "",
        };

        foreach (var argument in request.Arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        if (request.Environment is not null)
        {
            foreach (var variable in request.Environment)
            {
                startInfo.Environment[variable.Key] = variable.Value;
            }
        }

        return startInfo;
    }

    private static void KillProcessTree(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // The process has already exited.
        }
    }
}
