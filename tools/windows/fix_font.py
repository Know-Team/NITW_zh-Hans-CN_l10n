"""Keep glyph addresses at native pointer width on Windows x64."""
from hashlib import sha256

FONT = "Night in the Woods_Data/Managed/NightintheWoods.dll"
BEFORE = "cbbc9f800f7acd8116ad9a1ee8a756851228360abc0157c86ab58c2a9da6ab8d"
AFTER = "bbeb575954cfd644b058aa5bbbfa297fa0d9a13df2ded57086afc449a29d5972"


def fix_font(original: bytes) -> bytes:
    if sha256(original).hexdigest() != BEFORE:
        raise ValueError("Expected the unmodified v1.1 NightintheWoods.dll")
    result = bytearray(original)
    # NightintheWoods.MyFont.GetCharData IL starts at file offset 0x27C.
    # Skip the width, the height, then advance one pixel per iteration.
    for offset, step in [(0x12, 4), (0x27, 4), (0x5D, 1)]:
        start = 0x27C + offset
        # ldc.i4.<step>; add. A native int plus an int32 stays native-width.
        advance = bytes([0x16 + step, 0x58])
        to_int32 = bytes.fromhex("28 10 00 00 0a")
        to_intptr = bytes.fromhex("28 11 00 00 0a")
        if original[start:start + 12] != to_int32 + advance + to_intptr:
            raise ValueError(f"Unexpected instructions at IL_{offset:04x}")
        # Replace both conversions with nop, preserving branch offsets.
        result[start:start + 12] = bytes(5) + advance + bytes(5)
    if sha256(result).hexdigest() != AFTER:
        raise ValueError("Generated DLL did not match the tested build")
    return bytes(result)
