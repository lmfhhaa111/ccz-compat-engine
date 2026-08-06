using System.Globalization;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Media;
using 引擎.核心.状态;
using 引擎.数据.当前版本;

namespace 引擎.表现.MonoGame;

public sealed class 音频播放服务 : IDisposable
{
    private readonly 模组表现资源库 资源库;
    private readonly Dictionary<int, Song> 音乐 = [];
    private readonly Dictionary<int, SoundEffect> 音效 = [];
    private readonly HashSet<Wav格式> Wav格式 = [];
    private SoundEffectInstance? 当前音效;
    private int? 当前音乐号;
    private int? 当前音效号;
    private 音效播放模式 当前模式;
    private int 目标播放次数;
    private int 已开始次数;
    private bool 已释放;

    public 音频播放服务(模组表现资源库 资源库)
    {
        this.资源库 = 资源库;
    }

    public int 已加载音乐数 => 音乐.Count;
    public int 已加载音效数 => 音效.Count;
    public int 已加载WAV格式数 => Wav格式.Count;
    public int? 当前音乐Track号 => 当前音乐号;
    public int? 当前WAV编号 => 当前音效号;
    public bool 包含音效(int 编号) => 音效.ContainsKey(编号);

    public void 加载第一阶段全部资源()
    {
        foreach (var 资源 in 资源库.音频视频.第一阶段音乐)
        {
            var Track号 = 从用途取末尾编号(资源.用途, "背景音乐Track");
            var 路径 = 资源库.取得已核对文件路径(资源.包内相对路径);
            音乐.Add(Track号, Song.FromUri($"Track{Track号}", new Uri(路径)));
        }

        foreach (var 资源 in 资源库.音频视频.第一阶段音效
                     .Concat(资源库.音频视频.音效格式验收样本))
        {
            var 编号 = 从音效文件名取编号(Path.GetFileName(资源.包内相对路径));
            var 路径 = 资源库.取得已核对文件路径(资源.包内相对路径);
            Wav格式.Add(Wav格式识别器.识别(File.ReadAllBytes(路径)));
            using var 流 = File.OpenRead(路径);
            音效.Add(编号, SoundEffect.FromStream(流));
        }
    }

    public void 播放音乐(int Track号, float 音量 = 1)
    {
        ObjectDisposedException.ThrowIf(已释放, this);
        if (当前音乐号 == Track号 && MediaPlayer.State == MediaState.Playing)
        {
            return;
        }

        if (!音乐.TryGetValue(Track号, out var 曲目))
        {
            throw new InvalidDataException($"第一阶段音乐Track{Track号}未加载或不存在。");
        }

        MediaPlayer.Stop();
        MediaPlayer.Volume = Math.Clamp(音量, 0, 1);
        MediaPlayer.IsRepeating = true;
        MediaPlayer.Play(曲目);
        当前音乐号 = Track号;
    }

    public void 停止音乐()
    {
        MediaPlayer.Stop();
        当前音乐号 = null;
    }

    public void 播放音效(int 编号, 音效播放模式 模式, int 重复次数 = 1, float 音量 = 1)
    {
        ObjectDisposedException.ThrowIf(已释放, this);
        if (!音效.TryGetValue(编号, out var 资源))
        {
            throw new InvalidDataException($"第一阶段音效编号{编号}未加载或不存在。");
        }

        停止音效();
        当前音效 = 资源.CreateInstance();
        当前音效.Volume = Math.Clamp(音量, 0, 1);
        当前音效.IsLooped = 模式 == 音效播放模式.持续循环;
        当前模式 = 模式;
        目标播放次数 = 模式 == 音效播放模式.重复
            ? Math.Max(2, 重复次数)
            : 1;
        已开始次数 = 1;
        当前音效号 = 编号;
        当前音效.Play();
    }

    public void 每帧更新()
    {
        if (当前音效 is null
            || 当前模式 != 音效播放模式.重复
            || 当前音效.State != SoundState.Stopped
            || 已开始次数 >= 目标播放次数)
        {
            return;
        }

        当前音效.Play();
        已开始次数 += 1;
    }

    public void 停止音效()
    {
        当前音效?.Stop();
        当前音效?.Dispose();
        当前音效 = null;
        当前音效号 = null;
        当前模式 = 音效播放模式.无;
        目标播放次数 = 0;
        已开始次数 = 0;
    }

    private static int 从用途取末尾编号(string 用途, string 前缀)
    {
        if (!用途.StartsWith(前缀, StringComparison.Ordinal)
            || !int.TryParse(用途[前缀.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var 编号))
        {
            throw new InvalidDataException($"无法从用途“{用途}”取得音频编号。");
        }

        return 编号;
    }

    public static int 从音效文件名取编号(string 文件名)
    {
        var 名称 = Path.GetFileNameWithoutExtension(文件名).ToUpperInvariant();
        if (名称.StartsWith("SE_M_", StringComparison.Ordinal)
            && int.TryParse(名称[5..], out var M))
        {
            return 100 + M;
        }

        if (名称.StartsWith("SE_E_", StringComparison.Ordinal)
            && int.TryParse(名称[5..], out var E))
        {
            return 200 + E;
        }

        if (名称.StartsWith("SE", StringComparison.Ordinal)
            && int.TryParse(名称[2..], out var 普通))
        {
            return 普通;
        }

        throw new InvalidDataException($"无法识别音效文件名：{文件名}");
    }

    public void Dispose()
    {
        if (已释放)
        {
            return;
        }

        停止音乐();
        停止音效();
        foreach (var 当前 in 音乐.Values)
        {
            当前.Dispose();
        }

        foreach (var 当前 in 音效.Values)
        {
            当前.Dispose();
        }

        已释放 = true;
    }
}
