```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error     | StdDev   | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|----------:|---------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |    421.6 ns |   1.26 ns |  0.75 ns |   4.20 |    0.02 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |    565.2 ns |   3.26 ns |  1.94 ns |   5.63 |    0.03 | 0.0038 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     |  2,885.4 ns |  21.22 ns | 12.63 ns |  28.74 |    0.16 | 0.0153 |    1328 B |        5.93 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     |  4,976.1 ns |  25.14 ns | 16.63 ns |  49.56 |    0.24 | 0.0305 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     |  4,859.7 ns |  30.93 ns | 18.41 ns |  48.40 |    0.25 | 0.0229 |    2440 B |       10.89 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     |  5,037.1 ns |  33.49 ns | 22.15 ns |  50.17 |    0.28 | 0.0229 |    2312 B |       10.32 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     |  9,842.7 ns |  76.20 ns | 50.40 ns |  98.04 |    0.60 | 0.0458 |    4368 B |       19.50 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |    515.5 ns |   1.35 ns |  0.81 ns |   5.13 |    0.02 | 0.0057 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |    100.4 ns |   0.64 ns |  0.38 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 13,540.1 ns | 103.34 ns | 61.50 ns | 134.86 |    0.76 | 0.0763 |    6400 B |       28.57 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     |  5,056.6 ns |  39.46 ns | 26.10 ns |  50.37 |    0.31 | 0.0305 |    2600 B |       11.61 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |    446.9 ns |   1.89 ns |  1.25 ns |   4.45 |    0.02 | 0.0062 |     520 B |        2.32 |
|                          |            |                |             |             |           |          |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |    425.3 ns |  31.20 ns |  1.71 ns |   4.23 |    0.02 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |    561.2 ns |  48.90 ns |  2.68 ns |   5.58 |    0.03 | 0.0038 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           |  2,916.2 ns | 203.96 ns | 11.18 ns |  29.02 |    0.15 | 0.0153 |    1328 B |        5.93 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           |  5,042.2 ns | 701.93 ns | 38.48 ns |  50.17 |    0.38 | 0.0305 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           |  4,861.8 ns | 213.65 ns | 11.71 ns |  48.38 |    0.21 | 0.0229 |    2440 B |       10.89 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           |  4,997.4 ns | 706.87 ns | 38.75 ns |  49.73 |    0.38 | 0.0229 |    2312 B |       10.32 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           |  9,795.9 ns | 434.14 ns | 23.80 ns |  97.47 |    0.42 | 0.0458 |    4368 B |       19.50 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |    521.0 ns |  18.97 ns |  1.04 ns |   5.18 |    0.02 | 0.0057 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |    100.5 ns |   7.98 ns |  0.44 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 13,458.0 ns | 327.18 ns | 17.93 ns | 133.91 |    0.53 | 0.0763 |    6400 B |       28.57 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           |  5,007.0 ns | 165.52 ns |  9.07 ns |  49.82 |    0.20 | 0.0305 |    2600 B |       11.61 |
| Mask_Phone               | ShortRun   | 3              | 1           |    447.1 ns |   7.89 ns |  0.43 ns |   4.45 |    0.02 | 0.0062 |     520 B |        2.32 |
