using AvaloniaAgentWorkspace.Core.Models;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the name based read-only classification that keeps harmless tools out of the approval
/// dialog.
/// </summary>
public sealed class ToolSafetyTests
{
    [Theory]
    [InlineData("Time.get_current_time")]
    [InlineData("FileIO.read_text")]
    [InlineData("FileIO.list_files")]
    [InlineData("FileIO.path_exists")]
    [InlineData("FileIO.search_files")]
    [InlineData("GitPlatform.git_status")]
    [InlineData("GitPlatform.git_diff")]
    [InlineData("HttpPlugin.http_get")]
    [InlineData("Notes.recall")]
    [InlineData("Calculator.calculate")]
    [InlineData("SystemInfo.get_cpu_info")]
    [InlineData("Window.screenshot")]
    [InlineData("WebScraper.scrape_text")]
    [InlineData("UtcpBridge.list_tools")]
    [InlineData("Processes.get_process_info")]
    [InlineData("Archive.list_archive")]
    [InlineData("Archive.read_archive_entry")]
    [InlineData("Environment.list_environment_variables")]
    [InlineData("Environment.get_environment_variable")]
    [InlineData("Environment.find_executable")]
    [InlineData("Ocr.read_image_text")]
    [InlineData("Ocr.read_screen_text")]
    [InlineData("FileIO.get_file_info")]
    [InlineData("FileIO.get_file_hash")]
    [InlineData("FileIO.diff_files")]
    [InlineData("Time.GetCurrentTime")]
    public void IsReadOnly_AcceptsReadVerbs(string functionName)
        => Assert.True(ToolSafety.IsReadOnly(functionName));

    [Theory]
    [InlineData("FileIO.write_text")]
    [InlineData("FileIO.delete_file")]
    [InlineData("Clipboard.read_and_write")]
    [InlineData("Notes.remember")]
    [InlineData("Notes.add_note")]
    [InlineData("Notes.delete_note")]
    [InlineData("Telegram.send_telegram_message")]
    [InlineData("Scheduling.schedule_task")]
    [InlineData("Scheduling.delete_task")]
    [InlineData("UtcpBridge.call_tool")]
    [InlineData("UtcpBridge.handle_json_rpc")]
    [InlineData("Tasks.todo_write")]
    [InlineData("Notifications.notify_user")]
    [InlineData("Questions.ask_user")]
    [InlineData("Window.get_window_text_and_type")]
    public void IsReadOnly_RejectsWriteVerbs(string functionName)
        => Assert.False(ToolSafety.IsReadOnly(functionName));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Custom.frobnicate")]
    public void IsReadOnly_UnknownNamesStayGuarded(string functionName)
        => Assert.False(ToolSafety.IsReadOnly(functionName));

    [Fact]
    public void IsReadOnly_HandlesNull()
        => Assert.False(ToolSafety.IsReadOnly(null));

    [Fact]
    public void IsReadOnly_IgnoresThePluginPrefix()
    {
        // The qualifier must not decide: a plugin called "Reader" does not make every call a read.
        Assert.True(ToolSafety.IsReadOnly("Reader.get_item"));
        Assert.False(ToolSafety.IsReadOnly("Reader.save_item"));
    }

    [Fact]
    public void IsReadOnly_AcceptsCamelCaseAndKebabCase()
    {
        Assert.True(ToolSafety.IsReadOnly("Time.getCurrentTime"));
        Assert.True(ToolSafety.IsReadOnly("FileIO.list-directories"));
    }
}
