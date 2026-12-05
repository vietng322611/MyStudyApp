using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using MyStudyApp.Dev;
using MyStudyApp.Dev.Views;
using MyStudyApp.ViewModels;
using Xunit;

namespace MyStudyApp.Ui.Tests;

/// <summary>
/// Smoke test cho cửa sổ dev: cửa sổ phải mở được, chuyển được scene,
/// và chạy được từng bước walkthrough. Đây là công cụ dev nên chỉ cần chứng minh nó sống.
/// </summary>
public sealed class DevWindowTests
{
    private static (DevWindow Window, DevViewModel ViewModel) Open()
    {
        var window = new DevWindow();
        window.Show();
        return (window, (DevViewModel)window.DataContext!);
    }

    [AvaloniaFact]
    public void Dev_window_opens_on_the_subjects_scene()
    {
        var (window, vm) = Open();
        try
        {
            Assert.Equal("Subjects", vm.Shell.ActiveTab);
            Assert.NotNull(vm.Shell.SubjectsPage);
            Assert.Equal(6, vm.Scenes.Count);
            Assert.Same(vm.Scenes[0], vm.SelectedScene);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Top_bar_switches_the_embedded_app_page()
    {
        var (window, vm) = Open();
        try
        {
            vm.Shell.ShowQuestionsCommand.Execute(null);
            vm.Drain();
            Assert.Equal("Questions", vm.Shell.ActiveTab);

            vm.Shell.ShowImportCommand.Execute(null);
            vm.Drain();
            Assert.Equal("Import", vm.Shell.ActiveTab);
            Assert.IsType<ImportViewModel>(vm.Shell.CurrentPage);

            vm.Shell.ShowSubjectsCommand.Execute(null);
            vm.Drain();
            Assert.Equal("Subjects", vm.Shell.ActiveTab);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Selecting_a_scene_jumps_straight_to_it()
    {
        var (window, vm) = Open();
        try
        {
            var study = vm.Scenes.Single(s => s.Title == "Study");
            vm.SelectedScene = study;
            vm.Drain();

            Assert.IsType<StudyViewModel>(vm.Shell.CurrentPage);

            var import = vm.Scenes.Single(s => s.Title == "Import");
            vm.SelectedScene = import;
            vm.Drain();

            Assert.IsType<ImportViewModel>(vm.Shell.CurrentPage);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Stepping_through_the_walkthrough_moves_the_embedded_app_one_step_at_a_time()
    {
        var (window, vm) = Open();
        try
        {
            // Chưa chạy gì thì thanh dưới không có nhãn trạng thái.
            Assert.Equal(string.Empty, vm.StepTitle);

            vm.StepCommand.Execute(null);
            vm.Drain();

            Assert.False(vm.StepTitle.StartsWith("FAIL", StringComparison.Ordinal), vm.StepTitle);
            Assert.Contains("Subjects: tạo môn mới", vm.StepTitle);
            Assert.Contains("(1/6)", vm.StepTitle);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Running_the_whole_walkthrough_from_the_dev_window_passes_every_step()
    {
        var (window, vm) = Open();
        try
        {
            vm.RunWalkthroughCommand.Execute(null);
            vm.Drain();

            Assert.Equal("Passed 6/6", vm.StepTitle);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Every_scene_entry_point_renders_without_throwing()
    {
        var (window, vm) = Open();
        try
        {
            foreach (var scene in vm.Scenes)
            {
                vm.SelectedScene = scene;
                vm.Drain();
                Assert.DoesNotContain("FAIL", vm.StepTitle);
            }
        }
        finally
        {
            window.Close();
        }
    }
}
