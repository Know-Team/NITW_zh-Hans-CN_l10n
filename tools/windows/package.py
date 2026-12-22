"""Build full and incremental Windows patches from the upstream v1.1 ZIP."""
from argparse import ArgumentParser
from hashlib import sha256
from pathlib import Path
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED

from fix_font import FONT, fix_font

ROOT = Path(__file__).resolve().parents[2]
BASE_SHA = "60e41914d8b2210d902dee12b0223f08f3a212fce743292d72f82686cbd6f6de"
MENU = "Night in the Woods_Data/Managed/Assembly-CSharp.dll"
MENU_SHA = "a46d189995b085811c65783ba428d0f05cd0d69200d08c35d87e8a748c10bfe0"
NOTES = "说明.txt"
LOG = "更新日志.txt"


def windows_text(text):
    return text.replace("\r\n", "\n").replace("\n", "\r\n").encode("utf-8")


def instructions(old):
    # Retain the original redistribution terms and early contributor credits.
    credits = (ROOT / "README.md").read_text(encoding="utf-8").split("## 制作人员\n", 1)[1]
    early = old.decode("utf-8").split("最后感谢以下成员做出的贡献", 1)[1]
    people, terms = early.split("更多合作", 1)
    terms = terms[terms.index("本补丁仅作学习"):]
    return windows_text("""识渡汉化组《林中之夜》简体中文补丁 v1.2

适用于 Windows 64 位 Steam 和 Epic 版。
首次安装请下载完整包。增量包仅供已安装识渡 v1.1 的玩家使用。
完全退出游戏，将压缩包里的内容解压到 Night in the Woods.exe 所在目录，合并文件夹并覆盖文件。

方向键或 WASD 移动和选择，空格或 X 跳跃，C 或 F 互动。这四个按键均可确认和推进对话。
V 取消，Esc 打开或关闭日记、返回上级菜单。贝斯使用主键盘数字 1 至 4。
标题菜单、选项和额外内容支持鼠标。左键确认，右键返回。音量可拖动，分辨率和画质可点箭头或用滚轮调整，选好后自动应用。

项目与反馈 https://github.com/Know-Team/NITW_zh-Hans-CN_l10n
字体和字库实现沿用原 3DM 补丁 https://dl.3dmgame.com/patch/105604.html

""" + credits.strip() + "\n\n早期版本贡献者" + people.rstrip() + "\n\n" + terms)


def write_package(path, source, names, changes):
    with ZipFile(path, "x") as output:
        for name in names:
            data = changes[name] if name in changes else source.read(name)
            info = ZipInfo(name, source.getinfo(name).date_time)
            output.writestr(info, data, compress_type=ZIP_DEFLATED, compresslevel=9)
    with ZipFile(path) as result:
        if result.namelist() != names or result.testzip() is not None:
            raise ValueError(f"Invalid archive: {path}")
        for name in names:
            expected = changes[name] if name in changes else source.read(name)
            if result.read(name) != expected:
                raise ValueError(f"Content mismatch: {name}")
    print(sha256(path.read_bytes()).hexdigest(), path.name)


def build(base, out):
    if sha256(base.read_bytes()).hexdigest() != BASE_SHA:
        raise ValueError("Expected the original v1.1 release ZIP")
    menu = (ROOT / "common/Assembly-CSharp.dll").read_bytes()
    if sha256(menu).hexdigest() != MENU_SHA:
        raise ValueError("Unexpected menu assembly")
    with ZipFile(base) as source:
        changes = {
            FONT: fix_font(source.read(FONT)),
            MENU: menu,
            NOTES: instructions(source.read(NOTES)),
            LOG: windows_text((ROOT / "tools/windows/changes.txt").read_text(encoding="utf-8").rstrip() + "\n\n")
            + source.read(LOG),
        }
        out.mkdir(parents=True, exist_ok=False)
        write_package(out / "NITW_zh-Hans_l10n.v1.2.zip", source, source.namelist(), changes)
        write_package(out / "NITW_zh-Hans_l10n.v1.1-to-v1.2.zip", source, list(changes), changes)


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("v11_zip", type=Path)
    parser.add_argument("new_output_directory", type=Path)
    args = parser.parse_args()
    build(args.v11_zip, args.new_output_directory)
