using 引擎.表现.MonoGame;
using 引擎.数据.当前版本;

namespace 引擎.基础测试;

public sealed class MonoGame运行外壳测试
{
    [Fact]
    public void 任一表现FIFO未空都阻止宿主提前推进总循环()
    {
        Assert.False(战斗表现模式规则.表现FIFO已全部消费(1, 0));
        Assert.False(战斗表现模式规则.表现FIFO已全部消费(0, 1));
        Assert.False(战斗表现模式规则.表现FIFO已全部消费(1, 1));
        Assert.True(战斗表现模式规则.表现FIFO已全部消费(0, 0));
    }

    [Fact]
    public void 死亡退场最后十六格会同时衰减颜色和透明度()
    {
        Assert.Equal(new Microsoft.Xna.Framework.Color(255, 255, 255, 255), 死亡退场表现规则.计算交叉混合颜色(52));
        Assert.Equal(new Microsoft.Xna.Framework.Color(128, 128, 128, 128), 死亡退场表现规则.计算交叉混合颜色(60));
        Assert.Equal(new Microsoft.Xna.Framework.Color(16, 16, 16, 16), 死亡退场表现规则.计算交叉混合颜色(67));
    }

    [Fact]
    public void 物品图标在目标身上的十六格会同时衰减颜色和透明度()
    {
        Assert.Equal(new Microsoft.Xna.Framework.Color(255, 255, 255, 255), 物品公共动画表现规则.计算目标交叉混合颜色(15));
        Assert.Equal(new Microsoft.Xna.Framework.Color(128, 128, 128, 128), 物品公共动画表现规则.计算目标交叉混合颜色(23));
        Assert.Equal(new Microsoft.Xna.Framework.Color(16, 16, 16, 16), 物品公共动画表现规则.计算目标交叉混合颜色(30));
    }

