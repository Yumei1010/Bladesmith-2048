using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Setting;
using Bladesmith2048.scripts.cqrs.setting.query.result;

namespace Bladesmith2048.Tests;

/// <summary>
///     设置模型与查询快照的可单测语义（不挂架构、不碰 Godot 应用器）。
/// </summary>
/// <remarks>
///     Reset/Apply 走事件与引擎桥，需要完整架构上下文，归 headless 冒烟覆盖；
///     这里只测 Model 数据语义与 View 快照解耦——两者是设置域自己的代码。
/// </remarks>
public class SettingsModelTests
{
    private static SettingsModel<ISettingsDataRepository> NewModel() => new(null, null);

    [Fact]
    public void 数据默认值_与框架预设一致()
    {
        var model = NewModel();

        var audio = model.GetData<AudioSettings>();
        var graphics = model.GetData<GraphicsSettings>();
        var localization = model.GetData<LocalizationSettings>();

        Assert.Equal(1f, audio.MasterVolume);
        Assert.Equal(0.8f, audio.BgmVolume);
        Assert.Equal(0.8f, audio.SfxVolume);
        Assert.False(graphics.Fullscreen);
        Assert.Equal(1920, graphics.ResolutionWidth);
        Assert.Equal(1080, graphics.ResolutionHeight);
        Assert.NotEmpty(localization.Language);
    }

    [Fact]
    public void 同类型数据_幂等获取()
    {
        var model = NewModel();

        var first = model.GetData<AudioSettings>();
        var second = model.GetData<AudioSettings>();

        Assert.Same(first, second);
    }

    [Fact]
    public void 快照_与模型解耦_修改模型后新快照反映_旧快照不变()
    {
        var model = NewModel();
        model.GetData<AudioSettings>().MasterVolume = 0.4f;

        var snapshot = SettingsView.From(model);
        Assert.Equal(0.4f, snapshot.MasterVolume);

        // 改模型：旧快照保持原值，新快照反映变化
        model.GetData<AudioSettings>().MasterVolume = 0.9f;
        Assert.Equal(0.4f, snapshot.MasterVolume);
        Assert.Equal(0.9f, SettingsView.From(model).MasterVolume);
    }

    [Fact]
    public void 快照_七个字段全拷贝()
    {
        var model = NewModel();
        var audio = model.GetData<AudioSettings>();
        var graphics = model.GetData<GraphicsSettings>();
        model.GetData<LocalizationSettings>().Language = "eng";
        audio.MasterVolume = 0.1f;
        audio.BgmVolume = 0.2f;
        audio.SfxVolume = 0.3f;
        graphics.Fullscreen = true;
        graphics.ResolutionWidth = 1600;
        graphics.ResolutionHeight = 900;

        var snapshot = SettingsView.From(model);

        Assert.Equal(0.1f, snapshot.MasterVolume);
        Assert.Equal(0.2f, snapshot.BgmVolume);
        Assert.Equal(0.3f, snapshot.SfxVolume);
        Assert.True(snapshot.Fullscreen);
        Assert.Equal(1600, snapshot.ResolutionWidth);
        Assert.Equal(900, snapshot.ResolutionHeight);
        Assert.Equal("eng", snapshot.Language);
    }




    [Fact]
    public void 应用器_注册后可取回_未注册返回空()
    {
        var model = NewModel();

        Assert.Null(model.GetApplicator<TestAudioApplicator>());

        var applicator = new TestAudioApplicator(model);
        model.RegisterApplicator(applicator);

        Assert.Same(applicator, model.GetApplicator<TestAudioApplicator>());
    }

    /// <summary>测试用应用器：记录 Apply 调用次数（生产环境由 Godot 应用器承担）。</summary>
    private sealed class TestAudioApplicator(SettingsModel<ISettingsDataRepository> model)
        : IResetApplyAbleSettings
    {
        public int ApplyCount { get; private set; }

        public ISettingsData Data { get; } = model.GetData<AudioSettings>();

        public Type DataType { get; } = typeof(AudioSettings);

        public Task ApplyAsync()
        {
            ApplyCount++;
            return Task.CompletedTask;
        }

        public void Reset() => model.GetData<AudioSettings>().Reset();
    }
}
