"""Packs a text for a C# string literal: UTF-8, raw deflate, then 15 bits per character (U+3400 to U+B3FF).
The compiler stores strings as UTF-16, so plain text takes two bytes per letter in the exe. Packed, the language tables
and the changelog take about a sixth of that. src/App/Packed.cs is the reader. Used by gen_l10n.py and gen_changelog.py."""
import zlib


def pack(text):
    c = zlib.compressobj(9, zlib.DEFLATED, -15, 9)
    data = c.compress(text.encode("utf-8")) + c.flush()
    n = len(data)
    out, acc, bits = [chr(0x3400 + (n >> 15)), chr(0x3400 + (n & 0x7FFF))], 0, 0
    for b in data:
        acc = (acc << 8) | b
        bits += 8
        if bits >= 15:
            bits -= 15
            out.append(chr(0x3400 + (acc >> bits)))
            acc &= (1 << bits) - 1
    if bits:
        out.append(chr(0x3400 + (acc << (15 - bits))))
    return "".join(out)
