```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean         | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |-------------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| Mask_SSN                 | Job-YFEFPZ | 10             | Default     |    327.37 ns |   1.183 ns |  0.782 ns |   4.05 |    0.07 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | Job-YFEFPZ | 10             | Default     |    431.11 ns |   1.526 ns |  1.009 ns |   5.34 |    0.09 | 0.0043 |     384 B |        1.71 |
| MaskObject_NoAttributes  | Job-YFEFPZ | 10             | Default     |  2,197.30 ns |   9.347 ns |  4.889 ns |  27.19 |    0.48 | 0.0153 |    1328 B |        5.93 |
| MaskForAudit_SingleField | Job-YFEFPZ | 10             | Default     |  3,718.77 ns |   5.752 ns |  3.008 ns |  46.02 |    0.81 | 0.0305 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | Job-YFEFPZ | 10             | Default     |  3,603.45 ns |   7.869 ns |  5.205 ns |  44.60 |    0.79 | 0.0267 |    2440 B |       10.89 |
| MaskForLog_SingleField   | Job-YFEFPZ | 10             | Default     |  3,774.84 ns |  15.331 ns | 10.140 ns |  46.72 |    0.83 | 0.0267 |    2312 B |       10.32 |
| MaskForLog_MultiField    | Job-YFEFPZ | 10             | Default     |  7,443.63 ns |  15.920 ns | 10.530 ns |  92.12 |    1.62 | 0.0458 |    4368 B |       19.50 |
| Mask_CreditCard          | Job-YFEFPZ | 10             | Default     |    388.43 ns |   1.333 ns |  0.882 ns |   4.81 |    0.09 | 0.0062 |     544 B |        2.43 |
| Mask_Email               | Job-YFEFPZ | 10             | Default     |     80.83 ns |   2.252 ns |  1.489 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | Job-YFEFPZ | 10             | Default     | 10,235.54 ns |  36.394 ns | 21.658 ns | 126.67 |    2.24 | 0.0763 |    6400 B |       28.57 |
| MaskObject_SingleField   | Job-YFEFPZ | 10             | Default     |  3,757.14 ns |  14.971 ns |  9.903 ns |  46.50 |    0.83 | 0.0305 |    2600 B |       11.61 |
| Mask_Phone               | Job-YFEFPZ | 10             | Default     |    334.28 ns |   2.893 ns |  1.914 ns |   4.14 |    0.08 | 0.0062 |     520 B |        2.32 |
|                          |            |                |             |              |            |           |        |         |        |           |             |
| Mask_SSN                 | ShortRun   | 3              | 1           |    327.64 ns |  11.655 ns |  0.639 ns |   4.26 |    0.02 | 0.0062 |     520 B |        2.32 |
| Mask_WithRegexPattern    | ShortRun   | 3              | 1           |    429.59 ns |   4.887 ns |  0.268 ns |   5.59 |    0.03 | 0.0043 |     384 B |        1.71 |
| MaskObject_NoAttributes  | ShortRun   | 3              | 1           |  2,252.44 ns | 215.011 ns | 11.785 ns |  29.30 |    0.21 | 0.0153 |    1328 B |        5.93 |
| MaskForAudit_SingleField | ShortRun   | 3              | 1           |  3,732.46 ns |  90.749 ns |  4.974 ns |  48.55 |    0.27 | 0.0305 |    2600 B |       11.61 |
| MaskForAudit_NonGeneric  | ShortRun   | 3              | 1           |  3,660.40 ns |  93.957 ns |  5.150 ns |  47.62 |    0.26 | 0.0267 |    2440 B |       10.89 |
| MaskForLog_SingleField   | ShortRun   | 3              | 1           |  3,778.56 ns | 151.454 ns |  8.302 ns |  49.15 |    0.28 | 0.0267 |    2312 B |       10.32 |
| MaskForLog_MultiField    | ShortRun   | 3              | 1           |  7,414.09 ns | 231.038 ns | 12.664 ns |  96.44 |    0.53 | 0.0458 |    4368 B |       19.50 |
| Mask_CreditCard          | ShortRun   | 3              | 1           |    390.59 ns |  10.000 ns |  0.548 ns |   5.08 |    0.03 | 0.0062 |     544 B |        2.43 |
| Mask_Email               | ShortRun   | 3              | 1           |     76.88 ns |   8.639 ns |  0.474 ns |   1.00 |    0.00 | 0.0026 |     224 B |        1.00 |
| MaskObject_MultiField    | ShortRun   | 3              | 1           | 10,210.39 ns | 128.797 ns |  7.060 ns | 132.82 |    0.71 | 0.0763 |    6400 B |       28.57 |
| MaskObject_SingleField   | ShortRun   | 3              | 1           |  3,804.42 ns | 203.288 ns | 11.143 ns |  49.49 |    0.29 | 0.0305 |    2600 B |       11.61 |
| Mask_Phone               | ShortRun   | 3              | 1           |    334.37 ns |  20.080 ns |  1.101 ns |   4.35 |    0.03 | 0.0062 |     520 B |        2.32 |
