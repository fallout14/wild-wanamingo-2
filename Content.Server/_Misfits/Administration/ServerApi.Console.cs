// Ported from fallout14-template (https://github.com/fallout14/fallout14-template): Content.Server/Administration/ServerApi.Console.cs
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Content.Server.Administration.Logs;
using Content.Shared.Database;
using Robust.Server.ServerStatus;
using Robust.Shared.Console;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server.Administration;

/// <summary>
/// Server console over the admin HTTP API (<c>POST /admin/actions/console</c>). Runs one console command as the
/// server itself, as if typed into the server window, and returns what it printed. Uses the same
/// <c>admin.api_token</c> check as the rest of the API, and every command goes to the server log and the admin
/// logs with who sent it.
/// </summary>
public sealed partial class ServerApi
{
    /// <summary>
    /// Characters of command output sent back; longer output is cut so one command can't build a huge reply.
    /// </summary>
    private const int MaxConsoleOutput = 16000;

    [Dependency] private IConsoleHost _consoleHost = default!;
    [Dependency] private IAdminLogManager _adminLog = default!;

    private void RegisterConsoleHandlers()
    {
        RegisterActorHandler(HttpMethod.Post, "/admin/actions/console", ActionConsole);
    }

    private async Task ActionConsole(IStatusHandlerContext context, Actor actor)
    {
        var body = await ReadJson<ConsoleActionBody>(context);
        if (body == null)
            return;

        var command = body.Command.Trim();
        if (command.Length == 0)
        {
            await context.RespondJsonAsync(new { Error = "No command" }, HttpStatusCode.BadRequest);
            return;
        }

        _sawmill.Info($"Console command \"{command}\" by {FormatLogActor(actor)}.");

        var output = await RunOnMainThread(() => ExecuteCaptured(actor, command));

        await context.RespondJsonAsync(new { Output = output });
    }

    private string ExecuteCaptured(Actor actor, string command)
    {
        _adminLog.Add(LogType.Action,
            LogImpact.High,
            $"{FormatLogActor(actor)} ran server console command: {command}");

        var shell = new CapturingShell(_consoleHost);
        var args = new List<string>();
        CommandParsing.ParseArguments(command, args);

        if (args.Count == 0 || !_consoleHost.AvailableCommands.TryGetValue(args[0], out var consoleCommand))
        {
            // Toolshed and anything else the normal console parses; its output only reaches the server log.
            _consoleHost.ExecuteCommand(command);
            shell.WriteLine("(ran through the normal console, any output is in the server log)");
            return shell.Text;
        }

        var name = args[0];
        args.RemoveAt(0);
        try
        {
            consoleCommand.Execute(shell, command, args.ToArray());
        }
        // Commands are arbitrary code and the engine's own console host catches everything they throw too;
        // report the failure to the caller instead of failing the whole HTTP request.
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            shell.WriteError($"{name} failed: {e.Message}");
        }

        return shell.Text;
    }

    private sealed class ConsoleActionBody
    {
        public required string Command { get; init; }
    }

    /// <summary>
    /// A server-side shell that keeps what a command prints instead of only logging it.
    /// </summary>
    private sealed class CapturingShell(IConsoleHost host) : IConsoleShell
    {
        private readonly StringBuilder _output = new();

        /// <summary>
        /// Everything written so far, cut at <see cref="MaxConsoleOutput"/> characters.
        /// </summary>
        public string Text => _output.Length > MaxConsoleOutput
            ? _output.ToString(0, MaxConsoleOutput) + "\n...cut off"
            : _output.ToString();

        public IConsoleHost ConsoleHost => host;
        public bool IsServer => true;
        public ICommonSession? Player => null;
        public bool IsLocal => true;

        public void ExecuteCommand(string command)
        {
            host.ExecuteCommand(null, command);
        }

        public void RemoteExecuteCommand(string command)
        {
        }

        public void WriteLine(string text)
        {
            _output.AppendLine(text);
        }

        public void WriteLine(FormattedMessage message)
        {
            _output.AppendLine(message.ToString());
        }

        public void WriteError(string text)
        {
            _output.AppendLine("ERROR: " + text);
        }

        public void Clear()
        {
        }
    }
}
