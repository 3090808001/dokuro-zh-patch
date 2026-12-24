# Third-Party Notices

## Mono.Cecil (src/lib/Mono.Cecil.dll)

- Version: 0.11.5 (Copyright (c) 2008 - 2018 Jb Evain)
- Project: https://github.com/jbevain/cecil
- License: MIT
- Included unmodified so the patch tools can be built offline.

```
MIT License

Copyright (c) 2008 - 2018 Jb Evain

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Pillow / NumPy

Used at build time (not redistributed here). Pillow is MIT-CMU / HPND; NumPy is BSD-3-Clause.

## Microsoft YaHei

Not redistributed. `tools/build_font.py` renders the glyphs from the font
already installed on the user's Windows system (`C:\Windows\Fonts\msyh.ttc`).