    [Theory]
    [InlineData(71, -1)]
    [InlineData(72, -1)]
    [InlineData(73, 44)]
    [InlineData(77, 44)]
    [InlineData(78, 34)]
    [InlineData(79, 34)]
    [InlineData(80, 35)]
    [InlineData(81, 36)]
    [InlineData(82, 37)]
    [InlineData(83, -1)]
    [InlineData(84, -1)]
    public void 十四类战斗物品按原版选择后续动画(int 物品类型, int 动画值)
    {
        Assert.Equal(动画值, 物品公共动画表现规则.取得后续动画值(物品类型));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 后期药品引用的五段Meff都能完整读取()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径) || !Directory.Exists(路径))
        {
            return;
        }

        var 资源 = new 模组表现资源库(路径);
        foreach (var 动画值 in new[] { 34, 35, 36, 37, 44 })
        {
            var 动画 = 资源.取得战斗效果动画(动画值);
            Assert.NotEmpty(动画.播放记录);
            Assert.Contains(
                动画.播放记录,
                记录 => 资源.读取战斗效果帧(动画, 记录, 0).像素.Any(像素 => 像素.透明度 > 0));
        }
    }

    [Fact]
    public void 可点击地点显示光标但人物不显示()
    {
        var 地点 = 建立R对象人物(1006, "搜寻1", 439, 50);
        var 人物 = 建立R对象人物(4, "田伯光", 4, 11);

        Assert.True(当前版本R场景对象规则.是地点槽(地点));
        Assert.False(当前版本R场景对象规则.是地点槽(人物));
        Assert.True(R地点光标画面工厂.应该显示(true, true, true, 地点));
        Assert.False(R地点光标画面工厂.应该显示(true, true, true, 人物));
        Assert.False(R地点光标画面工厂.应该显示(false, true, true, 地点));
        Assert.False(R地点光标画面工厂.应该显示(true, false, true, 地点));
        Assert.False(R地点光标画面工厂.应该显示(true, true, false, 地点));
    }

    [Fact]
    public void 当前真实人物表能完整区分地点槽和人物槽()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径) || !Directory.Exists(路径))
        {
            throw new InvalidOperationException(
                "未设置E5_TEST_PACKAGE_DIR，真实地点槽测试没有执行。");
        }

        var 资源 = new 模组表现资源库(路径);
        var 地点 = 资源.模组包.DATA.人物
            .Where(当前版本R场景对象规则.是地点槽)
            .ToArray();

        Assert.Equal(235, 地点.Length);
        Assert.Contains(地点, 项 => 项.人物号 == 1006 && 项.姓名 == "搜寻1");
        Assert.DoesNotContain(地点, 项 => 项.人物号 == 4 && 项.姓名 == "田伯光");
        Assert.Equal(784, 地点.Min(项 => 项.人物号));
        Assert.Equal(1018, 地点.Max(项 => 项.人物号));
    }

    [Fact]
    public void 地点光标落在真实鼠标点击框内()
    {
        var 点击框 = R场景投影.R人物画布矩形(new 引擎.核心.状态.坐标(66, 38));
        var 光标框 = R地点光标画面工厂.计算绘制矩形(点击框);
        var 光标画面 = R地点光标画面工厂.建立();

        Assert.Equal(点击框.Center.X, 光标框.Center.X);
        Assert.True(点击框.Contains(光标框));
        Assert.Equal(R地点光标画面工厂.宽, 光标画面.宽);
        Assert.Equal(R地点光标画面工厂.高, 光标画面.高);
        Assert.Contains(光标画面.像素, 像素 => 像素.透明度 == 0);
        Assert.Contains(光标画面.像素, 像素 => 像素.透明度 == 255);
    }

    [Fact]
    public void 剧情延时每个五十毫秒逻辑更新推进一格()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(50), 游戏画面规格.逻辑更新时间);
        Assert.Equal(1, 游戏画面规格.每次逻辑更新推进兼容时间格);

        const int 原始延时参数 = 5;
        var 剩余兼容时间格 = 原始延时参数 * 2;
        var 实际毫秒 = 剩余兼容时间格
            * 游戏画面规格.每次逻辑更新推进兼容时间格
            * 游戏画面规格.逻辑更新时间.TotalMilliseconds;
        Assert.Equal(500, 实际毫秒);
    }

    private static DATA人物 建立R对象人物(
        int 人物号,
        string 姓名,
        ushort 头像号,
        byte 职业号) =>
        new(
            人物号,
            姓名,
            头像号,
            0,
            0,
            byte.MaxValue,
            0,
            0,
            0,
            0,
            0,
            120,
            0,
            职业号,
            0,
            0,
            0,
            0,
            0,
            []);

    [Fact]
    public void 玩家主动点击R人物后会跳过对话前后的纯延时()
    {
        Assert.Equal(
            long.MaxValue,
            游戏画面规格.取得剧情延时推进格(
                自动完整路线: false,
                玩家要求跳过当前纯延时: true));
        Assert.Equal(
            游戏画面规格.每次逻辑更新推进兼容时间格,
            游戏画面规格.取得剧情延时推进格(
                自动完整路线: false,
                玩家要求跳过当前纯延时: false));
    }

    [Fact]
    public void 已经判出胜负但还没扫描时必须进入战后剧情()
    {
        Assert.True(游戏画面规格.应该启动战后剧情(
            战斗进行中: true,
            战斗已有结果: true,
            战场事件扫描中: false,
            剧本正在执行: false));
        Assert.False(游戏画面规格.应该启动战后剧情(true, false, false, false));
        Assert.False(游戏画面规格.应该启动战后剧情(true, true, true, false));
    }

    [Fact]
    public void 鼠标使用与画面相同的整数倍和黑边()
    {
        var 布局 = 逻辑画布.计算布局(1366, 768);

        Assert.Equal(1, 布局.整数倍);
        Assert.Equal(363, 布局.窗口内画面.X);
        Assert.Null(布局.换算鼠标(362, 200));
        Assert.Equal(new Microsoft.Xna.Framework.Point(0, 0), 布局.换算鼠标(363, 144));
        Assert.Equal(new Microsoft.Xna.Framework.Point(639, 479), 布局.换算鼠标(1002, 623));
    }

    [Fact]
    public void 战场扩大画布后窗口和鼠标仍使用同一整数倍()
    {
        var 布局 = 逻辑画布.计算布局(1728, 2440, 864, 1220);

        Assert.Equal(2, 布局.整数倍);
        Assert.Equal(new Microsoft.Xna.Framework.Rectangle(0, 0, 1728, 2440), 布局.窗口内画面);
        Assert.Equal(new Microsoft.Xna.Framework.Point(360, 764), 布局.换算鼠标(720, 1528));
    }

    [Fact]
    public void 按住确认不会穿透成多次确认()
    {
        var 服务 = new 输入边沿服务();
        var 按下 = new 原始输入状态(
            new HashSet<游戏输入键> { 游戏输入键.确认 },
            false,
            false,
            10,
            20,
            true);
        var 空 = new 原始输入状态(
            new HashSet<游戏输入键>(),
            false,
            false,
            10,
            20,
            true);

        Assert.Contains(游戏输入键.确认, 服务.更新(按下).新按键);
        Assert.Empty(服务.更新(按下).新按键);
        Assert.Empty(服务.更新(空).新按键);
        Assert.Contains(游戏输入键.确认, 服务.更新(按下).新按键);
    }

    [Fact]
    public void 鼠标只有进入画布或实际移动时才产生移动边沿()
    {
        var 服务 = new 输入边沿服务();
        var 原位 = new 原始输入状态(new HashSet<游戏输入键>(), false, false, 250, 200, true);
        var 移动 = new 原始输入状态(new HashSet<游戏输入键>(), false, false, 250, 238, true);

        Assert.True(服务.更新(原位).鼠标已移动);
        Assert.False(服务.更新(原位).鼠标已移动);
        Assert.True(服务.更新(移动).鼠标已移动);
        Assert.False(服务.更新(移动).鼠标已移动);
    }

    [Fact]
    public void 剧情快进必须持续按住回车半秒()
    {
        var 服务 = new 剧情长按快进服务();

        Assert.False(服务.更新(true, TimeSpan.FromMilliseconds(300)));
        Assert.False(服务.更新(true, TimeSpan.FromMilliseconds(199)));
        Assert.False(服务.已激活);
        Assert.True(服务.更新(true, TimeSpan.FromMilliseconds(1)));
        Assert.True(服务.已激活);
        Assert.False(服务.更新(true, TimeSpan.FromMilliseconds(89)));
        Assert.True(服务.更新(true, TimeSpan.FromMilliseconds(1)));

        Assert.False(服务.更新(false, TimeSpan.FromMilliseconds(1)));
        Assert.False(服务.已激活);
        Assert.False(服务.更新(true, TimeSpan.FromMilliseconds(499)));
    }

    [Fact]
    public void 剧情选择框只有点中具体选项才返回对应位置()
    {
        Assert.Equal(0, 剧情界面画面工厂.命中选择(250, 193, 3));
        Assert.Equal(1, 剧情界面画面工厂.命中选择(250, 231, 3));
        Assert.Equal(2, 剧情界面画面工厂.命中选择(250, 269, 3));
        Assert.Null(剧情界面画面工厂.命中选择(120, 231, 3));
        Assert.Null(剧情界面画面工厂.命中选择(250, 310, 3));
    }

    [Fact]
    public void 动画按真实毫秒推进而不是按显示器帧数()
    {
        var 播放器 = new 定时帧播放器(3, 100, false);

        播放器.更新(TimeSpan.FromMilliseconds(50));
        Assert.Equal(0, 播放器.当前帧);
        播放器.更新(TimeSpan.FromMilliseconds(250));
        Assert.Equal(2, 播放器.当前帧);
        Assert.True(播放器.已完成);
    }

    [Fact]
    public void 调色板按蓝红绿顺序和高四位解码()
    {
        var 调色板 = 索引色画面解码器.解码调色板([0xA7, 0x31, 0xF2]);

        Assert.Equal(new 像素颜色(0x30, 0xF0, 0xA0, 255), 调色板[0]);
    }

    [Fact]
    public void Mcall内置四位调色板不再右移()
    {
        var 调色板 = 索引色画面解码器.解码调色板([10, 3, 15], true);

        Assert.Equal(new 像素颜色(48, 240, 160, 255), 调色板[0]);
    }

    [Fact]
    public void 零号透明像素同时清空颜色防止紫边()
    {
        var 画面 = 索引色画面解码器.解码普通画面(
            1,
            1,
            [0],
            [new 像素颜色(255, 0, 255, 255)],
            true);

        Assert.Equal(new 像素颜色(0, 0, 0, 0), 画面.像素[0]);
    }

    [Fact]
    public void HM图块按地图格拼成平面()
    {
        var 调色板 = Enumerable.Range(0, 4)
            .Select(值 => new 像素颜色((byte)值, 0, 0, 255))
            .ToArray();

        var 画面 = 索引色画面解码器.拼合战场图块(
            2,
            1,
            2,
            [
                0, 1,
                2, 3,
                3, 2,
                1, 0,
            ],
            调色板);

        Assert.Equal(4, 画面.宽);
        Assert.Equal(2, 画面.高);
        Assert.Equal(
            new byte[] { 0, 1, 3, 2, 2, 3, 1, 0 },
            画面.像素.Select(像素 => 像素.红).ToArray());
    }

    [Fact]
    public void Windows八位DIB按底向上行和调色板解成原版工具栏画面()
    {
        var 数据 = new byte[40 + 8 + 8];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(数据.AsSpan(0, 4), 40);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(数据.AsSpan(4, 4), 2);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(数据.AsSpan(8, 4), 2);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(数据.AsSpan(12, 2), 1);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(数据.AsSpan(14, 2), 8);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(数据.AsSpan(32, 4), 2);
        数据[40] = 3;
        数据[41] = 2;
        数据[42] = 1;
        数据[44] = 30;
        数据[45] = 20;
        数据[46] = 10;
        数据[48] = 1;
        数据[49] = 0;
        数据[52] = 0;
        数据[53] = 1;

        var 画面 = WindowsDIB画面解码器.解码八位索引色(数据);

        Assert.Equal((2, 2), (画面.宽, 画面.高));
        Assert.Equal(new 像素颜色(1, 2, 3, 255), 画面.像素[0]);
        Assert.Equal(new 像素颜色(10, 20, 30, 255), 画面.像素[1]);
        Assert.Equal(new 像素颜色(10, 20, 30, 255), 画面.像素[2]);
        Assert.Equal(new 像素颜色(1, 2, 3, 255), 画面.像素[3]);
    }

    [Fact]
    public void 原版八个工具栏按钮有固定位置和间隔()
    {
        Assert.Equal(8, 游戏内菜单状态.工具栏按钮.Count);
        Assert.Equal(0, 游戏内菜单状态.命中工具栏按钮(8, 8));
        Assert.Equal(4, 游戏内菜单状态.命中工具栏按钮(127, 8));
        Assert.Null(游戏内菜单状态.命中工具栏按钮(123, 8));
    }

    [Fact]
    public void 左侧工作台存档窗口的列表和三个操作按钮互不重叠()
    {
        Assert.Equal(5, 游戏内菜单状态.存档可见行数);
        Assert.False(游戏内菜单状态.存档列表区域.Intersects(游戏内菜单状态.存档主要按钮));
        Assert.False(游戏内菜单状态.存档主要按钮.Intersects(游戏内菜单状态.存档删除按钮));
        Assert.False(游戏内菜单状态.存档删除按钮.Intersects(游戏内菜单状态.存档返回按钮));
        Assert.True(游戏内菜单状态.存档列表区域.Contains(130, 140));
    }

    [Fact]
    public void 实用型页面的鼠标区域与可见行数相符()
    {
        Assert.False(游戏内菜单状态.设置音乐区域.Intersects(游戏内菜单状态.设置音效区域));
        Assert.Equal(6, 游戏内菜单状态.人物情报可见行数);
        Assert.Equal(216, 游戏内菜单状态.人物情报可见行数 * 游戏内菜单状态.人物情报行高);
        Assert.Equal(9, 游戏内菜单状态.宝物图鉴可见行数);
        Assert.Equal(243, 游戏内菜单状态.宝物图鉴可见行数 * 游戏内菜单状态.宝物图鉴行高);
        Assert.False(游戏内菜单状态.页面主要按钮.Intersects(游戏内菜单状态.页面次要按钮));
        Assert.False(游戏内菜单状态.页面次要按钮.Intersects(游戏内菜单状态.页面返回按钮));
        Assert.True(游戏内菜单状态.背包列表区域.Contains(160, 150));
        Assert.True(游戏内菜单状态.部队装备槽列表区域.Contains(330, 270));
    }

    [Fact]
    public void 空存档窗口也能生成完整的半透明画面()
    {
        var 菜单 = new 游戏内菜单状态();
        菜单.打开(游戏内菜单页.保存进度);
        var 工具栏 = new 已解码画面(192, 28, new 像素颜色[192 * 28]);

        var 画面 = 游戏内菜单画面工厂.建立(
            null, null, null, 工具栏, false, false, false, false, 菜单);

        Assert.Equal((640, 480), (画面.宽, 画面.高));
        Assert.True(画面.像素[60 * 640 + 25].透明度 > 0);
        Assert.True(画面.像素[400 * 640 + 400].透明度 > 0);
    }

    [Fact]
    public void 快照树窗口有独立入口并能生成空树画面()
    {
        Assert.False(游戏内菜单状态.快照切换按钮.Intersects(游戏内菜单状态.存档列表区域));
        Assert.False(游戏内菜单状态.快照说明按钮.Intersects(游戏内菜单状态.存档主要按钮));
        var 菜单 = new 游戏内菜单状态();
        菜单.打开(游戏内菜单页.快照树);
        var 工具栏 = new 已解码画面(192, 28, new 像素颜色[192 * 28]);

        var 画面 = 游戏内菜单画面工厂.建立(
            null, null, null, 工具栏, false, false, false, false, 菜单);

        Assert.Equal((640, 480), (画面.宽, 画面.高));
        Assert.True(画面.像素[160 * 640 + 24].透明度 > 0);
        Assert.True(画面.像素[410 * 640 + 430].透明度 > 0);
    }

    [Fact]
    public void 战斗工具栏可以只启用保存按钮()
    {
        var 红色像素 = Enumerable.Repeat(new 像素颜色(255, 0, 0, 255), 192 * 28).ToArray();
        var 工具栏 = new 已解码画面(192, 28, 红色像素);
        var 菜单 = new 游戏内菜单状态();

        var 画面 = 游戏内菜单画面工厂.建立(
            null, null, null, 工具栏, true, false, true, false, 菜单);
        var 保存框 = 游戏内菜单状态.工具栏按钮[1];
        var 读档框 = 游戏内菜单状态.工具栏按钮[2];
        var 保存像素 = 画面.像素[(保存框.Y + 8) * 640 + 保存框.X + 8];
        var 读档像素 = 画面.像素[(读档框.Y + 8) * 640 + 读档框.X + 8];

        Assert.True(保存像素.红 > 保存像素.绿);
        Assert.Equal(读档像素.红, 读档像素.绿);
        Assert.Equal(读档像素.绿, 读档像素.蓝);
    }

    [Fact]
    public void 战场范围使用原版网点颜色()
    {
        Assert.Equal(System.Drawing.Color.FromArgb(255, 0, 0, 192), 战场界面画面工厂.原版移动范围色);
        Assert.Equal(System.Drawing.Color.FromArgb(255, 240, 0, 0), 战场界面画面工厂.原版攻击范围色);
    }

    [Theory]
    [InlineData("SE00.WAV", 0)]
    [InlineData("SE_M_36.WAV", 136)]
    [InlineData("SE_E_08.WAV", 208)]
    public void 音效文件名按原编号规则换算(string 文件名, int 预期)
    {
        Assert.Equal(预期, 音频播放服务.从音效文件名取编号(文件名));
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(0, 2, false)]
    [InlineData(0, 3, true)]
    [InlineData(1, 0, false)]
    [InlineData(1, 2, false)]
    [InlineData(1, 3, true)]
    public void 招式动画声音按原记录事件触发(int 记录号, uint 本步事件号, bool 预期)
    {
        Assert.Equal(
            预期,
            当前版本招式动画声音规则.当前记录需要播放(记录号, 本步事件号));
        Assert.Equal(104, 当前版本招式动画声音规则.取得音效号(0xABCD0004));
    }

    [Fact]
    public void Wav格式从Fmt块读取()
    {
        byte[] 数据 =
        [
            0x52, 0x49, 0x46, 0x46, 36, 0, 0, 0,
            0x57, 0x41, 0x56, 0x45,
            0x66, 0x6D, 0x74, 0x20, 16, 0, 0, 0,
            1, 0, 2, 0, 0x44, 0xAC, 0, 0,
            0, 0, 0, 0, 4, 0, 16, 0,
            0x64, 0x61, 0x74, 0x61, 0, 0, 0, 0,
        ];

        Assert.Equal(new Wav格式(1, 2, 44100, 16), Wav格式识别器.识别(数据));
    }

    [Fact]
    public void AVI视频流头可以识别Xvid编码()
    {
        var 数据 = new byte[64];
        System.Text.Encoding.ASCII.GetBytes("strh").CopyTo(数据, 8);
        System.Text.Encoding.ASCII.GetBytes("vids").CopyTo(数据, 16);
        System.Text.Encoding.ASCII.GetBytes("xvid").CopyTo(数据, 20);

        Assert.Equal("xvid", Windows片头播放器.读取AVI视频编码(数据));
    }

    [Fact]
    public void 片头自然结束和跳过都只进入同一个主菜单出口()
    {
        var 自然 = new 启动流程状态机(false);
        var 跳过 = new 启动流程状态机(false);

        自然.片头自然结束();
        跳过.处理输入(
            输入(新鼠标左键: true),
            主菜单像素布局.建立());

        Assert.Equal(启动画面阶段.主菜单, 自然.阶段);
        Assert.Equal(启动画面阶段.主菜单, 跳过.阶段);
        Assert.NotEqual(自然.片头结束原因, 跳过.片头结束原因);
    }

    [Fact]
    public void 主菜单对话框和点击区固定成同一套像素()
    {
        var 布局 = 主菜单像素布局.建立();

        Assert.Equal(new Microsoft.Xna.Framework.Rectangle(18, 138, 220, 306), 布局.对话框);
        Assert.Equal(new Microsoft.Xna.Framework.Rectangle(20, 178, 216, 264), 布局.客户区);
        Assert.Equal(new Microsoft.Xna.Framework.Rectangle(30, 190, 196, 44), 布局.按钮[0]);
        Assert.Equal(new Microsoft.Xna.Framework.Rectangle(30, 358, 196, 44), 布局.按钮[3]);
    }

    [Fact]
    public void 键盘和鼠标都能选择闯荡江湖()
    {
        var 布局 = 主菜单像素布局.建立();
        var 键盘流程 = new 启动流程状态机(true);
        var 鼠标流程 = new 启动流程状态机(true);

        var 键盘动作 = 键盘流程.处理输入(
            输入(新按键: new HashSet<游戏输入键> { 游戏输入键.确认 }),
            布局);
        var 第一按钮 = 布局.按钮[0];
        var 鼠标动作 = 鼠标流程.处理输入(
            输入(
                新鼠标左键: true,
                X: 第一按钮.Center.X,
                Y: 第一按钮.Center.Y),
            布局);

        Assert.Equal(启动流程动作.开始新游戏, 键盘动作);
        Assert.Equal(启动流程动作.开始新游戏, 鼠标动作);
        Assert.Equal(启动画面阶段.新游戏已经建立, 键盘流程.阶段);
        Assert.Equal(启动画面阶段.新游戏已经建立, 鼠标流程.阶段);
    }

    [Fact]
    public void 主菜单上下选择会循环且重出江湖发出读档动作()
    {
        var 布局 = 主菜单像素布局.建立();
        var 流程 = new 启动流程状态机(true);

        流程.处理输入(
            输入(新按键: new HashSet<游戏输入键> { 游戏输入键.上 }),
            布局);
        Assert.Equal(3, 流程.当前项目);
        流程.处理输入(
            输入(新按键: new HashSet<游戏输入键> { 游戏输入键.下 }),
            布局);
        流程.处理输入(
            输入(新按键: new HashSet<游戏输入键> { 游戏输入键.下 }),
            布局);
        var 动作 = 流程.处理输入(
            输入(新按键: new HashSet<游戏输入键> { 游戏输入键.确认 }),
            布局);

        Assert.Equal(1, 流程.当前项目);
        Assert.Equal(启动流程动作.读取存档, 动作);
        Assert.Equal(启动画面阶段.主菜单, 流程.阶段);
        Assert.Null(流程.最近提示);
    }

    [Fact]
    public void 清晰字体主菜单能生成透明叠加画面()
    {
        var 画面 = 系统主菜单画面工厂.建立(主菜单像素布局.建立(), 0, null);

        Assert.Equal((640, 480), (画面.宽, 画面.高));
        Assert.Equal(0, 画面.像素[0].透明度);
        Assert.Contains(画面.像素, 像素 => 像素.透明度 > 0);
    }

    [Fact]
    public void 真实转换包能读出任务五代表资源()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径) || !Directory.Exists(路径))
        {
            return;
        }

        var 资源 = new 模组表现资源库(路径);
        var 背景 = 资源.读取R背景(9);
        var 会客厅 = 资源.读取R背景(48);
        var 战场 = 资源.读取战场底图(0);
        var 人物 = 资源.读取分帧图片("PMAPOBJ.e5", 0, 0, "Pmpalet.e5", 0, true);
        var 单位 = 资源.读取分帧图片("UNIT_MOV.E5", 0, 0, "Spalet.e5", 0, true);
        var Meff = 资源.读取动画主画面("Meff.e5", 3, 0, 0);
        var Mcall = 资源.读取动画主画面("Mcall00.e5", 0, 0, 0);
        var 字模 = 资源.读取归档Font字模(0);
        var 标题 = 资源.读取Logo画面(0);

        for (var 画面号 = 0; 画面号 < 232; 画面号 += 1)
        {
            var 当前背景 = 资源.读取R背景(画面号);
            Assert.Equal((640, 400), (当前背景.宽, 当前背景.高));
            Assert.Equal(256000, 当前背景.像素.Count);
        }

        Assert.Equal((640, 400), (背景.宽, 背景.高));
        Assert.Equal(new 像素颜色(192, 192, 176, 255), 背景.像素[0]);
        Assert.Equal(new 像素颜色(80, 64, 64, 255), 背景.像素[200 * 背景.宽 + 320]);
        Assert.Equal(new 像素颜色(160, 144, 128, 255), 会客厅.像素[0]);
        Assert.Equal(new 像素颜色(176, 80, 32, 255), 会客厅.像素[200 * 会客厅.宽 + 320]);
        Assert.Equal((864, 1152), (战场.宽, 战场.高));
        Assert.Equal((48, 64), (人物.宽, 人物.高));
        Assert.Equal((48, 48), (单位.宽, 单位.高));
        Assert.True(Meff.宽 > 0 && Meff.高 > 0);
        Assert.Equal((240, 240), (Mcall.宽, Mcall.高));
        Assert.Equal((16, 16), (字模.宽, 字模.高));
        Assert.Equal((640, 400), (标题.宽, 标题.高));
        Assert.Equal(35, 资源.音频视频.第一阶段音乐.Count);
        Assert.True(资源.音频视频.第一阶段音效.Count >= 30);
        Assert.Equal(3, 资源.音频视频.音效格式验收样本.Count);
        Assert.Equal("资源/视频/logo.avi", 资源.音频视频.片头视频.包内相对路径);

        foreach (var 动画值 in new[] { 3, 4, 24 })
        {
            var 动画 = 资源.取得战斗效果动画(动画值);
            Assert.Equal(动画.播放记录数, 动画.播放记录.Count);
            Assert.True(动画.每步间隔毫秒 is 50 or 100);
            var 第一帧 = 资源.读取战斗效果帧(动画, 动画.播放记录[0], 0);
            Assert.Equal((动画.帧宽, 动画.帧高), (第一帧.宽, 第一帧.高));
            Assert.Contains(第一帧.像素, 像素 => 像素.透明度 > 0);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前七十四项招式引用的Meff和Mcall都能读取代表帧()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径) || !Directory.Exists(路径))
        {
            return;
        }

        var 资源 = new 模组表现资源库(路径);
        var 动画值 = Enumerable.Range(0, 当前版本招式动画表.数量)
            .Select(当前版本招式动画表.取得)
            .Where(值 => 值 != 0xFF)
            .Distinct()
            .Order()
            .ToArray();
        Assert.NotEmpty(动画值);
        var 已导入音效号 = 资源.音频视频.第一阶段音效
            .Select(项 => 音频播放服务.从音效文件名取编号(Path.GetFileName(项.包内相对路径)))
            .ToHashSet();
        foreach (var 值 in 动画值)
        {
            var 动画 = 资源.取得战斗效果动画(值);
            Assert.Contains(100 + (int)(动画.整段事件号 & 0xFF), 已导入音效号);
            var 有可见画面 = false;
            foreach (var 记录 in 动画.播放记录)
            {
                var 画面 = 资源.读取战斗效果帧(动画, 记录, 0);
                Assert.Equal((动画.帧宽, 动画.帧高), (画面.宽, 画面.高));
                有可见画面 |= 画面.像素.Any(像素 => 像素.透明度 > 0);
            }
            Assert.True(有可见画面, $"动画值{值}整段没有任何可见像素。");
        }
    }

    private static 输入边沿事件 输入(
        IReadOnlySet<游戏输入键>? 新按键 = null,
        bool 新鼠标左键 = false,
        int X = 0,
        int Y = 0) =>
        new(
            1,
            新按键 ?? new HashSet<游戏输入键>(),
            新鼠标左键,
            false,
            X,
            Y,
            true);
}
