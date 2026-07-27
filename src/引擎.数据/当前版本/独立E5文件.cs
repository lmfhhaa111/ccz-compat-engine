namespace 引擎.数据.当前版本;

public sealed record IMSG文字表(
    string 文件SHA256,
    IReadOnlyList<IMSG文字记录> 记录);

public sealed record IMSG文字记录(
    int 记录号,
    string 分区,
    string 文字,
    byte[] 原始字节);

public sealed record Star扩展数据(
    string 文件SHA256,
    IReadOnlyList<Star扩展物品> 扩展物品,
    byte[] 用途未确认原始区,
    索引色图片 覆盖图甲,
    索引色图片 覆盖图乙);

public sealed record Star扩展物品(
    int 物品号,
    int Star记录号,
    string 名称,
    byte 类型,
    byte 装备特效号,
    byte 价格字段,
    byte 图标号,
    byte 初始能力,
    byte 特效效果值,
    byte 升级成长,
    byte 宝物图鉴标记,
    byte[] 原始记录);

public sealed record PERSON旧形象旁表(
    string 文件SHA256,
    byte[] 人物旧特殊形象号,
    byte[] 原始尾部);

public sealed record Font字模表(
    string 文件SHA256,
    IReadOnlyList<单色字模> 字模,
    byte[] 原始尾部);

public sealed record 单色字模(
    int 字模号,
    int 宽,
    int 高,
    byte[] 大端逐行位图);

public sealed record Mark图片表(
    string 文件SHA256,
    IReadOnlyList<索引色图片> 图片,
    byte[] 原始尾部);

public sealed record 索引色图片(
    int 图片号,
    string 分组,
    int 宽,
    int 高,
    byte[] 像素);

public sealed record 分帧索引色资源(
    int 条目号,
    string 用途,
    int 帧宽,
    int 帧高,
    int 帧数,
    byte[] 帧像素,
    byte[] 原始尾部)
{
    public int 单帧字节数 => 帧宽 * 帧高;

    public ReadOnlyMemory<byte> 取得帧(int 帧号)
    {
        if (帧号 < 0 || 帧号 >= 帧数)
        {
            throw new ArgumentOutOfRangeException(nameof(帧号));
        }

        return 帧像素.AsMemory(帧号 * 单帧字节数, 单帧字节数);
    }
}
