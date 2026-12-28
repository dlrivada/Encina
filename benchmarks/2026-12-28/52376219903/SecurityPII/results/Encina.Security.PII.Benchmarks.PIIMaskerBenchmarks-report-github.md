```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.25 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|-------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |   327.42 ns |     9.246 ns |  5.502 ns |   4.46 |    0.10 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |   453.34 ns |     2.404 ns |  1.431 ns |   6.18 |    0.09 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     | 1,919.56 ns |    16.463 ns | 10.889 ns |  26.16 |    0.40 | 0.0591 |    1008 B |        4.50 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     | 3,496.65 ns |    27.498 ns | 18.188 ns |  47.66 |    0.72 | 0.1411 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     | 3,414.94 ns |    33.135 ns | 19.718 ns |  46.55 |    0.71 | 0.1335 |    2240 B |       10.00 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     | 3,525.65 ns |    27.189 ns | 16.180 ns |  48.06 |    0.72 | 0.1259 |    2144 B |        9.57 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     | 6,241.90 ns |    57.507 ns | 38.037 ns |  85.08 |    1.31 | 0.2518 |    4248 B |       18.96 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |   413.85 ns |     4.468 ns |  2.955 ns |   5.64 |    0.09 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |    73.38 ns |     1.685 ns |  1.115 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 8,686.29 ns |    93.812 ns | 62.051 ns | 118.40 |    1.88 | 0.3662 |    6248 B |       27.89 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     | 3,555.58 ns |    28.023 ns | 14.657 ns |  48.46 |    0.72 | 0.1411 |    2400 B |       10.71 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |   331.02 ns |     3.285 ns |  2.173 ns |   4.51 |    0.07 | 0.0310 |     520 B |        2.32 |
|                          |            |                |             |             |              |           |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |   326.05 ns |     8.667 ns |  0.475 ns |   4.60 |    0.05 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |   462.27 ns |    71.099 ns |  3.897 ns |   6.52 |    0.08 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           | 1,995.79 ns |   401.115 ns | 21.986 ns |  28.13 |    0.39 | 0.0572 |    1008 B |        4.50 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           | 3,604.35 ns | 1,184.177 ns | 64.909 ns |  50.81 |    0.94 | 0.1411 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           | 3,464.27 ns |   341.859 ns | 18.738 ns |  48.83 |    0.54 | 0.1335 |    2240 B |       10.00 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           | 3,599.06 ns |   572.725 ns | 31.393 ns |  50.73 |    0.64 | 0.1259 |    2144 B |        9.57 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           | 6,447.03 ns | 1,160.638 ns | 63.618 ns |  90.88 |    1.20 | 0.2518 |    4248 B |       18.96 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |   418.93 ns |   214.094 ns | 11.735 ns |   5.91 |    0.16 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |    70.95 ns |    15.065 ns |  0.826 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 8,436.25 ns | 1,809.173 ns | 99.167 ns | 118.92 |    1.70 | 0.3662 |    6248 B |       27.89 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           | 3,591.00 ns |   196.905 ns | 10.793 ns |  50.62 |    0.53 | 0.1411 |    2400 B |       10.71 |
| Mask_Phone               | ShortRun   | 3              | 1           |   337.23 ns |    16.273 ns |  0.892 ns |   4.75 |    0.05 | 0.0310 |     520 B |        2.32 |
