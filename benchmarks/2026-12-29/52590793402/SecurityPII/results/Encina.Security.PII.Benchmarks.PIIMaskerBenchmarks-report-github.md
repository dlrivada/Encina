```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.94 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean         | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |-------------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |    318.40 ns |   1.792 ns |  1.185 ns |   4.07 |    0.03 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |    430.44 ns |   2.996 ns |  1.982 ns |   5.50 |    0.04 | 0.0043 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     |  2,175.31 ns |  29.893 ns | 17.789 ns |  27.78 |    0.26 | 0.0153 |    1328 B |        5.93 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     |  3,780.32 ns |  11.969 ns |  7.123 ns |  48.27 |    0.26 | 0.0305 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     |  3,651.01 ns |  12.082 ns |  7.992 ns |  46.62 |    0.26 | 0.0267 |    2440 B |       10.89 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     |  3,774.94 ns |   3.404 ns |  1.780 ns |  48.20 |    0.25 | 0.0267 |    2312 B |       10.32 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     |  7,490.34 ns |  15.249 ns |  9.074 ns |  95.65 |    0.50 | 0.0458 |    4368 B |       19.50 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |    397.50 ns |   3.020 ns |  1.998 ns |   5.08 |    0.04 | 0.0062 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |     78.31 ns |   0.816 ns |  0.427 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 10,353.16 ns |  42.736 ns | 25.431 ns | 132.20 |    0.74 | 0.0763 |    6400 B |       28.57 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     |  3,840.20 ns |  24.867 ns | 16.448 ns |  49.04 |    0.32 | 0.0305 |    2600 B |       11.61 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |    335.04 ns |   1.706 ns |  1.129 ns |   4.28 |    0.03 | 0.0062 |     520 B |        2.32 |
|                          |            |                |             |              |            |           |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |    321.85 ns |  29.242 ns |  1.603 ns |   4.17 |    0.04 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |    431.72 ns |  15.275 ns |  0.837 ns |   5.60 |    0.05 | 0.0043 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           |  2,186.95 ns | 175.308 ns |  9.609 ns |  28.36 |    0.28 | 0.0153 |    1328 B |        5.93 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           |  3,746.18 ns | 268.420 ns | 14.713 ns |  48.59 |    0.47 | 0.0305 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           |  3,691.42 ns |  94.521 ns |  5.181 ns |  47.88 |    0.44 | 0.0267 |    2440 B |       10.89 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           |  3,813.14 ns | 223.312 ns | 12.240 ns |  49.46 |    0.47 | 0.0229 |    2312 B |       10.32 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           |  7,441.12 ns | 196.596 ns | 10.776 ns |  96.51 |    0.89 | 0.0458 |    4368 B |       19.50 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |    392.36 ns |  17.077 ns |  0.936 ns |   5.09 |    0.05 | 0.0062 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |     77.11 ns |  14.808 ns |  0.812 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 10,245.77 ns |  69.962 ns |  3.835 ns | 132.89 |    1.21 | 0.0763 |    6400 B |       28.57 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           |  3,838.60 ns | 528.145 ns | 28.949 ns |  49.79 |    0.56 | 0.0305 |    2600 B |       11.61 |
| Mask_Phone               | ShortRun   | 3              | 1           |    332.79 ns |  16.438 ns |  0.901 ns |   4.32 |    0.04 | 0.0062 |     520 B |        2.32 |
