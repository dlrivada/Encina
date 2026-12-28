```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|-------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |   330.75 ns |     3.631 ns |  2.401 ns |   4.66 |    0.04 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |   463.05 ns |     2.861 ns |  1.496 ns |   6.52 |    0.04 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     | 1,937.61 ns |    17.078 ns | 10.163 ns |  27.28 |    0.21 | 0.0572 |    1008 B |        4.50 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     | 3,536.81 ns |    26.179 ns | 17.316 ns |  49.80 |    0.37 | 0.1411 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     | 3,446.09 ns |    27.324 ns | 16.260 ns |  48.53 |    0.36 | 0.1335 |    2240 B |       10.00 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     | 3,618.91 ns |    38.029 ns | 25.154 ns |  50.96 |    0.45 | 0.1259 |    2144 B |        9.57 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     | 6,335.16 ns |    60.215 ns | 39.828 ns |  89.21 |    0.75 | 0.2518 |    4248 B |       18.96 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |   426.80 ns |     5.142 ns |  2.690 ns |   6.01 |    0.05 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |    71.02 ns |     0.743 ns |  0.442 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 8,627.03 ns |    53.616 ns | 35.464 ns | 121.48 |    0.86 | 0.3662 |    6248 B |       27.89 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     | 3,621.23 ns |    29.824 ns | 19.727 ns |  50.99 |    0.40 | 0.1411 |    2400 B |       10.71 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |   341.40 ns |     9.823 ns |  6.497 ns |   4.81 |    0.09 | 0.0310 |     520 B |        2.32 |
|                          |            |                |             |             |              |           |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |   340.60 ns |     6.349 ns |  0.348 ns |   4.71 |    0.02 | 0.0310 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |   464.68 ns |    10.956 ns |  0.601 ns |   6.43 |    0.03 | 0.0229 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           | 1,992.80 ns |    28.883 ns |  1.583 ns |  27.56 |    0.12 | 0.0572 |    1008 B |        4.50 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           | 3,597.98 ns |   802.990 ns | 44.015 ns |  49.75 |    0.57 | 0.1411 |    2400 B |       10.71 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           | 3,594.23 ns |   265.492 ns | 14.553 ns |  49.70 |    0.27 | 0.1335 |    2240 B |       10.00 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           | 3,648.47 ns | 1,156.808 ns | 63.409 ns |  50.45 |    0.79 | 0.1259 |    2144 B |        9.57 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           | 6,386.67 ns |   771.079 ns | 42.265 ns |  88.32 |    0.63 | 0.2518 |    4248 B |       18.96 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |   424.79 ns |    39.953 ns |  2.190 ns |   5.87 |    0.04 | 0.0324 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |    72.32 ns |     6.472 ns |  0.355 ns |   1.00 |    0.00 | 0.0134 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 8,566.99 ns |   580.546 ns | 31.822 ns | 118.47 |    0.63 | 0.3662 |    6248 B |       27.89 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           | 3,579.72 ns |   362.247 ns | 19.856 ns |  49.50 |    0.32 | 0.1411 |    2400 B |       10.71 |
| Mask_Phone               | ShortRun   | 3              | 1           |   338.75 ns |    48.917 ns |  2.681 ns |   4.68 |    0.04 | 0.0310 |     520 B |        2.32 |
